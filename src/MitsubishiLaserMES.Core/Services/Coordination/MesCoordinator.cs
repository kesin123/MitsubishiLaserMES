using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MitsubishiLaserMES.Core.Common;
using MitsubishiLaserMES.Core.Logging;
using MitsubishiLaserMES.Core.Models.Config;
using MitsubishiLaserMES.Core.Models.Eap;
using MitsubishiLaserMES.Core.Services.Eap;
using MitsubishiLaserMES.Core.Services.Measurement;
using MitsubishiLaserMES.Core.Services.Opc;
using Protocol.Core.Base;
using Protocol.Core.Messages;
using Protocol.Core.Enums;

namespace MitsubishiLaserMES.Core.Services.Coordination
{
    public class MesCoordinator : IMesCoordinator
    {
        private readonly AppConfig _config;
        private readonly ILogService _logger;
        private readonly TrackedOrderStorageService _storageService;
        private readonly List<TrackedInOrderInfo> _trackedInOrders = new List<TrackedInOrderInfo>();

        public IEapMqttService EapService { get; }
        public IOpcService OpcService { get; }

        public string CurrentOperatorId { get; private set; } = string.Empty;
        public string CurrentOperatorName { get; private set; } = string.Empty;
        public bool IsOperatorLoggedIn => !string.IsNullOrWhiteSpace(CurrentOperatorId);
        public bool IsTrackedIn => CurrentOrder != null;
        public TrackedInOrderInfo CurrentOrder { get; private set; }
        public IList<TrackedInOrderInfo> TrackedInOrders => _trackedInOrders.AsReadOnly();
        public string StagedRecipeId { get; private set; } = string.Empty;

        // 最近一次通過驗證的完整加工程式路徑
        private string _validatedProgramPath = string.Empty;

        // 與 _validatedProgramPath 同一次驗證依規則組出的條件檔；手動指定或絕對路徑時為空
        private string _validatedConditionPath = string.Empty;
        public Func<string> ManualConditionFileProvider { get; set; }
        public Func<string> ManualProgramPathProvider { get; set; }
        public Func<(bool IsEnabled, string ProgramFile, string ConditionFile, short SheetCount)> TestRecipeProvider { get; set; }
        public const string DefaultFallbackOperatorId = "999999";
        private TaskCompletionSource<(string RecipeId, bool Succeeded)> _pendingPpSelectTcs;

        // 與 _pendingPpSelectTcs 同時設定：機台面板送出的 LotID，交握時作為 AdminNo
        private string _pendingMachineLotId;

        // 已送出、尚未收到回覆的進站請求。EAP 會先下發 PP_SELECT 才回覆進站，此時 CurrentOrder 尚未建立
        private string _inFlightWorkOrder;
        private short _inFlightQty;

        // 機台未要求配方時收到的 PP_SELECT 先暫存，待機台面板輸入相同 LotID 時直接交握
        private StagedMachineRecipe _stagedMachineRecipe;

        // PP_SELECT 早於進站回覆，料號先記在這裡，進站成功後再寫入工單 (受 _ppSelectLock 保護)
        private string _recipePartWorkOrder;
        private string _recipePartNo;

        // 保護上述交握相關欄位 (PP_SELECT、進站、機台請求分屬不同執行緒)
        private readonly object _ppSelectLock = new object();

        // 量測紀錄依工單保存 (不分大小寫)；僅存在記憶體，出站成功或移除工單時清除
        private readonly Dictionary<string, List<MeasurementRecord>> _measurements = new Dictionary<string, List<MeasurementRecord>>(StringComparer.OrdinalIgnoreCase);
        private readonly object _measurementLock = new object();

        private sealed class StagedMachineRecipe
        {
            public string ProgramPath;
            // PP_SELECT 當下已決定的條件檔 (含主畫面手動指定)，交握時直接使用，不再重讀畫面
            public string ConditionPath;
            public string ConditionSource;
            public string WorkOrder;
            public string RecipeName;
            // true = 機台未要求配方時收到 (主畫面進站)，需等 OP 於機台輸入 LotID；false = 已隨機台請求交握
            public bool AwaitingMachine;
        }

        public event Action<string, string> OperatorLoggedIn;
        public event Action OperatorLoggedOut;
        public event Action<TrackedInOrderInfo> TrackInCompleted;
        public event Action<string> TrackOutCompleted;
        public event Action<string> TrackInRemoved;
        public event Action<string> TerminalMessageNotified;
        public event Action<string> SystemLogMessage;
        public event Action<string> ConditionFileResolved;
        public event Action<string, string> PartNoResolved;
        public event Action<string, MachineRecipeState, string> MachineRecipeStatusChanged;

        public MesCoordinator(AppConfig config, IEapMqttService eapService, IOpcService opcService, ILogService logger = null, TrackedOrderStorageService storageService = null)
        {
            _config = config ?? new AppConfig();
            _logger = logger ?? LogService.Instance;
            _storageService = storageService ?? new TrackedOrderStorageService();
            if (!string.IsNullOrWhiteSpace(_config.Mqtt?.EqID))
            {
                _logger.DefaultEquipmentId = _config.Mqtt.EqID;
            }

            EapService = eapService;
            OpcService = opcService;

            // 自動從本機還原已進站工單快取 (重啟不遺失)
            try
            {
                var persisted = _storageService.Load();
                if (persisted != null && persisted.Count > 0)
                {
                    _trackedInOrders.AddRange(persisted);
                    CurrentOrder = _trackedInOrders.LastOrDefault();
                    _logger.Info("Coordinator", $"[本地快取還原] 已自動載入 {persisted.Count} 筆未出站工單 (當前主工單: {CurrentOrder?.WorkOrder})");
                }
            }
            catch (Exception ex)
            {
                _logger.Warn("Coordinator", $"[本地快取還原失敗] {ex.Message}");
            }

            // 綁定日誌
            EapService.LogMessage += msg =>
            {
                _logger.Info("MQTT", msg, _config.Mqtt?.EqID);
                SystemLogMessage?.Invoke(msg);
            };
            OpcService.LogMessage += msg =>
            {
                _logger.Info("OPC", msg, _config.Mqtt?.EqID);
                SystemLogMessage?.Invoke(msg);
            };

            // 綁定 OPC 狀態與事件監聽
            OpcService.StatusLightChanged += OnOpcStatusLightChanged;
            OpcService.ProcessedCountChanged += OnOpcProcessedCountChanged;
            OpcService.AlarmTriggered += OnOpcAlarmTriggered;
            OpcService.ConnectionStateChanged += OnOpcConnectionStateChanged;
            OpcService.RecipeRequestedByMachine += OnRecipeRequestedByMachine;

            // 綁定 EAP 下行指令與遠端指令交握處理器
            EapService.RemoteCommandHandler = HandleRemoteCommandAsync;
            EapService.RemoteCommandReceived += OnRemoteCommandReceived;
            EapService.TerminalDisplayReceived += OnTerminalDisplayReceived;
            EapService.TimeCalibrationReceived += OnTimeCalibrationReceived;
        }

        public async Task<bool> InitializeAsync(CancellationToken cancellationToken = default)
        {
            SystemLogMessage?.Invoke("[系統初始化] 開始連線上位 EAP 與機台 OPC...");
            var eapTask = EapService.ConnectAsync(cancellationToken);
            var opcTask = OpcService.ConnectAsync(cancellationToken);
            await TaskCompat.WhenAll(eapTask, opcTask).ConfigureAwait(false);

            SystemLogMessage?.Invoke($"[系統初始化完成] EAP連線: {EapService.IsConnected}, OPC連線: {OpcService.IsConnected}");

            // 程式啟動初始化完成後，若機台 OPC 已連線，自動下令切換機台為 SEMI-AUTO 模式
            if (OpcService.IsConnected && OpcService.CurrentOpcMode != MitsubishiOpcMode.OnlineSemiAuto)
            {
                try
                {
                    SystemLogMessage?.Invoke("[模式切換] 程式啟動連線完成，自動下令機台切換為 SEMI-AUTO (OnlineSemiAuto) 模式...");
                    bool modeOk = await SwitchOpcModeAsync((short)MitsubishiOpcMode.OnlineSemiAuto, cancellationToken).ConfigureAwait(false);
                    if (modeOk)
                    {
                        _logger.Info("Coordinator", "程式啟動完成，機台已自動切換為 SEMI-AUTO 模式。");
                        SystemLogMessage?.Invoke("[模式切換成功] 機台已切換為 SEMI-AUTO 模式。");
                    }
                    else
                    {
                        _logger.Warn("Coordinator", "程式啟動完成，但自動切換為 SEMI-AUTO 模式未成功。");
                        SystemLogMessage?.Invoke("[模式切換未成功] 自動切換為 SEMI-AUTO 模式未成功 (機台可能非 Idle 狀態)。");
                    }
                }
                catch (Exception ex)
                {
                    _logger.Warn("Coordinator", $"[模式切換例外] {ex.Message}");
                }
            }

            return EapService.IsConnected || OpcService.IsConnected;
        }

        public async Task<UserVerifyReplyPayload> LoginWithBarcodeAsync(string userBarcode, CancellationToken cancellationToken = default)
        {
            if (!EapService.IsAliveGreen)
            {
                _logger.Warn("UserVerify", "EAP 未連線 (非綠燈狀態)，無法進行人員登入。");
                SystemLogMessage?.Invoke("[人員驗證失敗] EAP 未連線。");
                return new UserVerifyReplyPayload
                {
                    RtnResult = "FAIL",
                    RtnMsg = "EAP未連線"
                };
            }

            if (string.IsNullOrWhiteSpace(userBarcode))
            {
                return new UserVerifyReplyPayload { RtnResult = "FAIL", RtnMsg = "請輸入或掃描人員二維條碼" };
            }

            string eventId = _config.Profile?.GetEventId("USER_VERIFY", "104") ?? "104";
            string eventName = _config.Profile?.GetEventName(eventId, "USER_VERIFY") ?? "USER_VERIFY";
            string barcodeParam = _config.Profile?.GetVariableId("User_Barcode", "1028") ?? "1028";

            _logger.Info("UserVerify", $"正在向 EAP 驗證工號/條碼: {userBarcode} (EventID: {eventId}, Param: {barcodeParam})");
            SystemLogMessage?.Invoke($"[人員驗證] 正在向 EAP 驗證工號/條碼: {userBarcode} (EventID: {eventId})");
            var req = new UserVerifyReqPayload(eventId, eventName)
            {
                Machine = _config.Mqtt.EqID,
                Data = new List<EventReportItem>
                {
                    new EventReportItem { Parameter = barcodeParam, Value = userBarcode }
                }
            };

            var reply = await EapService.SendRequestAsync<UserVerifyReqPayload, UserVerifyReplyPayload>(req, cancellationToken).ConfigureAwait(false);
            if (reply.IsPass)
            {
                // EAP 回傳的 rtnmessage 即為人員工號，直接擷取
                string employeeId = !string.IsNullOrWhiteSpace(reply.EmployeeId) ? reply.EmployeeId : userBarcode.Trim();
                CurrentOperatorId = employeeId;
                CurrentOperatorName = employeeId;
                OperatorLoggedIn?.Invoke(CurrentOperatorId, CurrentOperatorName);
                _logger.Info("UserVerify", $"人員登入成功，工號: {CurrentOperatorId}");
                SystemLogMessage?.Invoke($"[人員登入成功] 工號: {CurrentOperatorId}");
            }
            else
            {
                _logger.Warn("UserVerify", $"人員登入失敗: {reply.RtnMsg}");
                SystemLogMessage?.Invoke($"[人員登入失敗] {reply.RtnMsg}");
            }
            return reply;
        }

