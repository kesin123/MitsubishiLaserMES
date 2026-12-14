using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using MitsubishiLaserMES.Core.Models.Config;
using MitsubishiLaserMES.Core.Services.Coordination;
using MitsubishiLaserMES.Core.Services.Measurement;

namespace MitsubishiLaserMES.WinForms.Forms
{
    /// <summary>
    /// 主畫面量測區：依設定的量測片數、點數與項目輸入量測值並判定上下限。
    /// 紀錄存放於 Coordinator (依工單)，按「工單出站」時由 Coordinator 自動上傳 EAP。
    /// </summary>
    public partial class MeasurementPanel : UserControl
    {
        private const int MaxNgLines = 10;

        private IMesCoordinator _coordinator;
        private AppConfig _config;
        private Func<bool> _isTestMode = () => false;
        // 注意：含 Core 型別的欄位不可寫欄位初始值 (會編進建構函式)，否則 VS 設計工具
        // 建立本控制項時需載入 MitsubishiLaserMES.Core.dll 而失敗；改由 InitState() 建立。
        private List<MeasurementItemConfig> _items;
        private int _pointCount = 5;
        private bool _initialized;
        private bool _loadingSheetCount;

        private string _workOrder = string.Empty;

        // 畫面上的工作副本；每次異動後寫回 Coordinator
        private List<MeasurementRecord> _records;

        // 正在修改的片號；null 代表新增下一片
        private int? _editingSheet;

        public MeasurementPanel()
        {
            InitializeComponent();

            // 設計工具中只顯示版面，不建立任何 Core 型別
            if (System.ComponentModel.LicenseManager.UsageMode == System.ComponentModel.LicenseUsageMode.Designtime)
            {
                return;
            }
            InitState();
        }

        /// <summary>建立執行時期狀態 (獨立方法：設計工具不會呼叫，也就不會因 JIT 而載入 Core)。</summary>
        private void InitState()
        {
            if (_items == null) _items = new List<MeasurementItemConfig>();
            if (_records == null) _records = new List<MeasurementRecord>();
        }

        /// <summary>目前量測區綁定的工單 (空字串代表沒有)。</summary>
        public string WorkOrder => _workOrder;

        #region 初始化與工單切換

        /// <summary>主畫面建立後呼叫一次：建立點位欄位、項目列與事件。</summary>
        public void Initialize(IMesCoordinator coordinator, AppConfig config, Func<bool> isTestMode)
        {
            if (_initialized) return;
            InitState();
            _coordinator = coordinator ?? throw new ArgumentNullException(nameof(coordinator));
            _config = config ?? new AppConfig();
            if (_config.Measurement == null) _config.Measurement = new MeasurementConfig();
            _isTestMode = isTestMode ?? (() => false);

            var cfg = _config.Measurement;
            _items.AddRange((cfg.Items ?? new List<MeasurementItemConfig>()).Where(i => i != null && !string.IsNullOrWhiteSpace(i.Code)));
            _pointCount = Math.Max(1, Math.Min(MeasurementReportBuilder.MaxPoints, cfg.PointsPerSheet));

            BuildColumns();
            lblPoints.Text = _pointCount.ToString();

            _loadingSheetCount = true;
            numSheetCount.Value = MeasurementReportBuilder.RequiredSheets(cfg);
            _loadingSheetCount = false;

            btnAdd.Click += (s, e) => AddCurrentSheet();
            btnCancelEdit.Click += (s, e) =>
            {
                _editingSheet = null;
                ClearInputCells();
                RefreshView();
            };
            btnEdit.Click += (s, e) => EditSelectedSheet();
            btnRemove.Click += (s, e) => RemoveSelectedSheet();
            numSheetCount.ValueChanged += (s, e) => OnSheetCountChanged();

            _initialized = true;
            RefreshView();
        }

