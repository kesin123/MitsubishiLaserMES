using System;
using System.IO;
using System.Text;

namespace Net40Probe
{
    /// <summary>MQTT 3.1.1 連線測試：只送 CONNECT 與 DISCONNECT，不訂閱、不發送。</summary>
    internal static class MqttProbe
    {
        private static readonly string[] Reasons =
        {
            "接受連線", "不支援 MQTT 3.1.1", "ClientId 被拒絕", "Broker 無法服務", "帳號或密碼錯誤", "未授權"
        };

        public static string Run(string host, int port, string user, string password, int timeoutMs)
        {
            string clientId = "Net40Probe" + Guid.NewGuid().ToString("N").Substring(0, 8);
            using (TcpConnection connection = TcpConnection.Open(host, port, timeoutMs))
            {
                byte[] packet = BuildConnect(clientId, user, password);
                connection.Stream.Write(packet, 0, packet.Length);

                byte[] ack = connection.ReadExact(4);
                if (ack[0] != 0x20 || ack[1] != 2)
                    throw new InvalidDataException("CONNACK 格式不符: " + BitConverter.ToString(ack));
                if (ack[3] != 0)
                    throw new InvalidOperationException("Broker 拒絕連線: " + (ack[3] < Reasons.Length ? Reasons[ack[3]] : "代碼 " + ack[3]));

                connection.Stream.Write(new byte[] { 0xE0, 0x00 }, 0, 2);
                return "ClientId=" + clientId + "，已連線並正常斷線";
            }
        }

        private static byte[] BuildConnect(string clientId, string user, string password)
        {
            bool hasUser = !string.IsNullOrEmpty(user);
            var body = new MemoryStream();
            WriteString(body, "MQTT");
            body.WriteByte(4);                                  // 協定版本 3.1.1
            body.WriteByte((byte)(0x02 | (hasUser ? 0xC0 : 0))); // CleanSession、帳號、密碼
            body.WriteByte(0);
            body.WriteByte(30);                                 // KeepAlive 秒數
            WriteString(body, clientId);
            if (hasUser)
            {
                WriteString(body, user);
                WriteString(body, password ?? string.Empty);
            }

            var packet = new MemoryStream();
            packet.WriteByte(0x10);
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
            stream.WriteByte((byte)(bytes.Length >> 8));
            stream.WriteByte((byte)bytes.Length);
            stream.Write(bytes, 0, bytes.Length);
        }
    }
}
