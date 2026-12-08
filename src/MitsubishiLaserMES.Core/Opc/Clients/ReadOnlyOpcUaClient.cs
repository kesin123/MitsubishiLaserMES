using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MitsubishiLaserOpc.Interfaces;
using MitsubishiLaserOpc.Nodes;

namespace MitsubishiLaserOpc.Clients
{
    /// <summary>唯讀模式：於通訊層擋下所有寫入 (含心跳、模式切換與配方交握)，讀取照常。</summary>
    public sealed class ReadOnlyOpcUaClient : IOpcUaClient, IDisposable
    {
        private readonly IOpcUaClient _inner;

        public ReadOnlyOpcUaClient(IOpcUaClient inner)
        {
            if (inner == null) throw new ArgumentNullException("inner");
            _inner = inner;
        }

        public Task<OpcReadResult> ReadAsync(NodeDescriptor node, CancellationToken cancellationToken = default(CancellationToken))
        {
            return _inner.ReadAsync(node, cancellationToken);
        }

        public Task<OpcWriteResult> WriteAsync(NodeDescriptor node, object value, CancellationToken cancellationToken = default(CancellationToken))
        {
            return TaskCompat.FromResult(new OpcWriteResult(false, "ReadOnlyMode", "唯讀模式已啟用，未寫入機台"));
        }

        public IDisposable Subscribe(ICollection<NodeDescriptor> nodes, Action<OpcSubscriptionUpdate> onUpdate)
        {
            return _inner.Subscribe(nodes, onUpdate);
        }

        public void Dispose()
        {
            var disposable = _inner as IDisposable;
            if (disposable != null) disposable.Dispose();
        }
    }
}
