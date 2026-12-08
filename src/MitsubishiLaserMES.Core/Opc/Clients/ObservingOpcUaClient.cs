using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MitsubishiLaserOpc.Interfaces;
using MitsubishiLaserOpc.Models;
using MitsubishiLaserOpc.Nodes;

namespace MitsubishiLaserOpc.Clients
{
    /// <summary>讀值觀察器：讀取結果經過時記下最新值供畫面檢視，不產生額外讀取，寫入原樣轉交。</summary>
    public sealed class ObservingOpcUaClient : IOpcUaClient, IDisposable
    {
        private readonly IOpcUaClient _inner;
        private readonly Dictionary<string, OpcLiveValue> _values = new Dictionary<string, OpcLiveValue>(StringComparer.Ordinal);

        public ObservingOpcUaClient(IOpcUaClient inner)
        {
            if (inner == null) throw new ArgumentNullException("inner");
            _inner = inner;
        }

        public async Task<OpcReadResult> ReadAsync(NodeDescriptor node, CancellationToken cancellationToken = default(CancellationToken))
        {
            OpcReadResult result;
            try
            {
                result = await _inner.ReadAsync(node, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                // 中斷連線時的取消不視為讀取失敗
                throw;
            }
            catch (Exception ex)
            {
                Record(node, false, null, ex.Message);
                throw;
            }

            if (result != null)
            {
                Record(node, result.Succeeded, result.Value,
                    string.IsNullOrEmpty(result.Error) || result.Error == result.StatusCode ? result.StatusCode : result.StatusCode + " " + result.Error);
            }
            return result;
        }

        public Task<OpcWriteResult> WriteAsync(NodeDescriptor node, object value, CancellationToken cancellationToken = default(CancellationToken))
        {
            return _inner.WriteAsync(node, value, cancellationToken);
        }

        public IDisposable Subscribe(ICollection<NodeDescriptor> nodes, Action<OpcSubscriptionUpdate> onUpdate)
        {
            return _inner.Subscribe(nodes, onUpdate);
        }

        /// <summary>取得目前所有讀值的複本。</summary>
        public IDictionary<string, OpcLiveValue> GetSnapshot()
        {
            lock (_values)
            {
                return new Dictionary<string, OpcLiveValue>(_values, StringComparer.Ordinal);
            }
        }

        public void Dispose()
        {
            var disposable = _inner as IDisposable;
            if (disposable != null) disposable.Dispose();
        }

        private void Record(NodeDescriptor node, bool succeeded, object value, string error)
        {
            if (node == null || node.SpecTag == null) return;

            lock (_values)
            {
                OpcLiveValue previous;
                _values.TryGetValue(node.SpecTag, out previous);
                _values[node.SpecTag] = new OpcLiveValue(
                    node.SpecTag,
                    succeeded ? value : (previous == null ? null : previous.Value),
                    succeeded,
                    succeeded ? string.Empty : error,
                    succeeded ? DateTime.Now : (previous == null ? (DateTime?)null : previous.LastSuccessTime),
                    Environment.TickCount);
            }
        }
    }
}
