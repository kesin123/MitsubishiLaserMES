using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace Net40Probe
{
    /// <summary>
    /// 最小 OPC UA Binary 用戶端 (SecurityPolicy=None、匿名)。
    /// 僅實作建立連線、讀取與關閉，刻意不含任何寫入服務，確保測試不會改變機台狀態。
    /// </summary>
    internal sealed class OpcUaProbe : IDisposable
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
        private const ushort AnonymousToken = 321;

        private readonly TcpConnection _connection;
        private readonly string _endpoint;
        private readonly int _timeoutMs;
        private uint _channelId, _tokenId, _sequence, _requestId;
        private byte[] _authToken = { 0, 0 };
        private bool _channelOpen, _sessionOpen;

        private OpcUaProbe(TcpConnection connection, string endpoint, int timeoutMs)
        {
            _connection = connection;
            _endpoint = endpoint;
            _timeoutMs = timeoutMs;
        }

        public static string Run(string endpoint, string nodeId, int timeoutMs)
        {
            var uri = new Uri(endpoint);
            int port = uri.Port > 0 ? uri.Port : 4840;
            byte[] node = UaWriter.ParseNodeId(nodeId);

            using (var probe = new OpcUaProbe(TcpConnection.Open(uri.Host, port, timeoutMs), endpoint, timeoutMs))
            {
                probe.Step("Hello", probe.Hello);
                probe.Step("OpenSecureChannel", probe.OpenChannel);
                string policyId = null;
                probe.Step("GetEndpoints", () => policyId = probe.FindAnonymousPolicy());
                probe.Step("CreateSession", probe.CreateSession);
                probe.Step("ActivateSession", () => probe.ActivateSession(policyId));
                object value = null;
                probe.Step("Read", () => value = probe.Read(node));
                probe.Step("Close", probe.Close);
                return nodeId + " = " + value + " (" + (value == null ? "null" : value.GetType().Name) + ")，連線正常關閉";
            }
        }

        private void Step(string name, Action action)
        {
            try { action(); }
            catch (Exception ex) { throw new InvalidOperationException("OPC UA 步驟 " + name + " 失敗: " + ex.Message, ex); }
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

        private void OpenChannel()
        {
            UaWriter body = NewRequest(OpenChannelRequest);
            body.U32(0);          // ClientProtocolVersion
            body.I32(0);          // RequestType = Issue
            body.I32(1);          // SecurityMode = None
            body.Bytes(null);     // ClientNonce
            body.U32(600000);     // RequestedLifetime
            UaReader reader = Exchange("OPN", body, OpenChannelResponse);
            reader.U32();
            _channelId = reader.U32();
            _tokenId = reader.U32();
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

        private void CreateSession()
        {
            UaWriter body = NewRequest(CreateSessionRequest);
            body.Str("urn:" + Environment.MachineName + ":Net40Probe");
            body.Str("urn:Net40Probe");
            body.Byte(2);                 // LocalizedText：僅含文字
            body.Str("Net40Probe");
            body.I32(1);                  // ApplicationType = Client
            body.Str(null);
            body.Str(null);
            body.I32(-1);
            body.Str(null);               // ServerUri
            body.Str(_endpoint);
            body.Str("Net40Probe " + Guid.NewGuid().ToString("N").Substring(0, 8));
            byte[] nonce = new byte[32];
            new System.Security.Cryptography.RNGCryptoServiceProvider().GetBytes(nonce);
            body.Bytes(nonce);
            body.Bytes(null);             // ClientCertificate
            body.F64(60000);              // 異常中斷時，Server 於一分鐘內自動回收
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

        private object Read(byte[] nodeId)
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
            if (reader.Count() != 1) throw new InvalidDataException("Read 回覆筆數不符");

            byte mask = reader.Byte();
            object value = (mask & 1) != 0 ? reader.Variant() : null;
            uint status = (mask & 2) != 0 ? reader.U32() : 0;
            // 最高兩位元為 00 才是 Good
            if ((status & 0xC0000000) != 0) throw new InvalidOperationException("節點狀態 0x" + status.ToString("X8"));
            if (value == null) throw new InvalidOperationException("節點沒有值");
            return value;
        }

        private void Close()
        {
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

        public void Dispose()
        {
            // 中途失敗時仍嘗試關閉 Session，避免佔用機台的連線數
            try { Close(); }
            catch (Exception) { }
            _connection.Dispose();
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
                if (frame.U32() != requestId) throw new InvalidDataException("RequestId 不符");
                if (chunk == 'A') throw new InvalidOperationException("Server 中止回覆 0x" + frame.U32().ToString("X8"));
                byte[] rest = frame.Rest();
                if (payload.Length + rest.Length > MaxMessageBytes) throw new InvalidDataException("回覆過大");
                payload.Write(rest, 0, rest.Length);
            } while (chunk == 'C');

            var reader = new UaReader(payload.ToArray());
            uint typeId = reader.NumericNodeId();
            uint result = reader.ResponseHeader();
            if (typeId == ServiceFault || (result & 0xC0000000) != 0)
                throw new InvalidOperationException("Server 回覆錯誤 0x" + result.ToString("X8"));
            if (typeId != expected) throw new InvalidDataException("回覆類型 " + typeId + "，預期 " + expected);
            return reader;
        }

        private void SendFrame(string type, byte[] body)
        {
            var frame = new UaWriter();
            frame.Raw(Encoding.ASCII.GetBytes(type + "F"));
            frame.U32((uint)(body.Length + 8));
            frame.Raw(body);
            byte[] bytes = frame.ToArray();
            _connection.Stream.Write(bytes, 0, bytes.Length);
        }

        private UaReader ReadFrame(out string type, out char chunk)
        {
            byte[] header = _connection.ReadExact(8);
            type = Encoding.ASCII.GetString(header, 0, 3);
            chunk = (char)header[3];
            uint size = BitConverter.ToUInt32(header, 4);
            if (size < 8 || size > MaxMessageBytes) throw new InvalidDataException("訊息長度異常: " + size);
            var reader = new UaReader(_connection.ReadExact((int)size - 8));
            if (type == "ERR")
            {
                uint code = reader.U32();
                throw new InvalidOperationException("Server 錯誤 0x" + code.ToString("X8") + " " + reader.Str());
            }
            return reader;
        }
    }

    internal sealed class UaWriter
    {
        private readonly MemoryStream _stream = new MemoryStream();

        public void Raw(byte[] value) { _stream.Write(value, 0, value.Length); }
        public void Byte(byte value) { _stream.WriteByte(value); }
        public void U16(ushort value) { Raw(BitConverter.GetBytes(value)); }
        public void U32(uint value) { Raw(BitConverter.GetBytes(value)); }
        public void I32(int value) { Raw(BitConverter.GetBytes(value)); }
        public void I64(long value) { Raw(BitConverter.GetBytes(value)); }
        public void F64(double value) { Raw(BitConverter.GetBytes(value)); }
        public byte[] ToArray() { return _stream.ToArray(); }

        public void Bytes(byte[] value)
        {
            if (value == null) { I32(-1); return; }
            I32(value.Length);
            Raw(value);
        }

        public void Str(string value) { Bytes(value == null ? null : Encoding.UTF8.GetBytes(value)); }

        public void NumericNodeId(ushort id)
        {
            Byte(1);
            Byte(0);
            U16(id);
        }

        /// <summary>支援 ns=N;s=文字 與 ns=N;i=數字。</summary>
        public static byte[] ParseNodeId(string text)
        {
            ushort ns = 0;
            string rest = text;
            if (rest.StartsWith("ns=", StringComparison.Ordinal))
            {
                int split = rest.IndexOf(';');
                if (split < 0) throw new FormatException("NodeId 格式錯誤: " + text);
                ns = ushort.Parse(rest.Substring(3, split - 3), CultureInfo.InvariantCulture);
                rest = rest.Substring(split + 1);
            }

            var writer = new UaWriter();
            if (rest.StartsWith("s=", StringComparison.Ordinal))
            {
                writer.Byte(3);
                writer.U16(ns);
                writer.Str(rest.Substring(2));
            }
            else if (rest.StartsWith("i=", StringComparison.Ordinal))
            {
                writer.Byte(2);
                writer.U16(ns);
                writer.U32(uint.Parse(rest.Substring(2), CultureInfo.InvariantCulture));
            }
            else throw new FormatException("NodeId 格式錯誤: " + text);
            return writer.ToArray();
        }
    }

    internal sealed class UaReader
    {
        private readonly byte[] _data;
        private int _position;

        public UaReader(byte[] data) { _data = data; }

        private int Take(int count)
        {
            if (count < 0 || count > _data.Length - _position) throw new InvalidDataException("回覆資料長度不足");
            int start = _position;
            _position += count;
            return start;
        }

        public byte Byte() { return _data[Take(1)]; }
        public ushort U16() { return BitConverter.ToUInt16(_data, Take(2)); }
        public uint U32() { return BitConverter.ToUInt32(_data, Take(4)); }
        public int I32() { return BitConverter.ToInt32(_data, Take(4)); }

        /// <summary>陣列筆數；null 陣列 (-1) 視為 0。</summary>
        public int Count() { return Math.Max(0, I32()); }

        public byte[] Bytes()
        {
            int length = I32();
            return length < 0 ? null : Copy(length);
        }

        public string Str()
        {
            byte[] bytes = Bytes();
            return bytes == null ? null : Encoding.UTF8.GetString(bytes);
        }

        public byte[] Rest() { return Copy(_data.Length - _position); }

        private byte[] Copy(int count)
        {
            int start = Take(count);
            var result = new byte[count];
            Buffer.BlockCopy(_data, start, result, 0, count);
            return result;
        }

        public uint NumericNodeId()
        {
            byte kind = Byte();
            if (kind == 0) return Byte();
            if (kind == 1) { Byte(); return U16(); }
            if (kind == 2) { U16(); return U32(); }
            throw new InvalidDataException("非數字型 NodeId: " + kind);
        }

        /// <summary>原樣取出 NodeId 編碼，供 AuthenticationToken 回送。</summary>
        public byte[] NodeIdBytes()
        {
            int start = _position;
            switch (Byte())
            {
                case 0: Take(1); break;
                case 1: Take(3); break;
                case 2: Take(6); break;
                case 3: case 5: Take(2); Bytes(); break;
                case 4: Take(18); break;
                default: throw new InvalidDataException("NodeId 編碼不支援");
            }
            var result = new byte[_position - start];
            Buffer.BlockCopy(_data, start, result, 0, result.Length);
            return result;
        }

        public uint ResponseHeader()
        {
            Take(12);
            uint result = U32();
            SkipDiagnostic(0);
            int count = Count();
            for (int i = 0; i < count; i++) Str();
            NodeIdBytes();
            if (Byte() != 0) Bytes();
            return result;
        }

        private void SkipDiagnostic(int depth)
        {
            if (depth > 16) throw new InvalidDataException("DiagnosticInfo 層數過深");
            byte mask = Byte();
            for (int bit = 1; bit <= 8; bit <<= 1)
            {
                if ((mask & bit) != 0) Take(4);
            }
            if ((mask & 0x10) != 0) Str();
            if ((mask & 0x20) != 0) Take(4);
            if ((mask & 0x40) != 0) SkipDiagnostic(depth + 1);
        }

        public void SkipApplicationDescription()
        {
            Str();
            Str();
            byte mask = Byte();
            if ((mask & 1) != 0) Str();
            if ((mask & 2) != 0) Str();
            I32();
            Str();
            Str();
            int urls = Count();
            for (int i = 0; i < urls; i++) Str();
        }

        /// <summary>測試只讀單一純量值，陣列與結構不支援。</summary>
        public object Variant()
        {
            byte kind = Byte();
            switch (kind)
            {
                case 0: return null;
                case 1: return Byte() != 0;
                case 2: return unchecked((sbyte)Byte());
                case 3: return Byte();
                case 4: return BitConverter.ToInt16(_data, Take(2));
                case 5: return U16();
                case 6: return I32();
                case 7: return U32();
                case 8: return BitConverter.ToInt64(_data, Take(8));
                case 9: return BitConverter.ToUInt64(_data, Take(8));
                case 10: return BitConverter.ToSingle(_data, Take(4));
                case 11: return BitConverter.ToDouble(_data, Take(8));
                case 12: return Str();
                default: throw new InvalidDataException("不支援的資料型別代碼 " + kind);
            }
        }
    }
}
