using System;
using System.IO;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;

namespace MitsubishiLaserOpc.Clients
{
    /// <summary>
    /// 單一 OPC UA TCP 連線與 Session (SecurityPolicy=None、匿名)。
    /// 非執行緒安全，由 MitsubishiOpcUaClient 負責序列化；任何例外後此連線即不可再用。
    /// </summary>
    internal sealed class UaSession : IDisposable
    {
        private const string PolicyNone = "http://opcfoundation.org/UA/SecurityPolicy#None";
        private const int MaxMessageBytes = 16 * 1024 * 1024;

        // 服務訊息的 Binary 編碼識別碼 (命名空間 0)
        private const ushort ServiceFault = 397;
        private const ushort GetEndpointsRequest = 428, GetEndpointsResponse = 431;
        private const ushort OpenChannelRequest = 446, OpenChannelResponse = 449;
        private const ushort CloseChannelRequest = 452;
        private const ushort CreateSessionRequest = 461, CreateSessionResponse = 464;
        private const ushort ActivateSessionRequest = 467, ActivateSessionResponse = 470;
        private const ushort CloseSessionRequest = 473, CloseSessionResponse = 476;
        private const ushort ReadRequest = 631, ReadResponse = 634;
        private const ushort WriteRequest = 673, WriteResponse = 676;
        private const ushort AnonymousToken = 321;

        private readonly TcpClient _client;
        private readonly NetworkStream _stream;
        private readonly string _endpoint;
        private readonly string _applicationName;
        private readonly int _timeoutMs;
        private uint _channelId, _tokenId, _sequence, _requestId;
        private byte[] _authToken = { 0, 0 };
        private bool _channelOpen, _sessionOpen;
        private uint _requestedLifetimeMs;
        private DateTime _renewAtUtc;

        private UaSession(TcpClient client, string endpoint, string applicationName, int timeoutMs)
        {
            _client = client;
            _stream = client.GetStream();
            _endpoint = endpoint;
            _applicationName = applicationName;
            _timeoutMs = timeoutMs;
        }

        public static UaSession Open(string endpoint, string applicationName, uint sessionTimeoutMs, int timeoutMs, uint channelLifetimeMs)
        {
            var uri = new Uri(endpoint);
            var session = new UaSession(ConnectTcp(uri.Host, uri.Port > 0 ? uri.Port : 4840, timeoutMs), endpoint, applicationName, timeoutMs);
            session._requestedLifetimeMs = channelLifetimeMs;
            try
            {
                session.Step("Hello", session.Hello);
                session.Step("OpenSecureChannel", () => session.OpenChannel(false));
                string policyId = null;
                session.Step("GetEndpoints", () => policyId = session.FindAnonymousPolicy());
                session.Step("CreateSession", () => session.CreateSession(sessionTimeoutMs));
                session.Step("ActivateSession", () => session.ActivateSession(policyId));
                return session;
            }
            catch
            {
                session.Dispose();
                throw;
            }
        }

        /// <summary>讀取節點值。解碼失敗時以 NotSupportedException 回報，連線仍可續用。</summary>
        public object Read(byte[] nodeId, out uint status)
        {
            UaWriter body = NewRequest(ReadRequest);
            body.F64(0);
            body.I32(2);                  // TimestampsToReturn = Both
            body.I32(1);
            body.Raw(nodeId);
            body.U32(13);                 // AttributeId = Value
            body.Str(null);
            body.U16(0);
            body.Str(null);
            UaReader reader = Exchange("MSG", body, ReadResponse);
            if (reader.Count() != 1) throw new InvalidDataException("OPC UA Read 回覆筆數不符");

            byte mask = reader.Byte();
            object value = (mask & 1) != 0 ? reader.Variant() : null;
            status = (mask & 2) != 0 ? reader.U32() : 0;
            return value;
        }

        /// <summary>寫入節點值並回傳狀態碼。送出後若發生例外，代表結果不明，呼叫端不可自動重送。</summary>
        public uint Write(byte[] nodeId, object value)
        {
            // 先編碼 Variant，型別不支援時不會送出任何資料
            var variant = new UaWriter();
            variant.Variant(value);

            UaWriter body = NewRequest(WriteRequest);
            body.I32(1);
            body.Raw(nodeId);
            body.U32(13);
            body.Str(null);
            body.Byte(1);                 // DataValue 僅含 Value
            body.Raw(variant.ToArray());
            UaReader reader = Exchange("MSG", body, WriteResponse);
            if (reader.Count() != 1) throw new InvalidDataException("OPC UA Write 回覆筆數不符");
            return reader.U32();
        }

        /// <summary>安全通道權杖到期前更新，否則 Server 會中斷連線。</summary>
        public void RenewIfNeeded()
        {
            if (DateTime.UtcNow >= _renewAtUtc) Step("RenewSecureChannel", () => OpenChannel(true));
        }

