using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MitsubishiLaserMES.Core.Common;
using MitsubishiLaserMES.Core.Models.Config;
using MitsubishiLaserOpc.Clients;
using MitsubishiLaserOpc.Interfaces;
using MitsubishiLaserOpc.Models;
using MitsubishiLaserOpc.Nodes;
using MitsubishiLaserOpc.Enums;
using MitsubishiLaserOpc.Services;

namespace MitsubishiLaserMES.Core.Services.Opc
{
    public class MitsubishiOpcService : IOpcService
    {
        private readonly OpcSettings _settings;
        private IOpcUaClient _client;
        private volatile ObservingOpcUaClient _observer;
        private NodeDiagnosticService _diagnosticService;
        private RecipeHandshakeService _handshakeService;
        private OpcWatchdogService _watchdog;

        private CancellationTokenSource _pollCts;
        private Task _pollTask;
        private readonly Dictionary<string, string> _activeAlarms = new Dictionary<string, string>();
        private bool _lastGetRecipeReq = false;
        private string _lastGetRecipeLotId = string.Empty;

        public bool IsConnected { get; private set; }
        public bool IsVirtual => _settings.UseVirtualSimulator;
        public MitsubishiMachineStatusCode CurrentStatusCode { get; private set; } = MitsubishiMachineStatusCode.Idle;
        public MachineStatusLight CurrentStatusLight { get; private set; } = MachineStatusLight.Standby;
        public int ProcessedCount { get; private set; } = 0;
        public int ScheduledCount { get; private set; } = 0;
        public string ActiveLotId { get; private set; } = string.Empty;
        public string ActiveProgramFile { get; private set; } = string.Empty;
        public MitsubishiOpcMode CurrentOpcMode { get; private set; } = MitsubishiOpcMode.Offline;
        public bool? LastActiveProgramMatched { get; private set; }

        public event Action<bool> ConnectionStateChanged;
        public event Action<MitsubishiOpcMode> OpcModeChanged;
        public event Action<MachineStatusLight, MachineStatusLight> StatusLightChanged;
        public event Action<int, int> ProcessedCountChanged;
        public event Action<string, string, bool> AlarmTriggered;
        public event Action<string> RecipeRequestedByMachine;
        public event Action<string> LogMessage;

        public MitsubishiOpcService(OpcSettings settings)
        {
            _settings = settings ?? new OpcSettings();
        }

        public async Task<bool> ConnectAsync(CancellationToken cancellationToken = default)
        {
            if (IsConnected)
            {
                LogMessage?.Invoke("[OPC] 目前已處於連線狀態，無需重複連線。");
                return true;
            }

            // 重新連線時捨棄前次讀值
            _observer = null;

            try
            {
                LogMessage?.Invoke($"[OPC] 正在建立連線... (模式: {(IsVirtual ? "虛擬模擬器" : "實機 OPC-UA")})");
                if (IsVirtual)
                {
                    _client = new VirtualOpcUaClient();
                }
                else
                {
                    var options = new MitsubishiOpcUaOptions
                    {
                        EndpointUrl = _settings.EndpointUrl,
                        UseSecurity = _settings.UseSecurity,
                        MinimumCertificateKeySize = _settings.MinimumCertificateKeySize,
                        RejectSha1SignedCertificates = _settings.RejectSha1SignedCertificates,
                        AutoAcceptUntrustedCertificates = _settings.AutoAcceptUntrustedCertificates
                    };
                    var realClient = new MitsubishiOpcUaClient(options);
                    await realClient.ConnectAsync(cancellationToken).ConfigureAwait(false);
                    _client = realClient;
                }

                if (_settings.ReadOnlyMode)
                {
                    _client = new ReadOnlyOpcUaClient(_client);
                    LogMessage?.Invoke("[OPC 唯讀模式] 已啟用，所有寫入 (心跳、模式切換、配方交握) 均不會送至機台。");
                }

                var observer = new ObservingOpcUaClient(_client);
                _client = observer;
                _observer = observer;

                _diagnosticService = new NodeDiagnosticService(_client);
                _handshakeService = new RecipeHandshakeService(_diagnosticService);

                // 啟動原廠 WatchDog 心跳
                _watchdog = new OpcWatchdogService(_client);
                _watchdog.Start(_settings.WatchdogIntervalSec);

                IsConnected = true;
                ConnectionStateChanged?.Invoke(true);
                LogMessage?.Invoke("[OPC] 連線成功，WatchDog 心跳已啟動。");

                // 啟動定時輪詢監控
                _pollCts = new CancellationTokenSource();
                _pollTask = TaskCompat.Run(() => PollingLoopAsync(_pollCts.Token));

                return true;
            }
            catch (Exception ex)
            {
                IsConnected = false;
                ConnectionStateChanged?.Invoke(false);
                LogMessage?.Invoke($"[OPC 連線失敗] {ex.Message}");
                return false;
            }
        }

