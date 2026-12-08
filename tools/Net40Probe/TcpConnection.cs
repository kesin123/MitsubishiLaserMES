using System;
using System.IO;
using System.Net.Sockets;

namespace Net40Probe
{
    /// <summary>具備連線與讀寫逾時的 TCP 連線 (IPv4)。</summary>
    internal sealed class TcpConnection : IDisposable
    {
        private readonly TcpClient _client;

        private TcpConnection(TcpClient client)
        {
            _client = client;
            Stream = client.GetStream();
        }

        public NetworkStream Stream { get; private set; }

        public static TcpConnection Open(string host, int port, int timeoutMs)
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
                return new TcpConnection(client);
            }
            catch
            {
                client.Close();
                throw;
            }
        }

        public byte[] ReadExact(int count)
        {
            var buffer = new byte[count];
            int offset = 0;
            while (offset < count)
            {
                int read = Stream.Read(buffer, offset, count - offset);
                if (read == 0) throw new EndOfStreamException("對方已關閉連線");
                offset += read;
            }
            return buffer;
        }

        public void Dispose() { _client.Close(); }
    }
}