        private static TcpClient ConnectTcp(string host, int port, int timeoutMs)
        {
            var client = new TcpClient();
            try
            {
                IAsyncResult pending = client.BeginConnect(host, port, null, null);
                if (!pending.AsyncWaitHandle.WaitOne(timeoutMs))
                    throw new TimeoutException("連線 " + host + ":" + port + " 逾時");
                client.EndConnect(pending);
                client.NoDelay = true;
                client.ReceiveTimeout = timeoutMs;
                client.SendTimeout = timeoutMs;
                return client;
            }
            catch
            {
                client.Close();
                throw;
            }
        }

        private void Step(string name, Action action)
        {
            try { action(); }
            catch (Exception ex) { throw new InvalidOperationException("OPC UA " + name + " 失敗: " + ex.Message, ex); }
        }

        private void Hello()
        {
            var body = new UaWriter();
            body.U32(0);
            body.U32(65536);
            body.U32(65536);
            body.U32(0);
            body.U32(0);
            body.Str(_endpoint);
            SendFrame("HEL", body.ToArray());

            string type;
            char chunk;
            ReadFrame(out type, out chunk);
            if (type != "ACK") throw new InvalidDataException("預期 ACK，收到 " + type);
        }

        private void OpenChannel(bool renew)
        {
            UaWriter body = NewRequest(OpenChannelRequest);
            body.U32(0);                  // ClientProtocolVersion
            body.I32(renew ? 1 : 0);      // RequestType
            body.I32(1);                  // SecurityMode = None
            body.Bytes(null);             // ClientNonce
            body.U32(_requestedLifetimeMs);
            UaReader reader = Exchange("OPN", body, OpenChannelResponse);
            reader.U32();
            _channelId = reader.U32();
            _tokenId = reader.U32();
            reader.I64();
            uint lifetime = reader.U32();
            _renewAtUtc = DateTime.UtcNow.AddMilliseconds(Math.Max(1000, lifetime * 0.7));
            _channelOpen = true;
        }

        /// <summary>找出未加密端點中的匿名登入原則；沒有則代表現場需要帳號或加密。</summary>
        private string FindAnonymousPolicy()
        {
            UaWriter body = NewRequest(GetEndpointsRequest);
            body.Str(_endpoint);
            body.I32(-1);
            body.I32(-1);
            UaReader reader = Exchange("MSG", body, GetEndpointsResponse);

            var summary = new StringBuilder();
            string found = null;
            bool hasAnonymous = false;
            int count = reader.Count();
            for (int i = 0; i < count; i++)
            {
                reader.Str();
                reader.SkipApplicationDescription();
                reader.Bytes();
                int mode = reader.I32();
                string policy = reader.Str();
                int tokens = reader.Count();
                for (int t = 0; t < tokens; t++)
                {
                    string id = reader.Str();
                    int tokenType = reader.I32();
                    reader.Str();
                    reader.Str();
                    reader.Str();
                    if (mode == 1 && policy == PolicyNone && tokenType == 0 && !hasAnonymous)
                    {
                        found = id;
                        hasAnonymous = true;
                    }
                    summary.Append(" [mode=" + mode + ",token=" + tokenType + "]");
                }
                reader.Str();
                reader.Byte();
            }

            if (!hasAnonymous) throw new InvalidOperationException("Server 沒有「未加密＋匿名」端點，可用端點:" + summary);
            return found;
        }

        private void CreateSession(uint sessionTimeoutMs)
        {
            UaWriter body = NewRequest(CreateSessionRequest);
            body.Str("urn:" + Environment.MachineName + ":" + _applicationName);
            body.Str("urn:" + _applicationName);
            body.Byte(2);                 // LocalizedText：僅含文字
            body.Str(_applicationName);
            body.I32(1);                  // ApplicationType = Client
            body.Str(null);
            body.Str(null);
            body.I32(-1);
            body.Str(null);               // ServerUri
            body.Str(_endpoint);
            body.Str(_applicationName);
            var nonce = new byte[32];
            using (var random = RandomNumberGenerator.Create()) random.GetBytes(nonce);
            body.Bytes(nonce);
            body.Bytes(null);             // ClientCertificate
            body.F64(sessionTimeoutMs);
            body.U32(MaxMessageBytes);

            UaReader reader = Exchange("MSG", body, CreateSessionResponse);
            reader.NodeIdBytes();
            _authToken = reader.NodeIdBytes();
            _sessionOpen = true;
        }

        private void ActivateSession(string policyId)
        {
            UaWriter body = NewRequest(ActivateSessionRequest);
            body.Str(null);
            body.Bytes(null);
            body.I32(-1);
            body.I32(-1);
            var token = new UaWriter();
            token.Str(policyId);
            body.NumericNodeId(AnonymousToken);
            body.Byte(1);
            body.Bytes(token.ToArray());
            body.Str(null);
            body.Bytes(null);
            Exchange("MSG", body, ActivateSessionResponse);
        }