        public IDictionary<string, OpcLiveValue> GetLiveValues()
        {
            var observer = _observer;
            return observer == null ? new Dictionary<string, OpcLiveValue>() : observer.GetSnapshot();
        }

        public Task DisconnectAsync()
        {
            try
            {
                _pollCts?.Cancel();
                _watchdog?.Stop();
                if (_client is IDisposable disposable)
                {
                    disposable.Dispose();
                }
            }
            catch { }
            finally
            {
                IsConnected = false;
                ConnectionStateChanged?.Invoke(false);
                LogMessage?.Invoke("[OPC] 已斷開連線。");
            }
            return TaskCompat.CompletedTask;
        }

        public Task<bool> DeliverRecipeAsync(string recipeId, short sheetCount, CancellationToken cancellationToken = default)
        {
            return HandshakeRecipeToMachineAsync(recipeId, "*****", sheetCount, null, cancellationToken);
        }

        public Task<bool> DeliverRecipeAsync(string programFile, string conditionFile, short sheetCount, string adminNo = null, CancellationToken cancellationToken = default)
        {
            return HandshakeRecipeToMachineAsync(programFile, conditionFile, sheetCount, adminNo, cancellationToken);
        }

        public async Task<bool> HandshakeRecipeToMachineAsync(string programFile, string conditionFile, short sheetCount, string adminNo = null, CancellationToken cancellationToken = default)
        {
            LastActiveProgramMatched = null;
            if (!IsConnected || _client == null || _diagnosticService == null)
            {
                LogMessage?.Invoke("[OPC 交握失敗] 未連線，無法執行配方交握。");
                return false;
            }

            try
            {
                // 原廠規格化：AdminNo (批號/管理番號)
                string admin = !string.IsNullOrWhiteSpace(adminNo)
                    ? adminNo.Trim()
                    : (!string.IsNullOrWhiteSpace(_lastGetRecipeLotId)
                        ? _lastGetRecipeLotId.Trim()
                        : (!string.IsNullOrWhiteSpace(ActiveLotId) ? ActiveLotId.Trim() : "LOT-DEFAULT"));

                // ProgramFile 與 ConditionFile 可含完整路徑，先去除前後空白與引號，下方再轉為機台格式
                string prog = NormalizeRecipeFileName(programFile);
                string cond = string.IsNullOrWhiteSpace(conditionFile) ? "*****" : NormalizeRecipeFileName(conditionFile);
                short sheets = sheetCount <= 0 ? (short)5 : sheetCount;

                // 轉換為機台格式 (所有配方來源最後都經過此處，故統一在此處理)：
                // 1. 固定去除配方根目錄 — PBN_KADO 以「pbn_opc_std.ini 的 ProgramDirPath/ConditionDirPath + Host 送的路徑」組出檔案，
                //    根目錄為 c:\uPOL\Auto 時送完整路徑會組成 c:\uPOL\Auto\c:\uPOL\Auto\... 而報 02317 Invalid Data (12/10 實機驗證)
                // 2. 依設定去除副檔名
                string progNote = BuildMachineRecipePath(ref prog, ".prg", "ProgramFile");
                string condNote = BuildMachineRecipePath(ref cond, ".cnd", "ConditionFile");

                // 原廠交握必須由機台先發出 GetRecipe.Req；機台未要求時寫入的配方不會被套用，
                // 且 Req 原本即為 false 會被誤判為「機台已確認」，故未要求時一律不寫入
                var preReq = await _client.ReadAsync(LaserOpcNodeCatalog.Get(LaserOpcNode.GetRecipeRequest), cancellationToken).ConfigureAwait(false);
                if (!preReq.Succeeded || preReq.Value == null || !Convert.ToBoolean(preReq.Value))
                {
                    string reqState = preReq.Succeeded ? (preReq.Value?.ToString() ?? "null") : $"讀取失敗: {preReq.Error}";
                    LogMessage?.Invoke($"[OPC 配方交握拒絕] 機台未發出 GetRecipe.Req (目前: {reqState})，不寫入配方。請 OP 於機台面板輸入 LotID 要求配方。");
                    return false;
                }

                LogMessage?.Invoke($"[OPC 配方交握開始] 依原廠時序寫入配方參數: AdminNo='{admin}', ProgramFile='{prog}'{progNote}, ConditionFile='{cond}'{condNote}, SheetNum={sheets}");

                // Ack 時序保護：PBN_KADO 約每 1 秒讀取一次 Ack，必須先讀到 0、再讀到 1 才視為 Host 回應。
                // 上次交握殘留 -1/1 時若立即寫 1，機台看不到 0→1 變化會報 02317 HostAckWait : Timeout，
                // 因此先寫 Ack=0，並保證至少間隔 RecipeAckDelayMs 後才寫 Ack=1。
                int ackDelayMs = _settings.RecipeAckDelayMs;
                DateTime ackZeroTime = DateTime.UtcNow;
                if (ackDelayMs > 0)
                {
                    var zeroRes = await _diagnosticService.WriteAsync(LaserOpcNode.GetRecipeAck, (short)0, cancellationToken).ConfigureAwait(false);
                    if (!zeroRes.Succeeded)
                    {
                        LogMessage?.Invoke($"[OPC 配方交握失敗] 寫入 GetRecipe.Ack=0 失敗: {zeroRes.Error}");
                        return false;
                    }
                    ackZeroTime = DateTime.UtcNow;
                }

                // 0. 寫入 AdminNo (批號/管理番號 - 原廠 PBN_KADO ini [RECIPE] 第一項)
                var aRes = await _diagnosticService.WriteAsync(LaserOpcNode.RecipeAdminNo, admin, cancellationToken).ConfigureAwait(false);
                if (!aRes.Succeeded)
                {
                    LogMessage?.Invoke($"[OPC 配方交握失敗] 寫入 AdminNo ('{admin}') 失敗: {aRes.Error}");
                    return false;
                }

                // 1. 寫入 ProgramFile
                var pRes = await _diagnosticService.WriteAsync(LaserOpcNode.RecipeProgramFile, prog, cancellationToken).ConfigureAwait(false);
                if (!pRes.Succeeded)
                {
                    LogMessage?.Invoke($"[OPC 配方交握失敗] 寫入 ProgramFile 失敗: {pRes.Error}");
                    return false;
                }

                // 2. 寫入 ConditionFile
                var cRes = await _diagnosticService.WriteAsync(LaserOpcNode.RecipeConditionFile, cond, cancellationToken).ConfigureAwait(false);
                if (!cRes.Succeeded)
                {
                    LogMessage?.Invoke($"[OPC 配方交握失敗] 寫入 ConditionFile 失敗: {cRes.Error}");
                    return false;
                }

                // 3. 寫入 SheetNum
                var sRes = await _diagnosticService.WriteAsync(LaserOpcNode.RecipeSheetNum, sheets, cancellationToken).ConfigureAwait(false);
                if (!sRes.Succeeded)
                {
                    LogMessage?.Invoke($"[OPC 配方交握失敗] 寫入 SheetNum 失敗: {sRes.Error}");
                    return false;
                }

                // 3.5 補足 Ack=0 的最短維持時間，並確認機台仍在要求配方 (OP 取消或機台逾時則不寫 1)
                if (ackDelayMs > 0)
                {
                    int remainMs = ackDelayMs - (int)(DateTime.UtcNow - ackZeroTime).TotalMilliseconds;
                    LogMessage?.Invoke($"[OPC 配方交握] 已先寫 Ack=0，等待 {Math.Max(remainMs, 0)}ms 讓機台確認後再寫 Ack=1 (最短間隔 {ackDelayMs}ms)。");
                    if (remainMs > 0)
                    {
                        await TaskCompat.Delay(remainMs, cancellationToken).ConfigureAwait(false);
                    }

                    var midReq = await _client.ReadAsync(LaserOpcNodeCatalog.Get(LaserOpcNode.GetRecipeRequest), cancellationToken).ConfigureAwait(false);
                    if (!midReq.Succeeded || midReq.Value == null || !Convert.ToBoolean(midReq.Value))
                    {
                        string reqState = midReq.Succeeded ? (midReq.Value?.ToString() ?? "null") : $"讀取失敗: {midReq.Error}";
                        LogMessage?.Invoke($"[OPC 配方交握失敗] 等待 Ack 間隔期間機台已撤回 GetRecipe.Req (目前: {reqState})，不寫入 Ack=1。");
                        return false;
                    }
                }

                // 4. 置位 GetRecipe.Ack = 1
                var ackRes = await _diagnosticService.WriteAsync(LaserOpcNode.GetRecipeAck, (short)1, cancellationToken).ConfigureAwait(false);
                if (!ackRes.Succeeded)
                {
                    LogMessage?.Invoke($"[OPC 配方交握失敗] 寫入 GetRecipe.Ack=1 失敗: {ackRes.Error}");
                    return false;
                }

                LogMessage?.Invoke("[OPC 配方交握] GetRecipe.Ack = 1 已送出，等待機台復位 GetRecipe.Req (逾時 10 秒)...");

                // 5. 等待機台將 GetRecipe.Req 降為 false
                bool machineAcked = false;
                DateTime timeoutTime = DateTime.UtcNow.AddSeconds(10);
                while (DateTime.UtcNow < timeoutTime && !cancellationToken.IsCancellationRequested)
                {
                    await TaskCompat.Delay(100, cancellationToken).ConfigureAwait(false);
                    var checkReq = await _client.ReadAsync(LaserOpcNodeCatalog.Get(LaserOpcNode.GetRecipeRequest), cancellationToken).ConfigureAwait(false);
                    if (checkReq.Succeeded && checkReq.Value != null)
                    {
                        if (!Convert.ToBoolean(checkReq.Value))
                        {
                            machineAcked = true;
                            _lastGetRecipeReq = false;
                            break;
                        }
                    }
                }

                // 6. 原廠規範重要步驟：Host 必須將 GetRecipe.Ack 清零復位 (0)
                try
                {
                    await _diagnosticService.WriteAsync(LaserOpcNode.GetRecipeAck, (short)0, cancellationToken).ConfigureAwait(false);
                    LogMessage?.Invoke("[OPC 配方交握] Host 已成功復位 GetRecipe.Ack = 0。");
                }
                catch (Exception exReset)
                {
                    LogMessage?.Invoke($"[OPC 配方交握警告] 復位 GetRecipe.Ack=0 發生異常: {exReset.Message}");
                }

                if (machineAcked)
                {
                    LogMessage?.Invoke($"[OPC 配方交握成功] 機台已確認接收配方，Req 已降為 false，交握流程圓滿完成！");
                    LastActiveProgramMatched = await VerifyActiveProgramAsync(prog, cancellationToken).ConfigureAwait(false);
                    return true;
                }
                else
                {
                    LogMessage?.Invoke($"[OPC 配方交握逾時] 等待機台 GetRecipe.Req 復歸逾時 (10s)，交握可能未被機台完全載入。");
                    return false;
                }
            }
            catch (Exception ex)
            {
                LogMessage?.Invoke($"[OPC 配方交握例外] {ex.Message}");
                try
                {
                    await _diagnosticService.WriteAsync(LaserOpcNode.GetRecipeAck, (short)0, CancellationToken.None).ConfigureAwait(false);
                }
                catch { }
                return false;
            }
        }

