using System;

namespace MitsubishiLaserOpc.Models
{
    /// <summary>單一 OPC 項目的最近讀取結果 (不可變，可安全跨執行緒傳遞)。</summary>
    public sealed class OpcLiveValue
    {
        public OpcLiveValue(string tag, object value, bool succeeded, string error, DateTime? lastSuccessTime, int readTick)
        {
            Tag = tag;
            Value = value;
            Succeeded = succeeded;
            Error = error;
            LastSuccessTime = lastSuccessTime;
            _readTick = readTick;
        }

        private readonly int _readTick;

        public string Tag { get; private set; }

        /// <summary>最近一次讀取成功的值；讀取失敗時保留前次值。</summary>
        public object Value { get; private set; }

        /// <summary>最近一次讀取是否成功。</summary>
        public bool Succeeded { get; private set; }

        public string Error { get; private set; }

        /// <summary>最近一次讀取成功的時間，從未成功則為 null。</summary>
        public DateTime? LastSuccessTime { get; private set; }

        /// <summary>距離最近一次讀取的毫秒數。採用系統計時，不受電腦校時影響。</summary>
        public int AgeMs
        {
            get { return unchecked(Environment.TickCount - _readTick); }
        }
    }
}