        /// <summary>切換量測區綁定的工單並重新載入紀錄；空字串代表沒有工單 (量測區停用)。</summary>
        public void LoadWorkOrder(string workOrder)
        {
            if (!_initialized) return;
            string wo = (workOrder ?? string.Empty).Trim();
            if (!string.Equals(wo, _workOrder, StringComparison.OrdinalIgnoreCase))
            {
                _editingSheet = null;
                ClearInputCells();
            }

            _workOrder = wo;
            _records = wo.Length > 0 ? _coordinator.GetMeasurementRecords(wo).ToList() : new List<MeasurementRecord>();
            RefreshView();
        }

        /// <summary>OP 修改量測片數：寫回設定 (Coordinator 共用同一份設定)，並存檔供下次沿用。</summary>
        private void OnSheetCountChanged()
        {
            if (_loadingSheetCount || _config?.Measurement == null) return;
            _config.Measurement.SheetCount = (int)numSheetCount.Value;
            ConfigHelper.SaveConfig(_config);
            RefreshView();
        }

        /// <summary>依設定點數動態加入「點1~N」欄位，並建立每個量測項目的輸入列。</summary>
        private void BuildColumns()
        {
            for (int i = 1; i <= _pointCount; i++)
            {
                dgvInput.Columns.Add(new DataGridViewTextBoxColumn { Name = "colInP" + i, HeaderText = "點" + i, Width = 60, SortMode = DataGridViewColumnSortMode.NotSortable });
                dgvRecords.Columns.Add(new DataGridViewTextBoxColumn { Name = "colRecP" + i, HeaderText = "點" + i, Width = 55, SortMode = DataGridViewColumnSortMode.NotSortable });
            }
            dgvRecords.Columns.Add(new DataGridViewTextBoxColumn { Name = "colRecTime", HeaderText = "量測時間", Width = 80, SortMode = DataGridViewColumnSortMode.NotSortable });

            foreach (var item in _items)
            {
                int row = dgvInput.Rows.Add();
                dgvInput.Rows[row].Cells[colInItem.Index].Value = ItemTitle(item.Name, item.Unit, item.Code);
                dgvInput.Rows[row].Cells[colInMin.Index].Value = MeasurementReportBuilder.FormatValue(item.Min);
                dgvInput.Rows[row].Cells[colInMax.Index].Value = MeasurementReportBuilder.FormatValue(item.Max);
                dgvInput.Rows[row].Tag = item;
            }
        }

        #endregion

        #region 新增 / 修改 / 移除

