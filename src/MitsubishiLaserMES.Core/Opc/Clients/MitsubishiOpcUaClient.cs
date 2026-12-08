using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using MitsubishiLaserOpc.Interfaces;
using MitsubishiLaserOpc.Models;
using MitsubishiLaserOpc.Nodes;
using MitsubishiLaserOpc.Services;

namespace MitsubishiLaserOpc.Clients
{
    /// <summary>
    /// 實機 OPC UA 用戶端。.NET 4.0 無法使用官方套件，因此以自製 Binary 協定實作，
    /// 僅支援 SecurityPolicy=None 與匿名登入。所有存取以 _gate 序列化。
    /// </summary>
    public sealed class MitsubishiOpcUaClient : IOpcUaClient, IDisposable
    {
        // 心跳須於 10 秒內更新，單次等待不可過長
        private const int OperationTimeoutMs = 4000;
        // 連線失敗後短時間內直接回報失敗，避免排隊的讀寫各自等待逾時
        private const int ReconnectBackoffMs = 2000;

        private readonly MitsubishiOpcUaOptions _options;
        private readonly IOpcAuditLogger _auditLogger;
        private readonly object _gate = new object();
        private UaSession _session;
        private DateTime _retryAfterUtc = DateTime.MinValue;
        private string _lastConnectError = string.Empty;
        private bool _disposed;

        public MitsubishiOpcUaClient(MitsubishiOpcUaOptions options)
            : this(options, null)
        {
        }

        public MitsubishiOpcUaClient(MitsubishiOpcUaOptions options, IOpcAuditLogger auditLogger)
        {
            if (options == null) throw new ArgumentNullException("options");
            _options = options;
            _auditLogger = auditLogger ?? new CsvOpcAuditLogger(GetAuditLogDirectory(options));
        }

        public string AuditLogFilePath { get { return _auditLogger.CurrentLogFilePath; } }

        public bool IsConnected { get { return _session != null; } }

        public Task ConnectAsync(CancellationToken cancellationToken = default(CancellationToken))
        {
            return TaskCompat.Run(() =>
            {
                lock (_gate)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    _retryAfterUtc = DateTime.MinValue;
                    EnsureSession();
                }
            }, cancellationToken);
        }

        public Task DisconnectAsync()
        {
            return TaskCompat.Run(() =>
            {
                lock (_gate) CloseSession("OPC UA session disconnected.");
            });
        }

        public Task<OpcReadResult> ReadAsync(NodeDescriptor node, CancellationToken cancellationToken = default(CancellationToken))
        {
            return TaskCompat.Run(() => Read(node, cancellationToken));
        }

        public Task<OpcWriteResult> WriteAsync(NodeDescriptor node, object value, CancellationToken cancellationToken = default(CancellationToken))
        {
            return TaskCompat.Run(() => Write(node, value, cancellationToken));
        }

        public IDisposable Subscribe(ICollection<NodeDescriptor> nodes, Action<OpcSubscriptionUpdate> onUpdate)
        {
            // 系統以輪詢取得狀態，沒有使用訂閱
            throw new NotSupportedException("此用戶端不支援 OPC UA 訂閱。");
        }

