using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace MitsubishiLaserMES.Core.Services.Eap
{
    /// <summary>
    /// MQTT 3.1.1 用戶端 (無 TLS)，提供訂閱與 QoS 1 發送。
    /// 一個執行個體對應一次連線，斷線後由呼叫端建立新的執行個體。
    /// </summary>
    internal sealed class Mqtt311Client : IDisposable
    {
        private const int TimeoutMs = 10000;
        private const int KeepAliveSec = 15;
        private const int PingIntervalMs = 5000;
        private const int MaxPacketBytes = 16 * 1024 * 1024;
        private static readonly string[] ConnectErrors =
        {
            "", "不支援 MQTT 3.1.1", "ClientId 被拒絕", "Broker 無法服務", "帳號或密碼錯誤", "未授權"
        };

        private readonly object _sendLock = new object();
        private readonly object _stateLock = new object();
        private readonly Dictionary<ushort, TaskCompletionSource<byte>> _pending = new Dictionary<ushort, TaskCompletionSource<byte>>();
        private readonly BlockingCollection<Incoming> _incoming = new BlockingCollection<Incoming>();
        private TcpClient _tcp;
        private NetworkStream _stream;
        private Timer _pingTimer;
        private ushort _packetId;
        private volatile bool _connected;
        private bool _closed;
        private int _lastReceiveTick;

        private sealed class Incoming
        {
            public string Topic;
            public string Payload;
            public ushort PacketId;
        }

        public bool IsConnected { get { return _connected; } }

        /// <summary>收到訊息。由專屬執行緒依序呼叫，不會阻塞 ACK 與心跳的接收。</summary>
        public event Action<string, string> MessageReceived;

        /// <summary>連線成功後非主動斷線時觸發一次。</summary>
        public event Action<string> ConnectionLost;

        public void Connect(string host, int port, string clientId, string user, string password)
        {
            var tcp = new TcpClient();
            try
            {
                IAsyncResult pending = tcp.BeginConnect(host, port, null, null);
                if (!pending.AsyncWaitHandle.WaitOne(TimeoutMs)) throw new TimeoutException("連線 " + host + ":" + port + " 逾時");
                tcp.EndConnect(pending);
                tcp.NoDelay = true;
                tcp.SendTimeout = TimeoutMs;
                tcp.ReceiveTimeout = TimeoutMs;

                lock (_stateLock)
                {
                    if (_closed) throw new ObjectDisposedException("Mqtt311Client");
                    _tcp = tcp;
                    _stream = tcp.GetStream();
                }

                Send(BuildConnect(clientId, user, password));
                byte[] ack = ReadExact(4);
                if (ack[0] != 0x20 || ack[1] != 2) throw new InvalidDataException("CONNACK 格式不符");
                if (ack[3] != 0)
                    throw new InvalidOperationException("Broker 拒絕連線: " + (ack[3] < ConnectErrors.Length ? ConnectErrors[ack[3]] : "代碼 " + ack[3]));
            }
            catch
            {
                tcp.Close();
                throw;
            }

            // 連線後由心跳逾時判定斷線，接收執行緒不設逾時
            tcp.ReceiveTimeout = 0;
            lock (_stateLock)
            {
                if (_closed) throw new ObjectDisposedException("Mqtt311Client");
                _lastReceiveTick = Environment.TickCount;
                _connected = true;
                _pingTimer = new Timer(_ => OnPingTimer(), null, PingIntervalMs, PingIntervalMs);
            }
            new Thread(ReceiveLoop) { IsBackground = true, Name = "MqttReceive" }.Start();
            new Thread(DispatchLoop) { IsBackground = true, Name = "MqttDispatch" }.Start();
        }

        public async Task SubscribeAsync(string topic, CancellationToken token)
        {
            byte code = await RequestAsync(id =>
            {
                var body = new MemoryStream();
                WriteU16(body, id);
                WriteString(body, topic);
                body.WriteByte(1);
                return Packet(0x82, body);
            }, token).ConfigureAwait(false);
            if (code > 2) throw new InvalidOperationException("Broker 拒絕訂閱主題 " + topic);
        }

        /// <summary>以 QoS 1 發送，收到 PUBACK 才算完成。</summary>
        public Task PublishAsync(string topic, string payload, CancellationToken token)
        {
            return RequestAsync(id =>
            {
                var body = new MemoryStream();
                WriteString(body, topic);
                WriteU16(body, id);
                byte[] bytes = Encoding.UTF8.GetBytes(payload);
                body.Write(bytes, 0, bytes.Length);
                return Packet(0x32, body);
            }, token);
        }

        public void Dispose()
        {
            try
            {
                if (_connected) Send(new byte[] { 0xE0, 0x00 });
            }
            catch (Exception) { }
            Close("用戶端主動斷線", false);
        }

        private async Task<byte> RequestAsync(Func<ushort, byte[]> build, CancellationToken token)
        {
            var tcs = new TaskCompletionSource<byte>(TaskCompat.AsyncContinuations);
            ushort id;
            lock (_stateLock)
            {
                if (!_connected) throw new InvalidOperationException("MQTT 未連線");
                do { _packetId = (ushort)(_packetId == ushort.MaxValue ? 1 : _packetId + 1); } while (_pending.ContainsKey(_packetId));
                id = _packetId;
                _pending[id] = tcs;
            }

            try
            {
                byte[] packet = build(id);
                // 網路寫入可能阻塞，不可佔用呼叫端 (可能是 UI) 執行緒
                await TaskCompat.Run(() => SendOrClose(packet)).ConfigureAwait(false);

                using (CancellationTokenSource timeout = TaskCompat.CreateTimeoutSource(TimeoutMs))
                using (timeout.Token.Register(() => tcs.TrySetException(new TimeoutException("MQTT 等待 Broker 確認逾時"))))
                using (token.Register(() => tcs.TrySetCanceled()))
                {
                    return await tcs.Task.ConfigureAwait(false);
                }
            }
            finally
            {
                lock (_stateLock) _pending.Remove(id);
            }
        }

        private void Complete(ushort id, byte code)
        {
            TaskCompletionSource<byte> tcs;
            lock (_stateLock)
            {
                if (!_pending.TryGetValue(id, out tcs)) return;
            }
            tcs.TrySetResult(code);
        }

        private void OnPingTimer()
        {
            // 計時器執行緒的未處理例外會終止程式，一律轉為斷線處理
            try
            {
                if (!_connected) return;
                if (unchecked(Environment.TickCount - _lastReceiveTick) > KeepAliveSec * 1500)
                {
                    Close("Broker 無回應", true);
                    return;
                }
                Send(new byte[] { 0xC0, 0x00 });
            }
            catch (Exception ex)
            {
                Close(ex.Message, true);
            }
        }

        private void ReceiveLoop()
        {
            try
            {
                while (true)
                {
                    byte header = ReadExact(1)[0];
                    byte[] body = ReadExact(ReadLength());
                    _lastReceiveTick = Environment.TickCount;
                    switch (header >> 4)
                    {
                        case 3: HandlePublish(header, body); break;
                        case 4: Complete(U16(body, 0), 0); break;
                        case 9:
                            if (body.Length < 3) throw new InvalidDataException("SUBACK 格式不符");
                            Complete(U16(body, 0), body[2]);
                            break;
                    }
                }
            }
            catch (Exception ex)
            {
                Close(ex.Message, true);
            }
        }

        private void HandlePublish(byte header, byte[] body)
        {
            int qos = (header >> 1) & 3;
            if (qos > 1) throw new InvalidDataException("收到未協議的 QoS 等級");
            int topicLength = U16(body, 0);
            int offset = 2 + topicLength;
            ushort id = 0;
            if (offset > body.Length) throw new InvalidDataException("PUBLISH 格式不符");
            if (qos == 1)
            {
                id = U16(body, offset);
                offset += 2;
            }
            _incoming.Add(new Incoming
            {
                Topic = Encoding.UTF8.GetString(body, 2, topicLength),
                Payload = Encoding.UTF8.GetString(body, offset, body.Length - offset),
                PacketId = id
            });
        }

        private void DispatchLoop()
        {
            foreach (Incoming message in _incoming.GetConsumingEnumerable())
            {
                // 斷線後不再處理殘留訊息：未確認者 Broker 不會視為已送達
                if (!_connected) break;
                try
                {
                    Action<string, string> handler = MessageReceived;
                    if (handler != null) handler(message.Topic, message.Payload);
                }
                catch (Exception) { /* 訊息處理失敗不可中斷連線 */ }

                try
                {
                    if (message.PacketId != 0)
                        SendOrClose(new byte[] { 0x40, 2, (byte)(message.PacketId >> 8), (byte)message.PacketId });
                }
                catch (Exception) { break; }
            }
        }

        private void Close(string reason, bool notify)
        {
            List<TaskCompletionSource<byte>> waiting;
            bool wasConnected;
            lock (_stateLock)
            {
                if (_closed) return;
                _closed = true;
                wasConnected = _connected;
                _connected = false;
                waiting = new List<TaskCompletionSource<byte>>(_pending.Values);
                if (_pingTimer != null) _pingTimer.Dispose();
                if (_tcp != null) _tcp.Close();
            }

            try { _incoming.CompleteAdding(); }
            catch (ObjectDisposedException) { }
            foreach (TaskCompletionSource<byte> tcs in waiting) tcs.TrySetException(new IOException("MQTT 連線中斷: " + reason));

            if (!notify || !wasConnected) return;
            Action<string> handler = ConnectionLost;
            if (handler == null) return;
            try { handler(reason); }
            catch (Exception) { /* 通知失敗不可使背景執行緒終止程式 */ }
        }

        private void SendOrClose(byte[] packet)
        {
            try { Send(packet); }
            catch (Exception ex)
            {
                Close(ex.Message, true);
                throw;
            }
        }

        private void Send(byte[] packet)
        {
            lock (_sendLock) _stream.Write(packet, 0, packet.Length);
        }

        private int ReadLength()
        {
            int value = 0;
            for (int shift = 0; shift < 28; shift += 7)
            {
                int digit = ReadExact(1)[0];
                value |= (digit & 0x7F) << shift;
                if ((digit & 0x80) != 0) continue;
                if (value > MaxPacketBytes) throw new InvalidDataException("MQTT 訊息過大");
                return value;
            }
            throw new InvalidDataException("MQTT 長度欄位異常");
        }

        private byte[] ReadExact(int count)
        {
            var buffer = new byte[count];
            int offset = 0;
            while (offset < count)
            {
                int read = _stream.Read(buffer, offset, count - offset);
                if (read == 0) throw new EndOfStreamException("Broker 已關閉連線");
                offset += read;
            }
            return buffer;
        }

        private static byte[] BuildConnect(string clientId, string user, string password)
        {
            bool hasUser = !string.IsNullOrWhiteSpace(user);
            var body = new MemoryStream();
            WriteString(body, "MQTT");
            body.WriteByte(4);                                   // 協定版本 3.1.1
            body.WriteByte((byte)(0x02 | (hasUser ? 0xC0 : 0))); // CleanSession、帳號、密碼
            WriteU16(body, KeepAliveSec);
            WriteString(body, clientId);
            if (hasUser)
            {
                WriteString(body, user);
                WriteString(body, password ?? string.Empty);
            }
            return Packet(0x10, body);
        }

        private static byte[] Packet(byte header, MemoryStream body)
        {
            if (body.Length > MaxPacketBytes) throw new ArgumentException("MQTT 訊息過大");
            var packet = new MemoryStream();
            packet.WriteByte(header);
            int remaining = (int)body.Length;
            do
            {
                int digit = remaining % 128;
                remaining /= 128;
                packet.WriteByte((byte)(remaining > 0 ? digit | 0x80 : digit));
            } while (remaining > 0);
            body.WriteTo(packet);
            return packet.ToArray();
        }

        private static void WriteString(Stream stream, string value)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(value);
            if (bytes.Length > ushort.MaxValue) throw new ArgumentException("MQTT 字串過長");
            WriteU16(stream, (ushort)bytes.Length);
            stream.Write(bytes, 0, bytes.Length);
        }

        private static void WriteU16(Stream stream, ushort value)
        {
            stream.WriteByte((byte)(value >> 8));
            stream.WriteByte((byte)value);
        }

        private static ushort U16(byte[] data, int offset)
        {
            if (offset + 2 > data.Length) throw new InvalidDataException("MQTT 訊息長度不足");
            return (ushort)((data[offset] << 8) | data[offset + 1]);
        }
    }
}
