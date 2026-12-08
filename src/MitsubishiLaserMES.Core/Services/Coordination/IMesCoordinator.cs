using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MitsubishiLaserMES.Core.Common;
using MitsubishiLaserMES.Core.Models.Eap;
using MitsubishiLaserMES.Core.Services.Eap;
using MitsubishiLaserMES.Core.Services.Measurement;
using MitsubishiLaserMES.Core.Services.Opc;
using Protocol.Core.Messages;

namespace MitsubishiLaserMES.Core.Services.Coordination
{
    public class TrackedInOrderInfo
    {
        public string WorkOrder { get; set; } = string.Empty;
        public string CassetteId { get; set; } = string.Empty;
        public string RecipeId { get; set; } = string.Empty;
        public string PartNo { get; set; } = string.Empty;

        /// <summary>
        /// 料號是否由 EAP PP_SELECT 的 RecipeID 自動帶入 (EAP 進站回覆不帶料號)。
        /// 自動帶入的料號不作為配方路徑的「工單料號」備援與比對來源。
        /// </summary>
        public bool PartNoFromRecipe { get; set; }

        public string Layer { get; set; } = string.Empty;
        public string ProcessNo { get; set; } = string.Empty;
        public string ProcessName { get; set; } = string.Empty;
        public int TotalQty { get; set; } = 0;
        public DateTime TrackInTime { get; set; } = DateTime.Now;
    }

    /// <summary>機台配方 (換料號) 狀態，供主畫面提示 OP。</summary>
    public enum MachineRecipeState
    {
        /// <summary>無需提示 (出站、移除工單或清除畫面)。</summary>
        Cleared = 0,
        /// <summary>已進站且配方已暫存，等待 OP 於機台面板輸入 LotID。</summary>
        Waiting = 1,
        /// <summary>交握完成且讀回 Active.ProgramFile 相符，機台已換好配方。</summary>
        Loaded = 2,
        /// <summary>交握失敗，或讀回程式不符 / 無法讀取，需人員確認機台畫面。</summary>
        Unconfirmed = 3
    }

    public interface IMesCoordinator : IDisposable
    {
        IEapMqttService EapService { get; }
        IOpcService OpcService { get; }

        string CurrentOperatorId { get; }
        string CurrentOperatorName { get; }
        bool IsOperatorLoggedIn { get; }
        bool IsTrackedIn { get; }
        TrackedInOrderInfo CurrentOrder { get; }
        IList<TrackedInOrderInfo> TrackedInOrders { get; }
        string StagedRecipeId { get; }
        Func<string> ManualConditionFileProvider { get; set; }
        Func<string> ManualProgramPathProvider { get; set; }
        Func<(bool IsEnabled, string ProgramFile, string ConditionFile, short SheetCount)> TestRecipeProvider { get; set; }

        event Action<string, string> OperatorLoggedIn; // id, name
        event Action OperatorLoggedOut;
        event Action<TrackedInOrderInfo> TrackInCompleted;
        event Action<string> TrackOutCompleted;
        event Action<string> TrackInRemoved;
        event Action<string> TerminalMessageNotified;
        event Action<string> SystemLogMessage;

        /// <summary>
        /// PP_SELECT 處理完成後通知本次 EAP 配方依規則組出的條件檔完整路徑；
        /// 路徑驗證失敗或無規則條件檔 (手動程式、絕對路徑) 時為空字串。
        /// </summary>
        event Action<string> ConditionFileResolved;

        /// <summary>
        /// 已進站工單的料號由 PP_SELECT RecipeID 自動帶入時通知 (工單號碼, 料號)。
        /// PP_SELECT 早於進站回覆時，料號改於進站成功後隨 TrackInCompleted 帶入，不另觸發本事件。
        /// </summary>
        event Action<string, string> PartNoResolved;

        /// <summary>
        /// 機台配方狀態變更 (工單號碼, 狀態, 顯示文字)。原廠交握須由機台發出 GetRecipe.Req，
        /// 主畫面進站後配方僅暫存，需 OP 至機台面板輸入 LotID 才會換配方，故以此提示。
        /// </summary>
        event Action<string, MachineRecipeState, string> MachineRecipeStatusChanged;

        Task<bool> InitializeAsync(CancellationToken cancellationToken = default);
        Task<UserVerifyReplyPayload> LoginWithBarcodeAsync(string userBarcode, CancellationToken cancellationToken = default);
        void LogoutOperator();
        Task<ReplyTrackInReqMessage> TrackInAsync(TrackInReqMessage req, CancellationToken cancellationToken = default);
        Task<ReplyTrackOutReqMessage> TrackOutAsync(TrackOutReqMessage req, CancellationToken cancellationToken = default);
        Task<ReplyTrackInReqPayload> TrackInAsync(TrackInReqPayload req, CancellationToken cancellationToken = default);
        Task<ReplyTrackOutReqPayload> TrackOutAsync(TrackOutReqPayload req, CancellationToken cancellationToken = default);
        bool RemoveTrackedInOrder(string workOrder);
        void ClearStagedRecipe();
        /// <summary>取得指定工單的量測紀錄副本 (依片號排序)。</summary>
        IList<MeasurementRecord> GetMeasurementRecords(string workOrder);

        /// <summary>以畫面編輯後的紀錄取代指定工單的量測紀錄 (修改後須重新上傳)。</summary>
        void SaveMeasurementRecords(string workOrder, IList<MeasurementRecord> records);

        /// <summary>指定工單的量測進度 (依設定的量測片數與項目判斷是否完成)。</summary>
        MeasurementProgress GetMeasurementProgress(string workOrder);

        /// <summary>將指定工單 (須已進站) 的量測紀錄以 ProcessDataReport 上傳 EAP。</summary>
        Task<bool> UploadMeasurementAsync(string workOrder, CancellationToken cancellationToken = default);

        Task<bool> SwitchOpcModeAsync(short mode, CancellationToken cancellationToken = default);
        Task<bool> TriggerManualRecipeHandshakeAsync(string programFile = null, string conditionFile = null, short sheetCount = 0, string adminNo = null, CancellationToken cancellationToken = default);
    }
}