        private OpcReadResult Read(NodeDescriptor node, CancellationToken cancellationToken)
        {
            try
            {
                object value;
                uint status = 0;
                lock (_gate)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    value = Execute(session => session.Read(ResolveNodeId(node), out status));
                }

                string statusText = FormatStatus(status);
                OpcReadResult result = IsGood(status)
                    ? new OpcReadResult(true, value, statusText)
                    : new OpcReadResult(false, value, statusText, statusText);
                WriteAudit("Read", node, null, value, result.StatusCode, result.Succeeded, result.Error);
                return result;
            }
            catch (Exception ex)
            {
                WriteAudit("Read", node, null, null, "Bad", false, ex.Message);
                return new OpcReadResult(false, null, "Bad", ex.Message);
            }
        }

        private OpcWriteResult Write(NodeDescriptor node, object value, CancellationToken cancellationToken)
        {
            try
            {
                uint status;
                lock (_gate)
                {
                    // 取得鎖之後再檢查，避免已取消的指令延後才送進機台
                    cancellationToken.ThrowIfCancellationRequested();
                    status = Execute(session => session.Write(ResolveNodeId(node), value));
                }

                string statusText = FormatStatus(status);
                OpcWriteResult result = IsGood(status)
                    ? new OpcWriteResult(true, statusText)
                    : new OpcWriteResult(false, statusText, statusText);
                WriteAudit("Write", node, value, null, result.StatusCode, result.Succeeded, result.Error);
                return result;
            }
            catch (Exception ex)
            {
                WriteAudit("Write", node, value, null, "Bad", false, ex.Message);
                return new OpcWriteResult(false, "Bad", ex.Message);
            }
        }

        /// <summary>
        /// 執行一次通訊，失敗時捨棄連線，由下一次操作重建。
        /// 刻意不重送：寫入逾時無法得知機台是否已收到，重送可能造成重複動作。
        /// </summary>
        private T Execute<T>(Func<UaSession, T> operation)
        {
            UaSession session = EnsureSession();
            try
            {
                session.RenewIfNeeded();
                return operation(session);
            }
            catch (NotSupportedException)
            {
                // 型別不支援不影響連線，完整回覆已收完或尚未送出
                throw;
            }
            catch (FormatException)
            {
                throw;
            }
            catch (Exception ex)
            {
                CloseSession("OPC UA session dropped: " + ex.Message);
                throw;
            }
        }

        private UaSession EnsureSession()
        {
            if (_disposed) throw new ObjectDisposedException("MitsubishiOpcUaClient");
            if (_session != null) return _session;
            if (DateTime.UtcNow < _retryAfterUtc)
                throw new InvalidOperationException("OPC UA 未連線，等待重試: " + _lastConnectError);

            try
            {
                if (string.IsNullOrWhiteSpace(_options.EndpointUrl))
                    throw new InvalidOperationException("OPC UA EndpointUrl is required.");
                if (_options.UseSecurity)
                    throw new NotSupportedException("此版本不支援 OPC UA 加密連線，請將 UseSecurity 設為 false。");
                if (!string.IsNullOrWhiteSpace(_options.UserName))
                    throw new NotSupportedException("此版本僅支援 OPC UA 匿名登入。");

                _session = UaSession.Open(_options.EndpointUrl, _options.ApplicationName,
                    _options.SessionTimeoutMs, OperationTimeoutMs, _options.ChannelLifetimeMs);
                WriteAudit("Connect", null, null, null, "Good", true, "OPC UA session connected. Endpoint=" + _options.EndpointUrl);
                return _session;
            }
            catch (Exception ex)
            {
                _lastConnectError = ex.Message;
                _retryAfterUtc = DateTime.UtcNow.AddMilliseconds(ReconnectBackoffMs);
                WriteAudit("Connect", null, null, null, "Bad", false, ex.Message);
                throw;
            }
        }

        private void CloseSession(string reason)
        {
            if (_session == null) return;
            UaSession session = _session;
            _session = null;
            session.Dispose();
            WriteAudit("Disconnect", null, null, null, "Good", true, reason);
        }

        public void Dispose()
        {
            lock (_gate)
            {
                // 標記後，仍在排隊的讀寫不會再重建連線
                _disposed = true;
                CloseSession("OPC UA session disconnected.");
            }
        }

        private static bool IsGood(uint status) { return (status & 0xC0000000) == 0; }

        private static string FormatStatus(uint status) { return status == 0 ? "Good" : "0x" + status.ToString("X8"); }

        private byte[] ResolveNodeId(NodeDescriptor node)
        {
            string configured;
            return UaWriter.ParseNodeId(_options.NodeIdsBySpecTag.TryGetValue(node.SpecTag, out configured)
                ? configured
                : "ns=" + _options.DefaultNamespaceIndex + ";s=" + node.SpecTag);
        }

        private static string GetAuditLogDirectory(MitsubishiOpcUaOptions options)
        {
            return !string.IsNullOrWhiteSpace(options.AuditLogDirectory)
                ? options.AuditLogDirectory
                : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs");
        }

        private void WriteAudit(string direction, NodeDescriptor node, object requestValue, object responseValue,
            string statusCode, bool succeeded, string message)
        {
            _auditLogger.Write(new OpcAuditLogEntry(
                DateTime.Now,
                direction,
                node == null ? string.Empty : node.Node.ToString(),
                node == null ? string.Empty : node.SpecTag,
                requestValue,
                responseValue,
                statusCode,
                succeeded,
                message));
        }
    }
}