        public void Dispose()
        {
            // 仍嘗試關閉 Session，避免佔用機台的連線數；連線已中斷時不應久候
            try
            {
                _stream.ReadTimeout = Math.Min(_timeoutMs, 2000);
                _stream.WriteTimeout = Math.Min(_timeoutMs, 2000);
                if (_sessionOpen)
                {
                    _sessionOpen = false;
                    UaWriter body = NewRequest(CloseSessionRequest);
                    body.Byte(1);
                    Exchange("MSG", body, CloseSessionResponse);
                }
                if (_channelOpen)
                {
                    _channelOpen = false;
                    SendMessage("CLO", NewRequest(CloseChannelRequest));
                }
            }
            catch (Exception) { }
            _client.Close();
        }

        private UaWriter NewRequest(ushort typeId)
        {
            var writer = new UaWriter();
            writer.NumericNodeId(typeId);
            writer.Raw(_authToken);
            writer.I64(DateTime.UtcNow.ToFileTimeUtc());
            writer.U32(_requestId + 1);
            writer.U32(0);
            writer.Str(null);
            writer.U32((uint)_timeoutMs);
            writer.Raw(new byte[] { 0, 0, 0 });
            return writer;
        }

        private uint SendMessage(string type, UaWriter body)
        {
            var frame = new UaWriter();
            frame.U32(_channelId);
            if (type == "OPN")
            {
                frame.Str(PolicyNone);
                frame.Bytes(null);
                frame.Bytes(null);
            }
            else frame.U32(_tokenId);
            frame.U32(++_sequence);
            frame.U32(++_requestId);
            frame.Raw(body.ToArray());
            SendFrame(type, frame.ToArray());
            return _requestId;
        }

        private UaReader Exchange(string type, UaWriter body, ushort expected)
        {
            uint requestId = SendMessage(type, body);
            var payload = new MemoryStream();
            char chunk;
            do
            {
                string frameType;
                UaReader frame = ReadFrame(out frameType, out chunk);
                if (frameType != type) throw new InvalidDataException("預期 " + type + "，收到 " + frameType);
                frame.U32();
                if (type == "OPN")
                {
                    frame.Str();
                    frame.Bytes();
                    frame.Bytes();
                }
                else frame.U32();
                frame.U32();
                if (frame.U32() != requestId) throw new InvalidDataException("OPC UA RequestId 不符");
                if (chunk == 'A') throw new InvalidOperationException("Server 中止回覆 0x" + frame.U32().ToString("X8"));
                byte[] rest = frame.Rest();
                if (payload.Length + rest.Length > MaxMessageBytes) throw new InvalidDataException("OPC UA 回覆過大");
                payload.Write(rest, 0, rest.Length);
            } while (chunk == 'C');

            var reader = new UaReader(payload.ToArray());
            uint typeId = reader.NumericNodeId();
            uint result = reader.ResponseHeader();
            if (typeId == ServiceFault || (result & 0xC0000000) != 0)
                throw new InvalidOperationException("Server 回覆錯誤 0x" + result.ToString("X8"));
            if (typeId != expected) throw new InvalidDataException("OPC UA 回覆類型 " + typeId + "，預期 " + expected);
            return reader;
        }

        private void SendFrame(string type, byte[] body)
        {
            var frame = new UaWriter();
            frame.Raw(Encoding.ASCII.GetBytes(type + "F"));
            frame.U32((uint)(body.Length + 8));
            frame.Raw(body);
            byte[] bytes = frame.ToArray();
            _stream.Write(bytes, 0, bytes.Length);
        }

        private UaReader ReadFrame(out string type, out char chunk)
        {
            byte[] header = ReadExact(8);
            type = Encoding.ASCII.GetString(header, 0, 3);
            chunk = (char)header[3];
            uint size = BitConverter.ToUInt32(header, 4);
            if (size < 8 || size > MaxMessageBytes) throw new InvalidDataException("OPC UA 訊息長度異常: " + size);
            var reader = new UaReader(ReadExact((int)size - 8));
            if (type == "ERR")
            {
                uint code = reader.U32();
                throw new InvalidOperationException("Server 錯誤 0x" + code.ToString("X8") + " " + reader.Str());
            }
            return reader;
        }

        private byte[] ReadExact(int count)
        {
            var buffer = new byte[count];
            int offset = 0;
            while (offset < count)
            {
                int read = _stream.Read(buffer, offset, count - offset);
                if (read == 0) throw new EndOfStreamException("OPC UA Server 已關閉連線");
                offset += read;
            }
            return buffer;
        }
    }
}
