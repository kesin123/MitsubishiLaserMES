using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using MitsubishiLaserMES.Core.Common;
using MitsubishiLaserMES.Core.Models.Config;
using MitsubishiLaserMES.Core.Models.Eap;
using MitsubishiLaserMES.Core.Services.Coordination;
using Protocol.Core.Messages;
using Protocol.Core.Enums;
using MitsubishiLaserOpc.Models;
using MitsubishiLaserOpc.Nodes;
using MitsubishiLaserOpc.Enums;
using MitsubishiLaserMES.WinForms;

namespace MitsubishiLaserMES.WinForms.Forms
{
    public partial class MainForm : Form
    {
        private readonly IMesCoordinator _coordinator;
        private readonly AppConfig _config;
        private bool _isEnglish = false;
        private bool _isEngineerMode = false;

        // 條件檔名欄位最近一次依 EAP 配方自動填入的顯示值；欄位內容等於此值時視為「未手動指定」
        private volatile string _autoConditionText = string.Empty;
        private readonly ToolTip _conditionToolTip = new ToolTip();

        /// <summary>
        /// 提供 Visual Studio 設計工具 (WinForms Designer) 視覺化檢視與拖拉排版使用的無參數建構函式
        /// </summary>
        public MainForm()
        {
            InitializeComponent();
            if (DesignMode || System.ComponentModel.LicenseManager.UsageMode == System.ComponentModel.LicenseUsageMode.Designtime)
            {
                return;
            }
        }

        /// <summary>
        /// 執行時期由依賴注入與進入點呼叫之主要建構函式
        /// </summary>
        public MainForm(IMesCoordinator coordinator, AppConfig config) : this()
        {
            _coordinator = coordinator ?? throw new ArgumentNullException(nameof(coordinator));
            _config = config ?? new AppConfig();

            InitEngineerRoleFeature(); // 初始化工程師權限切換功能
            BindCoordinatorEvents();
            BindFormEvents();
            InitSampleData();
            RestoreTrackedInOrders();
            UpdateEapLed();
            InitLiveValues();          // OPC 即時讀值
            SetEngineerMode(false);    // 程式啟動預設為 OP 介面 (隱藏紅框區域)
        }

        private void BindCoordinatorEvents()
        {
            // 人員登入狀態
            _coordinator.OperatorLoggedIn += (id, name) => SafeInvoke(() =>
            {
                txtCurrentOpId.Text = id;
                txtCurrentOpName.Text = name;
                txtBarcode.Clear();
                SetResult("PASS", "200", $"人員工號 {id} 登入驗證成功。");
            });

            _coordinator.OperatorLoggedOut += () => SafeInvoke(() =>
            {
                txtCurrentOpId.Clear();
                txtCurrentOpName.Clear();
                SetResult("INFO", "0", "人員已更換/登出。");
            });

            // 工單進站成功
            _coordinator.TrackInCompleted += order => SafeInvoke(() =>
            {
                txtWorkOrder.Text = order.WorkOrder;
                txtBatchNo.Text = order.WorkOrder;
                txtPartNo.Text = order.PartNo;
                txtProcessNo.Text = order.ProcessNo;
                txtProcessName.Text = order.ProcessName;
                txtTotalQty.Text = order.TotalQty.ToString();
                txtRecipeId.Text = order.RecipeId;
                txtIsTrackedIn.Text = "已進站";
                txtIsTrackedIn.ForeColor = Color.DarkGreen;

                // 更新已進站清單與按鈕狀態
                dgvTrackedIn.Rows.Add(order.WorkOrder, order.CassetteId);
                btnTrackIn.Enabled = false;
                btnTrackOut.Enabled = true;
                SetResult("PASS", "200", $"工單 {order.WorkOrder} 進站成功，配方: {order.RecipeId}");
                RefreshMeasurementWorkOrder();
            });

            // EAP 配方決定條件檔：欄位跟著本次配方更新 (只顯示檔名，提示顯示完整路徑)
            _coordinator.ConditionFileResolved += path => SafeInvoke(() => ShowAutoConditionFile(path));

            // 已進站工單收到 PP_SELECT：料號由 RecipeID 帶入 (只更新畫面目前顯示的工單)
            _coordinator.PartNoResolved += (wo, partNo) => SafeInvoke(() =>
            {
                if (string.Equals(txtWorkOrder.Text.Trim(), wo, StringComparison.OrdinalIgnoreCase))
                {
                    txtPartNo.Text = partNo;
                }
            });

            // 機台配方狀態：主畫面進站後提示 OP 至機台輸入 LotID，換好 (讀回程式相符) 轉綠
            _coordinator.MachineRecipeStatusChanged += (wo, state, message) => SafeInvoke(() => ShowMachineRecipeStatus(wo, state, message));
            grpOrderActions.Resize += (s, e) => FitMachineRecipeStatusLabel();

            // 工單出站成功
            _coordinator.TrackOutCompleted += wo => SafeInvoke(() =>
            {
                ClearAutoConditionFileIfUnchanged();
                RestoreTrackedInOrders();
                SetResult("PASS", "200", $"工單 {wo} 出站過帳成功。");
            });

            // 工單手動移除成功 (防呆解卡死)
            _coordinator.TrackInRemoved += wo => SafeInvoke(() =>
            {
                ClearAutoConditionFileIfUnchanged();
                RestoreTrackedInOrders();
                SetResult("INFO", "0", $"已自本機清單手動強制移除工單 {wo}。");
            });

            // EAP 終端訊息
            _coordinator.TerminalMessageNotified += msg => SafeInvoke(() =>
            {
                using var form = new TerminalMessageForm(msg);
                form.ShowDialog(this);
            });

            // 系統日誌
            _coordinator.SystemLogMessage += msg => SafeInvoke(() =>
            {
                AppendLog(msg);
            });

            // EAP 連線狀態
            _coordinator.EapService.ConnectionStateChanged += connected => SafeInvoke(() =>
            {
                UpdateEapLed();
            });

            _coordinator.EapService.AliveStatusChanged += isGreen => SafeInvoke(() =>
            {
                UpdateEapLed();
            });

            // MQTT 封包日誌
            _coordinator.EapService.MessageSentLog += (topic, payload) => SafeInvoke(() =>
            {
                AddMqttLog("發送 (EQ ➔ EAP)", topic, payload);
            });

            _coordinator.EapService.MessageReceivedLog += (topic, payload) => SafeInvoke(() =>
            {
                AddMqttLog("接收 (EAP ➔ EQ)", topic, payload);
            });

            // OPC 機台監聽
            _coordinator.OpcService.ConnectionStateChanged += conn => SafeInvoke(() =>
            {
                RefreshLiveValues();
            });

            _coordinator.OpcService.OpcModeChanged += mode => SafeInvoke(() =>
            {
                UpdateModeButtons(mode);
            });

            _coordinator.OpcService.ProcessedCountChanged += (oldP, newP) => SafeInvoke(() =>
            {
                txtCompletedQty.Text = newP.ToString();
            });

            _coordinator.OpcService.AlarmTriggered += (code, msg, isStart) => SafeInvoke(() =>
            {
                if (isStart)
                {
                    dgvAlarms.Rows.Add(code, msg, "A", DateTime.Now.ToString("HH:mm:ss"));
                }
                else
                {
                    for (int i = dgvAlarms.Rows.Count - 1; i >= 0; i--)
                    {
                        if (dgvAlarms.Rows[i].Cells[0].Value?.ToString() == code)
                        {
                            dgvAlarms.Rows.RemoveAt(i);
                        }
                    }
                }
            });
        }