        /// <summary>
        /// 交握完成後確認機台 Active.ProgramFile 已換成送出的程式。
        /// 機台回報格式為不含路徑與副檔名的檔名 (例如 5PCS_MHUN12AD03SE-A-04)，故雙方皆只比對不含副檔名的檔名 (不分大小寫)。
        /// 更新時機與格式尚未於實機確認，不符時僅記錄警告，不影響交握結果。
        /// 回傳 true = 相符、false = 3 秒內不符、null = 無法比對 (送出程式為空或讀取例外)；全自動模式依此決定是否自動啟動。
        /// </summary>
        private async Task<bool?> VerifyActiveProgramAsync(string programFile, CancellationToken cancellationToken)
        {
            string expected = ProgramBaseName(programFile);
            if (expected.Length == 0) return null;

            string active = string.Empty;
            try
            {
                DateTime deadline = DateTime.UtcNow.AddSeconds(3);
                while (!cancellationToken.IsCancellationRequested)
                {
                    var res = await _client.ReadAsync(LaserOpcNodeCatalog.Get(LaserOpcNode.ActiveProgramFile), cancellationToken).ConfigureAwait(false);
                    if (res.Succeeded && res.Value != null)
                    {
                        active = res.Value.ToString();
                        if (string.Equals(ProgramBaseName(active), expected, StringComparison.OrdinalIgnoreCase))
                        {
                            LogMessage?.Invoke($"[OPC 配方確認] 機台 Active.ProgramFile='{active}'，與送出程式相符，已載入。");
                            return true;
                        }
                    }

                    if (DateTime.UtcNow >= deadline) break;
                    await TaskCompat.Delay(200, cancellationToken).ConfigureAwait(false);
                }
            }
            catch (Exception ex)
            {
                LogMessage?.Invoke($"[OPC 配方確認警告] 讀取 Active.ProgramFile 發生異常: {ex.Message}");
                return null;
            }

            if (cancellationToken.IsCancellationRequested) return null;
            LogMessage?.Invoke($"[OPC 配方確認警告] 3 秒內機台 Active.ProgramFile='{active}' 與送出程式 '{expected}' 不符，請於機台畫面確認是否已載入。");
            return false;
        }

