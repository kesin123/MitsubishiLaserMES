using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using MitsubishiLaserMES.Core.Models.Config;
using MitsubishiLaserMES.Core.Models.Eap;

namespace MitsubishiLaserMES.Core.Services.Measurement
{
    /// <summary>
    /// 單片單一項目的量測紀錄 (例如第 1 片 IC上孔徑 點1~5)。
    /// </summary>
    public class MeasurementRecord
    {
        public int SheetNo { get; set; }
        public string ItemCode { get; set; } = string.Empty;
        public string ItemName { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;
        public double Min { get; set; }
        public double Max { get; set; }
        public List<double> Points { get; set; } = new List<double>();
        public bool IsOk { get; set; }
        public DateTime MeasureTime { get; set; } = DateTime.Now;
        public DateTime? UploadTime { get; set; }
    }

    /// <summary>
    /// 量測進度：依設定的量測片數，檢查每一片是否所有項目都有紀錄。
    /// </summary>
    public class MeasurementProgress
    {
        /// <summary>需要量測的片數 (設定值，限制 1~100)。</summary>
        public int RequiredSheets { get; set; }

        /// <summary>1~RequiredSheets 中所有項目都已量測的片數。</summary>
        public int CompletedSheets { get; set; }

        /// <summary>第一個未完成的片號；全部完成為 0。</summary>
        public int NextSheet { get; set; }

        /// <summary>紀錄總筆數 (含超出量測片數的紀錄)。</summary>
        public int RecordCount { get; set; }

        public bool IsComplete => NextSheet == 0;
    }

    /// <summary>
    /// 量測判定與 ProcessDataReport 內容組裝 (不含 UI 與通訊，方便測試)。
    /// </summary>
    public static class MeasurementReportBuilder
    {
        public const int MaxSheets = 100;
        public const int MaxPoints = 10;

        /// <summary>設定的量測片數限制在 1~100。</summary>
        public static int RequiredSheets(MeasurementConfig config)
        {
            int count = config?.SheetCount ?? 1;
            return Math.Max(1, Math.Min(MaxSheets, count));
        }

        /// <summary>計算量測進度；沒有設定任何項目時視為完成 (無從量測)。</summary>
        public static MeasurementProgress GetProgress(MeasurementConfig config, IEnumerable<MeasurementRecord> records)
        {
            var list = (records ?? Enumerable.Empty<MeasurementRecord>()).ToList();
            var codes = (config?.Items ?? new List<MeasurementItemConfig>())
                .Where(i => i != null && !string.IsNullOrWhiteSpace(i.Code))
                .Select(i => i.Code)
                .ToList();
            int required = RequiredSheets(config);

            var progress = new MeasurementProgress { RequiredSheets = required, RecordCount = list.Count };
            for (int sheet = 1; sheet <= required; sheet++)
            {
                bool done = codes.All(code => list.Any(r => r.SheetNo == sheet && string.Equals(r.ItemCode, code, StringComparison.OrdinalIgnoreCase)));
                if (done)
                {
                    progress.CompletedSheets++;
                }
                else if (progress.NextSheet == 0)
                {
                    progress.NextSheet = sheet;
                }
            }
            return progress;
        }

        /// <summary>所有點都在 [Min, Max] 內才判定 OK；沒有任何點視為 NG。</summary>
        public static bool Judge(MeasurementItemConfig item, IList<double> points)
        {
            if (item == null || points == null || points.Count == 0) return false;
            return points.All(p => p >= item.Min && p <= item.Max);
        }

        /// <summary>建立一筆量測紀錄並完成判定。</summary>
        public static MeasurementRecord CreateRecord(MeasurementItemConfig item, int sheetNo, IList<double> points)
        {
            return new MeasurementRecord
            {
                SheetNo = sheetNo,
                ItemCode = item.Code ?? string.Empty,
                ItemName = item.Name ?? string.Empty,
                Unit = item.Unit ?? string.Empty,
                Min = item.Min,
                Max = item.Max,
                Points = new List<double>(points),
                IsOk = Judge(item, points),
                MeasureTime = DateTime.Now
            };
        }

        /// <summary>
        /// 依設定的上傳方式與參數名稱格式組出 ProcessData。
        /// PerPoint：每一點一筆；Average：每片每個項目一筆平均值。依片號、設定項目順序排列。
        /// 參數名稱格式的 {WorkOrder} 以 workOrder 取代 (EAP 管理項目格式為「工單:項目」時使用)。
        /// </summary>
        public static List<ProcessDataItem> BuildProcessData(MeasurementConfig config, IEnumerable<MeasurementRecord> records, string workOrder = null)
        {
            var cfg = config ?? new MeasurementConfig();
            bool average = string.Equals(cfg.UploadMode, MeasurementUploadModes.Average, StringComparison.OrdinalIgnoreCase);
            var itemOrder = (cfg.Items ?? new List<MeasurementItemConfig>()).Select(i => i.Code).ToList();

            var result = new List<ProcessDataItem>();
            var ordered = (records ?? Enumerable.Empty<MeasurementRecord>())
                .OrderBy(r => r.SheetNo)
                .ThenBy(r => { int idx = itemOrder.IndexOf(r.ItemCode); return idx < 0 ? int.MaxValue : idx; });

            foreach (var rec in ordered)
            {
                if (rec.Points == null || rec.Points.Count == 0) continue;

                if (average)
                {
                    result.Add(new ProcessDataItem
                    {
                        Parameter = FormatParameter(cfg, rec, 0, workOrder),
                        Value = FormatValue(rec.Points.Average())
                    });
                    continue;
                }

                for (int i = 0; i < rec.Points.Count; i++)
                {
                    result.Add(new ProcessDataItem
                    {
                        Parameter = FormatParameter(cfg, rec, i + 1, workOrder),
                        Value = FormatValue(rec.Points[i])
                    });
                }
            }

            return result;
        }

        /// <summary>全部 OK 回 PASS，否則回 NG。</summary>
        public static string OverallResult(IEnumerable<MeasurementRecord> records)
        {
            var list = (records ?? Enumerable.Empty<MeasurementRecord>()).ToList();
            return list.Count > 0 && list.All(r => r.IsOk) ? "PASS" : "NG";
        }

        /// <summary>數值固定以小數點 (InvariantCulture) 輸出，去除多餘的 0。</summary>
        public static string FormatValue(double value)
        {
            return value.ToString("0.######", CultureInfo.InvariantCulture);
        }

        private static string FormatParameter(MeasurementConfig cfg, MeasurementRecord rec, int point, string workOrder)
        {
            string format = string.IsNullOrWhiteSpace(cfg.ParameterFormat) ? "{Prefix}{Code}" : cfg.ParameterFormat;
            return format
                .Replace("{Prefix}", cfg.ParameterPrefix ?? string.Empty)
                .Replace("{WorkOrder}", workOrder?.Trim() ?? string.Empty)
                .Replace("{Code}", rec.ItemCode ?? string.Empty)
                .Replace("{Sheet}", rec.SheetNo.ToString(CultureInfo.InvariantCulture))
                .Replace("{Point}", point > 0 ? point.ToString(CultureInfo.InvariantCulture) : string.Empty);
        }
    }
}