        private void BindFormEvents()
        {
            // 綁定人工輸入的加工條件檔名提供者
            // 欄位仍為 EAP 自動填入值時回傳空白，讓 Core 依本次配方規則重新組條件檔
            _coordinator.ManualConditionFileProvider = () =>
            {
                string text = txtConditionFile.Text.Trim();
                return string.Equals(text, _autoConditionText, StringComparison.Ordinal) ? string.Empty : text;
            };
            // 綁定手動輸入的加工程式完整路徑提供者 (若非空值，PP_SELECT 時優先取代 MES Recipe)
            _coordinator.ManualProgramPathProvider = () => txtManualProgramPath.Text.Trim();
            // 綁定 IT 測試配方提供者 (若勾選啟用，機台請求配方時最高優先使用)
            _coordinator.TestRecipeProvider = () =>
            {
                bool enabled = chkEnableTestRecipe.Checked;
                string prg = txtTestPrg.Text.Trim();
                string cnd = txtTestCnd.Text.Trim();
                short sheets = (short)nudTestSheet.Value;
                return (enabled, prg, cnd, sheets);
            };

            // 機台請求配方時更新 IT 測試狀態顯示
            _coordinator.OpcService.RecipeRequestedByMachine += lotId => SafeInvoke(() =>
            {
                lblTestHandshakeStatus.Text = _isEnglish ? $"Status: Machine Requested (Lot: {lotId})" : $"交握狀態: 機台請求中 (批號: {lotId})";
                lblTestHandshakeStatus.ForeColor = Color.DarkBlue;
            });

            // 瀏覽加工程式檔案
            btnBrowseProgramPath.Click += (s, e) =>
            {
                using var ofd = new OpenFileDialog
                {
                    Title = "請選擇手動加工程式檔案",
                    Filter = "NC 程式或所有檔案 (*.nc;*.prg;*.txt;*.*)|*.nc;*.prg;*.txt;*.*|所有檔案 (*.*)|*.*",
                    CheckFileExists = true
                };
                if (!string.IsNullOrWhiteSpace(txtManualProgramPath.Text) && System.IO.File.Exists(txtManualProgramPath.Text))
                {
                    ofd.InitialDirectory = System.IO.Path.GetDirectoryName(txtManualProgramPath.Text);
                    ofd.FileName = System.IO.Path.GetFileName(txtManualProgramPath.Text);
                }
                else if (!string.IsNullOrWhiteSpace(_config.Opc?.RecipeDirectory) && System.IO.Directory.Exists(_config.Opc.RecipeDirectory))
                {
                    ofd.InitialDirectory = _config.Opc.RecipeDirectory;
                }

                if (ofd.ShowDialog(this) == DialogResult.OK)
                {
                    txtManualProgramPath.Text = ofd.FileName;
                }
            };

            // 清除手動加工程式路徑
            btnClearProgramPath.Click += (s, e) =>
            {
                txtManualProgramPath.Clear();
            };

            this.Load += async (s, e) =>
            {
                // 自動初始化連線
                await _coordinator.InitializeAsync();
            };

            // 掃碼槍 Enter 鍵自動認證
            txtBarcode.KeyDown += async (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    await DoUserAuthAsync();
                }
            };

            btnUserAuth.Click += async (s, e) => await DoUserAuthAsync();
            btnClearAuth.Click += (s, e) =>
            {
                txtBarcode.Clear();
                txtLoginUserId.Clear();
                txtLoginPassword.Clear();
                txtBarcode.Focus();
            };