        /// <summary>取不含目錄與副檔名的檔名；不用 Path API，避免 .NET 4.0 遇到非法路徑字元時拋出例外。</summary>
        internal static string ProgramBaseName(string path)
        {
            string name = (path ?? string.Empty).Trim().Trim('"');
            int slash = name.LastIndexOfAny(new[] { '\\', '/' });
            if (slash >= 0) name = name.Substring(slash + 1);
            int dot = name.LastIndexOf('.');
            if (dot > 0) name = name.Substring(0, dot);
            return name.Trim();
        }

        public async Task<bool> RejectRecipeHandshakeAsync(short errorCode = -1, CancellationToken cancellationToken = default)
        {
            if (!IsConnected || _client == null || _diagnosticService == null)
            {
                LogMessage?.Invoke("[OPC 拒絕配方] 未連線，無法寫入拒絕代碼。");
                return false;
            }

            try
            {
                short code = errorCode == 0 ? (short)-1 : errorCode;
                LogMessage?.Invoke($"[OPC 拒絕配方] 向機台發送拒絕交握代碼 GetRecipe.Ack = {code}...");
                var ackRes = await _diagnosticService.WriteAsync(LaserOpcNode.GetRecipeAck, code, cancellationToken).ConfigureAwait(false);
                if (!ackRes.Succeeded)
                {
                    LogMessage?.Invoke($"[OPC 拒絕配方失敗] 寫入 GetRecipe.Ack={code} 失敗: {ackRes.Error}");
                    return false;
                }

                // 等待機台將 GetRecipe.Req 降為 false
                DateTime timeoutTime = DateTime.UtcNow.AddSeconds(5);
                while (DateTime.UtcNow < timeoutTime && !cancellationToken.IsCancellationRequested)
                {
                    await TaskCompat.Delay(100, cancellationToken).ConfigureAwait(false);
                    var checkReq = await _client.ReadAsync(LaserOpcNodeCatalog.Get(LaserOpcNode.GetRecipeRequest), cancellationToken).ConfigureAwait(false);
                    if (checkReq.Succeeded && checkReq.Value != null && !Convert.ToBoolean(checkReq.Value))
                    {
                        _lastGetRecipeReq = false;
                        break;
                    }
                }

                // 復歸 Ack = 0
                await _diagnosticService.WriteAsync(LaserOpcNode.GetRecipeAck, (short)0, cancellationToken).ConfigureAwait(false);
                LogMessage?.Invoke("[OPC 拒絕配方] 已復歸 GetRecipe.Ack = 0。");
                return true;
            }
            catch (Exception ex)
            {
                LogMessage?.Invoke($"[OPC 拒絕配方例外] {ex.Message}");
                try
                {
                    await _diagnosticService.WriteAsync(LaserOpcNode.GetRecipeAck, (short)0, CancellationToken.None).ConfigureAwait(false);
                }
                catch { }
                return false;
            }
        }