        public void LogoutOperator()
        {
            _logger.Info("UserLogout", $"人員登出: 工號 {CurrentOperatorId}");
            CurrentOperatorId = string.Empty;
            CurrentOperatorName = string.Empty;
            OperatorLoggedOut?.Invoke();
            SystemLogMessage?.Invoke("[人員登出] 目前已切換為未登入狀態。");
        }

        public async Task<ReplyTrackInReqMessage> TrackInAsync(TrackInReqMessage req, CancellationToken cancellationToken = default)
        {
            if (!EapService.IsAliveGreen)
            {
                _logger.Warn("TrackIn", "EAP 未連線 (非綠燈狀態)，無法進行工單進站。");
                SystemLogMessage?.Invoke("[工單進站失敗] EAP 未連線。");
                return new ReplyTrackInReqMessage
                {
                    CMD = CommandType.ReplyTrackInReq,
                    RtnResult = RtnResult.FAIL,
                    RtnMsg = "EAP未連線"
                };
            }

            if (string.IsNullOrWhiteSpace(req.UserID))
            {
                req.UserID = !string.IsNullOrWhiteSpace(CurrentOperatorId) ? CurrentOperatorId : DefaultFallbackOperatorId;
            }
            req.CMD = CommandType.TrackInReq;
            req.Machine = _config.Mqtt?.EqID ?? string.Empty;
            if (string.IsNullOrWhiteSpace(req.Date))
            {
                req.Date = DateTimeUtils.NowEapDate();
            }
            if (string.IsNullOrWhiteSpace(req.TransactionID))
            {
                req.TransactionID = Guid.NewGuid().ToString();
            }

            string woStr = req.WorkOrder != null && req.WorkOrder.Count > 0 ? string.Join(",", req.WorkOrder) : string.Empty;
            string cstStr = req.CassetteID != null && req.CassetteID.Count > 0 ? string.Join(",", req.CassetteID) : string.Empty;

            _logger.Info("TrackIn", $"發送進站請求: 工單={woStr}, 卡匣={cstStr}, 數量={req.Qty}, 操作員={req.UserID}");
            SystemLogMessage?.Invoke($"[工單進站] 發送 TrackInReq: 工單={woStr}, 卡匣={cstStr}, 數量={req.Qty}");

            short inFlightQty;
            short.TryParse(req.Qty, out inFlightQty);
            lock (_ppSelectLock)
            {
                _inFlightWorkOrder = req.WorkOrder != null && req.WorkOrder.Count > 0 ? req.WorkOrder[0]?.Trim() : null;
                _inFlightQty = inFlightQty;
            }

            ReplyTrackInReqMessage reply;
            try
            {
                reply = await EapService.SendProtocolRequestAsync<TrackInReqMessage, ReplyTrackInReqMessage>(req, cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                lock (_ppSelectLock)
                {
                    _inFlightWorkOrder = null;
                    _inFlightQty = 0;
                }
            }

            bool isTrackInSuccess = (reply.RtnResult == RtnResult.PASS || string.Equals(reply.RtnResult.ToString(), "SUCCESS", StringComparison.OrdinalIgnoreCase))
                && (reply.CMD == CommandType.ReplyTrackInReq || reply.CMD == CommandType.AlarmReport);
            if (isTrackInSuccess)
            {
                string primaryWo = reply.WorkOrder != null && reply.WorkOrder.Count > 0 ? reply.WorkOrder[0] : (req.WorkOrder != null && req.WorkOrder.Count > 0 ? req.WorkOrder[0] : "");
                string primaryCst = reply.CassetteID != null && reply.CassetteID.Count > 0 ? reply.CassetteID[0] : (req.CassetteID != null && req.CassetteID.Count > 0 ? req.CassetteID[0] : "");
                short qty = 0;
                if (!string.IsNullOrWhiteSpace(req.Qty))
                {
                    short.TryParse(req.Qty, out qty);
                }

                string recId = !string.IsNullOrWhiteSpace(StagedRecipeId)
                    ? StagedRecipeId
                    : (!string.IsNullOrWhiteSpace(OpcService.ActiveProgramFile) ? OpcService.ActiveProgramFile : (CurrentOrder?.RecipeId ?? string.Empty));

                var orderInfo = new TrackedInOrderInfo
                {
                    WorkOrder = primaryWo,
                    CassetteId = primaryCst,
                    RecipeId = recId,
                    PartNo = req.MaterialID ?? string.Empty,
                    TotalQty = qty,
                    TrackInTime = DateTime.Now
                };

                // EAP 進站回覆不帶料號：改用本工單 PP_SELECT RecipeID 帶入的料號 (PP_SELECT 先於進站回覆到達)
                // 人員於畫面輸入的料號優先，不覆蓋
                string recipePartNo = TakeRecipePartNo(primaryWo);
                if (recipePartNo != null && string.IsNullOrWhiteSpace(orderInfo.PartNo))
                {
                    orderInfo.PartNo = recipePartNo;
                    orderInfo.PartNoFromRecipe = true;
                    _logger.Info("TrackIn", $"[料號帶入] 工單 {primaryWo} 料號取自 PP_SELECT RecipeID: {recipePartNo}");
                }
                else if (string.IsNullOrWhiteSpace(orderInfo.PartNo))
                {
                    _logger.Info("TrackIn", $"[料號帶入] 工單 {primaryWo} 進站時尚未收到 PP_SELECT，料號暫為空白，待 PP_SELECT 帶入。");
                }

                CurrentOrder = orderInfo;
                _trackedInOrders.Add(orderInfo);
                _storageService.Save(_trackedInOrders);
                TrackInCompleted?.Invoke(orderInfo);

                _logger.Info("TrackIn", $"工單進站成功: 工單={primaryWo}, 卡匣={primaryCst}, 記憶配方={recId}");
                SystemLogMessage?.Invoke($"[工單進站成功] 工單={primaryWo}, 卡匣={primaryCst}, 記憶配方={recId} (等待機台 GetRecipe.Req)");

                // PP_SELECT 先於進站回覆到達並已暫存 (機台未要求配方)：提示 OP 至機台面板輸入 LotID
                StagedMachineRecipe stagedForOrder;
                lock (_ppSelectLock)
                {
                    stagedForOrder = _stagedMachineRecipe;
                }
                bool recipeStaged = stagedForOrder != null && stagedForOrder.AwaitingMachine && IsSameLot(stagedForOrder.WorkOrder, primaryWo);
                if (recipeStaged)
                {
                    RaiseMachineRecipeStatus(primaryWo, MachineRecipeState.Waiting, $"請到機台面板輸入 LotID：{primaryWo}");
                }

                // 進站成功時不啟動運轉：主畫面進站時配方僅暫存，機台尚未換配方，此時啟動會以舊程式加工。
                // 全自動模式改於機台交握完成且讀回程式相符後啟動 (見 OnMachineRecipeHandshakeDoneAsync)。
                if (OpcService.IsConnected)
                {
                    if (OpcService.CurrentOpcMode == MitsubishiOpcMode.OnlineAuto)
                    {
                        _logger.Info("TrackIn", "目前機台為全自動模式 (OnlineAuto)，待機台換好配方並確認程式相符後自動啟動連續加工運轉。");
                        SystemLogMessage?.Invoke("[工單進站成功] 機台為全自動模式 (Auto)，待機台換好配方並確認後自動啟動運轉。");
                    }
                    else if (OpcService.CurrentOpcMode == MitsubishiOpcMode.OnlineSemiAuto)
                    {
                        _logger.Info("TrackIn", $"目前機台為半自動模式 (OnlineSemiAuto)，進站成功後不自動啟動，等待作業員於機台端按下啟動按鈕。");
                        SystemLogMessage?.Invoke(recipeStaged
                            ? $"[工單進站成功] 目前為半自動模式 (Semi-Auto)，配方已暫存，請 OP 於機台面板輸入 LotID '{primaryWo}' 載入配方後再按啟動。"
                            : "[工單進站成功] 目前為半自動模式 (Semi-Auto)，待機台配方交握完成後，請作業員於機台端手動按下啟動按鈕。");
                    }
                    else
                    {
                        _logger.Info("TrackIn", $"目前機台 OPC 模式為 {OpcService.CurrentOpcMode}，不自動發送啟動命令。");
                        SystemLogMessage?.Invoke($"[工單進站成功] 目前機台模式為 {OpcService.CurrentOpcMode}，不自動啟動加工。");
                    }
                }
            }
            else
            {
                _logger.Warn("TrackIn", $"工單進站失敗: {reply.RtnMsg}");
                SystemLogMessage?.Invoke($"[工單進站失敗] 原因: {reply.RtnMsg}");
            }

            return reply;
        }

        public async Task<ReplyTrackInReqPayload> TrackInAsync(TrackInReqPayload req, CancellationToken cancellationToken = default)
        {
            if (!string.IsNullOrWhiteSpace(req.RecipeID))
            {
                StagedRecipeId = req.RecipeID.Trim();
                _logger.Info("TrackIn", $"[進站指定配方] 記錄 StagedRecipeId = {StagedRecipeId}");
            }

            var msg = new TrackInReqMessage
            {
                WorkOrder = !string.IsNullOrWhiteSpace(req.WorkOrder) ? new List<string> { req.WorkOrder } : new List<string>(),
                CassetteID = !string.IsNullOrWhiteSpace(req.CassetteID) ? new List<string> { req.CassetteID } : new List<string>(),
                MaterialID = req.MaterialID,
                UserID = req.UserID,
                ToolingID = req.ToolingID,
                PanelID = req.PanelID,
                Qty = req.Qty
            };

            var replyMsg = await TrackInAsync(msg, cancellationToken).ConfigureAwait(false);
            if (CurrentOrder != null && !string.IsNullOrWhiteSpace(StagedRecipeId))
            {
                CurrentOrder.RecipeId = StagedRecipeId;
            }

            return new ReplyTrackInReqPayload
            {
                TransactionID = replyMsg.TransactionID,
                Machine = replyMsg.Machine,
                RtnResult = replyMsg.RtnResult.ToString(),
                RtnMsg = replyMsg.RtnMsg,
                WorkOrder = replyMsg.WorkOrder ?? new List<string>(),
                CassetteID = replyMsg.CassetteID ?? new List<string>(),
                UserID = replyMsg.UserID,
                MaterialID = replyMsg.MaterialID,
                ToolingID = replyMsg.ToolingID,
                RecipeID = CurrentOrder?.RecipeId ?? StagedRecipeId
            };
        }

        public async Task<ReplyTrackOutReqMessage> TrackOutAsync(TrackOutReqMessage req, CancellationToken cancellationToken = default)
        {
            if (!EapService.IsAliveGreen)
            {
                _logger.Warn("TrackOut", "EAP 未連線 (非綠燈狀態)，無法進行工單出站。");
                SystemLogMessage?.Invoke("[工單出站失敗] EAP 未連線。");
                return new ReplyTrackOutReqMessage
                {
                    CMD = CommandType.ReplyTrackOutReq,
                    RtnResult = RtnResult.FAIL,
                    RtnMsg = "EAP未連線"
                };
            }

            if (string.IsNullOrWhiteSpace(req.UserID))
            {
                req.UserID = CurrentOperatorId;
            }
            req.CMD = CommandType.TrackOutReq;
            req.Machine = _config.Mqtt?.EqID ?? string.Empty;
            if (string.IsNullOrWhiteSpace(req.Date))
            {
                req.Date = DateTimeUtils.NowEapDate();
            }
            if (string.IsNullOrWhiteSpace(req.TransactionID))
            {
                req.TransactionID = Guid.NewGuid().ToString();
            }

            string wo = req.WorkOrder != null && req.WorkOrder.Count > 0 ? string.Join(",", req.WorkOrder) : (CurrentOrder?.WorkOrder ?? string.Empty);

            // 畫面料號空白時改用工單紀錄的料號 (PP_SELECT RecipeID 帶入)
            if (string.IsNullOrWhiteSpace(req.MaterialID))
            {
                var outOrder = FindTrackedInOrder(req.WorkOrder?.FirstOrDefault() ?? CurrentOrder?.WorkOrder);
                if (!string.IsNullOrWhiteSpace(outOrder?.PartNo))
                {
                    req.MaterialID = outOrder.PartNo;
                }
            }

            // EAP 只在出站時檢查管理項目：出站前先確認量測片數並上傳量測 (ProcessDataReport)
            string measurementError = await PrepareMeasurementForTrackOutAsync(req.WorkOrder?.FirstOrDefault() ?? CurrentOrder?.WorkOrder, cancellationToken).ConfigureAwait(false);
            if (measurementError != null)
            {
                SystemLogMessage?.Invoke($"[工單出站失敗] {measurementError}");
                return new ReplyTrackOutReqMessage
                {
                    CMD = CommandType.ReplyTrackOutReq,
                    RtnResult = RtnResult.FAIL,
                    RtnMsg = measurementError
                };
            }

            _logger.Info("TrackOut", $"發送出站請求: 工單={wo}, 數量={req.Qty}, 結果={req.Result}, NGCode={req.NGCode}");
            SystemLogMessage?.Invoke($"[工單出站] 發送 TrackOutReq: 工單={wo}, 數量={req.Qty}, 結果={req.Result}");

            var reply = await EapService.SendProtocolRequestAsync<TrackOutReqMessage, ReplyTrackOutReqMessage>(req, cancellationToken).ConfigureAwait(false);

            bool isTrackOutSuccess = (reply.RtnResult == RtnResult.PASS || string.Equals(reply.RtnResult.ToString(), "SUCCESS", StringComparison.OrdinalIgnoreCase))
                && (reply.CMD == CommandType.ReplyTrackOutReq || reply.CMD == CommandType.AlarmReport);
            if (isTrackOutSuccess)
            {
                string primaryWo = req.WorkOrder?.FirstOrDefault() ?? (CurrentOrder?.WorkOrder ?? "");
                _trackedInOrders.RemoveAll(o => o.WorkOrder == primaryWo);
                if (CurrentOrder?.WorkOrder == primaryWo)
                {
                    CurrentOrder = _trackedInOrders.LastOrDefault();
                }
                _storageService.Save(_trackedInOrders);
                ClearStagedRecipeFor(primaryWo, "工單出站");
                ClearMeasurementFor(primaryWo, "工單出站");
                TrackOutCompleted?.Invoke(primaryWo);
                RaiseMachineRecipeStatus(primaryWo, MachineRecipeState.Cleared, string.Empty);
                _logger.Info("TrackOut", $"工單出站成功: 工單 {primaryWo} 帳務過帳完成。");
                SystemLogMessage?.Invoke($"[工單出站成功] 工單 {primaryWo} 帳務過帳完成。");

                // 出站成功後通知機台停止連續加工運轉
                if (OpcService.IsConnected)
                {
                    _ = TaskCompat.Run(async () =>
                    {
                        await OpcService.StopScheduleAsync().ConfigureAwait(false);
                    });
                }
            }
            else
            {
                _logger.Warn("TrackOut", $"工單出站失敗: 原因={reply.RtnMsg}");
                SystemLogMessage?.Invoke($"[工單出站失敗] 原因: {reply.RtnMsg}");
            }

            return reply;
        }

        public async Task<ReplyTrackOutReqPayload> TrackOutAsync(TrackOutReqPayload req, CancellationToken cancellationToken = default)
        {
            var msg = new TrackOutReqMessage
            {
                WorkOrder = req.WorkOrder ?? new List<string>(),
                CassetteID = req.CassetteID ?? new List<string>(),
                MaterialID = req.MaterialID,
                UserID = req.UserID,
                ToolingID = req.ToolingID,
                Qty = req.Qty,
                Result = req.Result,
                NGCode = req.NGCode
            };

            var replyMsg = await TrackOutAsync(msg, cancellationToken).ConfigureAwait(false);
            return new ReplyTrackOutReqPayload
            {
                TransactionID = replyMsg.TransactionID,
                Machine = replyMsg.Machine,
                RtnResult = replyMsg.RtnResult.ToString(),
                RtnMsg = replyMsg.RtnMsg,
                WorkOrder = replyMsg.WorkOrder?.FirstOrDefault() ?? string.Empty,
                CassetteID = replyMsg.CassetteID?.FirstOrDefault() ?? string.Empty,
                UserID = replyMsg.UserID,
                MaterialID = replyMsg.MaterialID,
                ToolingID = replyMsg.ToolingID
            };
        }

        public bool RemoveTrackedInOrder(string workOrder)
        {
            if (string.IsNullOrWhiteSpace(workOrder)) return false;

            int count = _trackedInOrders.RemoveAll(o => string.Equals(o.WorkOrder, workOrder, StringComparison.OrdinalIgnoreCase));
            if (count > 0)
            {
                if (string.Equals(CurrentOrder?.WorkOrder, workOrder, StringComparison.OrdinalIgnoreCase))
                {
                    CurrentOrder = _trackedInOrders.LastOrDefault();
                }
                _storageService.Save(_trackedInOrders);
                ClearStagedRecipeFor(workOrder, "手動移除進站");
                ClearMeasurementFor(workOrder, "手動移除進站");
                TrackInRemoved?.Invoke(workOrder);
                RaiseMachineRecipeStatus(workOrder, MachineRecipeState.Cleared, string.Empty);
                _logger.Warn("Coordinator", $"[手動解除進站] 人員手動強制自本機移除已進站工單: {workOrder}，剩餘已進站數: {_trackedInOrders.Count}");
                SystemLogMessage?.Invoke($"[手動移除進站] 已從本機清單強制移除工單: {workOrder}");
                return true;
            }
            return false;
        }

        #region 量測輸入與上傳

        public IList<MeasurementRecord> GetMeasurementRecords(string workOrder)
        {
            if (string.IsNullOrWhiteSpace(workOrder)) return new List<MeasurementRecord>();
            lock (_measurementLock)
            {
                List<MeasurementRecord> list;
                return _measurements.TryGetValue(workOrder.Trim(), out list)
                    ? list.Select(CloneRecord).OrderBy(r => r.SheetNo).ToList()
                    : new List<MeasurementRecord>();
            }
        }

        public void SaveMeasurementRecords(string workOrder, IList<MeasurementRecord> records)
        {
            if (string.IsNullOrWhiteSpace(workOrder)) return;
            string key = workOrder.Trim();
            lock (_measurementLock)
            {
                _measurements[key] = (records ?? new List<MeasurementRecord>()).Select(CloneRecord).ToList();
            }
        }

        public MeasurementProgress GetMeasurementProgress(string workOrder)
        {
            return MeasurementReportBuilder.GetProgress(_config.Measurement, GetMeasurementRecords(workOrder));
        }

        /// <summary>
        /// 出站前量測處理：未啟用量測時略過；片數未完成時擋下 (測試模式不擋)；
        /// 有紀錄則先上傳 ProcessDataReport，上傳失敗擋下出站。回傳 null 代表可繼續出站。
        /// </summary>
        private async Task<string> PrepareMeasurementForTrackOutAsync(string workOrder, CancellationToken cancellationToken)
        {
            var cfg = _config.Measurement;
            if (cfg == null || !cfg.Enabled) return null;

            string key = workOrder?.Trim() ?? string.Empty;
            bool testMode = _config.Opc?.UseVirtualSimulator ?? false;
            var progress = GetMeasurementProgress(key);

            // 片數未完成時是否擋下出站：測試模式一律不擋；正式模式依 RequireCompleteBeforeTrackOut 設定
            bool requireComplete = cfg.RequireCompleteBeforeTrackOut && !testMode;
            if (!progress.IsComplete && requireComplete)
            {
                string msg = $"Measurement incomplete: please input sheet {progress.NextSheet} of {progress.RequiredSheets} before track-out (量測未完成，請先輸入第 {progress.NextSheet} 片)";
                _logger.Warn("TrackOut", $"[量測未完成] 工單 {key} 量測 {progress.CompletedSheets}/{progress.RequiredSheets} 片，下一片為第 {progress.NextSheet} 片，不送出站。");
                return msg;
            }

            string skipReason = testMode ? "測試模式" : "設定允許未量完出站 (RequireCompleteBeforeTrackOut=false)";
            if (progress.RecordCount == 0)
            {
                // 只有不要求量完 (測試模式或設定關閉) 時會走到這裡：未量測也允許出站
                _logger.Info("TrackOut", $"[量測略過] {skipReason}，工單 {key} 沒有量測紀錄，不上傳量測直接出站。");
                SystemLogMessage?.Invoke($"[量測略過] 工單 {key} 沒有量測紀錄，不上傳量測直接出站 ({skipReason})。");
                return null;
            }

            if (!progress.IsComplete)
            {
                _logger.Info("TrackOut", $"[量測未完成仍出站] {skipReason}，工單 {key} 量測 {progress.CompletedSheets}/{progress.RequiredSheets} 片，上傳已量部分後出站。");
            }

            bool uploaded = await UploadMeasurementAsync(key, cancellationToken).ConfigureAwait(false);
            if (!uploaded)
            {
                _logger.Warn("TrackOut", $"[量測上傳失敗] 工單 {key} 量測資料未送達 EAP，不送出站。");
                return "Measurement upload failed, track-out cancelled (量測資料上傳失敗，未送出站)";
            }

            return null;
        }

        public async Task<bool> UploadMeasurementAsync(string workOrder, CancellationToken cancellationToken = default)
        {
            string key = workOrder?.Trim() ?? string.Empty;
            TrackedInOrderInfo order = FindTrackedInOrder(key);

            // 測試模式 (虛擬機台)：不要求工單已進站，以空白料號/卡匣/配方上傳，方便筆電測試
            bool testMode = _config.Opc?.UseVirtualSimulator ?? false;
            string modeNote = string.Empty;
            if (order == null && testMode && key.Length > 0)
            {
                order = new TrackedInOrderInfo { WorkOrder = key };
                modeNote = " (測試模式，未進站)";
            }

            if (order == null)
            {
                _logger.Warn("Measurement", $"[量測上傳] 工單 '{key}' 未進站，拒絕上傳。");
                SystemLogMessage?.Invoke($"[量測上傳失敗] 工單 '{key}' 未進站，無法上傳量測資料。");
                return false;
            }

            List<MeasurementRecord> records;
            lock (_measurementLock)
            {
                List<MeasurementRecord> list;
                records = _measurements.TryGetValue(key, out list) ? list.Select(CloneRecord).ToList() : new List<MeasurementRecord>();
            }

            if (records.Count == 0)
            {
                _logger.Warn("Measurement", $"[量測上傳] 工單 '{key}' 沒有量測紀錄，拒絕上傳。");
                SystemLogMessage?.Invoke($"[量測上傳失敗] 工單 '{key}' 沒有量測紀錄。");
                return false;
            }

            var cfg = _config.Measurement ?? new MeasurementConfig();
            var report = new ProcessDataReportPayload
            {
                Machine = _config.Mqtt?.EqID ?? string.Empty,
                UserID = CurrentOperatorId,
                MaterialID = order.PartNo ?? string.Empty,
                CassetteID = order.CassetteId ?? string.Empty,
                WorkOrder = order.WorkOrder,
                RecipeID = order.RecipeId ?? string.Empty,
                Result = MeasurementReportBuilder.OverallResult(records),
                ProcessTime = "0",
                ProcessData = MeasurementReportBuilder.BuildProcessData(cfg, records, order.WorkOrder)
            };

            string content = string.Join(", ", report.ProcessData.Select(p => $"{p.Parameter}={p.Value}").ToArray());
            _logger.Info("Measurement", $"[量測上傳] 工單={order.WorkOrder}{modeNote}, 結果={report.Result}, 方式={cfg.UploadMode}, 共 {report.ProcessData.Count} 筆: {content}");

            bool ok;
            try
            {
                ok = await EapService.PublishReportAsync(report).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _logger.Error("Measurement", $"[量測上傳] 工單 {order.WorkOrder} 發送例外: {ex.Message}");
                ok = false;
            }

            if (!ok)
            {
                _logger.Warn("Measurement", $"[量測上傳] 工單 {order.WorkOrder} 上傳失敗 (EAP 未連線時已暫存待補送)。");
                SystemLogMessage?.Invoke($"[量測上傳失敗] 工單 {order.WorkOrder} 量測資料未送達 EAP。");
                return false;
            }

            DateTime now = DateTime.Now;
            lock (_measurementLock)
            {
                List<MeasurementRecord> list;
                if (_measurements.TryGetValue(key, out list))
                {
                    foreach (var r in list) r.UploadTime = now;
                }
            }

            SystemLogMessage?.Invoke($"[量測上傳成功] 工單 {order.WorkOrder}{modeNote} 已上傳 {report.ProcessData.Count} 筆量測資料 (結果 {report.Result})。");
            return true;
        }

        private void ClearMeasurementFor(string workOrder, string reason)
        {
            if (string.IsNullOrWhiteSpace(workOrder)) return;
            bool removed;
            lock (_measurementLock)
            {
                removed = _measurements.Remove(workOrder.Trim());
            }

            if (removed)
            {
                _logger.Info("Measurement", $"[量測紀錄清除] {reason}，已清除工單 {workOrder} 的量測紀錄。");
            }
        }

        private static MeasurementRecord CloneRecord(MeasurementRecord r)
        {
            return new MeasurementRecord
            {
                SheetNo = r.SheetNo,
                ItemCode = r.ItemCode,
                ItemName = r.ItemName,
                Unit = r.Unit,
                Min = r.Min,
                Max = r.Max,
                Points = r.Points != null ? new List<double>(r.Points) : new List<double>(),
                IsOk = r.IsOk,
                MeasureTime = r.MeasureTime,
                UploadTime = r.UploadTime
            };
        }

        #endregion

        /// <summary>清除等待機台要求的暫存配方 (主畫面「清除」使用)。</summary>
        public void ClearStagedRecipe()
        {
            StagedMachineRecipe removed;
            lock (_ppSelectLock)
            {
                removed = _stagedMachineRecipe;
                _stagedMachineRecipe = null;
            }

            if (removed != null)
            {
                _logger.Info("PP_SELECT", $"[配方暫存清除] 人員清除畫面，已清除暫存配方: {removed.RecipeName} (工單 {removed.WorkOrder})");
                SystemLogMessage?.Invoke($"[配方暫存清除] 已清除暫存配方: {removed.RecipeName}");
                if (removed.AwaitingMachine)
                {
                    RaiseMachineRecipeStatus(removed.WorkOrder, MachineRecipeState.Cleared, string.Empty);
                }
            }
        }

        /// <summary>通知主畫面機台配方狀態；訂閱端例外不影響流程。</summary>
        private void RaiseMachineRecipeStatus(string workOrder, MachineRecipeState state, string message)
        {
            try
            {
                MachineRecipeStatusChanged?.Invoke(workOrder ?? string.Empty, state, message ?? string.Empty);
            }
            catch (Exception ex)
            {
                _logger.Warn("Coordinator", $"[機台配方狀態] 通知畫面發生例外: {ex.Message}");
            }
        }

        /// <summary>
        /// 機台配方交握結束後：依交握結果與讀回 Active.ProgramFile 的比對結果更新畫面狀態；
        /// 全自動模式 (OnlineAuto) 僅在交握成功且程式相符時才自動啟動連續運轉，避免以舊程式加工。
        /// </summary>
        private async Task OnMachineRecipeHandshakeDoneAsync(string workOrder, bool success, string recipeName)
        {
            if (!success)
            {
                RaiseMachineRecipeStatus(workOrder, MachineRecipeState.Unconfirmed, "機台配方交握失敗，請檢查機台畫面");
                return;
            }

            bool? matched = OpcService.LastActiveProgramMatched;
            string partNo = FindTrackedInOrder(workOrder)?.PartNo;
            string shown = !string.IsNullOrWhiteSpace(partNo) ? partNo : recipeName;
            if (matched == true)
            {
                RaiseMachineRecipeStatus(workOrder, MachineRecipeState.Loaded, $"機台已換成 {shown}");
            }
            else
            {
                RaiseMachineRecipeStatus(workOrder, MachineRecipeState.Unconfirmed, "機台配方未確認，請檢查機台畫面");
            }

            if (OpcService.CurrentOpcMode != MitsubishiOpcMode.OnlineAuto || FindTrackedInOrder(workOrder) == null)
            {
                return;
            }

            if (matched != true)
            {
                _logger.Warn("Coordinator", $"[自動啟動暫停] 工單 {workOrder} 機台程式未確認 (比對結果: {(matched == false ? "不符" : "無法讀取")})，不自動啟動運轉。");
                SystemLogMessage?.Invoke($"[自動啟動暫停] 工單 {workOrder} 機台程式未確認，請 OP 確認機台已載入 {shown} 後手動啟動。");
                return;
            }

            _logger.Info("Coordinator", $"[自動啟動] 工單 {workOrder} 機台已換好配方，全自動模式自動啟動連續加工運轉。");
            SystemLogMessage?.Invoke($"[自動啟動] 工單 {workOrder} 機台已換好配方 ({shown})，全自動模式自動啟動運轉...");
            // 沿用原本的 300ms 緩衝，讓機台完成 Req 復歸後再收啟動要求
            await TaskCompat.Delay(300).ConfigureAwait(false);
            bool started = await OpcService.StartScheduleAsync().ConfigureAwait(false);
            if (!started)
            {
                SystemLogMessage?.Invoke($"[自動啟動失敗] 工單 {workOrder} 發送連續運轉要求失敗，請 OP 於機台手動啟動。");
            }
        }

        /// <summary>暫存配方屬於指定工單時清除，避免下一張工單誤用。</summary>
        private void ClearStagedRecipeFor(string workOrder, string reason)
        {
            StagedMachineRecipe removed = null;
            lock (_ppSelectLock)
            {
                if (_stagedMachineRecipe != null && IsSameLot(_stagedMachineRecipe.WorkOrder, workOrder))
                {
                    removed = _stagedMachineRecipe;
                    _stagedMachineRecipe = null;
                }
            }

            if (removed != null)
            {
                _logger.Info("PP_SELECT", $"[配方暫存清除] {reason}，已清除工單 {workOrder} 的暫存配方: {removed.RecipeName}");
            }
        }

        /// <summary>回傳第一個非空白的值 (已去除前後空白)；皆為空白時回傳 null。</summary>
        private static string FirstNonEmpty(params string[] values)
        {
            foreach (string v in values)
            {
                if (!string.IsNullOrWhiteSpace(v)) return v.Trim();
            }
            return null;
        }

        /// <summary>
        /// 由 OPC 輪詢執行緒查詢已進站工單。清單可能同時被 UI 執行緒增刪，
        /// 以索引由後往前讀取，避免列舉中集合變更的例外。
        /// </summary>
        private TrackedInOrderInfo FindTrackedInOrder(string workOrder)
        {
            for (int i = _trackedInOrders.Count - 1; i >= 0; i--)
            {
                TrackedInOrderInfo order;
                try
                {
                    order = _trackedInOrders[i];
                }
                catch (ArgumentOutOfRangeException)
                {
                    continue;
                }

                if (order != null && IsSameLot(order.WorkOrder, workOrder)) return order;
            }
            return null;
        }

        /// <summary>
        /// PP_SELECT 通過驗證後，以 RecipeID (';' 前段，例如 MHUN12AD03SEC-B1-05) 作為工單料號。
        /// 工單已進站則直接更新並存檔、通知畫面；尚未進站 (PP_SELECT 早於進站回覆) 則先暫記，進站成功後帶入。
        /// </summary>
        private void ApplyRecipePartNo(string workOrder, string recipeId)
        {
            string wo = workOrder?.Trim() ?? string.Empty;
            string partNo = recipeId?.Trim() ?? string.Empty;
            // RecipeID 為絕對路徑時不是料號，不帶入
            if (wo.Length == 0 || partNo.Length == 0 || RecipePathBuilder.IsFullPath(partNo)) return;

            TrackedInOrderInfo order = FindTrackedInOrder(wo);
            if (order == null)
            {
                lock (_ppSelectLock)
                {
                    _recipePartWorkOrder = wo;
                    _recipePartNo = partNo;
                }
                _logger.Info("PP_SELECT", $"[料號帶入] 工單 {wo} 尚未完成進站，暫記料號 {partNo}，進站成功後帶入。");
                return;
            }

            if (order.PartNoFromRecipe && string.Equals(order.PartNo, partNo, StringComparison.Ordinal)) return;

            // 人員於畫面輸入 (進站時帶出) 的料號優先，不覆蓋；RecipeID 非料號格式時仍需它當資料夾
            if (!order.PartNoFromRecipe && !string.IsNullOrWhiteSpace(order.PartNo))
            {
                _logger.Info("PP_SELECT", $"[料號帶入] 工單 {order.WorkOrder} 已有畫面輸入料號 '{order.PartNo}'，保留不覆蓋 (RecipeID={partNo})。");
                return;
            }

            string oldPartNo = order.PartNo ?? string.Empty;
            order.PartNo = partNo;
            order.PartNoFromRecipe = true;
            _storageService.Save(_trackedInOrders);
            _logger.Info("PP_SELECT", $"[料號帶入] 工單 {order.WorkOrder} 料號更新為 {partNo} (原值 '{oldPartNo}')，取自 PP_SELECT RecipeID。");
            PartNoResolved?.Invoke(order.WorkOrder, partNo);
        }

        /// <summary>取出暫記且屬於指定工單的 PP_SELECT 料號 (取出後清除)；沒有則回傳 null。</summary>
        private string TakeRecipePartNo(string workOrder)
        {
            lock (_ppSelectLock)
            {
                if (_recipePartNo == null || !IsSameLot(_recipePartWorkOrder, workOrder)) return null;
                string partNo = _recipePartNo;
                _recipePartNo = null;
                _recipePartWorkOrder = null;
                return partNo;
            }
        }

        private static bool IsSameLot(string a, string b)
        {
            return !string.IsNullOrWhiteSpace(a) && !string.IsNullOrWhiteSpace(b)
                && string.Equals(a.Trim(), b.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        public async Task<bool> SwitchOpcModeAsync(short mode, CancellationToken cancellationToken = default)
        {
            _logger.Info("SwitchMode", $"請求切換 OPC 模式為: {mode}");
            return await OpcService.ChangeOperatingModeAsync(mode, cancellationToken).ConfigureAwait(false);
        }

        #region OPC 事件監聽 ➔ EAP 上報

        private void OnOpcConnectionStateChanged(bool connected)
        {
            if (connected)
            {
                _ = TaskCompat.Run(async () =>
                {
                    try
                    {
                        // 稍候 500ms 確保節點初始化與工作階段完全就緒
                        await TaskCompat.Delay(500).ConfigureAwait(false);
                        if (OpcService.IsConnected && OpcService.CurrentOpcMode != MitsubishiOpcMode.OnlineSemiAuto)
                        {
                            SystemLogMessage?.Invoke("[OPC 自動切換模式] 偵測到機台 OPC 已連線，自動發送命令切換為 SEMI-AUTO 模式...");
                            bool ok = await SwitchOpcModeAsync((short)MitsubishiOpcMode.OnlineSemiAuto).ConfigureAwait(false);
                            if (ok)
                            {
                                _logger.Info("Coordinator", "機台 OPC 連線建立，已自動切換機台為 SEMI-AUTO 模式。");
                                SystemLogMessage?.Invoke("[OPC 自動切換模式成功] 機台已切換為 SEMI-AUTO 模式。");
                            }
                            else
                            {
                                _logger.Warn("Coordinator", "機台 OPC 連線建立，但切換 SEMI-AUTO 模式未成功。");
                                SystemLogMessage?.Invoke("[OPC 自動切換模式未成功] 機台切換 SEMI-AUTO 模式未成功 (機台可能非 Idle 狀態)。");
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.Warn("Coordinator", $"[OPC 自動切換模式例外] {ex.Message}");
                    }
                });
            }
        }

        private void OnOpcStatusLightChanged(MachineStatusLight oldLight, MachineStatusLight newLight)
        {
            _logger.Info("MachineStatus", $"OPC 燈號變更: {(int)oldLight} ({oldLight}) ➔ {(int)newLight} ({newLight})");
            SystemLogMessage?.Invoke($"[OPC 燈號變更] {(int)oldLight} ({oldLight}) ➔ {(int)newLight} ({newLight})");
            var report = new StatusChangeReportPayload
            {
                Machine = _config.Mqtt.EqID,
                OldStatus = ((int)oldLight).ToString(),
                NewStatus = ((int)newLight).ToString()
            };
            _ = EapService.PublishReportAsync(report);
        }

        private void OnOpcAlarmTriggered(string code, string msg, bool isStart)
        {
            if (string.IsNullOrWhiteSpace(msg) || msg == "警報解除")
            {
                msg = _config.Profile?.GetAlarmMessage(code, "未定義警報");
            }

            string stateStr = isStart ? "Start(發生)" : "End(解除)";
            if (isStart)
            {
                _logger.Warn("Alarm", $"代碼: {code}, 狀態: {stateStr}, 訊息: {msg}");
            }
            else
            {
                _logger.Info("Alarm", $"代碼: {code}, 狀態: {stateStr}, 訊息: {msg}");
            }
            SystemLogMessage?.Invoke($"[OPC 警報事件] 代碼: {code}, 狀態: {stateStr}, 訊息: {msg}");
            var report = new AlarmReportPayload
            {
                Machine = _config.Mqtt.EqID,
                AlarmStatus = isStart ? "Start" : "End",
                AlarmCode = code,
                AlarmMsg = msg,
                AlarmType = "A"
            };
            _ = EapService.PublishReportAsync(report);
        }

        private void OnOpcProcessedCountChanged(int oldVal, int newVal)
        {
            _logger.Info("ProcessData", $"OPC 加工計數遞增: {oldVal} ➔ {newVal} (預定: {OpcService.ScheduledCount})");
            SystemLogMessage?.Invoke($"[OPC 加工計數遞增] 完成片數: {oldVal} ➔ {newVal}");

            // 自動組裝製程資料上報
            var report = new ProcessDataReportPayload
            {
                Machine = _config.Mqtt.EqID,
                UserID = CurrentOperatorId,
                WorkOrder = CurrentOrder?.WorkOrder ?? string.Empty,
                RecipeID = CurrentOrder?.RecipeId ?? string.Empty,
                CassetteID = CurrentOrder?.CassetteId ?? string.Empty,
                Result = "PASS",
                ProcessTime = "0.0",
                ProcessData = new List<ProcessDataItem>
                {
                    new ProcessDataItem { Parameter = "ProcessedCount", Value = newVal.ToString() },
                    new ProcessDataItem { Parameter = "ScheduledCount", Value = OpcService.ScheduledCount.ToString() }
                }
            };
            _ = EapService.PublishReportAsync(report);
        }

        #endregion

        #region EAP 下行指令處理與配方交握

        private async Task<ReplyRemoteCMDMessage> HandleRemoteCommandAsync(RemoteCMDMessage cmd)
        {
            var reply = new ReplyRemoteCMDMessage
            {
                TransactionID = cmd.TransactionID,
                Machine = _config.Mqtt?.EqID ?? string.Empty,
                Date = DateTimeUtils.NowEapDate(),
                RemoteCMDType = cmd.RemoteCMDType
            };

            SystemLogMessage?.Invoke($"[EAP 遠端指令交握] 收到 RemoteCMD: Type={cmd.RemoteCMDType}, RecipeID={cmd.RecipeID}");
            _logger.Info("RemoteCMD", $"收到 EAP 遠端指令: Type={cmd.RemoteCMDType}, RecipeID={cmd.RecipeID}");

            try
            {
                switch (cmd.RemoteCMDType)
                {
                    case RemoteCommandType.PP_SELECT:
                        string rawRecipe = cmd.RecipeID?.Trim() ?? string.Empty;
                        TaskCompletionSource<(string RecipeId, bool Succeeded)> pendingTcs = null;
                        string pendingMachineLot;
                        string inFlightWorkOrder;
                        short inFlightQty;
                        lock (_ppSelectLock)
                        {
                            pendingTcs = _pendingPpSelectTcs;
                            _pendingPpSelectTcs = null;
                            pendingMachineLot = _pendingMachineLotId;
                            _pendingMachineLotId = null;
                            inFlightWorkOrder = _inFlightWorkOrder;
                            inFlightQty = _inFlightQty;
                        }

                        string manualProgram = ManualProgramPathProvider?.Invoke()?.Trim();
                        string layer = (cmd as RemoteCmdMessageEx)?.Layer?.Trim() ?? string.Empty;
                        string side = (cmd as RemoteCmdMessageEx)?.Side?.Trim() ?? string.Empty;
                        string effectiveRecipeName;

                        // rawRecipe 與 layer 會改為由 "{RecipeID};{層}_{面}" 拆解後的值
                        var (targetProgramPath, pathError) = ResolveProgramPath(ref rawRecipe, ref layer, side, manualProgram, out string ruleCondition);
                        if (pathError != null)
                        {
                            reply.RtnResult = RtnResult.FAIL;
                            reply.RtnMsg = pathError;
                            // 一併清除先前配方，避免退回後被手動發送成上一筆
                            StagedRecipeId = string.Empty;
                            _validatedProgramPath = string.Empty;
                            _validatedConditionPath = string.Empty;
                            lock (_ppSelectLock)
                            {
                                _stagedMachineRecipe = null;
                            }
                            // 畫面條件檔名一併清空，避免仍顯示上一筆
                            ConditionFileResolved?.Invoke(string.Empty);
                            pendingTcs?.TrySetResult((string.Empty, false));
                            break;
                        }

                        // 驗證通過才記憶，供進站與手動發送使用
                        _validatedProgramPath = targetProgramPath;
                        _validatedConditionPath = ruleCondition;
                        if (!string.IsNullOrWhiteSpace(rawRecipe))
                        {
                            StagedRecipeId = rawRecipe;
                            if (CurrentOrder != null)
                            {
                                CurrentOrder.RecipeId = rawRecipe;
                            }
                            _logger.Info("PP_SELECT", $"[EAP 配方下發] 已記憶 StagedRecipeId: {StagedRecipeId}");
                            SystemLogMessage?.Invoke($"[EAP 配方下發] 收到 PP_SELECT: {StagedRecipeId} (已記憶)");
                        }

                        if (CurrentOrder != null)
                        {
                            CurrentOrder.Layer = layer;
                        }

                        if (!string.IsNullOrWhiteSpace(manualProgram))
                        {
                            // 使用者在畫面輸入了手動加工程式路徑，優先以此取代 MES 帶下來之 Recipe
                            effectiveRecipeName = System.IO.Path.GetFileName(manualProgram);
                            _logger.Info("PP_SELECT", $"[手動覆蓋] 偵測到手動指定加工程式路徑: '{manualProgram}'，取代 MES 下發之 Recipe: '{cmd.RecipeID}'");
                            SystemLogMessage?.Invoke($"[手動覆蓋] PP_SELECT 優先採用手動指定加工程式: {targetProgramPath} (原 MES Recipe: {cmd.RecipeID})");
                        }
                        else
                        {
                            effectiveRecipeName = rawRecipe;
                        }

                        // 條件檔在此一次決定 (主畫面手動值只作用於本次 PP_SELECT)，
                        // 決定後才通知畫面改為本次 EAP 配方的規則條件檔
                        string fullConditionPath = ResolveConditionFile(ruleCondition, out string conditionSource);
                        ConditionFileResolved?.Invoke(ruleCondition ?? string.Empty);

                        // 記下此配方所屬工單，供機台之後以相同 LotID 要求配方時直接交握
                        string stageWorkOrder = FirstNonEmpty(pendingMachineLot, inFlightWorkOrder, CurrentOrder?.WorkOrder);

                        // 料號 = EAP RecipeID (';' 前段)；EAP 進站回覆不帶料號，以此帶入工單
                        ApplyRecipePartNo(stageWorkOrder, rawRecipe);

                        lock (_ppSelectLock)
                        {
                            _stagedMachineRecipe = new StagedMachineRecipe
                            {
                                ProgramPath = targetProgramPath,
                                ConditionPath = fullConditionPath,
                                ConditionSource = conditionSource,
                                WorkOrder = stageWorkOrder,
                                RecipeName = effectiveRecipeName,
                                AwaitingMachine = pendingTcs == null
                            };
                        }

                        if (pendingTcs == null)
                        {
                            // 機台未發出 GetRecipe.Req (例如由主畫面進站)：此時寫入配方機台不會套用，
                            // 先暫存並回覆 PASS，待 OP 於機台面板輸入 LotID 時再交握
                            reply.RtnResult = RtnResult.PASS;
                            reply.RtnMsg = $"Recipe {effectiveRecipeName} staged, waiting for machine GetRecipe.Req";
                            LogRecipePath($"⑤ 最終路徑: {targetProgramPath}, 條件檔: {fullConditionPath} ({conditionSource}) → 機台未要求配方，已暫存 (工單 '{stageWorkOrder}')，待機台面板輸入 LotID 後交握");
                            SystemLogMessage?.Invoke($"[配方暫存] 已暫存配方 {effectiveRecipeName}，請 OP 於機台面板輸入 LotID '{stageWorkOrder}' 載入配方。");
                            // 工單已進站 (PP_SELECT 晚於進站回覆)：立即提示；尚未進站則於進站成功時提示
                            if (!string.IsNullOrWhiteSpace(stageWorkOrder) && FindTrackedInOrder(stageWorkOrder) != null)
                            {
                                RaiseMachineRecipeStatus(stageWorkOrder, MachineRecipeState.Waiting, $"請到機台面板輸入 LotID：{stageWorkOrder.Trim()}");
                            }
                            break;
                        }

                        if (!OpcService.IsConnected)
                        {
                            reply.RtnResult = RtnResult.FAIL;
                            reply.RtnMsg = "OPC UA is disconnected, cannot deliver recipe to laser machine";
                            LogRecipePath($"⑤ 最終路徑: {targetProgramPath} → 失敗，OPC 未連線，不交握 (RtnMsg: {reply.RtnMsg})", true);
                            pendingTcs?.TrySetResult((string.Empty, false));
                        }
                        else
                        {
                            LogRecipePath($"⑤ 最終路徑: {targetProgramPath}, 條件檔: {fullConditionPath} ({conditionSource}) → 成功，開始與機台交握");
                            // 進站回覆晚於 PP_SELECT，CurrentOrder 可能仍是空的或上一張，故優先採用進行中的進站數量
                            short sheetCount = inFlightQty > 0 ? inFlightQty
                                : (CurrentOrder?.TotalQty > 0 ? (short)CurrentOrder.TotalQty : (short)5);

                            SystemLogMessage?.Invoke($"[配方切換交握] 執行交握 ProgramFile: {targetProgramPath}, ConditionFile: {fullConditionPath} (片數: {sheetCount}) 至雷射機...");
                            _logger.Info("DeliverRecipe", $"準備交握機台配方: ProgramFile={targetProgramPath}, ConditionFile={fullConditionPath}, SheetNum={sheetCount}");

                            string adminNo = FirstNonEmpty(pendingMachineLot, inFlightWorkOrder, CurrentOrder?.WorkOrder, OpcService.ActiveLotId) ?? "LOT-DEFAULT";

                            bool success = await OpcService.HandshakeRecipeToMachineAsync(targetProgramPath, fullConditionPath, sheetCount, adminNo).ConfigureAwait(false);
                            if (success)
                            {
                                reply.RtnResult = RtnResult.PASS;
                                reply.RtnMsg = $"Recipe {effectiveRecipeName} delivered and acknowledged successfully";
                                SystemLogMessage?.Invoke($"[配方切換交握成功] 雷射機已確認切換至 ProgramFile: {targetProgramPath}, ConditionFile: {fullConditionPath}");

                                if (CurrentOrder != null)
                                {
                                    CurrentOrder.RecipeId = effectiveRecipeName;
                                }

                                pendingTcs?.TrySetResult((targetProgramPath, true));
                            }
                            else
                            {
                                reply.RtnResult = RtnResult.FAIL;
                                reply.RtnMsg = $"DeliverRecipe failed or timed out for Program: {targetProgramPath}";
                                SystemLogMessage?.Invoke($"[配方切換交握失敗] 雷射機配方切換失敗或逾時！");

                                pendingTcs?.TrySetResult((targetProgramPath, false));
                            }
                        }
                        break;

                    case RemoteCommandType.START:
                        bool startOk = await OpcService.StartScheduleAsync().ConfigureAwait(false);
                        reply.RtnResult = startOk ? RtnResult.PASS : RtnResult.FAIL;
                        reply.RtnMsg = startOk ? "START command executed successfully" : "START command failed";
                        break;

                    case RemoteCommandType.STOP:
                        bool stopOk = await OpcService.StopScheduleAsync().ConfigureAwait(false);
                        reply.RtnResult = stopOk ? RtnResult.PASS : RtnResult.FAIL;
                        reply.RtnMsg = stopOk ? "STOP command executed successfully" : "STOP command failed";
                        break;

                    case RemoteCommandType.PAUSE:
                    case RemoteCommandType.RESUME:
                        reply.RtnResult = RtnResult.PASS;
                        reply.RtnMsg = $"{cmd.RemoteCMDType} acknowledged";
                        break;

                    default:
                        reply.RtnResult = RtnResult.FAIL;
                        reply.RtnMsg = $"Unsupported command type: {cmd.RemoteCMDType}";
                        break;
                }
            }
            catch (Exception ex)
            {
                reply.RtnResult = RtnResult.FAIL;
                reply.RtnMsg = $"Exception executing {cmd.RemoteCMDType}: {ex.Message}";
                _logger.Error("RemoteCMD", $"執行遠端指令異常: {ex.Message} {ex.StackTrace}", _config.Mqtt?.EqID);
            }

            return reply;
        }

        private void OnRemoteCommandReceived(RemoteCMDMessage cmd)
        {
            SystemLogMessage?.Invoke($"[EAP 遠端指令通知] Type: {cmd.RemoteCMDType}, Recipe: {cmd.RecipeID}");
        }

        private void OnTerminalDisplayReceived(TerminalDisplayMessage msg)
        {
            SystemLogMessage?.Invoke($"[EAP 終端訊息] {msg.Message}");
            TerminalMessageNotified?.Invoke(msg.Message);
        }

        private void OnTimeCalibrationReceived(string serverDate)
        {
            SystemLogMessage?.Invoke($"[EAP 時間校正] 收到標準時間: {serverDate}");
        }

        /// <summary>
        /// 依優先順序決定加工程式路徑：手動指定 → RecipeID 為絕對路徑 → 規則組合，並逐步輸出 [配方路徑] LOG。
        /// </summary>
        /// <param name="rawRecipe">EAP 帶下的 RecipeID；為 "{RecipeID};{層}_{面}" 時改為 ';' 前段。</param>
        /// <param name="layer">EAP 帶下的 Layer；RecipeID 含 ';' 時改為 ';' 後段。</param>
        /// <param name="ruleCondition">規則組合成功時為同資料夾的條件檔 "{面} {層}.cnd"；其餘情況為空字串。</param>
        /// <returns>成功時 Error 為 null；失敗時 Error 為回覆 EAP 的英文原因。</returns>
        private (string Path, string Error) ResolveProgramPath(ref string rawRecipe, ref string layer, string side, string manualProgram, out string ruleCondition)
        {
            ruleCondition = string.Empty;
            // 由 RecipeID 自動帶入的料號 (例如 MHUN12AD03SEC-B1-05) 不是資料夾料號，
            // 不可再拿來當規則組合的備援資料夾或比對來源，只採用人員 / 工單提供的料號
            string orderPartNo = CurrentOrder != null && !CurrentOrder.PartNoFromRecipe
                ? CurrentOrder.PartNo?.Trim() ?? string.Empty
                : string.Empty;
            LogRecipePath($"① 收到 PP_SELECT: RecipeID='{rawRecipe}', Layer='{layer}', Side='{side}', 工單料號='{orderPartNo}'");

            string splitError = SplitRecipeAndLayer(ref rawRecipe, ref layer);
            if (splitError != null)
            {
                return (string.Empty, splitError);
            }

            if (!string.IsNullOrWhiteSpace(manualProgram))
            {
                LogRecipePath("② 路徑來源: 手動指定 (略過規則組合)");
                return CheckPathLength(manualProgram);
            }

            if (RecipePathBuilder.IsFullPath(rawRecipe))
            {
                LogRecipePath("② 路徑來源: RecipeID 為絕對路徑 (原樣使用，略過規則組合)");
                return CheckPathLength(rawRecipe);
            }

            LogRecipePath("② 路徑來源: 規則組合 (無手動指定、非絕對路徑)");

            string baseDir = _config.Opc?.RecipeDirectory;
            RecipePathResult result = RecipePathBuilder.Build(baseDir, rawRecipe, layer, side, orderPartNo);
            if (!result.Succeeded)
            {
                LogRecipePath($"③ 解析失敗: {result.ErrorDetail} → 失敗，回覆 EAP FAIL (RtnMsg: {result.ErrorMessage})，不交握", true);
                return (string.Empty, result.ErrorMessage);
            }

            LogRecipePath($"③ 解析結果: 料號='{result.PartNo}'{(result.PartNoFromOrder ? " (取自工單)" : string.Empty)}, " +
                $"面別='{result.Side}' ({(result.SideFromLayer ? "由 Layer 拆出" : result.SideFromMes ? "MES Side" : "由 RecipeID 推算，沿用舊規則")}), " +
                $"層別='{result.Layer}', 版本段='{result.VersionSegment}'");

            // 機台觸發的進站不帶料號，工單料號為空時無從比對
            if (result.PartNoFromOrder)
            {
                // 料號即取自工單，無需比對
            }
            else if (orderPartNo.Length == 0)
            {
                LogRecipePath("③ 工單料號為空，略過料號比對");
            }
            else if (!string.Equals(orderPartNo, result.PartNo, StringComparison.Ordinal))
            {
                LogRecipePath($"⚠ 料號不一致: RecipeID 解析出 '{result.PartNo}'，工單料號為 '{orderPartNo}' (僅警告，流程繼續)", true);
            }

            string extensionNote = AppendExtension(result.FullPath, out string fullPath);
            LogRecipePath($"④ 組合規則: {{根目錄}}\\{{料號}}\\{{面別}}\\{{層別}}\\{{作業程式}} (根目錄='{baseDir}', 副檔名={extensionNote})，" +
                $"條件檔='{result.ConditionPath}'");
            var checkedPath = CheckPathLength(fullPath);
            if (checkedPath.Error == null) ruleCondition = result.ConditionPath;
            return checkedPath;
        }

        /// <summary>
        /// 條件檔優先順序：主畫面條件檔名 → 規則組合的條件檔 → "*****" (由機台自行決定)。
        /// </summary>
        /// <param name="source">寫入 LOG 的來源說明。</param>
        private string ResolveConditionFile(string ruleCondition, out string source)
        {
            string manualCnd = ManualConditionFileProvider?.Invoke()?.Trim();
            if (!string.IsNullOrWhiteSpace(manualCnd))
            {
                // 只填檔名 (例如 "B LV2") 時，接上規則條件檔所在目錄並補 .cnd
                int ruleDirEnd = ruleCondition == null ? -1 : ruleCondition.LastIndexOfAny(new[] { '\\', '/' });
                if (manualCnd.IndexOfAny(new[] { '\\', '/', ':' }) < 0 && ruleDirEnd >= 0)
                {
                    string fileName = manualCnd.EndsWith(".cnd", StringComparison.OrdinalIgnoreCase) ? manualCnd : manualCnd + ".cnd";
                    source = "主畫面指定，接上規則目錄";
                    return ruleCondition.Substring(0, ruleDirEnd + 1) + fileName;
                }

                source = "主畫面指定";
                return manualCnd;
            }

            if (!string.IsNullOrWhiteSpace(ruleCondition))
            {
                source = "規則組合";
                return ruleCondition;
            }

            source = "未指定，送 *****";
            return "*****";
        }

        /// <summary>
        /// 依設定替規則組合的路徑補上副檔名；路徑已以該副檔名結尾 (不分大小寫) 時不重複加。
        /// </summary>
        /// <returns>寫入 LOG 的副檔名狀態說明。</returns>
        private string AppendExtension(string path, out string fullPath)
        {
            fullPath = path;
            if (_config.Opc == null || !_config.Opc.AppendProgramExtension) return "(關閉)";

            string ext = NormalizeExtension(_config.Opc.ProgramFileExtension);
            if (ext.Length == 0) return "(開啟，但副檔名空白，不加)";
            if (path.EndsWith(ext, StringComparison.OrdinalIgnoreCase)) return $"{ext} (開啟，RecipeID 已帶，不重複加)";

            fullPath = path + ext;
            return $"{ext} (開啟)";
        }

        /// <summary>去除前後空白並確保以 "." 開頭；空白時回傳空字串。</summary>
        internal static string NormalizeExtension(string ext)
        {
            string value = (ext ?? string.Empty).Trim();
            if (value.Length == 0 || value == ".") return string.Empty;
            return value[0] == '.' ? value : "." + value;
        }

        private (string Path, string Error) CheckPathLength(string path)
        {
            if (path.Length <= RecipePathBuilder.MaxPathLength) return (path, null);

            string error = $"Program path too long: {path.Length} > {RecipePathBuilder.MaxPathLength}";
            LogRecipePath($"③ 路徑長度 {path.Length} 超過上限 {RecipePathBuilder.MaxPathLength} → 失敗，回覆 EAP FAIL (RtnMsg: {error})，不交握", true);
            return (string.Empty, error);
        }

        /// <summary>
        /// EAP 將層別附在 RecipeID 後，以 ';' 分隔，格式 "{RecipeID};{層}_{面}" (例如 ABC123-A-V02;LV1_A)。
        /// 不含 ';' 時不變更；拆解後的層別仍交由 RecipePathBuilder 拆出面別。
        /// </summary>
        /// <returns>成功時為 null；失敗時為回覆 EAP 的英文原因 (已寫入 LOG)。</returns>
        private string SplitRecipeAndLayer(ref string recipe, ref string layer)
        {
            int sep = recipe.IndexOf(';');
            if (sep < 0) return null;

            string original = recipe;
            string recipePart = recipe.Substring(0, sep).Trim();
            string layerPart = recipe.Substring(sep + 1).Trim();
            string error = null;
            string detail = null;

            if (layerPart.IndexOf(';') >= 0)
            {
                detail = "含有一個以上的 ';'";
                error = $"RecipeID format invalid: '{original}', expected {{RecipeID}};{{Layer}}_{{Side}}";
            }
            else if (recipePart.Length == 0)
            {
                detail = "';' 前的 RecipeID 為空";
                error = $"RecipeID is empty: '{original}'";
            }
            else if (layerPart.Length == 0)
            {
                detail = "';' 後的層別為空";
                error = $"Layer is empty: '{original}'";
            }
            else if (layer.Length > 0 && !string.Equals(layer, layerPart, StringComparison.OrdinalIgnoreCase))
            {
                // 兩個來源的層別不同時無法判斷何者正確，直接擋下
                detail = $"RecipeID 帶的層別 '{layerPart}' 與 Layer 欄位 '{layer}' 不一致";
                error = $"Layer mismatch: RecipeID layer={layerPart}, Layer={layer}";
            }

            if (error != null)
            {
                LogRecipePath($"① 拆解 RecipeID 失敗: '{original}' {detail} → 失敗，回覆 EAP FAIL (RtnMsg: {error})，不交握", true);
                return error;
            }

            recipe = recipePart;
            layer = layerPart;
            LogRecipePath($"① 拆解 RecipeID: '{original}' → RecipeID='{recipe}', Layer='{layer}'");
            return null;
        }

        /// <summary>將配方路徑步驟同時寫入 LOG 檔與主畫面系統日誌。</summary>
        private void LogRecipePath(string message, bool isWarning = false)
        {
            string line = $"[配方路徑] {message}";
            if (isWarning) _logger.Warn("RecipePath", line);
            else _logger.Info("RecipePath", line);
            SystemLogMessage?.Invoke(line);
        }

        private void OnRecipeRequestedByMachine(string lotId)
        {
            _ = TaskCompat.Run(async () =>
            {
                try
                {
                    await ProcessMachineRecipeRequestAsync(lotId).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    _logger.Warn("Coordinator", $"處理機台配方請求例外: {ex.Message}");
                    SystemLogMessage?.Invoke($"[配方請求處理例外] {ex.Message}");
                }
            });
        }

        private async Task<bool> ProcessMachineRecipeRequestAsync(string machineLotId)
        {
            // 1. 優先權 1：IT 測試功能 (本機調試手動覆蓋)
            var testSetting = TestRecipeProvider?.Invoke();
            if (testSetting.HasValue && testSetting.Value.IsEnabled && !string.IsNullOrWhiteSpace(testSetting.Value.ProgramFile))
            {
                string targetProgram = testSetting.Value.ProgramFile.Trim();
                string targetCondition = !string.IsNullOrWhiteSpace(testSetting.Value.ConditionFile) ? testSetting.Value.ConditionFile.Trim() : "*****";
                short sheetCount = testSetting.Value.SheetCount > 0 ? testSetting.Value.SheetCount : (short)5;
                string testAdmin = !string.IsNullOrWhiteSpace(machineLotId)
                    ? machineLotId.Trim()
                    : (!string.IsNullOrWhiteSpace(CurrentOrder?.WorkOrder) ? CurrentOrder.WorkOrder : "LOT-TEST");
                SystemLogMessage?.Invoke($"[IT 測試功能指定] 響應機台配方交握: AdminNo='{testAdmin}', 程式='{targetProgram}', 條件='{targetCondition}', 片數={sheetCount}");
                return await OpcService.HandshakeRecipeToMachineAsync(targetProgram, targetCondition, sheetCount, testAdmin).ConfigureAwait(false);
            }

            // 2. 正常生產流程：OP 在設備操作面板輸入 LOT ID 後，發起工單進站
            if (string.IsNullOrWhiteSpace(machineLotId))
            {
                _logger.Warn("Coordinator", "[機台配方請求失敗] 機台送出的 LotID 為空白，拒絕交握。");
                SystemLogMessage?.Invoke("[機台配方請求失敗] 機台送出的 LotID 為空白，拒絕交握。");
                await OpcService.RejectRecipeHandshakeAsync(-1).ConfigureAwait(false);
                return false;
            }

            // 已由主畫面進站且 PP_SELECT 已暫存配方：不重複進站，直接以暫存配方交握
            string requestLot = machineLotId.Trim();
            StagedMachineRecipe staged;
            lock (_ppSelectLock)
            {
                staged = _stagedMachineRecipe;
            }
            TrackedInOrderInfo stagedOrder = FindTrackedInOrder(requestLot);
            if (staged != null && stagedOrder != null && IsSameLot(staged.WorkOrder, requestLot))
            {
                // 使用 PP_SELECT 當下已決定的條件檔；此時畫面欄位已換成 EAP 值，不可重讀
                string stagedCondition = string.IsNullOrWhiteSpace(staged.ConditionPath) ? "*****" : staged.ConditionPath;
                string stagedSource = staged.ConditionSource ?? string.Empty;
                short stagedSheets = stagedOrder.TotalQty > 0 ? (short)stagedOrder.TotalQty : (short)5;
                _logger.Info("Coordinator", $"[暫存配方交握] 機台 LotID='{requestLot}' 已進站且有暫存配方，不重複進站，直接交握: ProgramFile={staged.ProgramPath}, ConditionFile={stagedCondition} ({stagedSource}), SheetNum={stagedSheets}");
                SystemLogMessage?.Invoke($"[暫存配方交握] 工單 {requestLot} 已進站，直接載入暫存配方 {staged.RecipeName}...");

                bool stagedOk = await OpcService.HandshakeRecipeToMachineAsync(staged.ProgramPath, stagedCondition, stagedSheets, requestLot).ConfigureAwait(false);
                if (stagedOk)
                {
                    SystemLogMessage?.Invoke($"[機台配方載入完成] 工單 {requestLot} 暫存配方交握完成！");
                    await OnMachineRecipeHandshakeDoneAsync(stagedOrder.WorkOrder, true, staged.RecipeName).ConfigureAwait(false);
                    return true;
                }

                _logger.Warn("Coordinator", $"[暫存配方交握失敗] 工單 {requestLot} 暫存配方交握失敗，向機台發送拒絕交握。");
                SystemLogMessage?.Invoke($"[暫存配方交握失敗] 工單 {requestLot} 暫存配方交握失敗，向機台發送拒絕交握。");
                await OpcService.RejectRecipeHandshakeAsync(-1).ConfigureAwait(false);
                await OnMachineRecipeHandshakeDoneAsync(stagedOrder.WorkOrder, false, staged.RecipeName).ConfigureAwait(false);
                return false;
            }

            if (!EapService.IsAliveGreen)
            {
                _logger.Warn("Coordinator", "[機台進站失敗] 上位 EAP 未連線 (非綠燈狀態)，無法進行工單進站，拒絕機台交握。");
                SystemLogMessage?.Invoke("[機台進站失敗] 上位 EAP 未連線，無法進行工單進站，向機台發送拒絕交握。");
                await OpcService.RejectRecipeHandshakeAsync(-1).ConfigureAwait(false);
                return false;
            }

            string operatorId = !string.IsNullOrWhiteSpace(CurrentOperatorId) ? CurrentOperatorId : DefaultFallbackOperatorId;
            if (string.IsNullOrWhiteSpace(CurrentOperatorId))
            {
                _logger.Info("Coordinator", $"[機台自動進站] 現場尚未登入作業員，自動採用預設工號: {operatorId}");
                SystemLogMessage?.Invoke($"[機台自動進站] 現場尚未登入作業員，自動採用預設工號: {operatorId}");
            }

            string lot = machineLotId.Trim();

            // 建立非同步等待上位 EAP PP_SELECT 的等待器
            TaskCompletionSource<(string RecipeId, bool Succeeded)> ppSelectTcs;
            lock (_ppSelectLock)
            {
                _pendingPpSelectTcs = new TaskCompletionSource<(string RecipeId, bool Succeeded)>(TaskCompat.AsyncContinuations);
                ppSelectTcs = _pendingPpSelectTcs;
                _pendingMachineLotId = lot;
            }
            var trackInReq = new TrackInReqMessage
            {
                CMD = CommandType.TrackInReq,
                WorkOrder = new List<string> { lot },
                CassetteID = new List<string>(),
                MaterialID = string.Empty,
                UserID = operatorId,
                ToolingID = string.Empty,
                PanelID = string.Empty,
                Qty = "5"
            };

            SystemLogMessage?.Invoke($"[機台觸發進站] OP 於設備輸入 LotID='{lot}'，使用工號 '{operatorId}' 自動向上位 EAP 發起工單進站...");
            var reply = await TrackInAsync(trackInReq).ConfigureAwait(false);

            bool isTrackInSuccess = (reply.RtnResult == RtnResult.PASS || string.Equals(reply.RtnResult.ToString(), "SUCCESS", StringComparison.OrdinalIgnoreCase))
                && (reply.CMD == CommandType.ReplyTrackInReq || reply.CMD == CommandType.AlarmReport);

            if (!isTrackInSuccess)
            {
                lock (_ppSelectLock)
                {
                    if (_pendingPpSelectTcs == ppSelectTcs)
                    {
                        _pendingPpSelectTcs = null;
                        _pendingMachineLotId = null;
                    }
                }
                _logger.Warn("Coordinator", $"[機台進站失敗] EAP 進站審核拒絕 (原因: {reply.RtnMsg})，向機台發送拒絕代碼。");
                SystemLogMessage?.Invoke($"[機台進站失敗] EAP 進站審核拒絕: {reply.RtnMsg}，向機台發送拒絕交握。");
                await OpcService.RejectRecipeHandshakeAsync(-1).ConfigureAwait(false);
                return false;
            }

            // 等待上位 EAP 下發 PP_SELECT 指令並由其執行唯一一次交握 (安全逾時 25 秒)
            SystemLogMessage?.Invoke($"[機台進站成功] 工單 {lot} 進站成功，等待上位 EAP 下發 PP_SELECT 配方指令 (逾時 25 秒)...");
            var completedTask = await TaskCompat.WhenAny(ppSelectTcs.Task, TaskCompat.Delay(25000)).ConfigureAwait(false);
            if (completedTask == ppSelectTcs.Task)
            {
                var result = await ppSelectTcs.Task.ConfigureAwait(false);
                if (result.Succeeded)
                {
                    SystemLogMessage?.Invoke($"[機台配方載入完成] 工單 {lot} 配方交握完成！");
                    await OnMachineRecipeHandshakeDoneAsync(lot, true, MitsubishiOpcService.ProgramBaseName(result.RecipeId)).ConfigureAwait(false);
                    return true;
                }
                else
                {
                    _logger.Warn("Coordinator", $"[機台配方交握失敗] EAP PP_SELECT 配方交握機台失敗。");
                    SystemLogMessage?.Invoke($"[機台配方交握失敗] EAP PP_SELECT 配方交握機台失敗。");
                    await OpcService.RejectRecipeHandshakeAsync(-1).ConfigureAwait(false);
                    await OnMachineRecipeHandshakeDoneAsync(lot, false, MitsubishiOpcService.ProgramBaseName(result.RecipeId)).ConfigureAwait(false);
                    return false;
                }
            }
            else
            {
                lock (_ppSelectLock)
                {
                    if (_pendingPpSelectTcs == ppSelectTcs)
                    {
                        _pendingPpSelectTcs = null;
                        _pendingMachineLotId = null;
                    }
                }
                _logger.Warn("Coordinator", $"[等待 PP_SELECT 逾時] EAP 未在 25 秒內下發 PP_SELECT，向機台發送拒絕交握。");
                SystemLogMessage?.Invoke($"[等待 PP_SELECT 逾時] 等待 EAP PP_SELECT 逾時 (25s)，向機台發送拒絕交握。");
                await OpcService.RejectRecipeHandshakeAsync(-1).ConfigureAwait(false);
                return false;
            }
        }

        public async Task<bool> TriggerManualRecipeHandshakeAsync(string programFile = null, string conditionFile = null, short sheetCount = 0, string adminNo = null, CancellationToken cancellationToken = default)
        {
            string prog = programFile;
            string cond = conditionFile;
            short sheets = sheetCount;

            if (string.IsNullOrWhiteSpace(prog))
            {
                var testSetting = TestRecipeProvider?.Invoke();
                if (testSetting.HasValue && !string.IsNullOrWhiteSpace(testSetting.Value.ProgramFile))
                {
                    prog = testSetting.Value.ProgramFile;
                    cond = testSetting.Value.ConditionFile;
                    sheets = testSetting.Value.SheetCount;
                }
                else if (!string.IsNullOrWhiteSpace(ManualProgramPathProvider?.Invoke()))
                {
                    prog = ManualProgramPathProvider.Invoke();
                    cond = ManualConditionFileProvider?.Invoke();
                    sheets = CurrentOrder?.TotalQty > 0 ? (short)CurrentOrder.TotalQty : (short)5;
                }
                else if (!string.IsNullOrWhiteSpace(_validatedProgramPath))
                {
                    prog = _validatedProgramPath;
                    cond = ResolveConditionFile(_validatedConditionPath, out _);
                    sheets = CurrentOrder?.TotalQty > 0 ? (short)CurrentOrder.TotalQty : (short)5;
                }
                else if (RecipePathBuilder.IsFullPath(CurrentOrder?.RecipeId))
                {
                    // 僅有配方名稱時無法確認完整路徑，不可直接送進機台
                    prog = CurrentOrder.RecipeId;
                    cond = ManualConditionFileProvider?.Invoke();
                    sheets = CurrentOrder.TotalQty > 0 ? (short)CurrentOrder.TotalQty : (short)5;
                }
            }

            if (string.IsNullOrWhiteSpace(prog))
            {
                SystemLogMessage?.Invoke("[手動發送交握失敗] 請先輸入或指定加工程式檔名/路徑！");
                return false;
            }

            if (string.IsNullOrWhiteSpace(cond)) cond = "*****";
            if (sheets <= 0) sheets = 5;

            string effectiveAdmin = !string.IsNullOrWhiteSpace(adminNo)
                ? adminNo.Trim()
                : (!string.IsNullOrWhiteSpace(CurrentOrder?.WorkOrder)
                    ? CurrentOrder.WorkOrder
                    : (!string.IsNullOrWhiteSpace(OpcService.ActiveLotId) ? OpcService.ActiveLotId : "LOT-MANUAL"));

            SystemLogMessage?.Invoke($"[手動直接發送交握] 正在執行原廠交握: AdminNo='{effectiveAdmin}', Program='{prog}', Condition='{cond}', Sheets={sheets}...");
            return await OpcService.HandshakeRecipeToMachineAsync(prog, cond, sheets, effectiveAdmin, cancellationToken).ConfigureAwait(false);
        }

        #endregion

        public void Dispose()
        {
            EapService?.Dispose();
            OpcService?.Dispose();
        }
    }
}