            // 右上功能
            btnSettings.Click += (s, e) =>
            {
                using var form = new SettingsForm(_config);
                if (form.ShowDialog(this) == DialogResult.OK)
                {
                    // 量測設定可能變更 (是否必須量完才出站)，刷新量測區提示
                    RefreshMeasurementWorkOrder();
                    MessageBox.Show(this, "設定已更新！若更動連線位址，請點擊「MES 離線」再重新點擊「MES 連線」。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            };

            btnConnectMes.Click += async (s, e) =>
            {
                await MaskWaitForm.RunWithWaitAsync(this, "正在重新建立 MES 與 OPC 連線...", async () =>
                {
                    return await _coordinator.InitializeAsync();
                });
            };

            btnDisconnectMes.Click += async (s, e) =>
            {
                await _coordinator.EapService.DisconnectAsync();
                await _coordinator.OpcService.DisconnectAsync();
                SetResult("OFFLINE", "0", "已切換為離線模式。");
            };

            btnToggleLang.Click += (s, e) => ToggleLanguage();

            // 工單作業按鈕初值
            btnTrackIn.Enabled = true;
            btnTrackOut.Enabled = false;

            btnTrackIn.Click += async (s, e) => await DoTrackInAsync();
            btnTrackOut.Click += async (s, e) => await DoTrackOutAsync();
            btnChangeUser.Click += (s, e) =>
            {
                _coordinator.LogoutOperator();
                txtBarcode.Focus();
            };
            btnClearOrder.Click += (s, e) =>
            {
                ClearOrderInputs();
                _coordinator.ClearStagedRecipe();
            };

            // 量測區：設定停用時隱藏；跟隨目前進站工單 (測試模式下無工單也可輸入)
            measurementPanel.Visible = _config.Measurement?.Enabled ?? false;
            measurementPanel.Initialize(_coordinator, _config, () => IsMeasurementTestMode);
            txtWorkOrder.TextChanged += (s, e) =>
            {
                if (_coordinator.IsTrackedIn) return;

                // 刷新工單 (未進站)：清掉上一張工單的料號、數量等欄位，料號待 PP_SELECT 帶入
                ClearPreviousOrderFields();

                // 只有測試模式且未進站時，量測區才跟著畫面工單號碼
                if (IsMeasurementTestMode) RefreshMeasurementWorkOrder();
            };
            btnRemoveTrackedIn.Click += (s, e) => DoRemoveSelectedTrackedInOrder();
            tsmiRemoveTrackedIn.Click += (s, e) => DoRemoveSelectedTrackedInOrder();
            dgvTrackedIn.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Delete)
                {
                    e.SuppressKeyPress = true;
                    DoRemoveSelectedTrackedInOrder();
                }
            };


            // 設備功能按鈕
            btnModeLocal.Click += async (s, e) =>
            {
                bool ok = await _coordinator.SwitchOpcModeAsync((short)MitsubishiOpcMode.OnlineLocal);
                SetResult(ok ? "PASS" : "FAIL", "0", ok ? "已請求切換為 Local 模式" : "模式切換失敗 (機台非 Idle 或通訊異常)");
            };
            btnModeSemiAuto.Click += async (s, e) =>
            {
                bool ok = await _coordinator.SwitchOpcModeAsync((short)MitsubishiOpcMode.OnlineSemiAuto);
                SetResult(ok ? "PASS" : "FAIL", "0", ok ? "已請求切換為 Semi-Auto 模式" : "模式切換失敗 (機台非 Idle 或通訊異常)");
            };
            btnModeAuto.Click += async (s, e) =>
            {
                bool ok = await _coordinator.SwitchOpcModeAsync((short)MitsubishiOpcMode.OnlineAuto);
                SetResult(ok ? "PASS" : "FAIL", "0", ok ? "已請求切換為 Auto 模式" : "模式切換失敗 (機台非 Idle 或通訊異常)");
            };
            btnStartSchedule.Click += async (s, e) =>
            {
                bool ok = await _coordinator.OpcService.StartScheduleAsync();
                SetResult(ok ? "PASS" : "FAIL", "0", ok ? "連續運轉啟動成功" : "連續運轉啟動失敗");
            };

            btnOpenSimulator.Click += (s, e) =>
            {
                var simForm = new MitsubishiLaser.Simulator.Forms.SimulatorMainForm(MitsubishiLaserMES.Core.Simulator.LaserMachineSimulatorEngine.SharedInstance);
                simForm.Show(this);
            };

            // IT 測試按鈕
            btnTestAlive.Click += async (s, e) =>
            {
                var ping = new AliveCheckReqPayload { Machine = _config.Mqtt.EqID };
                var reply = await _coordinator.EapService.SendRequestAsync<AliveCheckReqPayload, AliveCheckReplyPayload>(ping);
                SetResult(reply.RtnResult, "0", $"存活測試結果: {reply.RtnResult} ({reply.RtnMsg})");
            };

            btnTestProcessData.Click += async (s, e) =>
            {
                if (!EnsureEapConnected()) return;

                var report = new ProcessDataReportPayload
                {
                    Machine = _config.Mqtt.EqID,
                    UserID = _coordinator.CurrentOperatorId,
                    WorkOrder = txtWorkOrder.Text,
                    RecipeID = txtRecipeId.Text,
                    Result = "PASS",
                    ProcessTime = "125.0",
                    ProcessData = new List<ProcessDataItem>
                    {
                        new ProcessDataItem { Parameter = "PeakPower", Value = "5500" },
                        new ProcessDataItem { Parameter = "PulseFreq", Value = "100" }
                    }
                };
                bool ok = await _coordinator.EapService.PublishReportAsync(report);
                SetResult(ok ? "PASS" : "FAIL", "0", "模擬製程資料已發布");
            };

            btnTestAlarmStart.Click += async (s, e) =>
            {
                if (!EnsureEapConnected()) return;

                var alarm = new AlarmReportPayload
                {
                    Machine = _config.Mqtt.EqID,
                    AlarmStatus = "Start",
                    AlarmCode = "ERR001",
                    AlarmMsg = "雷射發振器異常",
                    AlarmType = "A"
                };
                await _coordinator.EapService.PublishReportAsync(alarm);
                SetResult("PASS", "0", "已模擬發送警報開始");
            };

            btnTestAlarmEnd.Click += async (s, e) =>
            {
                if (!EnsureEapConnected()) return;

                var alarm = new AlarmReportPayload
                {
                    Machine = _config.Mqtt.EqID,
                    AlarmStatus = "End",
                    AlarmCode = "ERR001",
                    AlarmMsg = "雷射發振器異常",
                    AlarmType = "A"
                };
                await _coordinator.EapService.PublishReportAsync(alarm);
                SetResult("PASS", "0", "已模擬發送警報解除");
            };

            btnClearLogs.Click += (s, e) => dgvMqttLogs.Rows.Clear();

            // IT 配方交握測試
            btnBrowseTestPrg.Click += (s, e) =>
            {
                using var ofd = new OpenFileDialog
                {
                    Title = "請選擇 IT 測試加工程式檔案",
                    Filter = "NC 程式或所有檔案 (*.nc;*.prg;*.txt;*.*)|*.nc;*.prg;*.txt;*.*|所有檔案 (*.*)|*.*",
                    CheckFileExists = true
                };
                if (!string.IsNullOrWhiteSpace(txtTestPrg.Text) && System.IO.File.Exists(txtTestPrg.Text))
                {
                    ofd.InitialDirectory = System.IO.Path.GetDirectoryName(txtTestPrg.Text);
                    ofd.FileName = System.IO.Path.GetFileName(txtTestPrg.Text);
                }
                else if (!string.IsNullOrWhiteSpace(_config.Opc?.RecipeDirectory) && System.IO.Directory.Exists(_config.Opc.RecipeDirectory))
                {
                    ofd.InitialDirectory = _config.Opc.RecipeDirectory;
                }

                if (ofd.ShowDialog(this) == DialogResult.OK)
                {
                    txtTestPrg.Text = System.IO.Path.GetFileName(ofd.FileName);
                }
            };

            btnClearTestRecipe.Click += (s, e) =>
            {
                txtTestPrg.Text = "5PCS_MHUN12AD01SG1-A-A0";
                txtTestCnd.Text = "*****";
                nudTestSheet.Value = 5;
                chkEnableTestRecipe.Checked = false;
                lblTestHandshakeStatus.Text = _isEnglish ? "Status: Standby (Waiting Req)" : "交握狀態: 待命中 (等待 Req)";
                lblTestHandshakeStatus.ForeColor = Color.DarkSlateBlue;
            };

            btnTriggerHandshakeNow.Click += async (s, e) =>
            {
                if (!_coordinator.OpcService.IsConnected)
                {
                    MessageBox.Show(this, "OPC 尚未連線，無法執行配方交握！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                string prg = txtTestPrg.Text.Trim();
                if (string.IsNullOrWhiteSpace(prg))
                {
                    MessageBox.Show(this, "請輸入測試加工程式檔名或路徑！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                string cnd = txtTestCnd.Text.Trim();
                short sheets = (short)nudTestSheet.Value;

                lblTestHandshakeStatus.Text = _isEnglish ? "Status: Handshaking..." : "交握狀態: 交握執行中...";
                lblTestHandshakeStatus.ForeColor = Color.DarkGoldenrod;

                bool ok = await _coordinator.TriggerManualRecipeHandshakeAsync(prg, cnd, sheets);
                if (ok)
                {
                    lblTestHandshakeStatus.Text = _isEnglish ? "Status: Handshake OK (Ack=0 reset)" : "交握狀態: 交握成功 (已復歸 Ack=0)";
                    lblTestHandshakeStatus.ForeColor = Color.DarkGreen;
                    SetResult("PASS", "200", $"測試配方手動交握成功: {prg}");
                }
                else
                {
                    lblTestHandshakeStatus.Text = _isEnglish ? "Status: Handshake Failed/Timeout" : "交握狀態: 交握失敗或逾時";
                    lblTestHandshakeStatus.ForeColor = Color.DarkRed;
                    SetResult("FAIL", "500", $"測試配方手動交握失敗或逾時: {prg}");
                }
            };
        }

        private async Task DoUserAuthAsync()
        {
            if (!EnsureEapConnected()) return;

            string barcode = txtBarcode.Text.Trim();
            if (string.IsNullOrWhiteSpace(barcode))
            {
                barcode = txtLoginUserId.Text.Trim();
            }

            if (string.IsNullOrWhiteSpace(barcode))
            {
                MessageBox.Show(this, "請刷入工號二維條碼或手動輸入工號！", "驗證提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtBarcode.Focus();
                return;
            }

            var reply = await MaskWaitForm.RunWithWaitAsync(this, "正在向 EAP 驗證人員權限...", async () =>
            {
                return await _coordinator.LoginWithBarcodeAsync(barcode);
            });

            if (!reply.IsPass)
            {
                MessageBox.Show(this, $"人員驗證失敗：{reply.RtnMsg}", "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
                SetResult("FAIL", "401", reply.RtnMsg);
            }
        }

        private async Task DoTrackInAsync()
        {
            if (!EnsureEapConnected()) return;

            if (!_coordinator.IsOperatorLoggedIn)
            {
                MessageBox.Show(this, "請先執行作業員認證登入，再進行工單進站！", "權限提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtBarcode.Focus();
                return;
            }

            string wo = txtWorkOrder.Text.Trim();
            if (string.IsNullOrWhiteSpace(wo))
            {
                MessageBox.Show(this, "請輸入工單號碼！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtWorkOrder.Focus();
                return;
            }

            var req = new TrackInReqMessage
            {
                CMD = CommandType.TrackInReq,
                WorkOrder = new List<string> { wo },
                CassetteID = new List<string>(),
                MaterialID = txtPartNo.Text.Trim(),
                UserID = _coordinator.CurrentOperatorId,
                ToolingID = string.Empty,
                PanelID = string.Empty,
                Qty = string.IsNullOrWhiteSpace(txtTotalQty.Text) ? "10" : txtTotalQty.Text.Trim()
            };

            var reply = await MaskWaitForm.RunWithWaitAsync(this, "系統處理中... 正在向 EAP 申請工單進站與配方交握確認", async () =>
            {
                return await _coordinator.TrackInAsync(req);
            });

            if (reply.RtnResult != RtnResult.PASS)
            {
                MessageBox.Show(this, $"工單進站失敗：{reply.RtnMsg}", "EAP 進站核可失敗", MessageBoxButtons.OK, MessageBoxIcon.Error);
                SetResult("FAIL", "500", reply.RtnMsg);
            }
        }

        private async Task DoTrackOutAsync()
        {
            if (!EnsureEapConnected()) return;

            if (!_coordinator.IsTrackedIn && string.IsNullOrWhiteSpace(txtWorkOrder.Text))
            {
                MessageBox.Show(this, "當前無進行中或進站中之工單！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string wo = txtWorkOrder.Text.Trim();
            int qty = 10;
            int.TryParse(txtTotalQty.Text, out qty);

            // 量測：片數未完成不可出站 (測試模式或設定 RequireCompleteBeforeTrackOut=false 時不擋)；有 NG 先列明細確認。
            // 實際上傳由 Coordinator 在送出 TrackOutReq 前自動完成。
            if (_config.Measurement?.Enabled ?? false)
            {
                var progress = _coordinator.GetMeasurementProgress(wo);
                if (!progress.IsComplete && IsMeasurementRequiredBeforeTrackOut)
                {
                    MessageBox.Show(this,
                        $"工單 {wo} 量測未完成 ({progress.CompletedSheets}/{progress.RequiredSheets} 片)，請先在量測區輸入第 {progress.NextSheet} 片後再出站。",
                        "量測未完成", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                var ngRecords = _coordinator.GetMeasurementRecords(wo).Where(r => !r.IsOk).ToList();
                if (ngRecords.Count > 0 &&
                    MessageBox.Show(this,
                        $"以下量測超出上下限 (NG)：\n\n{measurementPanel.BuildNgDetail(ngRecords)}\n\n確定仍要出站嗎？量測結果將標示為 NG。",
                        "量測 NG 確認", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                {
                    return;
                }
            }

            var req = new TrackOutReqPayload
            {
                WorkOrder = new List<string> { wo },
                CassetteID = !string.IsNullOrWhiteSpace(_coordinator.CurrentOrder?.CassetteId)
                    ? new List<string> { _coordinator.CurrentOrder.CassetteId }
                    : new List<string>(),
                MaterialID = txtPartNo.Text.Trim(),
                UserID = _coordinator.CurrentOperatorId,
                Qty = qty.ToString(),
                Result = "PASS"
            };

            var reply = await MaskWaitForm.RunWithWaitAsync(this, "系統處理中... 正在向 EAP 執行工單出站過帳", async () =>
            {
                return await _coordinator.TrackOutAsync(req);
            });

            if (!reply.IsPass)
            {
                MessageBox.Show(this, $"工單出站失敗：{reply.RtnMsg}", "EAP 出站過帳失敗", MessageBoxButtons.OK, MessageBoxIcon.Error);
                SetResult("FAIL", "500", reply.RtnMsg);
            }
        }

        private void ClearOrderInputs()
        {
            txtWorkOrder.Clear();
            ClearPreviousOrderFields();
            txtConditionFile.Clear();
            _autoConditionText = string.Empty;
            _conditionToolTip.SetToolTip(txtConditionFile, string.Empty);
            txtIsTrackedIn.Text = "未進站";
            txtIsTrackedIn.ForeColor = Color.Black;
            if (!_coordinator.IsTrackedIn)
            {
                btnTrackIn.Enabled = true;
                btnTrackOut.Enabled = false;
            }
        }

        /// <summary>
        /// 清除上一張工單帶出的欄位 (工單號碼、條件檔名除外)。
        /// 料號改由 EAP PP_SELECT 帶入，避免把上一張或範例料號送給 EAP。
        /// </summary>
        private void ClearPreviousOrderFields()
        {
            txtBatchNo.Clear();
            txtPartNo.Clear();
            txtProcessNo.Clear();
            txtProcessName.Clear();
            txtTotalQty.Clear();
            txtRunQty.Clear();
            txtCompletedQty.Clear();
            txtRecipeId.Clear();
            txtComponentNo.Clear();
        }

        /// <summary>
        /// 測試模式 (使用虛擬機台，筆電測試模式強制開啟)：量測不卡控進站與片數。
        /// </summary>
        private bool IsMeasurementTestMode => _config?.Opc?.UseVirtualSimulator ?? false;

        /// <summary>出站前是否必須量完片數：測試模式一律不要求；正式模式依 Measurement.RequireCompleteBeforeTrackOut。</summary>
        private bool IsMeasurementRequiredBeforeTrackOut =>
            !IsMeasurementTestMode && (_config?.Measurement?.RequireCompleteBeforeTrackOut ?? true);

        /// <summary>
        /// 量測區綁定工單：已進站以目前進站工單為準；
        /// 測試模式未進站時用畫面工單號碼，空白則用 TEST；其他情況清空 (量測區停用)。
        /// </summary>
        private void RefreshMeasurementWorkOrder()
        {
            string wo = string.Empty;
            if (_coordinator.IsTrackedIn && !string.IsNullOrWhiteSpace(_coordinator.CurrentOrder?.WorkOrder))
            {
                wo = _coordinator.CurrentOrder.WorkOrder;
            }
            else if (IsMeasurementTestMode)
            {
                wo = string.IsNullOrWhiteSpace(txtWorkOrder.Text) ? "TEST" : txtWorkOrder.Text.Trim();
            }
            measurementPanel.LoadWorkOrder(wo);
        }

        /// <summary>
        /// 依 EAP 配方組出的條件檔更新欄位；空字串代表本次沒有規則條件檔，欄位清空。
        /// </summary>
        private void ShowAutoConditionFile(string fullPath)
        {
            string display = ConditionDisplayName(fullPath);
            _autoConditionText = display;
            txtConditionFile.Text = display;
            _conditionToolTip.SetToolTip(txtConditionFile, fullPath ?? string.Empty);
        }

        /// <summary>
        /// 出站或移除工單時，欄位若仍是自動填入值就清空；OP 手動輸入的值保留。
        /// </summary>
        private void ClearAutoConditionFileIfUnchanged()
        {
            if (_autoConditionText.Length > 0 && string.Equals(txtConditionFile.Text.Trim(), _autoConditionText, StringComparison.Ordinal))
            {
                ShowAutoConditionFile(string.Empty);
            }
        }

        /// <summary>
        /// 取完整路徑的檔名並去掉副檔名，例如 c:\uPOL\Auto\ABC123\A\LV1\A LV1.cnd → A LV1。
        /// 不使用 Path API，避免路徑含特殊字元時拋出例外。
        /// </summary>
        private static string ConditionDisplayName(string fullPath)
        {
            if (string.IsNullOrWhiteSpace(fullPath)) return string.Empty;
            string name = fullPath.Trim();
            int slash = name.LastIndexOfAny(new[] { '\\', '/' });
            if (slash >= 0) name = name.Substring(slash + 1);
            int dot = name.LastIndexOf('.');
            if (dot > 0) name = name.Substring(0, dot);
            return name;
        }

        private void InitSampleData()
        {
#if !DEBUG
            // 正式版不預填範例資料：12/07 機台曾把範例料號 MAT-ML-001 當 MaterialID 送給 EAP
            return;
#else
            // 筆電測試版 (Debug) 預設填入範例資料，方便測試
            txtWorkOrder.Text = "WO2026091601";
            txtBatchNo.Text = "B2026091601";
            txtPartNo.Text = "MAT-ML-001";
            txtProcessNo.Text = "PRC-DRILL-01";
            txtProcessName.Text = "CO2 雷射盲孔鑽孔製程";
            txtTotalQty.Text = "20";
            txtRunQty.Text = "20";
            txtCompletedQty.Text = "0";
            txtRecipeId.Text = "RECIPE_MITSUBISHI_01";
            txtConditionFile.Text = "";
            txtIsTrackedIn.Text = "未進站";
#endif
        }

        private void DoRemoveSelectedTrackedInOrder()
        {
            if (dgvTrackedIn.SelectedRows.Count == 0 && dgvTrackedIn.CurrentRow == null)
            {
                MessageBox.Show(this, "請先在「已進站工單清單」中選取要移除的工單！", "操作提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var selectedRow = dgvTrackedIn.SelectedRows.Count > 0 ? dgvTrackedIn.SelectedRows[0] : dgvTrackedIn.CurrentRow;
            string workOrder = selectedRow?.Cells[0].Value?.ToString()?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(workOrder))
            {
                MessageBox.Show(this, "選取的工單號碼無效！", "操作提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var dr = MessageBox.Show(this,
                $"確定要強制自本機移除已進站工單【{workOrder}】嗎？\n\n注意：此操作將自本機清單清除進站狀態以防卡死。\n若機台正在加工中，請務必先確認機台狀況以避免帳料不一致！",
                "強制解除進站確認",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2);

            if (dr == DialogResult.Yes)
            {
                bool ok = _coordinator.RemoveTrackedInOrder(workOrder);
                if (ok)
                {
                    RestoreTrackedInOrders();
                    MessageBox.Show(this, $"已成功移除工單【{workOrder}】之進站狀態！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    MessageBox.Show(this, $"移除工單【{workOrder}】失敗，該工單可能已不在清單中。", "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void RestoreTrackedInOrders()
        {
            dgvTrackedIn.Rows.Clear();
            if (_coordinator.TrackedInOrders != null && _coordinator.TrackedInOrders.Count > 0)
            {
                foreach (var order in _coordinator.TrackedInOrders)
                {
                    dgvTrackedIn.Rows.Add(order.WorkOrder, order.CassetteId);
                }

                var current = _coordinator.CurrentOrder ?? _coordinator.TrackedInOrders[_coordinator.TrackedInOrders.Count - 1];
                if (current != null)
                {
                    txtWorkOrder.Text = current.WorkOrder;
                    txtBatchNo.Text = current.WorkOrder;
                    if (!string.IsNullOrWhiteSpace(current.PartNo)) txtPartNo.Text = current.PartNo;
                    if (!string.IsNullOrWhiteSpace(current.ProcessNo)) txtProcessNo.Text = current.ProcessNo;
                    if (!string.IsNullOrWhiteSpace(current.ProcessName)) txtProcessName.Text = current.ProcessName;
                    if (current.TotalQty > 0) txtTotalQty.Text = current.TotalQty.ToString();
                    if (!string.IsNullOrWhiteSpace(current.RecipeId)) txtRecipeId.Text = current.RecipeId;
                }

                txtIsTrackedIn.Text = "已進站";
                txtIsTrackedIn.ForeColor = Color.DarkGreen;
                btnTrackIn.Enabled = false;
                btnTrackOut.Enabled = true;
            }
            else
            {
                txtIsTrackedIn.Text = "未進站";
                txtIsTrackedIn.ForeColor = Color.Black;
                btnTrackIn.Enabled = true;
                btnTrackOut.Enabled = false;
            }

            RefreshMeasurementWorkOrder();
        }

        private void UpdateEapLed()
        {
            if (!_coordinator.EapService.IsConnected)
            {
                pnlMqttLed.BackColor = Color.LightGray;
            }
            else if (_coordinator.EapService.IsAliveGreen)
            {
                pnlMqttLed.BackColor = Color.LimeGreen;
            }
            else
            {
                pnlMqttLed.BackColor = Color.Gold;
            }
        }

        private bool EnsureEapConnected()
        {
            if (!_coordinator.EapService.IsAliveGreen)
            {
                MessageBox.Show(this, "EAP未連線，無法執行此操作！請確認 EAP 連線狀態（燈號必須為綠燈）。", "連線提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            return true;
        }

        #region OPC 即時讀值

        /// <summary>輪詢項目超過此時間未更新即視為舊值 (毫秒)。</summary>
        private const int LiveValueStaleMs = 5000;

        private const int AlarmSlotCount = 10;

        private static readonly string TagOpcMode = LaserOpcNodeCatalog.Get(LaserOpcNode.MachineOpcMode).SpecTag;
        private static readonly string TagStatusCode = LaserOpcNodeCatalog.Get(LaserOpcNode.MachineStatusCode).SpecTag;
        private static readonly string TagLampGreen = LaserOpcNodeCatalog.Get(LaserOpcNode.WarningLampGreen).SpecTag;
        private static readonly string TagLampYellow = LaserOpcNodeCatalog.Get(LaserOpcNode.WarningLampYellow).SpecTag;
        private static readonly string TagLampRed = LaserOpcNodeCatalog.Get(LaserOpcNode.WarningLampRed).SpecTag;
        private static readonly string TagProcessed = LaserOpcNodeCatalog.Get(LaserOpcNode.ProcessedCount).SpecTag;
        private static readonly string TagScheduled = LaserOpcNodeCatalog.Get(LaserOpcNode.ScheduledCount).SpecTag;
        private static readonly string TagLotId = LaserOpcNodeCatalog.Get(LaserOpcNode.ActiveLotId).SpecTag;
        private static readonly string TagProgram = LaserOpcNodeCatalog.Get(LaserOpcNode.ActiveProgramFile).SpecTag;
        private static readonly string TagRecipeReq = LaserOpcNodeCatalog.Get(LaserOpcNode.GetRecipeRequest).SpecTag;
        private static readonly string TagRemoteLot = LaserOpcNodeCatalog.Get(LaserOpcNode.RemoteLotId).SpecTag;

        /// <summary>每輪輪詢都會讀取的主要項目 (不含警報)。</summary>
        private static readonly string[] MainTags =
        {
            TagOpcMode, TagStatusCode, TagLampGreen, TagLampYellow, TagLampRed,
            TagProcessed, TagScheduled, TagLotId, TagProgram, TagRecipeReq
        };

        private static readonly string[] AlarmNoTags = Enumerable.Range(0, AlarmSlotCount)
            .Select(i => LaserOpcNodeCatalog.FormatGroupTag(LaserOpcNodeGroup.Alarm, i, "No")).ToArray();

        /// <summary>僅在有配方要求或新警報時才讀取的項目，不適用逾時判斷。</summary>
        private static readonly string[] OnDemandTags = new[] { TagRemoteLot }
            .Concat(Enumerable.Range(0, AlarmSlotCount)
                .Select(i => LaserOpcNodeCatalog.FormatGroupTag(LaserOpcNodeGroup.Alarm, i, "Message"))).ToArray();

        private enum LiveState { NotRead, Ok, Failed, Stale }

        private void InitLiveValues()
        {
            foreach (string tag in MainTags.Concat(AlarmNoTags).Concat(OnDemandTags))
            {
                dgvLiveValues.Rows[dgvLiveValues.Rows.Add(tag)].Tag = tag;
            }

            btnExportLiveValues.Click += (s, e) => ExportLiveValues();
            tmrLiveValues.Tick += (s, e) => RefreshLiveValues();
            RefreshLiveValues();
            tmrLiveValues.Start();
        }

        private string L(string zh, string en)
        {
            return _isEnglish ? en : zh;
        }

        private static LiveState GetLiveState(IDictionary<string, OpcLiveValue> values, string tag)
        {
            if (!values.TryGetValue(tag, out var value)) return LiveState.NotRead;
            if (!value.Succeeded) return LiveState.Failed;
            return value.AgeMs > LiveValueStaleMs && !OnDemandTags.Contains(tag) ? LiveState.Stale : LiveState.Ok;
        }

        private static string FormatLiveValue(object value)
        {
            return Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty;
        }

        private static bool TryToInt(object value, out int number)
        {
            return int.TryParse(FormatLiveValue(value), out number);
        }

        private static string StatusName(int code)
        {
            return Enum.IsDefined(typeof(MitsubishiMachineStatusCode), code) ? ((MitsubishiMachineStatusCode)code).ToString() : "?";
        }

        /// <summary>以最近讀值更新即時讀值頁籤與主畫面；只讀記憶體複本，不會向機台發出讀取。</summary>
        private void RefreshLiveValues()
        {
            var values = _coordinator.OpcService.GetLiveValues();
            RefreshLiveGrid(values);
            RefreshOpcStatus(values);
        }

        private void RefreshLiveGrid(IDictionary<string, OpcLiveValue> values)
        {
            int ok = 0, failed = 0, stale = 0;
            foreach (DataGridViewRow row in dgvLiveValues.Rows)
            {
                string tag = (string)row.Tag;
                LiveState state = GetLiveState(values, tag);
                values.TryGetValue(tag, out var value);

                string result;
                Color back;
                switch (state)
                {
                    case LiveState.Ok: ok++; result = L("成功", "OK"); back = Color.White; break;
                    case LiveState.Failed: failed++; result = L("失敗", "Failed"); back = Color.MistyRose; break;
                    case LiveState.Stale: stale++; result = L("未更新", "Stale"); back = Color.Gainsboro; break;
                    default: result = L("尚未讀取", "Not read"); back = Color.White; break;
                }

                bool hasValue = value != null && value.LastSuccessTime.HasValue;
                SetCell(row, colLiveValue, !hasValue ? "—" : (value.Value == null ? L("(無資料)", "(null)") : FormatLiveValue(value.Value)));
                SetCell(row, colLiveMeaning, DescribeLiveValue(tag, hasValue ? value.Value : null));
                SetCell(row, colLiveResult, result);
                SetCell(row, colLiveTime, hasValue ? value.LastSuccessTime.Value.ToString("MM/dd HH:mm:ss") : "—");
                SetCell(row, colLiveError, value == null ? string.Empty : value.Error ?? string.Empty);
                if (row.DefaultCellStyle.BackColor != back)
                {
                    // 選取列維持狀態底色，避免失敗標示被選取顏色蓋住
                    row.DefaultCellStyle.BackColor = back;
                    row.DefaultCellStyle.SelectionBackColor = back;
                    row.DefaultCellStyle.SelectionForeColor = Color.Black;
                }
            }

            SetText(lblLiveSummary, values.Count == 0
                ? L("尚未讀取", "Not read")
                : L($"成功 {ok}　失敗 {failed}　未更新 {stale}", $"OK {ok}   Failed {failed}   Stale {stale}"));
        }

        private void RefreshOpcStatus(IDictionary<string, OpcLiveValue> values)
        {
            bool connected = _coordinator.OpcService.IsConnected;
            bool mainFailed = MainTags.Any(t => GetLiveState(values, t) == LiveState.Failed);
            bool mainStale = MainTags.Any(t => GetLiveState(values, t) == LiveState.Stale);

            string conn;
            if (!connected) conn = L("離線中", "Offline");
            else if (mainFailed) conn = L("已連線，但讀取失敗", "Connected, read failed");
            else if (mainStale) conn = L("已連線，但讀值未更新", "Connected, stale data");
            else if (_coordinator.OpcService.IsVirtual) conn = L("已連線 (虛擬模擬器)", "Connected (virtual)");
            else conn = L("已連線 (實機)", "Connected (machine)");
            SetText(lblOpcConn, L("OPC 連線: ", "OPC: ") + conn);
            lblOpcConn.ForeColor = connected && !mainFailed && !mainStale ? Color.DarkGreen : Color.DarkRed;

            SetText(lblMachineState, L("機台狀態代碼: ", "Status: ") + MainValueText(values, TagStatusCode,
                v => TryToInt(v, out int code) ? $"[{code}] {StatusName(code)}" : FormatLiveValue(v)));
            SetText(lblProgress, L("加工計數: ", "Count: ") + MainValueText(values, TagProcessed, FormatLiveValue)
                + " / " + MainValueText(values, TagScheduled, FormatLiveValue));
            SetText(lblActivePrg, L("目前加工程式: ", "Program: ") + MainValueText(values, TagProgram,
                v => FormatLiveValue(v).Length == 0 ? L("無", "None") : FormatLiveValue(v)));

            UpdateLamp(pnlLampGreen, values, TagLampGreen, Color.LimeGreen, Color.DarkGreen);
            UpdateLamp(pnlLampYellow, values, TagLampYellow, Color.Gold, Color.DarkGoldenrod);
            UpdateLamp(pnlLampRed, values, TagLampRed, Color.Red, Color.DarkRed);

            bool alarmOk = connected && AlarmNoTags.All(t => GetLiveState(values, t) == LiveState.Ok);
            bool alarmFailed = AlarmNoTags.Any(t => GetLiveState(values, t) == LiveState.Failed);
            SetText(lblAlarmReadFailed, alarmFailed
                ? L("警報讀取失敗，清單不可作為依據", "Alarm read failed. The list is not reliable.")
                : L("警報尚未讀取或未更新，清單不可作為依據", "Alarms not read or stale. The list is not reliable."));
            lblAlarmReadFailed.Visible = !alarmOk;
        }

        /// <summary>主畫面數值：僅在讀值有效時顯示，避免將舊值誤認為現值。</summary>
        private string MainValueText(IDictionary<string, OpcLiveValue> values, string tag, Func<object, string> format)
        {
            switch (GetLiveState(values, tag))
            {
                case LiveState.Ok: return values[tag].Value == null ? L("(無資料)", "(null)") : format(values[tag].Value);
                case LiveState.Failed: return L("讀取失敗", "Failed");
                case LiveState.Stale: return L("未更新", "Stale");
                default: return L("尚未讀取", "Not read");
            }
        }

        private static void UpdateLamp(Panel lamp, IDictionary<string, OpcLiveValue> values, string tag, Color on, Color off)
        {
            // 讀值無效時以灰色表示，避免誤認為熄燈
            lamp.BackColor = GetLiveState(values, tag) == LiveState.Ok && values[tag].Value != null
                ? (IsTrue(values[tag].Value) ? on : off)
                : Color.LightGray;
        }

        private static bool IsTrue(object value)
        {
            if (value is bool flag) return flag;
            return TryToInt(value, out int number) ? number != 0 : string.Equals(FormatLiveValue(value), "true", StringComparison.OrdinalIgnoreCase);
        }

        private string DescribeLiveValue(string tag, object value)
        {
            string text = string.Empty;
            if (tag == TagOpcMode)
            {
                if (TryToInt(value, out int mode))
                    text = Enum.IsDefined(typeof(MitsubishiOpcMode), mode) ? ((MitsubishiOpcMode)mode).ToString() : "?";
                return JoinDescription(L("運作模式", "OPC mode"), text);
            }
            if (tag == TagStatusCode)
            {
                if (TryToInt(value, out int code)) text = StatusName(code);
                return JoinDescription(L("機台狀態", "Machine status"), text);
            }
            if (tag == TagLampGreen || tag == TagLampYellow || tag == TagLampRed)
            {
                if (value != null) text = IsTrue(value) ? L("亮", "On") : L("滅", "Off");
                return JoinDescription(tag == TagLampGreen ? L("綠燈", "Green lamp") : tag == TagLampYellow ? L("黃燈", "Yellow lamp") : L("紅燈", "Red lamp"), text);
            }
            if (tag == TagProcessed) return L("已加工數", "Processed count");
            if (tag == TagScheduled) return L("預定數", "Scheduled count");
            if (tag == TagLotId) return L("批號", "Lot ID");
            if (tag == TagProgram) return L("加工程式", "Program file");
            if (tag == TagRecipeReq)
            {
                if (value != null) text = IsTrue(value) ? L("要求中", "Requested") : L("無要求", "None");
                return JoinDescription(L("機台要求配方", "Recipe request"), text);
            }
            if (tag == TagRemoteLot) return L("要求配方的批號 (有要求時才讀取)", "Requested lot (read on request)");
            if (AlarmNoTags.Contains(tag))
            {
                if (TryToInt(value, out int no)) text = no > 0 ? L("有警報", "Alarm") : L("無警報", "None");
                return JoinDescription(L("警報碼", "Alarm code"), text);
            }
            return L("警報訊息 (有新警報時才讀取)", "Alarm message (read on new alarm)");
        }

        private static string JoinDescription(string name, string text)
        {
            return text.Length == 0 ? name : name + ": " + text;
        }

        // 僅在內容變動時寫入，避免每秒重繪造成閃爍
        private static void SetCell(DataGridViewRow row, DataGridViewColumn column, string text)
        {
            if (!string.Equals(row.Cells[column.Index].Value as string, text, StringComparison.Ordinal))
                row.Cells[column.Index].Value = text;
        }

        private static void SetText(Control control, string text)
        {
            if (control.Text != text) control.Text = text;
        }

        private void ExportLiveValues()
        {
            // 先取得按下當時的內容，避免選擇檔案期間數值改變
            var csv = new System.Text.StringBuilder();
            DateTime exportTime = DateTime.Now;
            csv.AppendLine(string.Join(",", new[] { L("匯出時間", "Exported at"), exportTime.ToString("yyyy-MM-dd HH:mm:ss"), lblOpcConn.Text }.Select(EscapeCsv)));
            csv.AppendLine(string.Join(",", dgvLiveValues.Columns.Cast<DataGridViewColumn>().Select(c => EscapeCsv(c.HeaderText))));
            foreach (DataGridViewRow row in dgvLiveValues.Rows)
            {
                csv.AppendLine(string.Join(",", row.Cells.Cast<DataGridViewCell>().Select(c => EscapeCsv(c.Value as string))));
            }

            using var dialog = new SaveFileDialog
            {
                Filter = "CSV (*.csv)|*.csv",
                FileName = "OpcLiveValues_" + exportTime.ToString("yyyyMMdd_HHmmss") + ".csv"
            };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;

            try
            {
                System.IO.File.WriteAllText(dialog.FileName, csv.ToString(), new System.Text.UTF8Encoding(true));
                MessageBox.Show(this, L("匯出完成：", "Exported: ") + dialog.FileName, L("提示", "Info"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, L("匯出失敗：", "Export failed: ") + ex.Message, L("錯誤", "Error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static string EscapeCsv(string text)
        {
            return "\"" + (text ?? string.Empty).Replace("\"", "\"\"") + "\"";
        }

        private void ApplyLiveValueLanguage()
        {
            tabLiveValues.Text = L("OPC 即時讀值", "OPC Live Values");
            btnExportLiveValues.Text = L("匯出目前讀值", "Export Values");
            colLiveTag.HeaderText = L("項目", "Tag");
            colLiveValue.HeaderText = L("目前值", "Value");
            colLiveMeaning.HeaderText = L("說明", "Description");
            colLiveResult.HeaderText = L("結果", "Result");
            colLiveTime.HeaderText = L("最後成功時間", "Last Success");
            colLiveError.HeaderText = L("錯誤", "Error");
            RefreshLiveValues();
        }

        #endregion

        private void UpdateModeButtons(MitsubishiOpcMode mode)
        {
            btnModeLocal.BackColor = (mode == MitsubishiOpcMode.OnlineLocal) ? Color.PaleTurquoise : SystemColors.Control;
            btnModeSemiAuto.BackColor = (mode == MitsubishiOpcMode.OnlineSemiAuto) ? Color.PaleTurquoise : SystemColors.Control;
            btnModeAuto.BackColor = (mode == MitsubishiOpcMode.OnlineAuto) ? Color.PaleTurquoise : SystemColors.Control;
        }

        private void AddMqttLog(string direction, string topic, string payload)
        {
            dgvMqttLogs.Rows.Insert(0, DateTime.Now.ToString("HH:mm:ss.fff"), direction, topic, payload);
            if (dgvMqttLogs.Rows.Count > 100)
            {
                dgvMqttLogs.Rows.RemoveAt(dgvMqttLogs.Rows.Count - 1);
            }
        }

        // 目前提示所屬的工單；同時有多張進站工單時，只由同一張工單的「清除」隱藏提示
        private string _machineRecipeStatusWorkOrder = string.Empty;

        /// <summary>
        /// 更新工單作業區的機台配方提示：黃 = 等待 OP 於機台輸入 LotID、綠 = 機台已換好、紅 = 需確認機台畫面。
        /// </summary>
        private void ShowMachineRecipeStatus(string workOrder, MachineRecipeState state, string message)
        {
            if (state == MachineRecipeState.Cleared)
            {
                if (lblMachineRecipeStatus.Visible
                    && !string.Equals(_machineRecipeStatusWorkOrder, workOrder, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }
                lblMachineRecipeStatus.Visible = false;
                _machineRecipeStatusWorkOrder = string.Empty;
                return;
            }

            switch (state)
            {
                case MachineRecipeState.Waiting:
                    lblMachineRecipeStatus.BackColor = Color.Khaki;
                    lblMachineRecipeStatus.ForeColor = Color.Black;
                    break;
                case MachineRecipeState.Loaded:
                    lblMachineRecipeStatus.BackColor = Color.LightGreen;
                    lblMachineRecipeStatus.ForeColor = Color.DarkGreen;
                    break;
                default:
                    lblMachineRecipeStatus.BackColor = Color.LightCoral;
                    lblMachineRecipeStatus.ForeColor = Color.DarkRed;
                    break;
            }

            _machineRecipeStatusWorkOrder = workOrder ?? string.Empty;
            // 「：」後換行，讓工單號碼 / 料號獨立一行，窄欄位也完整顯示
            lblMachineRecipeStatus.Text = (message ?? string.Empty).Replace("：", "：\n");
            FitMachineRecipeStatusLabel();
            lblMachineRecipeStatus.Visible = true;
            lblMachineRecipeStatus.BringToFront();
            AppendLog($"[機台配方狀態] {message}");
        }

        /// <summary>
        /// 依工單作業區目前高度調整提示框：OP 介面未啟用量測時群組只有約 330 高，
        /// 提示框改為縮短並使用較小字體，避免被群組底部切掉。
        /// </summary>
        private void FitMachineRecipeStatusLabel()
        {
            const int FullHeight = 170;
            const int MinHeight = 40;
            int available = grpOrderActions.ClientSize.Height - lblMachineRecipeStatus.Top - 8;
            int height = Math.Max(MinHeight, Math.Min(FullHeight, available));
            if (lblMachineRecipeStatus.Height != height)
            {
                lblMachineRecipeStatus.Height = height;
            }

            float size = height < 110 ? 9F : 12F;
            if (Math.Abs(lblMachineRecipeStatus.Font.Size - size) > 0.01F)
            {
                lblMachineRecipeStatus.Font = new Font(lblMachineRecipeStatus.Font.FontFamily, size, FontStyle.Bold);
            }
        }

        private void SetResult(string result, string code, string message)
        {
            txtResult.Text = result;
            txtResult.ForeColor = result == "PASS" ? Color.DarkGreen : (result == "FAIL" ? Color.Red : Color.Black);
            txtResultCode.Text = code;
            AppendLog(message);
        }

        private void AppendLog(string message)
        {
            if (txtResultMessage.TextLength > 30000)
            {
                txtResultMessage.Text = txtResultMessage.Text.Substring(15000);
            }
            string line = $"[{DateTime.Now:HH:mm:ss}] {message}\r\n";
            txtResultMessage.AppendText(line);
            txtResultMessage.SelectionStart = txtResultMessage.TextLength;
            txtResultMessage.ScrollToCaret();
        }

        private void ToggleLanguage()
        {
            _isEnglish = !_isEnglish;
            if (_isEnglish)
            {
                btnUserAuth.Text = "Operator Auth";
                btnClearAuth.Text = "Clear";
                btnSettings.Text = "MES Config";
                btnConnectMes.Text = "MES Online";
                btnDisconnectMes.Text = "MES Offline";
                btnToggleLang.Text = "中文 / EN";
                tabWorkOrder.Text = "Work Order";
                tabEquipment.Text = "Equipment";
                tabItTest.Text = "IT Testing";
                btnTrackIn.Text = "Track In";
                btnTrackOut.Text = "Track Out";
                btnChangeUser.Text = "Switch User";
                btnClearOrder.Text = "Clear";
                btnRemoveTrackedIn.Text = "Remove Order";
                tsmiRemoveTrackedIn.Text = "Force Remove Order (Untrack)";
                grpTrackedInList.Text = "Tracked-in Orders";
                lblManualProgramPath.Text = "Manual Program Path :";
                btnBrowseProgramPath.Text = "Browse...";
                btnClearProgramPath.Text = "Clear";
                grpRecipeTest.Text = "Laser Recipe Handshake Testing (GetRecipe.Req)";
                chkEnableTestRecipe.Text = "Enable Test Recipe Override (Prioritized on Machine GetRecipe.Req)";
                btnTriggerHandshakeNow.Text = "Send Handshake Now";
                btnClearTestRecipe.Text = "Clear";
                lblTestHandshakeStatus.Text = "Status: Standby (Waiting Req)";
                lblTestPrg.Text = "Program Name/Path:";
                btnBrowseTestPrg.Text = "Browse...";
                lblTestCnd.Text = "Condition File:";
                lblTestSheet.Text = "Sheet Num:";
                btnRoleSwitch.Text = _isEngineerMode ? "Engineer" : "OP Mode";
            }
            else
            {
                btnUserAuth.Text = "作業員帳號認證";
                btnClearAuth.Text = "清除";
                btnSettings.Text = "MES 設定";
                btnConnectMes.Text = "MES 連線";
                btnDisconnectMes.Text = "MES 離線";
                btnToggleLang.Text = "中英切換";
                tabWorkOrder.Text = "工單功能";
                tabEquipment.Text = "設備功能";
                tabItTest.Text = "IT 測試";
                btnTrackIn.Text = "工單進站";
                btnTrackOut.Text = "工單出站";
                btnChangeUser.Text = "更換人員";
                btnClearOrder.Text = "清除";
                btnRemoveTrackedIn.Text = "移除選取工單";
                tsmiRemoveTrackedIn.Text = "強制移除此工單(解除進站)";
                grpTrackedInList.Text = "已進站工單清單";
                lblManualProgramPath.Text = "手動加工程式路徑 :";
                btnBrowseProgramPath.Text = "瀏覽...";
                btnClearProgramPath.Text = "清除";
                grpRecipeTest.Text = "雷射機原廠配方交握測試 (GetRecipe.Req 響應測試)";
                chkEnableTestRecipe.Text = "啟用測試配方覆蓋 (當收到機台 GetRecipe.Req 時優先使用以下設定交握)";
                btnTriggerHandshakeNow.Text = "立即手動發送交握";
                btnClearTestRecipe.Text = "清除設定";
                lblTestHandshakeStatus.Text = "交握狀態: 待命中 (等待 Req)";
                lblTestPrg.Text = "程式檔名/路徑:";
                btnBrowseTestPrg.Text = "瀏覽...";
                lblTestCnd.Text = "加工條件檔:";
                lblTestSheet.Text = "加工片數:";
                btnRoleSwitch.Text = _isEngineerMode ? "工程師模式" : "OP 模式";
            }
            ApplyLiveValueLanguage();
        }

        private void SafeInvoke(Action action)
        {
            if (this.IsDisposed) return;
            if (this.InvokeRequired)
            {
                this.BeginInvoke(action);
            }
            else
            {
                action();
            }
        }
        private void InitEngineerRoleFeature()
        {
            this.KeyPreview = true;
            this.KeyDown += (s, e) =>
            {
                if (e.Control && e.Shift && e.KeyCode == Keys.E)
                {
                    e.SuppressKeyPress = true;
                    HandleRoleSwitchClick();
                }
            };

            btnRoleSwitch.Cursor = Cursors.Hand;
            btnRoleSwitch.Click += (s, e) => HandleRoleSwitchClick();
            btnRoleSwitch.BringToFront();
        }

        private void HandleRoleSwitchClick()
        {
            if (!_isEngineerMode)
            {
                using var loginForm = new EngineerLoginForm("1234");
                if (loginForm.ShowDialog(this) == DialogResult.OK)
                {
                    SetEngineerMode(true);
                }
            }
            else
            {
                SetEngineerMode(false);
            }
        }

        private void SetEngineerMode(bool isEngineer)
        {
            _isEngineerMode = isEngineer;

            grpOpcStatus.Visible = isEngineer;
            grpResult.Visible = isEngineer;

            if (isEngineer)
            {
                if (!tabMain.TabPages.Contains(tabItTest))
                    tabMain.TabPages.Add(tabItTest);
            }
            else
            {
                if (tabMain.TabPages.Contains(tabItTest))
                {
                    tabMain.SelectedTab = tabWorkOrder;
                    tabMain.TabPages.Remove(tabItTest);
                }
            }

            // 量測區啟用時，OP 介面也要顯示量測區，工單資訊不再撐滿整頁
            bool measurementEnabled = _config?.Measurement?.Enabled ?? false;
            bool fixedCards = isEngineer || measurementEnabled;
            ApplyWorkOrderLayout(isEngineer, fixedCards);

            if (isEngineer)
            {
                btnRoleSwitch.Text = _isEnglish ? "Engineer" : "工程師模式";
                btnRoleSwitch.BackColor = Color.MistyRose;
                btnRoleSwitch.ForeColor = Color.DarkRed;
                this.Text = "MES - 2026/09/16 [工程師權限]";
            }
            else
            {
                btnRoleSwitch.Text = _isEnglish ? "OP Mode" : "OP 模式";
                btnRoleSwitch.BackColor = Color.WhiteSmoke;
                btnRoleSwitch.ForeColor = Color.DimGray;
                this.Text = "MES - 2026/09/16 [OP 作業介面]";
            }
        }

        /// <summary>工單資訊/已進站清單卡片固定高度 (量測區與 OPC 區接在下方)。</summary>
        private const int WorkOrderCardHeight = 235;

        /// <summary>TabControl 頁籤列與邊框佔用的高度。</summary>
        private const int TabChromeHeight = 30;

        /// <summary>
        /// 依角色與量測設定排版「工單功能」頁並調整視窗高度：
        /// 工單資訊 → 量測區 (啟用時) → OPC 區 (工程師)，執行結果 (工程師) 固定在視窗下方。
        /// 視窗高度以內容所需為準，但不超過螢幕工作區；放不下時由工單頁捲軸捲動，不會被切掉。
        /// </summary>
        private void ApplyWorkOrderLayout(bool isEngineer, bool fixedCards)
        {
            // 先捲回頂端，避免捲動位移影響控制項座標計算
            tabWorkOrder.AutoScrollPosition = new Point(0, 0);

            int contentBottom = 0;
            if (fixedCards)
            {
                grpOrderInfo.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
                grpTrackedInList.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                grpOrderInfo.Height = WorkOrderCardHeight;
                grpTrackedInList.Height = WorkOrderCardHeight;

                // 量測停用時 OPC 區往上補位，不留空白
                bool measurementEnabled = _config?.Measurement?.Enabled ?? false;
                contentBottom = measurementEnabled ? measurementPanel.Bottom : grpOrderInfo.Bottom;
                grpOpcStatus.Top = contentBottom + 6;
                if (isEngineer)
                    contentBottom = grpOpcStatus.Bottom;
                contentBottom += 10;
            }

            // 執行結果區 (工程師) 佔用：本身高度 + 上下間距
            int bottomArea = isEngineer ? grpResult.Height + 24 : 12;
            int desiredClientHeight = fixedCards
                ? tabMain.Top + TabChromeHeight + contentBottom + bottomArea
                : 512; // 量測停用的 OP 介面維持原本精簡高度

            int chrome = this.Height - this.ClientSize.Height;
            int maxClientHeight = Screen.FromControl(this).WorkingArea.Height - chrome;
            int clientHeight = Math.Max(400, Math.Min(desiredClientHeight, maxClientHeight));

            this.MinimumSize = new Size(1180, Math.Min(isEngineer ? 800 : 550, clientHeight + chrome));
            if (this.WindowState == FormWindowState.Normal)
                this.ClientSize = new Size(1164, clientHeight);

            tabMain.Height = this.ClientSize.Height - tabMain.Top - bottomArea;
            tabWorkOrder.AutoScrollMinSize = new Size(0, contentBottom);

            if (!fixedCards)
            {
                // 量測停用的 OP 介面：工單資訊撐滿整頁 (原行為)
                int cardHeight = tabWorkOrder.ClientSize.Height - 20;
                grpOrderInfo.Height = cardHeight;
                grpTrackedInList.Height = cardHeight;
                grpOrderInfo.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
                grpTrackedInList.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Right;
            }
        }

        



    }
}