        private void AddCurrentSheet()
        {
            if (!HasWorkOrder()) return;

            int sheet = CurrentSheet();
            if (sheet <= 0)
            {
                MessageBox.Show(this, "已量測完全部片數，如需更正請選取紀錄後按「修改」。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            dgvInput.EndEdit();
            var newRecords = new List<MeasurementRecord>();
            foreach (DataGridViewRow row in dgvInput.Rows)
            {
                var item = row.Tag as MeasurementItemConfig;
                if (item == null) continue;

                var points = new List<double>();
                for (int i = 1; i <= _pointCount; i++)
                {
                    var cell = row.Cells["colInP" + i];
                    double value;
                    if (!TryParseNumber(Convert.ToString(cell.Value), out value))
                    {
                        dgvInput.CurrentCell = cell;
                        MessageBox.Show(this, $"「{ItemTitle(item.Name, item.Unit, item.Code)}」點{i} 請輸入數值。", "輸入錯誤", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    points.Add(value);
                }
                newRecords.Add(MeasurementReportBuilder.CreateRecord(item, sheet, points));
            }

            // 同一片重新輸入時取代舊紀錄
            _records.RemoveAll(r => r.SheetNo == sheet);
            _records.AddRange(newRecords);
            _editingSheet = null;
            ClearInputCells();
            SaveRecords();
            RefreshView();

            // 當下就告知 OP 哪一點超限，方便立即修改 (紀錄已存入，不阻擋)
            var ngRecords = newRecords.Where(r => !r.IsOk).ToList();
            if (ngRecords.Count > 0)
            {
                MessageBox.Show(this,
                    $"第 {sheet} 片量測超出上下限 (NG)：\n\n{BuildNgDetail(ngRecords)}\n\n如需更正，請選取紀錄後按「修改」。",
                    "量測 NG", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void EditSelectedSheet()
        {
            int sheet = SelectedSheet();
            if (sheet <= 0)
            {
                MessageBox.Show(this, "請先在量測紀錄中選取要修改的片號。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            ClearInputCells();
            foreach (DataGridViewRow row in dgvInput.Rows)
            {
                var item = row.Tag as MeasurementItemConfig;
                var rec = item == null ? null : _records.FirstOrDefault(r => r.SheetNo == sheet && string.Equals(r.ItemCode, item.Code, StringComparison.OrdinalIgnoreCase));
                if (rec == null) continue;
                for (int i = 0; i < _pointCount && i < rec.Points.Count; i++)
                {
                    row.Cells["colInP" + (i + 1)].Value = MeasurementReportBuilder.FormatValue(rec.Points[i]);
                }
            }

            _editingSheet = sheet;
            RefreshView();
        }

        private void RemoveSelectedSheet()
        {
            int sheet = SelectedSheet();
            if (sheet <= 0)
            {
                MessageBox.Show(this, "請先在量測紀錄中選取要移除的片號。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (MessageBox.Show(this, $"確定要移除第 {sheet} 片的全部量測紀錄嗎？", "確認移除", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }

            _records.RemoveAll(r => r.SheetNo == sheet);
            if (_editingSheet == sheet)
            {
                _editingSheet = null;
                ClearInputCells();
            }
            SaveRecords();
            RefreshView();
        }

        #endregion

        #region 畫面更新

        private void RefreshView()
        {
            if (!_initialized) return;

            dgvRecords.Rows.Clear();
            foreach (var rec in OrderRecords(_records))
            {
                int row = dgvRecords.Rows.Add();
                var cells = dgvRecords.Rows[row].Cells;
                cells[colRecSheet.Index].Value = rec.SheetNo;
                cells[colRecItem.Index].Value = ItemTitle(rec.ItemName, rec.Unit, rec.ItemCode);
                cells[colRecJudge.Index].Value = rec.IsOk ? "OK" : "NG";
                if (!rec.IsOk) MarkNgCell(cells[colRecJudge.Index]);
                for (int i = 0; i < _pointCount; i++)
                {
                    bool hasPoint = i < rec.Points.Count;
                    cells["colRecP" + (i + 1)].Value = hasPoint ? MeasurementReportBuilder.FormatValue(rec.Points[i]) : string.Empty;
                    if (hasPoint && IsOutOfLimit(rec, rec.Points[i])) MarkNgCell(cells["colRecP" + (i + 1)]);
                }
                cells["colRecTime"].Value = rec.MeasureTime.ToString("HH:mm:ss");
                dgvRecords.Rows[row].Tag = rec.SheetNo;
            }

            bool active = HasWorkOrder();
            int current = CurrentSheet();
            lblCurrentSheet.Text = !active ? "-" : (current > 0 ? current.ToString() : "完成");
            lblCurrentSheetCaption.Text = _editingSheet.HasValue ? "修改片號" : "目前片號";
            btnAdd.Text = _editingSheet.HasValue ? "儲存修改" : "新增";
            dgvInput.Enabled = active;
            btnAdd.Enabled = active && current > 0 && _items.Count > 0;
            btnCancelEdit.Enabled = active;
            btnEdit.Enabled = active && _records.Count > 0;
            btnRemove.Enabled = active && _records.Count > 0;
            grpMeasurement.Text = active
                ? $"量測 (工單 {_workOrder}，出站時自動上傳 EAP){(_isTestMode() ? " [測試模式]" : string.Empty)}"
                : "量測 (出站時自動上傳 EAP)";
            UpdateStatus(active);
        }

        private void UpdateStatus(bool active)
        {
            if (_items.Count == 0)
            {
                SetStatus(Color.LightCoral, "設定檔未設定量測項目 (Measurement.Items)");
                return;
            }

            if (!active)
            {
                SetStatus(Color.Gainsboro, "目前沒有進站工單");
                return;
            }

            if (_editingSheet.HasValue)
            {
                SetStatus(Color.LightGoldenrodYellow, $"修改第 {_editingSheet.Value} 片，輸入後按「儲存修改」");
                return;
            }

            var progress = MeasurementReportBuilder.GetProgress(_config.Measurement, _records);
            if (!progress.IsComplete)
            {
                // 設定讀取當下值：設定畫面存檔後共用同一份 _config，下次刷新即反映
                string status;
                if (_isTestMode())
                    status = $"[測試模式] 請輸入第 {progress.NextSheet} 片 (共 {progress.RequiredSheets} 片，未量完也可出站)";
                else if (!_config.Measurement.RequireCompleteBeforeTrackOut)
                    status = $"請輸入第 {progress.NextSheet} 片量測資料 (共 {progress.RequiredSheets} 片，未量完也可出站)";
                else
                    status = $"請輸入第 {progress.NextSheet} 片量測資料 (共 {progress.RequiredSheets} 片，量完才能出站)";
                SetStatus(Color.LightGoldenrodYellow, status);
                return;
            }

            var firstNg = OrderRecords(_records.Where(r => !r.IsOk)).FirstOrDefault();
            if (firstNg != null)
            {
                SetStatus(Color.Orange, $"量測完成，含 NG：{NgSummary(firstNg)} (出站時確認)");
                return;
            }

            SetStatus(Color.LightGreen, "量測完成，出站時自動上傳");
        }

        private void SetStatus(Color color, string text)
        {
            lblStatus.BackColor = color;
            lblStatus.Text = text;
        }

        private bool HasWorkOrder()
        {
            return _initialized && _workOrder.Length > 0;
        }

        /// <summary>修改中回傳修改片號，否則回傳下一個未量測片號；全部完成回傳 0。</summary>
        private int CurrentSheet()
        {
            return _editingSheet ?? MeasurementReportBuilder.GetProgress(_config?.Measurement, _records).NextSheet;
        }

        private int SelectedSheet()
        {
            var row = dgvRecords.CurrentRow;
            return row != null && row.Tag is int sheet ? sheet : 0;
        }

        private void ClearInputCells()
        {
            foreach (DataGridViewRow row in dgvInput.Rows)
            {
                for (int i = 1; i <= _pointCount; i++)
                {
                    var col = "colInP" + i;
                    if (dgvInput.Columns.Contains(col)) row.Cells[col].Value = null;
                }
            }
        }

        private void SaveRecords()
        {
            if (_workOrder.Length > 0) _coordinator?.SaveMeasurementRecords(_workOrder, _records);
        }

        #endregion

        #region NG 明細

        private static bool IsBelow(MeasurementRecord rec, double value) => value < rec.Min;
        private static bool IsAbove(MeasurementRecord rec, double value) => value > rec.Max;
        private static bool IsOutOfLimit(MeasurementRecord rec, double value) => IsBelow(rec, value) || IsAbove(rec, value);

        /// <summary>超限儲存格紅底白字；選取時改深紅，避免被藍色選取色蓋掉。</summary>
        private static void MarkNgCell(DataGridViewCell cell)
        {
            cell.Style.BackColor = Color.Red;
            cell.Style.ForeColor = Color.White;
            cell.Style.SelectionBackColor = Color.DarkRed;
            cell.Style.SelectionForeColor = Color.White;
        }

        /// <summary>依片號、設定的項目順序排列。</summary>
        private IEnumerable<MeasurementRecord> OrderRecords(IEnumerable<MeasurementRecord> records)
        {
            var itemOrder = _items.Select(i => i.Code).ToList();
            return records.OrderBy(r => r.SheetNo).ThenBy(r => { int idx = itemOrder.IndexOf(r.ItemCode); return idx < 0 ? int.MaxValue : idx; });
        }

        /// <summary>
        /// NG 明細 (主畫面出站確認也使用)：每筆紀錄的低於下限 / 高於上限各一行，例如
        /// 「第 1 片 IC上孔徑 um：點1=100、點2=100 低於下限 110 (範圍 110~120)」。
        /// 超過 10 行時只列前段並註明剩餘行數。
        /// </summary>
        public string BuildNgDetail(IEnumerable<MeasurementRecord> ngRecords)
        {
            var lines = new List<string>();
            foreach (var rec in OrderRecords(ngRecords ?? Enumerable.Empty<MeasurementRecord>()))
            {
                string head = $"第 {rec.SheetNo} 片 {ItemTitle(rec.ItemName, rec.Unit, rec.ItemCode)}：";
                string range = $"(範圍 {MeasurementReportBuilder.FormatValue(rec.Min)}~{MeasurementReportBuilder.FormatValue(rec.Max)})";
                string below = PointValues(rec, IsBelow);
                string above = PointValues(rec, IsAbove);
                if (below.Length > 0) lines.Add($"{head}{below} 低於下限 {MeasurementReportBuilder.FormatValue(rec.Min)} {range}");
                if (above.Length > 0) lines.Add($"{head}{above} 高於上限 {MeasurementReportBuilder.FormatValue(rec.Max)} {range}");
                if (below.Length == 0 && above.Length == 0) lines.Add($"{head}沒有量測值 {range}");
            }

            if (lines.Count <= MaxNgLines) return string.Join("\n", lines.ToArray());
            return string.Join("\n", lines.Take(MaxNgLines).ToArray()) + $"\n…另有 {lines.Count - MaxNgLines} 行";
        }

        /// <summary>狀態列用的簡短 NG 說明，例如「第 1 片 IC上孔徑 點1~5 低於下限」。</summary>
        private static string NgSummary(MeasurementRecord rec)
        {
            string title = string.IsNullOrWhiteSpace(rec.ItemName) ? rec.ItemCode : rec.ItemName;
            var below = PointIndexes(rec, IsBelow);
            var above = PointIndexes(rec, IsAbove);
            var parts = new List<string>();
            if (below.Count > 0) parts.Add($"點{CompressRanges(below)} 低於下限");
            if (above.Count > 0) parts.Add($"點{CompressRanges(above)} 高於上限");
            return $"第 {rec.SheetNo} 片 {title} " + (parts.Count > 0 ? string.Join("；", parts.ToArray()) : "沒有量測值");
        }

        private static string PointValues(MeasurementRecord rec, Func<MeasurementRecord, double, bool> match)
        {
            return string.Join("、", PointIndexes(rec, match).Select(i => $"點{i}={MeasurementReportBuilder.FormatValue(rec.Points[i - 1])}").ToArray());
        }

        /// <summary>符合條件的點號 (從 1 起算)。</summary>
        private static List<int> PointIndexes(MeasurementRecord rec, Func<MeasurementRecord, double, bool> match)
        {
            var result = new List<int>();
            if (rec.Points == null) return result;
            for (int i = 0; i < rec.Points.Count; i++)
            {
                if (match(rec, rec.Points[i])) result.Add(i + 1);
            }
            return result;
        }

        /// <summary>連續點號合併，例如 1,2,3,5 → 「1~3、5」。</summary>
        private static string CompressRanges(List<int> indexes)
        {
            var parts = new List<string>();
            int start = 0;
            while (start < indexes.Count)
            {
                int end = start;
                while (end + 1 < indexes.Count && indexes[end + 1] == indexes[end] + 1) end++;
                parts.Add(end > start ? $"{indexes[start]}~{indexes[end]}" : indexes[start].ToString());
                start = end + 1;
            }
            return string.Join("、", parts.ToArray());
        }

        #endregion

        private static string ItemTitle(string name, string unit, string code)
        {
            string title = string.IsNullOrWhiteSpace(name) ? code : name;
            return string.IsNullOrWhiteSpace(unit) ? title : title + " " + unit;
        }

        /// <summary>接受小數點或目前文化的格式 (例如 119.5)。</summary>
        private static bool TryParseNumber(string text, out double value)
        {
            text = (text ?? string.Empty).Trim();
            return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
                || double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out value);
        }
    }
}