        private static string NormalizeRecipeFileName(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath)) return string.Empty;
            return filePath.Trim().Trim('\"');
        }

        /// <summary>
        /// 將配方路徑轉為送給機台的格式 (去除配方根目錄，並依設定去除副檔名)，直接改寫 <paramref name="path"/>。
        /// 回傳附加於日誌的說明；未變更時回傳空字串。
        /// </summary>
        private string BuildMachineRecipePath(ref string path, string extension, string fieldName)
        {
            string original = path;
            var changes = new List<string>();

            string relative = ToRecipeRelativePath(path, _settings.RecipeDirectory);
            if (!string.Equals(relative, path, StringComparison.Ordinal))
            {
                path = relative;
                changes.Add("已去除配方根目錄");
            }
            else if (IsAbsolutePath(path))
            {
                // 完整路徑卻不在配方根目錄底下：機台組出的路徑必然錯誤，仍原樣送出以免改變原意，但留下警告
                LogMessage?.Invoke($"[OPC 配方交握警告] {fieldName} '{path}' 不在配方根目錄 '{_settings.RecipeDirectory}' 底下，原樣送出；機台可能回報 02317 Invalid Data。");
            }

            if (_settings.StripRecipeFileExtension)
            {
                string stripped = StripExtension(path, extension);
                if (!string.Equals(stripped, path, StringComparison.Ordinal))
                {
                    path = stripped;
                    changes.Add("已去除副檔名");
                }
            }

            return changes.Count == 0 ? string.Empty : $" (原路徑 '{original}'，{string.Join("、", changes.ToArray())})";
        }

        /// <summary>
        /// 路徑位於配方根目錄底下 (不分大小寫，根目錄結尾有無 "\" 皆可) 時，去除根目錄與開頭的 "\"，
        /// 例如 c:\uPOL\Auto\MHUN12AD03SEC\B\LV1\B LV1.cnd → MHUN12AD03SEC\B\LV1\B LV1.cnd。
        /// 根目錄未設定、路徑不在根目錄底下 (含 "*****" 與已是相對路徑者)、或去除後為空時，回傳原值。
        /// </summary>
        internal static string ToRecipeRelativePath(string path, string recipeDirectory)
        {
            if (string.IsNullOrEmpty(path) || string.IsNullOrWhiteSpace(recipeDirectory)) return path;

            string baseDir = recipeDirectory.Trim().Trim('\"').Replace('/', '\\').TrimEnd('\\');
            if (baseDir.Length == 0) return path;

            string normalized = path.Replace('/', '\\');
            // 須以根目錄 + "\" 開頭，避免 c:\uPOL\Auto2\... 被誤判為 c:\uPOL\Auto 底下
            string prefix = baseDir + "\\";
            if (!normalized.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return path;

            string relative = normalized.Substring(prefix.Length).TrimStart('\\');
            return relative.Length == 0 ? path : relative;
        }

        /// <summary>磁碟機絕對路徑 (C:\...) 或 UNC 路徑 (\\server\...)。</summary>
        private static bool IsAbsolutePath(string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            if (path.StartsWith("\\\\", StringComparison.Ordinal) || path.StartsWith("//", StringComparison.Ordinal)) return true;
            return path.Length >= 2 && path[1] == ':' && char.IsLetter(path[0]);
        }

        /// <summary>
        /// 路徑以指定副檔名結尾 (不分大小寫) 時去除；只處理該副檔名，不影響資料夾或檔名中的其他 "."。
        /// 去除後檔名為空 (例如路徑僅為 ".prg" 或 "c:\dir\.prg") 時保留原值，避免送出無檔名的路徑。
        /// </summary>
        internal static string StripExtension(string path, string extension)
        {
            if (string.IsNullOrEmpty(path) || !path.EndsWith(extension, StringComparison.OrdinalIgnoreCase)) return path;

            string stripped = path.Substring(0, path.Length - extension.Length);
            if (stripped.Length == 0 || stripped.EndsWith("\\") || stripped.EndsWith("/")) return path;
            return stripped;
        }

        public async Task<bool> StartScheduleAsync(CancellationToken cancellationToken = default)
        {
            if (!IsConnected || _handshakeService == null) return false;
            try
            {
                LogMessage?.Invoke("[OPC] 發送連續運轉要求 (StartScheduleRequest)...");
                var result = await _handshakeService.StartAutoScheduleAsync(cancellationToken).ConfigureAwait(false);
                return result.Succeeded;
            }
            catch (Exception ex)
            {
                LogMessage?.Invoke($"[OPC] 啟動運轉例外: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> StopScheduleAsync(CancellationToken cancellationToken = default)
        {
            // 透過切換模式至 Idle 或寫入 Ack 清除
            return await TaskCompat.FromResult(true);
        }

        public async Task<bool> ChangeOperatingModeAsync(short mode, CancellationToken cancellationToken = default)
        {
            if (!IsConnected || _diagnosticService == null) return false;
            try
            {
                await _diagnosticService.WriteAsync(LaserOpcNode.RequestedOpcMode, mode, cancellationToken).ConfigureAwait(false);
                var ack = await _diagnosticService.WriteAsync(LaserOpcNode.ChangeOpcModeRequest, true, cancellationToken).ConfigureAwait(false);
                if (ack.Succeeded)
                {
                    await TaskCompat.Delay(100, cancellationToken).ConfigureAwait(false);
                    var modeRes = await _client.ReadAsync(LaserOpcNodeCatalog.Get(LaserOpcNode.MachineOpcMode), cancellationToken).ConfigureAwait(false);
                    if (modeRes.Succeeded && modeRes.Value != null)
                    {
                        short modeVal = Convert.ToInt16(modeRes.Value);
                        if (Enum.IsDefined(typeof(MitsubishiOpcMode), (int)modeVal))
                        {
                            var newMode = (MitsubishiOpcMode)modeVal;
                            if (newMode != CurrentOpcMode)
                            {
                                CurrentOpcMode = newMode;
                                OpcModeChanged?.Invoke(newMode);
                            }
                        }
                    }
                    // 復歸 ChangeOpcModeRequest
                    await _diagnosticService.WriteAsync(LaserOpcNode.ChangeOpcModeRequest, false, cancellationToken).ConfigureAwait(false);
                }
                return ack.Succeeded;
            }
            catch (Exception ex)
            {
                LogMessage?.Invoke($"[OPC] 切換模式例外: {ex.Message}");
                return false;
            }
        }

        private async Task PollingLoopAsync(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    await PollMachineStateAsync(token).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    LogMessage?.Invoke($"[OPC 輪詢警告] {ex.Message}");
                }

                try
                {
                    await TaskCompat.Delay(_settings.PollingIntervalMs, token).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }

        private async Task PollMachineStateAsync(CancellationToken token)
        {
            if (_client == null || !IsConnected) return;

            // 0. 讀取機台 OPC 模式
            var modeRes = await _client.ReadAsync(LaserOpcNodeCatalog.Get(LaserOpcNode.MachineOpcMode), token).ConfigureAwait(false);
            if (modeRes.Succeeded && modeRes.Value != null)
            {
                short modeVal = Convert.ToInt16(modeRes.Value);
                if (Enum.IsDefined(typeof(MitsubishiOpcMode), (int)modeVal))
                {
                    var newMode = (MitsubishiOpcMode)modeVal;
                    if (newMode != CurrentOpcMode)
                    {
                        CurrentOpcMode = newMode;
                        OpcModeChanged?.Invoke(newMode);
                    }
                }
            }

            // 1. 讀取狀態碼
            var statusRes = await _client.ReadAsync(LaserOpcNodeCatalog.Get(LaserOpcNode.MachineStatusCode), token).ConfigureAwait(false);
            if (statusRes.Succeeded && statusRes.Value != null)
            {
                int codeVal = Convert.ToInt32(statusRes.Value);
                CurrentStatusCode = (MitsubishiMachineStatusCode)codeVal;
            }

            // 2. 讀取三色燈
            var greenRes = await _client.ReadAsync(LaserOpcNodeCatalog.Get(LaserOpcNode.WarningLampGreen), token).ConfigureAwait(false);
            var yellowRes = await _client.ReadAsync(LaserOpcNodeCatalog.Get(LaserOpcNode.WarningLampYellow), token).ConfigureAwait(false);
            var redRes = await _client.ReadAsync(LaserOpcNodeCatalog.Get(LaserOpcNode.WarningLampRed), token).ConfigureAwait(false);

            bool isGreen = greenRes.Succeeded && Convert.ToBoolean(greenRes.Value);
            bool isYellow = yellowRes.Succeeded && Convert.ToBoolean(yellowRes.Value);
            bool isRed = redRes.Succeeded && Convert.ToBoolean(redRes.Value);

            // 映射至 13 種狀態燈號
            MachineStatusLight newLight = DetermineStatusLight(CurrentStatusCode, isGreen, isYellow, isRed);
            if (newLight != CurrentStatusLight)
            {
                var oldLight = CurrentStatusLight;
                CurrentStatusLight = newLight;
                StatusLightChanged?.Invoke(oldLight, newLight);
            }

            // 3. 讀取加工片數
            var procRes = await _client.ReadAsync(LaserOpcNodeCatalog.Get(LaserOpcNode.ProcessedCount), token).ConfigureAwait(false);
            if (procRes.Succeeded && procRes.Value != null)
            {
                int newProc = Convert.ToInt32(procRes.Value);
                if (newProc != ProcessedCount)
                {
                    int oldProc = ProcessedCount;
                    ProcessedCount = newProc;
                    ProcessedCountChanged?.Invoke(oldProc, newProc);
                }
            }

            var schedRes = await _client.ReadAsync(LaserOpcNodeCatalog.Get(LaserOpcNode.ScheduledCount), token).ConfigureAwait(false);
            if (schedRes.Succeeded && schedRes.Value != null)
            {
                ScheduledCount = Convert.ToInt32(schedRes.Value);
            }

            var lotRes = await _client.ReadAsync(LaserOpcNodeCatalog.Get(LaserOpcNode.ActiveLotId), token).ConfigureAwait(false);
            if (lotRes.Succeeded && lotRes.Value != null)
            {
                ActiveLotId = lotRes.Value.ToString();
            }

            var prgRes = await _client.ReadAsync(LaserOpcNodeCatalog.Get(LaserOpcNode.ActiveProgramFile), token).ConfigureAwait(false);
            if (prgRes.Succeeded && prgRes.Value != null)
            {
                ActiveProgramFile = prgRes.Value.ToString();
            }

            // 3.5. 檢查機台端 GetRecipe.Req (上升緣 0->1 觸發配方交握)
            var reqRes = await _client.ReadAsync(LaserOpcNodeCatalog.Get(LaserOpcNode.GetRecipeRequest), token).ConfigureAwait(false);
            if (reqRes.Succeeded && reqRes.Value != null)
            {
                bool currentReq = Convert.ToBoolean(reqRes.Value);
                if (currentReq && !_lastGetRecipeReq)
                {
                    string reqLot = string.Empty;
                    var lotReqRes = await _client.ReadAsync(LaserOpcNodeCatalog.Get(LaserOpcNode.RemoteLotId), token).ConfigureAwait(false);
                    if (lotReqRes.Succeeded && lotReqRes.Value != null)
                    {
                        reqLot = lotReqRes.Value.ToString();
                        _lastGetRecipeLotId = reqLot;
                    }
                    if (_settings.ReadOnlyMode)
                    {
                        LogMessage?.Invoke($"[OPC 唯讀模式] 偵測到機台請求配方 (LotID: '{reqLot}')，不進行進站與交握。");
                    }
                    else
                    {
                        LogMessage?.Invoke($"[OPC 機台請求配方] 偵測到機台發出 GetRecipe.Req = true (LotID: '{reqLot}')，觸發配方交握程序。");
                        RecipeRequestedByMachine?.Invoke(reqLot);
                    }
                }
                _lastGetRecipeReq = currentReq;
            }

            // 4. 檢查警報 Slot 000 ~ 009
            await CheckAlarmsAsync(token).ConfigureAwait(false);
        }

        private MachineStatusLight DetermineStatusLight(MitsubishiMachineStatusCode status, bool isGreen, bool isYellow, bool isRed)
        {
            if (isRed || status == MitsubishiMachineStatusCode.Stop)
            {
                return MachineStatusLight.Alarm;
            }
            if (status == MitsubishiMachineStatusCode.Running)
            {
                return MachineStatusLight.AutoRunning;
            }
            if (status == MitsubishiMachineStatusCode.Maintain)
            {
                return MachineStatusLight.Tuning;
            }
            if (status == MitsubishiMachineStatusCode.Ready)
            {
                return MachineStatusLight.Standby;
            }
            if (status == MitsubishiMachineStatusCode.MachineDown)
            {
                return MachineStatusLight.SafetyStop;
            }
            return MachineStatusLight.Standby;
        }

        private async Task CheckAlarmsAsync(CancellationToken token)
        {
            var currentPollAlarms = new HashSet<string>();

            for (int i = 0; i < 10; i++)
            {
                var noDesc = new NodeDescriptor(
                    LaserOpcNode.MachineType,
                    LaserOpcNodeCatalog.FormatGroupTag(LaserOpcNodeGroup.Alarm, i, "No"),
                    OpcValueType.Int32,
                    NodeDirection.MachineToHost,
                    $"Alarm {i:000} No");

                var readNo = await _client.ReadAsync(noDesc, token).ConfigureAwait(false);
                if (readNo.Succeeded && readNo.Value != null)
                {
                    long no = Convert.ToInt64(readNo.Value);
                    if (no > 0)
                    {
                        string codeStr = no.ToString("D4");
                        currentPollAlarms.Add(codeStr);

                        if (!_activeAlarms.ContainsKey(codeStr))
                        {
                            // 讀取警報訊息
                            var msgDesc = new NodeDescriptor(
                                LaserOpcNode.MachineType,
                                LaserOpcNodeCatalog.FormatGroupTag(LaserOpcNodeGroup.Alarm, i, "Message"),
                                OpcValueType.String,
                                NodeDirection.MachineToHost,
                                $"Alarm {i:000} Message");
                            var readMsg = await _client.ReadAsync(msgDesc, token).ConfigureAwait(false);
                            string msgStr = readMsg.Value?.ToString() ?? "機台異常";

                            _activeAlarms[codeStr] = msgStr;
                            AlarmTriggered?.Invoke(codeStr, msgStr, true);
                        }
                    }
                }
            }

            // 檢查復歸 (原本在 _activeAlarms 但不在 currentPollAlarms)
            var resolved = _activeAlarms.Keys.Where(a => !currentPollAlarms.Contains(a)).ToList();
            foreach (var code in resolved)
            {
                string originalMsg = _activeAlarms.TryGetValue(code, out var m) ? m : string.Empty;
                _activeAlarms.Remove(code);
                AlarmTriggered?.Invoke(code, originalMsg, false);
            }
        }

        public void Dispose()
        {
            DisconnectAsync().GetAwaiter().GetResult();
            _pollCts?.Dispose();
        }
    }
}
