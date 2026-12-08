namespace MitsubishiLaserMES.WinForms.Forms
{
    partial class MainForm
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this.grpCurrentOperator = new System.Windows.Forms.GroupBox();
            this.lblOpId = new System.Windows.Forms.Label();
            this.txtCurrentOpId = new System.Windows.Forms.TextBox();
            this.lblOpName = new System.Windows.Forms.Label();
            this.txtCurrentOpName = new System.Windows.Forms.TextBox();
            this.grpAuth = new System.Windows.Forms.GroupBox();
            this.lblBarcode = new System.Windows.Forms.Label();
            this.txtBarcode = new System.Windows.Forms.TextBox();
            this.btnUserAuth = new System.Windows.Forms.Button();
            this.lblUserId = new System.Windows.Forms.Label();
            this.txtLoginUserId = new System.Windows.Forms.TextBox();
            this.lblPassword = new System.Windows.Forms.Label();
            this.txtLoginPassword = new System.Windows.Forms.TextBox();
            this.btnClearAuth = new System.Windows.Forms.Button();
            this.btnSettings = new System.Windows.Forms.Button();
            this.btnConnectMes = new System.Windows.Forms.Button();
            this.btnToggleLang = new System.Windows.Forms.Button();
            this.btnDisconnectMes = new System.Windows.Forms.Button();
            this.pnlMqttLed = new System.Windows.Forms.Panel();
            this.lblMqttLed = new System.Windows.Forms.Label();
            this.btnRoleSwitch = new System.Windows.Forms.Button();
            this.tabMain = new System.Windows.Forms.TabControl();
            this.tabWorkOrder = new System.Windows.Forms.TabPage();
            this.grpOrderInfo = new System.Windows.Forms.GroupBox();
            this.lblWo = new System.Windows.Forms.Label();
            this.txtWorkOrder = new System.Windows.Forms.TextBox();
            this.lblBatchNo = new System.Windows.Forms.Label();
            this.txtBatchNo = new System.Windows.Forms.TextBox();
            this.lblPartNo = new System.Windows.Forms.Label();
            this.txtPartNo = new System.Windows.Forms.TextBox();
            this.lblProcessNo = new System.Windows.Forms.Label();
            this.txtProcessNo = new System.Windows.Forms.TextBox();
            this.lblProcessName = new System.Windows.Forms.Label();
            this.txtProcessName = new System.Windows.Forms.TextBox();
            this.lblTotalQty = new System.Windows.Forms.Label();
            this.txtTotalQty = new System.Windows.Forms.TextBox();
            this.lblRunQty = new System.Windows.Forms.Label();
            this.txtRunQty = new System.Windows.Forms.TextBox();
            this.lblCompletedQty = new System.Windows.Forms.Label();
            this.txtCompletedQty = new System.Windows.Forms.TextBox();
            this.lblRecipeId = new System.Windows.Forms.Label();
            this.txtRecipeId = new System.Windows.Forms.TextBox();
            this.lblConditionFile = new System.Windows.Forms.Label();
            this.txtConditionFile = new System.Windows.Forms.TextBox();
            this.lblIsTrackedIn = new System.Windows.Forms.Label();
            this.txtIsTrackedIn = new System.Windows.Forms.TextBox();
            this.lblComponentNo = new System.Windows.Forms.Label();
            this.txtComponentNo = new System.Windows.Forms.TextBox();
            this.grpTrackedInList = new System.Windows.Forms.GroupBox();
            this.dgvTrackedIn = new System.Windows.Forms.DataGridView();
            this.colWoNo = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colOther1 = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.cmsTrackedIn = new System.Windows.Forms.ContextMenuStrip(this.components);
            this.tsmiRemoveTrackedIn = new System.Windows.Forms.ToolStripMenuItem();
            this.btnRemoveTrackedIn = new System.Windows.Forms.Button();
            this.grpOpcStatus = new System.Windows.Forms.GroupBox();
            this.lblOpcConn = new System.Windows.Forms.Label();
            this.lblMachineState = new System.Windows.Forms.Label();
            this.lblProgress = new System.Windows.Forms.Label();
            this.lblActivePrg = new System.Windows.Forms.Label();
            this.pnlLampGreen = new System.Windows.Forms.Panel();
            this.lblLampGreen = new System.Windows.Forms.Label();
            this.pnlLampYellow = new System.Windows.Forms.Panel();
            this.lblLampYellow = new System.Windows.Forms.Label();
            this.pnlLampRed = new System.Windows.Forms.Panel();
            this.lblLampRed = new System.Windows.Forms.Label();
            this.btnModeLocal = new System.Windows.Forms.Button();
            this.btnModeSemiAuto = new System.Windows.Forms.Button();
            this.btnModeAuto = new System.Windows.Forms.Button();
            this.btnStartSchedule = new System.Windows.Forms.Button();
            this.btnOpenSimulator = new System.Windows.Forms.Button();
            this.lblManualProgramPath = new System.Windows.Forms.Label();
            this.txtManualProgramPath = new System.Windows.Forms.TextBox();
            this.btnBrowseProgramPath = new System.Windows.Forms.Button();
            this.btnClearProgramPath = new System.Windows.Forms.Button();
            this.grpOrderActions = new System.Windows.Forms.GroupBox();
            this.btnTrackIn = new System.Windows.Forms.Button();
            this.btnTrackOut = new System.Windows.Forms.Button();
            this.btnChangeUser = new System.Windows.Forms.Button();
            this.btnClearOrder = new System.Windows.Forms.Button();
            this.lblMachineRecipeStatus = new System.Windows.Forms.Label();
            this.measurementPanel = new MitsubishiLaserMES.WinForms.Forms.MeasurementPanel();
            this.tabEquipment = new System.Windows.Forms.TabPage();
            this.grpAlarmList = new System.Windows.Forms.GroupBox();
            this.dgvAlarms = new System.Windows.Forms.DataGridView();
            this.colAlarmCode = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colAlarmMsg = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colAlarmType = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colAlarmTime = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.lblAlarmReadFailed = new System.Windows.Forms.Label();
            this.tabLiveValues = new System.Windows.Forms.TabPage();
            this.dgvLiveValues = new System.Windows.Forms.DataGridView();
            this.colLiveTag = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colLiveValue = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colLiveMeaning = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colLiveResult = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colLiveTime = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colLiveError = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.pnlLiveTop = new System.Windows.Forms.Panel();
            this.btnExportLiveValues = new System.Windows.Forms.Button();
            this.lblLiveSummary = new System.Windows.Forms.Label();
            this.tabItTest = new System.Windows.Forms.TabPage();
            this.grpTestActions = new System.Windows.Forms.GroupBox();
            this.btnTestAlive = new System.Windows.Forms.Button();
            this.btnTestProcessData = new System.Windows.Forms.Button();
            this.btnTestAlarmStart = new System.Windows.Forms.Button();
            this.btnTestAlarmEnd = new System.Windows.Forms.Button();
            this.btnClearLogs = new System.Windows.Forms.Button();
            this.grpRecipeTest = new System.Windows.Forms.GroupBox();
            this.chkEnableTestRecipe = new System.Windows.Forms.CheckBox();
            this.btnTriggerHandshakeNow = new System.Windows.Forms.Button();
            this.btnClearTestRecipe = new System.Windows.Forms.Button();
            this.lblTestHandshakeStatus = new System.Windows.Forms.Label();
            this.lblTestPrg = new System.Windows.Forms.Label();
            this.txtTestPrg = new System.Windows.Forms.TextBox();
            this.btnBrowseTestPrg = new System.Windows.Forms.Button();
            this.lblTestCnd = new System.Windows.Forms.Label();
            this.txtTestCnd = new System.Windows.Forms.TextBox();
            this.lblTestSheet = new System.Windows.Forms.Label();
            this.nudTestSheet = new System.Windows.Forms.NumericUpDown();
            this.grpLog = new System.Windows.Forms.GroupBox();
            this.dgvMqttLogs = new System.Windows.Forms.DataGridView();
            this.colLogTime = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colLogDir = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colLogTopic = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colLogPayload = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.tmrLiveValues = new System.Windows.Forms.Timer(this.components);
            this.grpResult = new System.Windows.Forms.GroupBox();
            this.lblResult = new System.Windows.Forms.Label();
            this.txtResult = new System.Windows.Forms.TextBox();
            this.lblResultCode = new System.Windows.Forms.Label();
            this.txtResultCode = new System.Windows.Forms.TextBox();
            this.lblResultMessage = new System.Windows.Forms.Label();
            this.txtResultMessage = new System.Windows.Forms.TextBox();
            this.grpCurrentOperator.SuspendLayout();
            this.grpAuth.SuspendLayout();
            this.tabMain.SuspendLayout();
            this.tabWorkOrder.SuspendLayout();
            this.grpOrderInfo.SuspendLayout();
            this.grpTrackedInList.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvTrackedIn)).BeginInit();
            this.cmsTrackedIn.SuspendLayout();
            this.grpOpcStatus.SuspendLayout();
            this.grpOrderActions.SuspendLayout();
            this.tabEquipment.SuspendLayout();
            this.grpAlarmList.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvAlarms)).BeginInit();
            this.tabLiveValues.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvLiveValues)).BeginInit();
            this.pnlLiveTop.SuspendLayout();
            this.tabItTest.SuspendLayout();
            this.grpTestActions.SuspendLayout();
            this.grpRecipeTest.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.nudTestSheet)).BeginInit();
            this.grpLog.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvMqttLogs)).BeginInit();
            this.grpResult.SuspendLayout();
            this.SuspendLayout();
            // 
            // grpCurrentOperator
            // 
            this.grpCurrentOperator.Controls.Add(this.lblOpId);
            this.grpCurrentOperator.Controls.Add(this.txtCurrentOpId);
            this.grpCurrentOperator.Controls.Add(this.lblOpName);
            this.grpCurrentOperator.Controls.Add(this.txtCurrentOpName);
            this.grpCurrentOperator.Location = new System.Drawing.Point(12, 8);
            this.grpCurrentOperator.Name = "grpCurrentOperator";
            this.grpCurrentOperator.Size = new System.Drawing.Size(260, 100);
            this.grpCurrentOperator.TabIndex = 0;
            this.grpCurrentOperator.TabStop = false;
            this.grpCurrentOperator.Text = "當前作業人員 :";
            // 
            // lblOpId
            // 
            this.lblOpId.AutoSize = true;
            this.lblOpId.Location = new System.Drawing.Point(15, 28);
            this.lblOpId.Name = "lblOpId";
            this.lblOpId.Size = new System.Drawing.Size(42, 19);
            this.lblOpId.TabIndex = 0;
            this.lblOpId.Text = "工號:";
            // 
            // txtCurrentOpId
            // 
            this.txtCurrentOpId.BackColor = System.Drawing.Color.WhiteSmoke;
            this.txtCurrentOpId.Location = new System.Drawing.Point(65, 25);
            this.txtCurrentOpId.Name = "txtCurrentOpId";
            this.txtCurrentOpId.ReadOnly = true;
            this.txtCurrentOpId.Size = new System.Drawing.Size(180, 27);
            this.txtCurrentOpId.TabIndex = 1;
            // 
            // lblOpName
            // 
            this.lblOpName.AutoSize = true;
            this.lblOpName.Location = new System.Drawing.Point(15, 62);
            this.lblOpName.Name = "lblOpName";
            this.lblOpName.Size = new System.Drawing.Size(42, 19);
            this.lblOpName.TabIndex = 2;
            this.lblOpName.Text = "姓名:";
            // 
            // txtCurrentOpName
            // 
            this.txtCurrentOpName.BackColor = System.Drawing.Color.WhiteSmoke;
            this.txtCurrentOpName.Location = new System.Drawing.Point(65, 59);
            this.txtCurrentOpName.Name = "txtCurrentOpName";
            this.txtCurrentOpName.ReadOnly = true;
            this.txtCurrentOpName.Size = new System.Drawing.Size(180, 27);
            this.txtCurrentOpName.TabIndex = 3;
            // 
            // grpAuth
            // 
            this.grpAuth.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.grpAuth.Controls.Add(this.lblBarcode);
            this.grpAuth.Controls.Add(this.txtBarcode);
            this.grpAuth.Controls.Add(this.btnUserAuth);
            this.grpAuth.Controls.Add(this.lblUserId);
            this.grpAuth.Controls.Add(this.txtLoginUserId);
            this.grpAuth.Controls.Add(this.lblPassword);
            this.grpAuth.Controls.Add(this.txtLoginPassword);
            this.grpAuth.Controls.Add(this.btnClearAuth);
            this.grpAuth.Location = new System.Drawing.Point(280, 8);
            this.grpAuth.Name = "grpAuth";
            this.grpAuth.Size = new System.Drawing.Size(455, 100);
            this.grpAuth.TabIndex = 1;
            this.grpAuth.TabStop = false;
            this.grpAuth.Text = "帳密驗證";
            // 
            // lblBarcode
            // 
            this.lblBarcode.AutoSize = true;
            this.lblBarcode.Location = new System.Drawing.Point(12, 28);
            this.lblBarcode.Name = "lblBarcode";
            this.lblBarcode.Size = new System.Drawing.Size(87, 19);
            this.lblBarcode.TabIndex = 0;
            this.lblBarcode.Text = "工號二維碼:";
            // 
            // txtBarcode
            // 
            this.txtBarcode.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.txtBarcode.Location = new System.Drawing.Point(105, 25);
            this.txtBarcode.Name = "txtBarcode";
            this.txtBarcode.Size = new System.Drawing.Size(200, 27);
            this.txtBarcode.TabIndex = 1;
            // 
            // btnUserAuth
            // 
            this.btnUserAuth.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnUserAuth.Location = new System.Drawing.Point(320, 23);
            this.btnUserAuth.Name = "btnUserAuth";
            this.btnUserAuth.Size = new System.Drawing.Size(120, 28);
            this.btnUserAuth.TabIndex = 2;
            this.btnUserAuth.Text = "作業員帳號認證";
            this.btnUserAuth.UseVisualStyleBackColor = true;
            // 
            // lblUserId
            // 
            this.lblUserId.AutoSize = true;
            this.lblUserId.Location = new System.Drawing.Point(12, 62);
            this.lblUserId.Name = "lblUserId";
            this.lblUserId.Size = new System.Drawing.Size(42, 19);
            this.lblUserId.TabIndex = 3;
            this.lblUserId.Text = "工號:";
            // 
            // txtLoginUserId
            // 
            this.txtLoginUserId.Location = new System.Drawing.Point(105, 59);
            this.txtLoginUserId.Name = "txtLoginUserId";
            this.txtLoginUserId.Size = new System.Drawing.Size(85, 27);
            this.txtLoginUserId.TabIndex = 4;
            // 
            // lblPassword
            // 
            this.lblPassword.AutoSize = true;
            this.lblPassword.Location = new System.Drawing.Point(198, 62);
            this.lblPassword.Name = "lblPassword";
            this.lblPassword.Size = new System.Drawing.Size(42, 19);
            this.lblPassword.TabIndex = 5;
            this.lblPassword.Text = "密碼:";
            // 
            // txtLoginPassword
            // 
            this.txtLoginPassword.Location = new System.Drawing.Point(240, 59);
            this.txtLoginPassword.Name = "txtLoginPassword";
            this.txtLoginPassword.PasswordChar = '*';
            this.txtLoginPassword.Size = new System.Drawing.Size(75, 27);
            this.txtLoginPassword.TabIndex = 6;
            // 
            // btnClearAuth
            // 
            this.btnClearAuth.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnClearAuth.Location = new System.Drawing.Point(320, 57);
            this.btnClearAuth.Name = "btnClearAuth";
            this.btnClearAuth.Size = new System.Drawing.Size(120, 28);
            this.btnClearAuth.TabIndex = 7;
            this.btnClearAuth.Text = "清除";
            this.btnClearAuth.UseVisualStyleBackColor = true;
            // 
            // btnSettings
            // 
            this.btnSettings.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnSettings.Location = new System.Drawing.Point(743, 31);
            this.btnSettings.Name = "btnSettings";
            this.btnSettings.Size = new System.Drawing.Size(110, 32);
            this.btnSettings.TabIndex = 2;
            this.btnSettings.Text = "MES 設定";
            this.btnSettings.UseVisualStyleBackColor = true;
            // 
            // btnConnectMes
            // 
            this.btnConnectMes.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnConnectMes.Location = new System.Drawing.Point(886, 31);
            this.btnConnectMes.Name = "btnConnectMes";
            this.btnConnectMes.Size = new System.Drawing.Size(110, 32);
            this.btnConnectMes.TabIndex = 3;
            this.btnConnectMes.Text = "MES 連線";
            this.btnConnectMes.UseVisualStyleBackColor = true;
            // 
            // btnToggleLang
            // 
            this.btnToggleLang.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnToggleLang.Location = new System.Drawing.Point(743, 84);
            this.btnToggleLang.Name = "btnToggleLang";
            this.btnToggleLang.Size = new System.Drawing.Size(110, 32);
            this.btnToggleLang.TabIndex = 4;
            this.btnToggleLang.Text = "中英切換";
            this.btnToggleLang.UseVisualStyleBackColor = true;
            // 
            // btnDisconnectMes
            // 
            this.btnDisconnectMes.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnDisconnectMes.Location = new System.Drawing.Point(886, 84);
            this.btnDisconnectMes.Name = "btnDisconnectMes";
            this.btnDisconnectMes.Size = new System.Drawing.Size(110, 32);
            this.btnDisconnectMes.TabIndex = 5;
            this.btnDisconnectMes.Text = "MES 離線";
            this.btnDisconnectMes.UseVisualStyleBackColor = true;
            // 
            // pnlMqttLed
            // 
            this.pnlMqttLed.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.pnlMqttLed.BackColor = System.Drawing.Color.LightGray;
            this.pnlMqttLed.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.pnlMqttLed.Location = new System.Drawing.Point(1083, 15);
            this.pnlMqttLed.Name = "pnlMqttLed";
            this.pnlMqttLed.Size = new System.Drawing.Size(22, 22);
            this.pnlMqttLed.TabIndex = 6;
            // 
            // lblMqttLed
            // 
            this.lblMqttLed.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.lblMqttLed.AutoSize = true;
            this.lblMqttLed.Font = new System.Drawing.Font("Arial", 8F, System.Drawing.FontStyle.Bold);
            this.lblMqttLed.Location = new System.Drawing.Point(1076, 49);
            this.lblMqttLed.Name = "lblMqttLed";
            this.lblMqttLed.Size = new System.Drawing.Size(34, 16);
            this.lblMqttLed.TabIndex = 7;
            this.lblMqttLed.Text = "EAP";
            // 
            // btnRoleSwitch
            // 
            this.btnRoleSwitch.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnRoleSwitch.BackColor = System.Drawing.Color.WhiteSmoke;
            this.btnRoleSwitch.FlatAppearance.BorderColor = System.Drawing.Color.Silver;
            this.btnRoleSwitch.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnRoleSwitch.Font = new System.Drawing.Font("微軟正黑體", 9F, System.Drawing.FontStyle.Bold);
            this.btnRoleSwitch.ForeColor = System.Drawing.Color.DimGray;
            this.btnRoleSwitch.Location = new System.Drawing.Point(1031, 84);
            this.btnRoleSwitch.Name = "btnRoleSwitch";
            this.btnRoleSwitch.Size = new System.Drawing.Size(102, 32);
            this.btnRoleSwitch.TabIndex = 10;
            this.btnRoleSwitch.Text = "OP 模式";
            this.btnRoleSwitch.UseVisualStyleBackColor = false;
            // 
            // tabMain
            // 
            this.tabMain.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.tabMain.Controls.Add(this.tabWorkOrder);
            this.tabMain.Controls.Add(this.tabEquipment);
            this.tabMain.Controls.Add(this.tabLiveValues);
            this.tabMain.Controls.Add(this.tabItTest);
            this.tabMain.Location = new System.Drawing.Point(12, 115);
            this.tabMain.Name = "tabMain";
            this.tabMain.SelectedIndex = 0;
            this.tabMain.Size = new System.Drawing.Size(1134, 768);
            this.tabMain.TabIndex = 8;
            // 
            // tabWorkOrder
            // 
            this.tabWorkOrder.Controls.Add(this.grpOrderInfo);
            this.tabWorkOrder.Controls.Add(this.grpTrackedInList);
            this.tabWorkOrder.Controls.Add(this.measurementPanel);
            this.tabWorkOrder.Controls.Add(this.grpOpcStatus);
            this.tabWorkOrder.Controls.Add(this.grpOrderActions);
            this.tabWorkOrder.AutoScroll = true;
            this.tabWorkOrder.AutoScrollMinSize = new System.Drawing.Size(1110, 740);
            this.tabWorkOrder.Location = new System.Drawing.Point(4, 28);
            this.tabWorkOrder.Name = "tabWorkOrder";
            this.tabWorkOrder.Padding = new System.Windows.Forms.Padding(3);
            this.tabWorkOrder.Size = new System.Drawing.Size(1126, 670);
            this.tabWorkOrder.TabIndex = 0;
            this.tabWorkOrder.Text = "工單功能";
            this.tabWorkOrder.UseVisualStyleBackColor = true;
            // 
            // grpOrderInfo
            // 
            this.grpOrderInfo.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.grpOrderInfo.Controls.Add(this.lblWo);
            this.grpOrderInfo.Controls.Add(this.txtWorkOrder);
            this.grpOrderInfo.Controls.Add(this.lblBatchNo);
            this.grpOrderInfo.Controls.Add(this.txtBatchNo);
            this.grpOrderInfo.Controls.Add(this.lblPartNo);
            this.grpOrderInfo.Controls.Add(this.txtPartNo);
            this.grpOrderInfo.Controls.Add(this.lblProcessNo);
            this.grpOrderInfo.Controls.Add(this.txtProcessNo);
            this.grpOrderInfo.Controls.Add(this.lblProcessName);
            this.grpOrderInfo.Controls.Add(this.txtProcessName);
            this.grpOrderInfo.Controls.Add(this.lblTotalQty);
            this.grpOrderInfo.Controls.Add(this.txtTotalQty);
            this.grpOrderInfo.Controls.Add(this.lblRunQty);
            this.grpOrderInfo.Controls.Add(this.txtRunQty);
            this.grpOrderInfo.Controls.Add(this.lblCompletedQty);
            this.grpOrderInfo.Controls.Add(this.txtCompletedQty);
            this.grpOrderInfo.Controls.Add(this.lblRecipeId);
            this.grpOrderInfo.Controls.Add(this.txtRecipeId);
            this.grpOrderInfo.Controls.Add(this.lblConditionFile);
            this.grpOrderInfo.Controls.Add(this.txtConditionFile);
            this.grpOrderInfo.Controls.Add(this.lblIsTrackedIn);
            this.grpOrderInfo.Controls.Add(this.txtIsTrackedIn);
            this.grpOrderInfo.Controls.Add(this.lblComponentNo);
            this.grpOrderInfo.Controls.Add(this.txtComponentNo);
            this.grpOrderInfo.Location = new System.Drawing.Point(10, 10);
            this.grpOrderInfo.Name = "grpOrderInfo";
            this.grpOrderInfo.Size = new System.Drawing.Size(624, 235);
            this.grpOrderInfo.TabIndex = 0;
            this.grpOrderInfo.TabStop = false;
            this.grpOrderInfo.Text = "工單訊息";
            // 
            // lblWo
            // 
            this.lblWo.AutoSize = true;
            this.lblWo.Location = new System.Drawing.Point(15, 28);
            this.lblWo.Name = "lblWo";
            this.lblWo.Size = new System.Drawing.Size(76, 19);
            this.lblWo.TabIndex = 0;
            this.lblWo.Text = "工單號碼 :";
            // 
            // txtWorkOrder
            // 
            this.txtWorkOrder.Location = new System.Drawing.Point(128, 25);
            this.txtWorkOrder.Name = "txtWorkOrder";
            this.txtWorkOrder.Size = new System.Drawing.Size(175, 27);
            this.txtWorkOrder.TabIndex = 1;
            // 
            // lblBatchNo
            // 
            this.lblBatchNo.AutoSize = true;
            this.lblBatchNo.Location = new System.Drawing.Point(320, 28);
            this.lblBatchNo.Name = "lblBatchNo";
            this.lblBatchNo.Size = new System.Drawing.Size(75, 19);
            this.lblBatchNo.TabIndex = 2;
            this.lblBatchNo.Text = "BatchNo :";
            // 
            // txtBatchNo
            // 
            this.txtBatchNo.Location = new System.Drawing.Point(438, 25);
            this.txtBatchNo.Name = "txtBatchNo";
            this.txtBatchNo.Size = new System.Drawing.Size(175, 27);
            this.txtBatchNo.TabIndex = 3;
            // 
            // lblPartNo
            // 
            this.lblPartNo.AutoSize = true;
            this.lblPartNo.Location = new System.Drawing.Point(15, 58);
            this.lblPartNo.Name = "lblPartNo";
            this.lblPartNo.Size = new System.Drawing.Size(46, 19);
            this.lblPartNo.TabIndex = 4;
            this.lblPartNo.Text = "料號 :";
            // 
            // txtPartNo
            // 
            this.txtPartNo.Location = new System.Drawing.Point(128, 55);
            this.txtPartNo.Name = "txtPartNo";
            this.txtPartNo.Size = new System.Drawing.Size(175, 27);
            this.txtPartNo.TabIndex = 5;
            // 
            // lblProcessNo
            // 
            this.lblProcessNo.AutoSize = true;
            this.lblProcessNo.Location = new System.Drawing.Point(320, 58);
            this.lblProcessNo.Name = "lblProcessNo";
            this.lblProcessNo.Size = new System.Drawing.Size(76, 19);
            this.lblProcessNo.TabIndex = 6;
            this.lblProcessNo.Text = "製程編號 :";
            // 
            // txtProcessNo
            // 
            this.txtProcessNo.Location = new System.Drawing.Point(438, 55);
            this.txtProcessNo.Name = "txtProcessNo";
            this.txtProcessNo.Size = new System.Drawing.Size(175, 27);
            this.txtProcessNo.TabIndex = 7;
            // 
            // lblProcessName
            // 
            this.lblProcessName.AutoSize = true;
            this.lblProcessName.Location = new System.Drawing.Point(15, 88);
            this.lblProcessName.Name = "lblProcessName";
            this.lblProcessName.Size = new System.Drawing.Size(76, 19);
            this.lblProcessName.TabIndex = 8;
            this.lblProcessName.Text = "製程名稱 :";
            // 
            // txtProcessName
            // 
            this.txtProcessName.Location = new System.Drawing.Point(128, 85);
            this.txtProcessName.Name = "txtProcessName";
            this.txtProcessName.Size = new System.Drawing.Size(485, 27);
            this.txtProcessName.TabIndex = 9;
            // 
            // lblTotalQty
            // 
            this.lblTotalQty.AutoSize = true;
            this.lblTotalQty.Location = new System.Drawing.Point(15, 118);
            this.lblTotalQty.Name = "lblTotalQty";
            this.lblTotalQty.Size = new System.Drawing.Size(76, 19);
            this.lblTotalQty.TabIndex = 10;
            this.lblTotalQty.Text = "工單數量 :";
            // 
            // txtTotalQty
            // 
            this.txtTotalQty.Location = new System.Drawing.Point(128, 115);
            this.txtTotalQty.Name = "txtTotalQty";
            this.txtTotalQty.Size = new System.Drawing.Size(485, 27);
            this.txtTotalQty.TabIndex = 11;
            // 
            // lblRunQty
            // 
            this.lblRunQty.AutoSize = true;
            this.lblRunQty.Location = new System.Drawing.Point(15, 148);
            this.lblRunQty.Name = "lblRunQty";
            this.lblRunQty.Size = new System.Drawing.Size(106, 19);
            this.lblRunQty.TabIndex = 12;
            this.lblRunQty.Text = "工單跑貨片數 :";
            // 
            // txtRunQty
            // 
            this.txtRunQty.Location = new System.Drawing.Point(128, 145);
            this.txtRunQty.Name = "txtRunQty";
            this.txtRunQty.Size = new System.Drawing.Size(175, 27);
            this.txtRunQty.TabIndex = 13;
            // 
            // lblCompletedQty
            // 
            this.lblCompletedQty.AutoSize = true;
            this.lblCompletedQty.Location = new System.Drawing.Point(320, 148);
            this.lblCompletedQty.Name = "lblCompletedQty";
            this.lblCompletedQty.Size = new System.Drawing.Size(91, 19);
            this.lblCompletedQty.TabIndex = 14;
            this.lblCompletedQty.Text = "已完成片數 :";
            // 
            // txtCompletedQty
            // 
            this.txtCompletedQty.BackColor = System.Drawing.Color.WhiteSmoke;
            this.txtCompletedQty.Location = new System.Drawing.Point(438, 145);
            this.txtCompletedQty.Name = "txtCompletedQty";
            this.txtCompletedQty.ReadOnly = true;
            this.txtCompletedQty.Size = new System.Drawing.Size(175, 27);
            this.txtCompletedQty.TabIndex = 15;
            // 
            // lblRecipeId
            // 
            this.lblRecipeId.AutoSize = true;
            this.lblRecipeId.Location = new System.Drawing.Point(15, 178);
            this.lblRecipeId.Name = "lblRecipeId";
            this.lblRecipeId.Size = new System.Drawing.Size(77, 19);
            this.lblRecipeId.TabIndex = 16;
            this.lblRecipeId.Text = "RecipeID :";
            // 
            // txtRecipeId
            // 
            this.txtRecipeId.Location = new System.Drawing.Point(128, 175);
            this.txtRecipeId.Name = "txtRecipeId";
            this.txtRecipeId.Size = new System.Drawing.Size(175, 27);
            this.txtRecipeId.TabIndex = 17;
            // 
            // lblConditionFile
            // 
            this.lblConditionFile.AutoSize = true;
            this.lblConditionFile.Location = new System.Drawing.Point(320, 178);
            this.lblConditionFile.Name = "lblConditionFile";
            this.lblConditionFile.Size = new System.Drawing.Size(76, 19);
            this.lblConditionFile.TabIndex = 18;
            this.lblConditionFile.Text = "條件檔名 :";
            // 
            // txtConditionFile
            // 
            this.txtConditionFile.Location = new System.Drawing.Point(438, 175);
            this.txtConditionFile.Name = "txtConditionFile";
            this.txtConditionFile.Size = new System.Drawing.Size(175, 27);
            this.txtConditionFile.TabIndex = 19;
            // 
            // lblIsTrackedIn
            // 
            this.lblIsTrackedIn.AutoSize = true;
            this.lblIsTrackedIn.Location = new System.Drawing.Point(15, 206);
            this.lblIsTrackedIn.Name = "lblIsTrackedIn";
            this.lblIsTrackedIn.Size = new System.Drawing.Size(91, 19);
            this.lblIsTrackedIn.TabIndex = 20;
            this.lblIsTrackedIn.Text = "是否已進站 :";
            // 
            // txtIsTrackedIn
            // 
            this.txtIsTrackedIn.BackColor = System.Drawing.Color.WhiteSmoke;
            this.txtIsTrackedIn.Location = new System.Drawing.Point(128, 203);
            this.txtIsTrackedIn.Name = "txtIsTrackedIn";
            this.txtIsTrackedIn.ReadOnly = true;
            this.txtIsTrackedIn.Size = new System.Drawing.Size(175, 27);
            this.txtIsTrackedIn.TabIndex = 21;
            // 
            // lblComponentNo
            // 
            this.lblComponentNo.AutoSize = true;
            this.lblComponentNo.Location = new System.Drawing.Point(320, 206);
            this.lblComponentNo.Name = "lblComponentNo";
            this.lblComponentNo.Size = new System.Drawing.Size(119, 19);
            this.lblComponentNo.TabIndex = 22;
            this.lblComponentNo.Text = "ComponentNo :";
            // 
            // txtComponentNo
            // 
            this.txtComponentNo.Location = new System.Drawing.Point(438, 203);
            this.txtComponentNo.Name = "txtComponentNo";
            this.txtComponentNo.Size = new System.Drawing.Size(175, 27);
            this.txtComponentNo.TabIndex = 23;
            // 
            // grpTrackedInList
            // 
            this.grpTrackedInList.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.grpTrackedInList.Controls.Add(this.dgvTrackedIn);
            this.grpTrackedInList.Controls.Add(this.btnRemoveTrackedIn);
            this.grpTrackedInList.Location = new System.Drawing.Point(644, 10);
            this.grpTrackedInList.Name = "grpTrackedInList";
            this.grpTrackedInList.Size = new System.Drawing.Size(295, 235);
            this.grpTrackedInList.TabIndex = 1;
            this.grpTrackedInList.TabStop = false;
            this.grpTrackedInList.Text = "已進站工單清單";
            // 
            // dgvTrackedIn
            // 
            this.dgvTrackedIn.AllowUserToAddRows = false;
            this.dgvTrackedIn.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.dgvTrackedIn.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.dgvTrackedIn.BackgroundColor = System.Drawing.Color.White;
            this.dgvTrackedIn.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvTrackedIn.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colWoNo,
            this.colOther1});
            this.dgvTrackedIn.ContextMenuStrip = this.cmsTrackedIn;
            this.dgvTrackedIn.Location = new System.Drawing.Point(6, 22);
            this.dgvTrackedIn.MultiSelect = false;
            this.dgvTrackedIn.Name = "dgvTrackedIn";
            this.dgvTrackedIn.ReadOnly = true;
            this.dgvTrackedIn.RowHeadersWidth = 51;
            this.dgvTrackedIn.RowTemplate.Height = 25;
            this.dgvTrackedIn.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvTrackedIn.Size = new System.Drawing.Size(283, 171);
            this.dgvTrackedIn.TabIndex = 0;
            // 
            // colWoNo
            // 
            this.colWoNo.HeaderText = "工單號碼(WoNo)";
            this.colWoNo.MinimumWidth = 6;
            this.colWoNo.Name = "colWoNo";
            this.colWoNo.ReadOnly = true;
            // 
            // colOther1
            // 
            this.colOther1.HeaderText = "卡匣號碼(CassetteId)";
            this.colOther1.MinimumWidth = 6;
            this.colOther1.Name = "colOther1";
            this.colOther1.ReadOnly = true;
            // 
            // cmsTrackedIn
            // 
            this.cmsTrackedIn.ImageScalingSize = new System.Drawing.Size(20, 20);
            this.cmsTrackedIn.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.tsmiRemoveTrackedIn});
            this.cmsTrackedIn.Name = "cmsTrackedIn";
            this.cmsTrackedIn.Size = new System.Drawing.Size(254, 28);
            // 
            // tsmiRemoveTrackedIn
            // 
            this.tsmiRemoveTrackedIn.Name = "tsmiRemoveTrackedIn";
            this.tsmiRemoveTrackedIn.Size = new System.Drawing.Size(253, 24);
            this.tsmiRemoveTrackedIn.Text = "強制移除此工單(解除進站)";
            // 
            // btnRemoveTrackedIn
            // 
            this.btnRemoveTrackedIn.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right)));
            this.btnRemoveTrackedIn.Location = new System.Drawing.Point(145, 199);
            this.btnRemoveTrackedIn.Name = "btnRemoveTrackedIn";
            this.btnRemoveTrackedIn.Size = new System.Drawing.Size(144, 28);
            this.btnRemoveTrackedIn.TabIndex = 1;
            this.btnRemoveTrackedIn.Text = "移除選取工單";
            this.btnRemoveTrackedIn.UseVisualStyleBackColor = true;
            // 
            // measurementPanel
            // 
            this.measurementPanel.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.measurementPanel.Font = new System.Drawing.Font("微軟正黑體", 10F);
            this.measurementPanel.Location = new System.Drawing.Point(10, 252);
            this.measurementPanel.Name = "measurementPanel";
            this.measurementPanel.Size = new System.Drawing.Size(929, 262);
            this.measurementPanel.TabIndex = 4;
            // 
            // grpOpcStatus
            // 
            this.grpOpcStatus.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.grpOpcStatus.Controls.Add(this.lblOpcConn);
            this.grpOpcStatus.Controls.Add(this.lblMachineState);
            this.grpOpcStatus.Controls.Add(this.lblProgress);
            this.grpOpcStatus.Controls.Add(this.lblActivePrg);
            this.grpOpcStatus.Controls.Add(this.pnlLampGreen);
            this.grpOpcStatus.Controls.Add(this.lblLampGreen);
            this.grpOpcStatus.Controls.Add(this.pnlLampYellow);
            this.grpOpcStatus.Controls.Add(this.lblLampYellow);
            this.grpOpcStatus.Controls.Add(this.pnlLampRed);
            this.grpOpcStatus.Controls.Add(this.lblLampRed);
            this.grpOpcStatus.Controls.Add(this.btnModeLocal);
            this.grpOpcStatus.Controls.Add(this.btnModeSemiAuto);
            this.grpOpcStatus.Controls.Add(this.btnModeAuto);
            this.grpOpcStatus.Controls.Add(this.btnStartSchedule);
            this.grpOpcStatus.Controls.Add(this.btnOpenSimulator);
            this.grpOpcStatus.Controls.Add(this.lblManualProgramPath);
            this.grpOpcStatus.Controls.Add(this.txtManualProgramPath);
            this.grpOpcStatus.Controls.Add(this.btnBrowseProgramPath);
            this.grpOpcStatus.Controls.Add(this.btnClearProgramPath);
            this.grpOpcStatus.Location = new System.Drawing.Point(10, 520);
            this.grpOpcStatus.Name = "grpOpcStatus";
            this.grpOpcStatus.Size = new System.Drawing.Size(929, 210);
            this.grpOpcStatus.TabIndex = 2;
            this.grpOpcStatus.TabStop = false;
            this.grpOpcStatus.Text = "三菱雷射機狀態與控制 (OPC UA)";
            // 
            // lblOpcConn
            // 
            this.lblOpcConn.AutoSize = true;
            this.lblOpcConn.Font = new System.Drawing.Font("微軟正黑體", 10F, System.Drawing.FontStyle.Bold);
            this.lblOpcConn.Location = new System.Drawing.Point(20, 28);
            this.lblOpcConn.Name = "lblOpcConn";
            this.lblOpcConn.Size = new System.Drawing.Size(143, 22);
            this.lblOpcConn.TabIndex = 0;
            this.lblOpcConn.Text = "OPC 連線: 離線中";
            // 
            // lblMachineState
            // 
            this.lblMachineState.AutoSize = true;
            this.lblMachineState.Font = new System.Drawing.Font("微軟正黑體", 10F, System.Drawing.FontStyle.Bold);
            this.lblMachineState.Location = new System.Drawing.Point(290, 28);
            this.lblMachineState.Name = "lblMachineState";
            this.lblMachineState.Size = new System.Drawing.Size(188, 22);
            this.lblMachineState.TabIndex = 1;
            this.lblMachineState.Text = "機台狀態代碼: 尚未讀取";
            // 
            // lblProgress
            // 
            this.lblProgress.AutoSize = true;
            this.lblProgress.Font = new System.Drawing.Font("微軟正黑體", 10F);
            this.lblProgress.Location = new System.Drawing.Point(510, 28);
            this.lblProgress.Name = "lblProgress";
            this.lblProgress.Size = new System.Drawing.Size(154, 22);
            this.lblProgress.TabIndex = 2;
            this.lblProgress.Text = "加工計數: 尚未讀取";
            // 
            // lblActivePrg
            // 
            this.lblActivePrg.AutoEllipsis = true;
            this.lblActivePrg.Location = new System.Drawing.Point(20, 50);
            this.lblActivePrg.Name = "lblActivePrg";
            this.lblActivePrg.Size = new System.Drawing.Size(680, 20);
            this.lblActivePrg.TabIndex = 3;
            this.lblActivePrg.Text = "目前加工程式: 尚未讀取";
            // 
            // pnlLampGreen
            // 
            this.pnlLampGreen.BackColor = System.Drawing.Color.DarkGreen;
            this.pnlLampGreen.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.pnlLampGreen.Location = new System.Drawing.Point(20, 72);
            this.pnlLampGreen.Name = "pnlLampGreen";
            this.pnlLampGreen.Size = new System.Drawing.Size(24, 24);
            this.pnlLampGreen.TabIndex = 4;
            // 
            // lblLampGreen
            // 
            this.lblLampGreen.AutoSize = true;
            this.lblLampGreen.Location = new System.Drawing.Point(50, 76);
            this.lblLampGreen.Name = "lblLampGreen";
            this.lblLampGreen.Size = new System.Drawing.Size(143, 19);
            this.lblLampGreen.TabIndex = 5;
            this.lblLampGreen.Text = "綠燈 (伺服ON/運行)";
            // 
            // pnlLampYellow
            // 
            this.pnlLampYellow.BackColor = System.Drawing.Color.DarkGoldenrod;
            this.pnlLampYellow.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.pnlLampYellow.Location = new System.Drawing.Point(210, 72);
            this.pnlLampYellow.Name = "pnlLampYellow";
            this.pnlLampYellow.Size = new System.Drawing.Size(24, 24);
            this.pnlLampYellow.TabIndex = 6;
            // 
            // lblLampYellow
            // 
            this.lblLampYellow.AutoSize = true;
            this.lblLampYellow.Location = new System.Drawing.Point(240, 76);
            this.lblLampYellow.Name = "lblLampYellow";
            this.lblLampYellow.Size = new System.Drawing.Size(152, 19);
            this.lblLampYellow.TabIndex = 7;
            this.lblLampYellow.Text = "黃燈 (待機/BeamON)";
            // 
            // pnlLampRed
            // 
            this.pnlLampRed.BackColor = System.Drawing.Color.DarkRed;
            this.pnlLampRed.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.pnlLampRed.Location = new System.Drawing.Point(420, 72);
            this.pnlLampRed.Name = "pnlLampRed";
            this.pnlLampRed.Size = new System.Drawing.Size(24, 24);
            this.pnlLampRed.TabIndex = 8;
            // 
            // lblLampRed
            // 
            this.lblLampRed.AutoSize = true;
            this.lblLampRed.Location = new System.Drawing.Point(450, 76);
            this.lblLampRed.Name = "lblLampRed";
            this.lblLampRed.Size = new System.Drawing.Size(119, 19);
            this.lblLampRed.TabIndex = 9;
            this.lblLampRed.Text = "紅燈 (警報/異常)";
            // 
            // btnModeLocal
            // 
            this.btnModeLocal.Location = new System.Drawing.Point(20, 115);
            this.btnModeLocal.Name = "btnModeLocal";
            this.btnModeLocal.Size = new System.Drawing.Size(105, 36);
            this.btnModeLocal.TabIndex = 10;
            this.btnModeLocal.Text = "Local 模式";
            this.btnModeLocal.UseVisualStyleBackColor = true;
            // 
            // btnModeSemiAuto
            // 
            this.btnModeSemiAuto.Location = new System.Drawing.Point(135, 115);
            this.btnModeSemiAuto.Name = "btnModeSemiAuto";
            this.btnModeSemiAuto.Size = new System.Drawing.Size(125, 36);
            this.btnModeSemiAuto.TabIndex = 11;
            this.btnModeSemiAuto.Text = "Semi-Auto 模式";
            this.btnModeSemiAuto.UseVisualStyleBackColor = true;
            // 
            // btnModeAuto
            // 
            this.btnModeAuto.Location = new System.Drawing.Point(270, 115);
            this.btnModeAuto.Name = "btnModeAuto";
            this.btnModeAuto.Size = new System.Drawing.Size(105, 36);
            this.btnModeAuto.TabIndex = 12;
            this.btnModeAuto.Text = "Auto 模式";
            this.btnModeAuto.UseVisualStyleBackColor = true;
            // 
            // btnStartSchedule
            // 
            this.btnStartSchedule.BackColor = System.Drawing.Color.PaleGreen;
            this.btnStartSchedule.Location = new System.Drawing.Point(385, 115);
            this.btnStartSchedule.Name = "btnStartSchedule";
            this.btnStartSchedule.Size = new System.Drawing.Size(135, 36);
            this.btnStartSchedule.TabIndex = 13;
            this.btnStartSchedule.Text = "啟動連續運轉";
            this.btnStartSchedule.UseVisualStyleBackColor = false;
            // 
            // btnOpenSimulator
            // 
            this.btnOpenSimulator.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnOpenSimulator.BackColor = System.Drawing.Color.LightSkyBlue;
            this.btnOpenSimulator.Font = new System.Drawing.Font("微軟正黑體", 9F, System.Drawing.FontStyle.Bold);
            this.btnOpenSimulator.Location = new System.Drawing.Point(711, 20);
            this.btnOpenSimulator.Name = "btnOpenSimulator";
            this.btnOpenSimulator.Size = new System.Drawing.Size(198, 34);
            this.btnOpenSimulator.TabIndex = 14;
            this.btnOpenSimulator.Text = "開啟機台模擬器 (OPC)";
            this.btnOpenSimulator.UseVisualStyleBackColor = false;
            // 
            // lblManualProgramPath
            // 
            this.lblManualProgramPath.AutoSize = true;
            this.lblManualProgramPath.Location = new System.Drawing.Point(20, 172);
            this.lblManualProgramPath.Name = "lblManualProgramPath";
            this.lblManualProgramPath.Size = new System.Drawing.Size(136, 19);
            this.lblManualProgramPath.TabIndex = 15;
            this.lblManualProgramPath.Text = "手動加工程式路徑 :";
            // 
            // txtManualProgramPath
            // 
            this.txtManualProgramPath.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.txtManualProgramPath.Location = new System.Drawing.Point(170, 169);
            this.txtManualProgramPath.Name = "txtManualProgramPath";
            this.txtManualProgramPath.Size = new System.Drawing.Size(554, 27);
            this.txtManualProgramPath.TabIndex = 16;
            // 
            // btnBrowseProgramPath
            // 
            this.btnBrowseProgramPath.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnBrowseProgramPath.Location = new System.Drawing.Point(734, 167);
            this.btnBrowseProgramPath.Name = "btnBrowseProgramPath";
            this.btnBrowseProgramPath.Size = new System.Drawing.Size(80, 27);
            this.btnBrowseProgramPath.TabIndex = 17;
            this.btnBrowseProgramPath.Text = "瀏覽...";
            this.btnBrowseProgramPath.UseVisualStyleBackColor = true;
            // 
            // btnClearProgramPath
            // 
            this.btnClearProgramPath.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnClearProgramPath.Location = new System.Drawing.Point(824, 167);
            this.btnClearProgramPath.Name = "btnClearProgramPath";
            this.btnClearProgramPath.Size = new System.Drawing.Size(80, 27);
            this.btnClearProgramPath.TabIndex = 18;
            this.btnClearProgramPath.Text = "清除";
            this.btnClearProgramPath.UseVisualStyleBackColor = true;
            // 
            // grpOrderActions
            // 
            this.grpOrderActions.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.grpOrderActions.Controls.Add(this.btnTrackIn);
            this.grpOrderActions.Controls.Add(this.btnTrackOut);
            this.grpOrderActions.Controls.Add(this.btnChangeUser);
            this.grpOrderActions.Controls.Add(this.btnClearOrder);
            this.grpOrderActions.Controls.Add(this.lblMachineRecipeStatus);
            this.grpOrderActions.Location = new System.Drawing.Point(949, 10);
            this.grpOrderActions.Name = "grpOrderActions";
            this.grpOrderActions.Size = new System.Drawing.Size(165, 720);
            this.grpOrderActions.TabIndex = 4;
            this.grpOrderActions.TabStop = false;
            this.grpOrderActions.Text = "工單作業";
            // 
            // btnTrackIn
            // 
            this.btnTrackIn.BackColor = System.Drawing.Color.LightSteelBlue;
            this.btnTrackIn.Font = new System.Drawing.Font("微軟正黑體", 10F, System.Drawing.FontStyle.Bold);
            this.btnTrackIn.Location = new System.Drawing.Point(15, 30);
            this.btnTrackIn.Name = "btnTrackIn";
            this.btnTrackIn.Size = new System.Drawing.Size(135, 42);
            this.btnTrackIn.TabIndex = 0;
            this.btnTrackIn.Text = "工單進站";
            this.btnTrackIn.UseVisualStyleBackColor = false;
            // 
            // btnTrackOut
            // 
            this.btnTrackOut.BackColor = System.Drawing.Color.LightSkyBlue;
            this.btnTrackOut.Font = new System.Drawing.Font("微軟正黑體", 10F, System.Drawing.FontStyle.Bold);
            this.btnTrackOut.Location = new System.Drawing.Point(15, 85);
            this.btnTrackOut.Name = "btnTrackOut";
            this.btnTrackOut.Size = new System.Drawing.Size(135, 42);
            this.btnTrackOut.TabIndex = 1;
            this.btnTrackOut.Text = "工單出站";
            this.btnTrackOut.UseVisualStyleBackColor = false;
            // 
            // btnChangeUser
            // 
            this.btnChangeUser.Location = new System.Drawing.Point(15, 160);
            this.btnChangeUser.Name = "btnChangeUser";
            this.btnChangeUser.Size = new System.Drawing.Size(135, 36);
            this.btnChangeUser.TabIndex = 2;
            this.btnChangeUser.Text = "更換人員";
            this.btnChangeUser.UseVisualStyleBackColor = true;
            // 
            // btnClearOrder
            // 
            this.btnClearOrder.Location = new System.Drawing.Point(15, 205);
            this.btnClearOrder.Name = "btnClearOrder";
            this.btnClearOrder.Size = new System.Drawing.Size(135, 36);
            this.btnClearOrder.TabIndex = 3;
            this.btnClearOrder.Text = "清除";
            this.btnClearOrder.UseVisualStyleBackColor = true;
            //
            // lblMachineRecipeStatus
            //
            this.lblMachineRecipeStatus.BackColor = System.Drawing.Color.Khaki;
            this.lblMachineRecipeStatus.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.lblMachineRecipeStatus.Font = new System.Drawing.Font("微軟正黑體", 12F, System.Drawing.FontStyle.Bold);
            this.lblMachineRecipeStatus.ForeColor = System.Drawing.Color.Black;
            this.lblMachineRecipeStatus.Location = new System.Drawing.Point(8, 258);
            this.lblMachineRecipeStatus.Name = "lblMachineRecipeStatus";
            this.lblMachineRecipeStatus.Padding = new System.Windows.Forms.Padding(4);
            this.lblMachineRecipeStatus.Size = new System.Drawing.Size(149, 170);
            this.lblMachineRecipeStatus.TabIndex = 4;
            this.lblMachineRecipeStatus.Text = "請到機台面板輸入 LotID";
            this.lblMachineRecipeStatus.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.lblMachineRecipeStatus.Visible = false;
            //
            // tabEquipment
            // 
            this.tabEquipment.Controls.Add(this.grpAlarmList);
            this.tabEquipment.Location = new System.Drawing.Point(4, 28);
            this.tabEquipment.Name = "tabEquipment";
            this.tabEquipment.Padding = new System.Windows.Forms.Padding(3);
            this.tabEquipment.Size = new System.Drawing.Size(1132, 468);
            this.tabEquipment.TabIndex = 1;
            this.tabEquipment.Text = "設備警報";
            this.tabEquipment.UseVisualStyleBackColor = true;
            // 
            // grpAlarmList
            // 
            this.grpAlarmList.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.grpAlarmList.Controls.Add(this.dgvAlarms);
            this.grpAlarmList.Controls.Add(this.lblAlarmReadFailed);
            this.grpAlarmList.Location = new System.Drawing.Point(15, 15);
            this.grpAlarmList.Name = "grpAlarmList";
            this.grpAlarmList.Size = new System.Drawing.Size(1095, 440);
            this.grpAlarmList.TabIndex = 0;
            this.grpAlarmList.TabStop = false;
            this.grpAlarmList.Text = "當前活躍警報清單 (Active Alarms 000~009)";
            // 
            // dgvAlarms
            // 
            this.dgvAlarms.AllowUserToAddRows = false;
            this.dgvAlarms.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.dgvAlarms.BackgroundColor = System.Drawing.Color.White;
            this.dgvAlarms.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvAlarms.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colAlarmCode,
            this.colAlarmMsg,
            this.colAlarmType,
            this.colAlarmTime});
            this.dgvAlarms.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvAlarms.Location = new System.Drawing.Point(3, 53);
            this.dgvAlarms.Name = "dgvAlarms";
            this.dgvAlarms.ReadOnly = true;
            this.dgvAlarms.RowHeadersWidth = 51;
            this.dgvAlarms.RowTemplate.Height = 25;
            this.dgvAlarms.Size = new System.Drawing.Size(1089, 384);
            this.dgvAlarms.TabIndex = 0;
            // 
            // colAlarmCode
            // 
            this.colAlarmCode.HeaderText = "警報代碼";
            this.colAlarmCode.MinimumWidth = 6;
            this.colAlarmCode.Name = "colAlarmCode";
            this.colAlarmCode.ReadOnly = true;
            // 
            // colAlarmMsg
            // 
            this.colAlarmMsg.HeaderText = "警報訊息內容";
            this.colAlarmMsg.MinimumWidth = 6;
            this.colAlarmMsg.Name = "colAlarmMsg";
            this.colAlarmMsg.ReadOnly = true;
            // 
            // colAlarmType
            // 
            this.colAlarmType.HeaderText = "等級";
            this.colAlarmType.MinimumWidth = 6;
            this.colAlarmType.Name = "colAlarmType";
            this.colAlarmType.ReadOnly = true;
            // 
            // colAlarmTime
            // 
            this.colAlarmTime.HeaderText = "偵測時間";
            this.colAlarmTime.MinimumWidth = 6;
            this.colAlarmTime.Name = "colAlarmTime";
            this.colAlarmTime.ReadOnly = true;
            // 
            // lblAlarmReadFailed
            // 
            this.lblAlarmReadFailed.BackColor = System.Drawing.Color.MistyRose;
            this.lblAlarmReadFailed.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblAlarmReadFailed.Font = new System.Drawing.Font("微軟正黑體", 10F, System.Drawing.FontStyle.Bold);
            this.lblAlarmReadFailed.ForeColor = System.Drawing.Color.DarkRed;
            this.lblAlarmReadFailed.Location = new System.Drawing.Point(3, 23);
            this.lblAlarmReadFailed.Name = "lblAlarmReadFailed";
            this.lblAlarmReadFailed.Size = new System.Drawing.Size(1089, 30);
            this.lblAlarmReadFailed.TabIndex = 1;
            this.lblAlarmReadFailed.Text = "警報讀取失敗，清單不可作為依據";
            this.lblAlarmReadFailed.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // tabLiveValues
            // 
            this.tabLiveValues.Controls.Add(this.dgvLiveValues);
            this.tabLiveValues.Controls.Add(this.pnlLiveTop);
            this.tabLiveValues.Location = new System.Drawing.Point(4, 28);
            this.tabLiveValues.Name = "tabLiveValues";
            this.tabLiveValues.Padding = new System.Windows.Forms.Padding(3);
            this.tabLiveValues.Size = new System.Drawing.Size(1132, 468);
            this.tabLiveValues.TabIndex = 2;
            this.tabLiveValues.Text = "OPC 即時讀值";
            this.tabLiveValues.UseVisualStyleBackColor = true;
            // 
            // dgvLiveValues
            // 
            this.dgvLiveValues.AllowUserToAddRows = false;
            this.dgvLiveValues.AllowUserToDeleteRows = false;
            this.dgvLiveValues.AllowUserToResizeRows = false;
            this.dgvLiveValues.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.dgvLiveValues.BackgroundColor = System.Drawing.Color.White;
            this.dgvLiveValues.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvLiveValues.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colLiveTag,
            this.colLiveValue,
            this.colLiveMeaning,
            this.colLiveResult,
            this.colLiveTime,
            this.colLiveError});
            this.dgvLiveValues.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvLiveValues.Location = new System.Drawing.Point(3, 43);
            this.dgvLiveValues.Name = "dgvLiveValues";
            this.dgvLiveValues.ReadOnly = true;
            this.dgvLiveValues.RowHeadersVisible = false;
            this.dgvLiveValues.RowHeadersWidth = 51;
            this.dgvLiveValues.RowTemplate.Height = 25;
            this.dgvLiveValues.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvLiveValues.Size = new System.Drawing.Size(1126, 422);
            this.dgvLiveValues.TabIndex = 1;
            // 
            // colLiveTag
            // 
            this.colLiveTag.FillWeight = 185F;
            this.colLiveTag.HeaderText = "項目";
            this.colLiveTag.MinimumWidth = 6;
            this.colLiveTag.Name = "colLiveTag";
            this.colLiveTag.ReadOnly = true;
            this.colLiveTag.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colLiveValue
            // 
            this.colLiveValue.FillWeight = 110F;
            this.colLiveValue.HeaderText = "目前值";
            this.colLiveValue.MinimumWidth = 6;
            this.colLiveValue.Name = "colLiveValue";
            this.colLiveValue.ReadOnly = true;
            this.colLiveValue.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colLiveMeaning
            // 
            this.colLiveMeaning.FillWeight = 120F;
            this.colLiveMeaning.HeaderText = "說明";
            this.colLiveMeaning.MinimumWidth = 6;
            this.colLiveMeaning.Name = "colLiveMeaning";
            this.colLiveMeaning.ReadOnly = true;
            this.colLiveMeaning.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colLiveResult
            // 
            this.colLiveResult.FillWeight = 50F;
            this.colLiveResult.HeaderText = "結果";
            this.colLiveResult.MinimumWidth = 6;
            this.colLiveResult.Name = "colLiveResult";
            this.colLiveResult.ReadOnly = true;
            this.colLiveResult.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colLiveTime
            // 
            this.colLiveTime.FillWeight = 60F;
            this.colLiveTime.HeaderText = "最後成功時間";
            this.colLiveTime.MinimumWidth = 6;
            this.colLiveTime.Name = "colLiveTime";
            this.colLiveTime.ReadOnly = true;
            this.colLiveTime.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colLiveError
            // 
            this.colLiveError.FillWeight = 110F;
            this.colLiveError.HeaderText = "錯誤";
            this.colLiveError.MinimumWidth = 6;
            this.colLiveError.Name = "colLiveError";
            this.colLiveError.ReadOnly = true;
            this.colLiveError.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // pnlLiveTop
            // 
            this.pnlLiveTop.Controls.Add(this.btnExportLiveValues);
            this.pnlLiveTop.Controls.Add(this.lblLiveSummary);
            this.pnlLiveTop.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlLiveTop.Location = new System.Drawing.Point(3, 3);
            this.pnlLiveTop.Name = "pnlLiveTop";
            this.pnlLiveTop.Size = new System.Drawing.Size(1126, 40);
            this.pnlLiveTop.TabIndex = 0;
            // 
            // btnExportLiveValues
            // 
            this.btnExportLiveValues.Location = new System.Drawing.Point(5, 4);
            this.btnExportLiveValues.Name = "btnExportLiveValues";
            this.btnExportLiveValues.Size = new System.Drawing.Size(160, 32);
            this.btnExportLiveValues.TabIndex = 0;
            this.btnExportLiveValues.Text = "匯出目前讀值";
            this.btnExportLiveValues.UseVisualStyleBackColor = true;
            // 
            // lblLiveSummary
            // 
            this.lblLiveSummary.AutoSize = true;
            this.lblLiveSummary.Location = new System.Drawing.Point(180, 11);
            this.lblLiveSummary.Name = "lblLiveSummary";
            this.lblLiveSummary.Size = new System.Drawing.Size(69, 19);
            this.lblLiveSummary.TabIndex = 1;
            this.lblLiveSummary.Text = "尚未讀取";
            // 
            // tabItTest
            // 
            this.tabItTest.Controls.Add(this.grpTestActions);
            this.tabItTest.Controls.Add(this.grpRecipeTest);
            this.tabItTest.Controls.Add(this.grpLog);
            this.tabItTest.Location = new System.Drawing.Point(4, 28);
            this.tabItTest.Name = "tabItTest";
            this.tabItTest.Padding = new System.Windows.Forms.Padding(3);
            this.tabItTest.Size = new System.Drawing.Size(1132, 468);
            this.tabItTest.TabIndex = 3;
            this.tabItTest.Text = "IT 測試";
            this.tabItTest.UseVisualStyleBackColor = true;
            // 
            // grpTestActions
            // 
            this.grpTestActions.Controls.Add(this.btnTestAlive);
            this.grpTestActions.Controls.Add(this.btnTestProcessData);
            this.grpTestActions.Controls.Add(this.btnTestAlarmStart);
            this.grpTestActions.Controls.Add(this.btnTestAlarmEnd);
            this.grpTestActions.Controls.Add(this.btnClearLogs);
            this.grpTestActions.Location = new System.Drawing.Point(15, 8);
            this.grpTestActions.Name = "grpTestActions";
            this.grpTestActions.Size = new System.Drawing.Size(1095, 62);
            this.grpTestActions.TabIndex = 0;
            this.grpTestActions.TabStop = false;
            this.grpTestActions.Text = "MQTT 通訊測試與模擬工具";
            // 
            // btnTestAlive
            // 
            this.btnTestAlive.Location = new System.Drawing.Point(15, 24);
            this.btnTestAlive.Name = "btnTestAlive";
            this.btnTestAlive.Size = new System.Drawing.Size(185, 30);
            this.btnTestAlive.TabIndex = 0;
            this.btnTestAlive.Text = "測試存活檢測 (AreYouThere)";
            this.btnTestAlive.UseVisualStyleBackColor = true;
            // 
            // btnTestProcessData
            // 
            this.btnTestProcessData.Location = new System.Drawing.Point(210, 24);
            this.btnTestProcessData.Name = "btnTestProcessData";
            this.btnTestProcessData.Size = new System.Drawing.Size(155, 30);
            this.btnTestProcessData.TabIndex = 1;
            this.btnTestProcessData.Text = "模擬製程資料上報";
            this.btnTestProcessData.UseVisualStyleBackColor = true;
            // 
            // btnTestAlarmStart
            // 
            this.btnTestAlarmStart.Location = new System.Drawing.Point(375, 24);
            this.btnTestAlarmStart.Name = "btnTestAlarmStart";
            this.btnTestAlarmStart.Size = new System.Drawing.Size(155, 30);
            this.btnTestAlarmStart.TabIndex = 2;
            this.btnTestAlarmStart.Text = "模擬警報發生 (Start)";
            this.btnTestAlarmStart.UseVisualStyleBackColor = true;
            // 
            // btnTestAlarmEnd
            // 
            this.btnTestAlarmEnd.Location = new System.Drawing.Point(540, 24);
            this.btnTestAlarmEnd.Name = "btnTestAlarmEnd";
            this.btnTestAlarmEnd.Size = new System.Drawing.Size(155, 30);
            this.btnTestAlarmEnd.TabIndex = 3;
            this.btnTestAlarmEnd.Text = "模擬警報解除 (End)";
            this.btnTestAlarmEnd.UseVisualStyleBackColor = true;
            // 
            // btnClearLogs
            // 
            this.btnClearLogs.Location = new System.Drawing.Point(705, 24);
            this.btnClearLogs.Name = "btnClearLogs";
            this.btnClearLogs.Size = new System.Drawing.Size(115, 30);
            this.btnClearLogs.TabIndex = 4;
            this.btnClearLogs.Text = "清空通訊日誌";
            this.btnClearLogs.UseVisualStyleBackColor = true;
            // 
            // grpRecipeTest
            // 
            this.grpRecipeTest.Controls.Add(this.chkEnableTestRecipe);
            this.grpRecipeTest.Controls.Add(this.btnTriggerHandshakeNow);
            this.grpRecipeTest.Controls.Add(this.btnClearTestRecipe);
            this.grpRecipeTest.Controls.Add(this.lblTestHandshakeStatus);
            this.grpRecipeTest.Controls.Add(this.lblTestPrg);
            this.grpRecipeTest.Controls.Add(this.txtTestPrg);
            this.grpRecipeTest.Controls.Add(this.btnBrowseTestPrg);
            this.grpRecipeTest.Controls.Add(this.lblTestCnd);
            this.grpRecipeTest.Controls.Add(this.txtTestCnd);
            this.grpRecipeTest.Controls.Add(this.lblTestSheet);
            this.grpRecipeTest.Controls.Add(this.nudTestSheet);
            this.grpRecipeTest.Location = new System.Drawing.Point(15, 74);
            this.grpRecipeTest.Name = "grpRecipeTest";
            this.grpRecipeTest.Size = new System.Drawing.Size(1095, 92);
            this.grpRecipeTest.TabIndex = 1;
            this.grpRecipeTest.TabStop = false;
            this.grpRecipeTest.Text = "雷射機原廠配方交握測試 (GetRecipe.Req 響應測試)";
            // 
            // chkEnableTestRecipe
            // 
            this.chkEnableTestRecipe.AutoSize = true;
            this.chkEnableTestRecipe.Font = new System.Drawing.Font("微軟正黑體", 9F, System.Drawing.FontStyle.Bold);
            this.chkEnableTestRecipe.Location = new System.Drawing.Point(15, 23);
            this.chkEnableTestRecipe.Name = "chkEnableTestRecipe";
            this.chkEnableTestRecipe.Size = new System.Drawing.Size(522, 23);
            this.chkEnableTestRecipe.TabIndex = 0;
            this.chkEnableTestRecipe.Text = "啟用測試配方覆蓋 (當收到機台 GetRecipe.Req 時優先使用以下設定交握)";
            this.chkEnableTestRecipe.UseVisualStyleBackColor = true;
            // 
            // btnTriggerHandshakeNow
            // 
            this.btnTriggerHandshakeNow.BackColor = System.Drawing.Color.LightSkyBlue;
            this.btnTriggerHandshakeNow.Font = new System.Drawing.Font("微軟正黑體", 9F, System.Drawing.FontStyle.Bold);
            this.btnTriggerHandshakeNow.Location = new System.Drawing.Point(563, 20);
            this.btnTriggerHandshakeNow.Name = "btnTriggerHandshakeNow";
            this.btnTriggerHandshakeNow.Size = new System.Drawing.Size(165, 28);
            this.btnTriggerHandshakeNow.TabIndex = 1;
            this.btnTriggerHandshakeNow.Text = "立即手動發送交握";
            this.btnTriggerHandshakeNow.UseVisualStyleBackColor = false;
            // 
            // btnClearTestRecipe
            // 
            this.btnClearTestRecipe.Location = new System.Drawing.Point(734, 20);
            this.btnClearTestRecipe.Name = "btnClearTestRecipe";
            this.btnClearTestRecipe.Size = new System.Drawing.Size(85, 28);
            this.btnClearTestRecipe.TabIndex = 2;
            this.btnClearTestRecipe.Text = "清除設定";
            this.btnClearTestRecipe.UseVisualStyleBackColor = true;
            // 
            // lblTestHandshakeStatus
            // 
            this.lblTestHandshakeStatus.AutoSize = true;
            this.lblTestHandshakeStatus.Font = new System.Drawing.Font("微軟正黑體", 9F, System.Drawing.FontStyle.Bold);
            this.lblTestHandshakeStatus.ForeColor = System.Drawing.Color.DarkSlateBlue;
            this.lblTestHandshakeStatus.Location = new System.Drawing.Point(834, 25);
            this.lblTestHandshakeStatus.Name = "lblTestHandshakeStatus";
            this.lblTestHandshakeStatus.Size = new System.Drawing.Size(199, 19);
            this.lblTestHandshakeStatus.TabIndex = 3;
            this.lblTestHandshakeStatus.Text = "交握狀態: 待命中 (等待 Req)";
            // 
            // lblTestPrg
            // 
            this.lblTestPrg.AutoSize = true;
            this.lblTestPrg.Location = new System.Drawing.Point(15, 57);
            this.lblTestPrg.Name = "lblTestPrg";
            this.lblTestPrg.Size = new System.Drawing.Size(108, 19);
            this.lblTestPrg.TabIndex = 4;
            this.lblTestPrg.Text = "程式檔名/路徑:";
            // 
            // txtTestPrg
            // 
            this.txtTestPrg.Location = new System.Drawing.Point(129, 52);
            this.txtTestPrg.Name = "txtTestPrg";
            this.txtTestPrg.Size = new System.Drawing.Size(260, 27);
            this.txtTestPrg.TabIndex = 5;
            this.txtTestPrg.Text = "5PCS_MHUN12AD01SG1-A-A0";
            // 
            // btnBrowseTestPrg
            // 
            this.btnBrowseTestPrg.Location = new System.Drawing.Point(395, 52);
            this.btnBrowseTestPrg.Name = "btnBrowseTestPrg";
            this.btnBrowseTestPrg.Size = new System.Drawing.Size(65, 27);
            this.btnBrowseTestPrg.TabIndex = 6;
            this.btnBrowseTestPrg.Text = "瀏覽...";
            this.btnBrowseTestPrg.UseVisualStyleBackColor = true;
            // 
            // lblTestCnd
            // 
            this.lblTestCnd.AutoSize = true;
            this.lblTestCnd.Location = new System.Drawing.Point(474, 57);
            this.lblTestCnd.Name = "lblTestCnd";
            this.lblTestCnd.Size = new System.Drawing.Size(87, 19);
            this.lblTestCnd.TabIndex = 7;
            this.lblTestCnd.Text = "加工條件檔:";
            // 
            // txtTestCnd
            // 
            this.txtTestCnd.Location = new System.Drawing.Point(567, 52);
            this.txtTestCnd.Name = "txtTestCnd";
            this.txtTestCnd.Size = new System.Drawing.Size(120, 27);
            this.txtTestCnd.TabIndex = 8;
            this.txtTestCnd.Text = "*****";
            // 
            // lblTestSheet
            // 
            this.lblTestSheet.AutoSize = true;
            this.lblTestSheet.Location = new System.Drawing.Point(717, 57);
            this.lblTestSheet.Name = "lblTestSheet";
            this.lblTestSheet.Size = new System.Drawing.Size(72, 19);
            this.lblTestSheet.TabIndex = 9;
            this.lblTestSheet.Text = "加工片數:";
            // 
            // nudTestSheet
            // 
            this.nudTestSheet.Location = new System.Drawing.Point(795, 52);
            this.nudTestSheet.Maximum = new decimal(new int[] {
            9999,
            0,
            0,
            0});
            this.nudTestSheet.Minimum = new decimal(new int[] {
            1,
            0,
            0,
            0});
            this.nudTestSheet.Name = "nudTestSheet";
            this.nudTestSheet.Size = new System.Drawing.Size(70, 27);
            this.nudTestSheet.TabIndex = 10;
            this.nudTestSheet.Value = new decimal(new int[] {
            5,
            0,
            0,
            0});
            // 
            // grpLog
            // 
            this.grpLog.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.grpLog.Controls.Add(this.dgvMqttLogs);
            this.grpLog.Location = new System.Drawing.Point(15, 172);
            this.grpLog.Name = "grpLog";
            this.grpLog.Size = new System.Drawing.Size(1095, 292);
            this.grpLog.TabIndex = 2;
            this.grpLog.TabStop = false;
            this.grpLog.Text = "MQTT 即時封包監聽紀錄";
            // 
            // dgvMqttLogs
            // 
            this.dgvMqttLogs.AllowUserToAddRows = false;
            this.dgvMqttLogs.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.dgvMqttLogs.BackgroundColor = System.Drawing.Color.White;
            this.dgvMqttLogs.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvMqttLogs.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colLogTime,
            this.colLogDir,
            this.colLogTopic,
            this.colLogPayload});
            this.dgvMqttLogs.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvMqttLogs.Location = new System.Drawing.Point(3, 23);
            this.dgvMqttLogs.Name = "dgvMqttLogs";
            this.dgvMqttLogs.ReadOnly = true;
            this.dgvMqttLogs.RowHeadersWidth = 51;
            this.dgvMqttLogs.RowTemplate.Height = 25;
            this.dgvMqttLogs.Size = new System.Drawing.Size(1089, 266);
            this.dgvMqttLogs.TabIndex = 0;
            // 
            // colLogTime
            // 
            this.colLogTime.HeaderText = "時間";
            this.colLogTime.MinimumWidth = 6;
            this.colLogTime.Name = "colLogTime";
            this.colLogTime.ReadOnly = true;
            // 
            // colLogDir
            // 
            this.colLogDir.HeaderText = "方向";
            this.colLogDir.MinimumWidth = 6;
            this.colLogDir.Name = "colLogDir";
            this.colLogDir.ReadOnly = true;
            // 
            // colLogTopic
            // 
            this.colLogTopic.HeaderText = "主題 (Topic)";
            this.colLogTopic.MinimumWidth = 6;
            this.colLogTopic.Name = "colLogTopic";
            this.colLogTopic.ReadOnly = true;
            // 
            // colLogPayload
            // 
            this.colLogPayload.HeaderText = "訊息內文 (JSON Payload)";
            this.colLogPayload.MinimumWidth = 6;
            this.colLogPayload.Name = "colLogPayload";
            this.colLogPayload.ReadOnly = true;
            // 
            // tmrLiveValues
            // 
            this.tmrLiveValues.Interval = 1000;
            // 
            // grpResult
            // 
            this.grpResult.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.grpResult.Controls.Add(this.lblResult);
            this.grpResult.Controls.Add(this.txtResult);
            this.grpResult.Controls.Add(this.lblResultCode);
            this.grpResult.Controls.Add(this.txtResultCode);
            this.grpResult.Controls.Add(this.lblResultMessage);
            this.grpResult.Controls.Add(this.txtResultMessage);
            this.grpResult.Location = new System.Drawing.Point(15, 918);
            this.grpResult.Name = "grpResult";
            this.grpResult.Size = new System.Drawing.Size(1134, 163);
            this.grpResult.TabIndex = 9;
            this.grpResult.TabStop = false;
            this.grpResult.Text = "執行結果";
            // 
            // lblResult
            // 
            this.lblResult.AutoSize = true;
            this.lblResult.Location = new System.Drawing.Point(5, 25);
            this.lblResult.Name = "lblResult";
            this.lblResult.Size = new System.Drawing.Size(59, 19);
            this.lblResult.TabIndex = 0;
            this.lblResult.Text = "Result :";
            // 
            // txtResult
            // 
            this.txtResult.Font = new System.Drawing.Font("微軟正黑體", 9.5F, System.Drawing.FontStyle.Bold);
            this.txtResult.Location = new System.Drawing.Point(65, 22);
            this.txtResult.Name = "txtResult";
            this.txtResult.ReadOnly = true;
            this.txtResult.Size = new System.Drawing.Size(142, 29);
            this.txtResult.TabIndex = 1;
            // 
            // lblResultCode
            // 
            this.lblResultCode.AutoSize = true;
            this.lblResultCode.Location = new System.Drawing.Point(5, 58);
            this.lblResultCode.Name = "lblResultCode";
            this.lblResultCode.Size = new System.Drawing.Size(96, 19);
            this.lblResultCode.TabIndex = 2;
            this.lblResultCode.Text = "ResultCode :";
            // 
            // txtResultCode
            // 
            this.txtResultCode.Location = new System.Drawing.Point(107, 55);
            this.txtResultCode.Name = "txtResultCode";
            this.txtResultCode.ReadOnly = true;
            this.txtResultCode.Size = new System.Drawing.Size(100, 27);
            this.txtResultCode.TabIndex = 3;
            // 
            // lblResultMessage
            // 
            this.lblResultMessage.AutoSize = true;
            this.lblResultMessage.Location = new System.Drawing.Point(213, 25);
            this.lblResultMessage.Name = "lblResultMessage";
            this.lblResultMessage.Size = new System.Drawing.Size(121, 19);
            this.lblResultMessage.TabIndex = 4;
            this.lblResultMessage.Text = "ResultMessage :";
            // 
            // txtResultMessage
            // 
            this.txtResultMessage.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.txtResultMessage.BackColor = System.Drawing.Color.WhiteSmoke;
            this.txtResultMessage.Location = new System.Drawing.Point(340, 22);
            this.txtResultMessage.Multiline = true;
            this.txtResultMessage.Name = "txtResultMessage";
            this.txtResultMessage.ReadOnly = true;
            this.txtResultMessage.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.txtResultMessage.Size = new System.Drawing.Size(779, 128);
            this.txtResultMessage.TabIndex = 5;
            // 
            // MainForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(9F, 19F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1164, 1093);
            this.Controls.Add(this.btnRoleSwitch);
            this.Controls.Add(this.grpCurrentOperator);
            this.Controls.Add(this.grpAuth);
            this.Controls.Add(this.btnSettings);
            this.Controls.Add(this.btnConnectMes);
            this.Controls.Add(this.btnToggleLang);
            this.Controls.Add(this.btnDisconnectMes);
            this.Controls.Add(this.pnlMqttLed);
            this.Controls.Add(this.lblMqttLed);
            this.Controls.Add(this.tabMain);
            this.Controls.Add(this.grpResult);
            this.Font = new System.Drawing.Font("微軟正黑體", 9F);
            this.MinimumSize = new System.Drawing.Size(1180, 550);
            this.Name = "MainForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "MES - 2026/09/16";
            this.grpCurrentOperator.ResumeLayout(false);
            this.grpCurrentOperator.PerformLayout();
            this.grpAuth.ResumeLayout(false);
            this.grpAuth.PerformLayout();
            this.tabMain.ResumeLayout(false);
            this.tabWorkOrder.ResumeLayout(false);
            this.grpOrderInfo.ResumeLayout(false);
            this.grpOrderInfo.PerformLayout();
            this.grpTrackedInList.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvTrackedIn)).EndInit();
            this.cmsTrackedIn.ResumeLayout(false);
            this.grpOpcStatus.ResumeLayout(false);
            this.grpOpcStatus.PerformLayout();
            this.grpOrderActions.ResumeLayout(false);
            this.tabEquipment.ResumeLayout(false);
            this.grpAlarmList.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvAlarms)).EndInit();
            this.tabLiveValues.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvLiveValues)).EndInit();
            this.pnlLiveTop.ResumeLayout(false);
            this.pnlLiveTop.PerformLayout();
            this.tabItTest.ResumeLayout(false);
            this.grpTestActions.ResumeLayout(false);
            this.grpRecipeTest.ResumeLayout(false);
            this.grpRecipeTest.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.nudTestSheet)).EndInit();
            this.grpLog.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvMqttLogs)).EndInit();
            this.grpResult.ResumeLayout(false);
            this.grpResult.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();

        }
        #endregion
        private System.Windows.Forms.GroupBox grpCurrentOperator;
        private System.Windows.Forms.Label lblOpId;
        private System.Windows.Forms.TextBox txtCurrentOpId;
        private System.Windows.Forms.Label lblOpName;
        private System.Windows.Forms.TextBox txtCurrentOpName;
        private System.Windows.Forms.GroupBox grpAuth;
        private System.Windows.Forms.Label lblBarcode;
        private System.Windows.Forms.TextBox txtBarcode;
        private System.Windows.Forms.Button btnUserAuth;
        private System.Windows.Forms.Label lblUserId;
        private System.Windows.Forms.TextBox txtLoginUserId;
        private System.Windows.Forms.Label lblPassword;
        private System.Windows.Forms.TextBox txtLoginPassword;
        private System.Windows.Forms.Button btnClearAuth;
        private System.Windows.Forms.Button btnSettings;
        private System.Windows.Forms.Button btnConnectMes;
        private System.Windows.Forms.Button btnToggleLang;
        private System.Windows.Forms.Button btnDisconnectMes;
        private System.Windows.Forms.Panel pnlMqttLed;
        private System.Windows.Forms.Label lblMqttLed;
        private System.Windows.Forms.Button btnRoleSwitch;
        private System.Windows.Forms.TabControl tabMain;
        private System.Windows.Forms.TabPage tabWorkOrder;
        private System.Windows.Forms.TabPage tabEquipment;
        private System.Windows.Forms.TabPage tabItTest;
        private System.Windows.Forms.Label lblAlarmReadFailed;
        private System.Windows.Forms.TabPage tabLiveValues;
        private System.Windows.Forms.DataGridView dgvLiveValues;
        private System.Windows.Forms.DataGridViewTextBoxColumn colLiveTag;
        private System.Windows.Forms.DataGridViewTextBoxColumn colLiveValue;
        private System.Windows.Forms.DataGridViewTextBoxColumn colLiveMeaning;
        private System.Windows.Forms.DataGridViewTextBoxColumn colLiveResult;
        private System.Windows.Forms.DataGridViewTextBoxColumn colLiveTime;
        private System.Windows.Forms.DataGridViewTextBoxColumn colLiveError;
        private System.Windows.Forms.Panel pnlLiveTop;
        private System.Windows.Forms.Button btnExportLiveValues;
        private System.Windows.Forms.Label lblLiveSummary;
        private System.Windows.Forms.Timer tmrLiveValues;
        private System.Windows.Forms.GroupBox grpOrderInfo;
        private System.Windows.Forms.Label lblWo;
        private System.Windows.Forms.TextBox txtWorkOrder;
        private System.Windows.Forms.Label lblBatchNo;
        private System.Windows.Forms.TextBox txtBatchNo;
        private System.Windows.Forms.Label lblPartNo;
        private System.Windows.Forms.TextBox txtPartNo;
        private System.Windows.Forms.Label lblProcessNo;
        private System.Windows.Forms.TextBox txtProcessNo;
        private System.Windows.Forms.Label lblProcessName;
        private System.Windows.Forms.TextBox txtProcessName;
        private System.Windows.Forms.Label lblTotalQty;
        private System.Windows.Forms.TextBox txtTotalQty;
        private System.Windows.Forms.Label lblRunQty;
        private System.Windows.Forms.TextBox txtRunQty;
        private System.Windows.Forms.Label lblCompletedQty;
        private System.Windows.Forms.TextBox txtCompletedQty;
        private System.Windows.Forms.Label lblRecipeId;
        private System.Windows.Forms.TextBox txtRecipeId;
        private System.Windows.Forms.Label lblConditionFile;
        private System.Windows.Forms.TextBox txtConditionFile;
        private System.Windows.Forms.Label lblIsTrackedIn;
        private System.Windows.Forms.TextBox txtIsTrackedIn;
        private System.Windows.Forms.Label lblComponentNo;
        private System.Windows.Forms.TextBox txtComponentNo;
        private System.Windows.Forms.GroupBox grpTrackedInList;
        private System.Windows.Forms.DataGridView dgvTrackedIn;
        private System.Windows.Forms.Button btnRemoveTrackedIn;
        private System.Windows.Forms.ContextMenuStrip cmsTrackedIn;
        private System.Windows.Forms.ToolStripMenuItem tsmiRemoveTrackedIn;
        private System.Windows.Forms.GroupBox grpOrderActions;
        private System.Windows.Forms.Button btnTrackIn;
        private System.Windows.Forms.Button btnTrackOut;
        private System.Windows.Forms.Button btnChangeUser;
        private System.Windows.Forms.Button btnClearOrder;
        private System.Windows.Forms.Label lblMachineRecipeStatus;
        private MitsubishiLaserMES.WinForms.Forms.MeasurementPanel measurementPanel;
        private System.Windows.Forms.GroupBox grpOpcStatus;
        private System.Windows.Forms.Label lblOpcConn;
        private System.Windows.Forms.Label lblMachineState;
        private System.Windows.Forms.Label lblProgress;
        private System.Windows.Forms.Label lblActivePrg;
        private System.Windows.Forms.Panel pnlLampGreen;
        private System.Windows.Forms.Label lblLampGreen;
        private System.Windows.Forms.Panel pnlLampYellow;
        private System.Windows.Forms.Label lblLampYellow;
        private System.Windows.Forms.Panel pnlLampRed;
        private System.Windows.Forms.Label lblLampRed;
        private System.Windows.Forms.Button btnModeLocal;
        private System.Windows.Forms.Button btnModeSemiAuto;
        private System.Windows.Forms.Button btnModeAuto;
        private System.Windows.Forms.Button btnStartSchedule;
        private System.Windows.Forms.Button btnOpenSimulator;
        private System.Windows.Forms.Label lblManualProgramPath;
        private System.Windows.Forms.TextBox txtManualProgramPath;
        private System.Windows.Forms.Button btnBrowseProgramPath;
        private System.Windows.Forms.Button btnClearProgramPath;
        private System.Windows.Forms.GroupBox grpAlarmList;
        private System.Windows.Forms.DataGridView dgvAlarms;
        private System.Windows.Forms.GroupBox grpTestActions;
        private System.Windows.Forms.Button btnTestAlive;
        private System.Windows.Forms.Button btnTestProcessData;
        private System.Windows.Forms.Button btnTestAlarmStart;
        private System.Windows.Forms.Button btnTestAlarmEnd;
        private System.Windows.Forms.Button btnClearLogs;
        private System.Windows.Forms.GroupBox grpRecipeTest;
        private System.Windows.Forms.CheckBox chkEnableTestRecipe;
        private System.Windows.Forms.Button btnTriggerHandshakeNow;
        private System.Windows.Forms.Button btnClearTestRecipe;
        private System.Windows.Forms.Label lblTestHandshakeStatus;
        private System.Windows.Forms.Label lblTestPrg;
        private System.Windows.Forms.TextBox txtTestPrg;
        private System.Windows.Forms.Button btnBrowseTestPrg;
        private System.Windows.Forms.Label lblTestCnd;
        private System.Windows.Forms.TextBox txtTestCnd;
        private System.Windows.Forms.Label lblTestSheet;
        private System.Windows.Forms.NumericUpDown nudTestSheet;
        private System.Windows.Forms.GroupBox grpLog;
        private System.Windows.Forms.DataGridView dgvMqttLogs;
        private System.Windows.Forms.GroupBox grpResult;
        private System.Windows.Forms.Label lblResult;
        private System.Windows.Forms.TextBox txtResult;
        private System.Windows.Forms.Label lblResultCode;
        private System.Windows.Forms.TextBox txtResultCode;
        private System.Windows.Forms.Label lblResultMessage;
        private System.Windows.Forms.TextBox txtResultMessage;
        private System.Windows.Forms.DataGridViewTextBoxColumn colWoNo;
        private System.Windows.Forms.DataGridViewTextBoxColumn colOther1;
        private System.Windows.Forms.DataGridViewTextBoxColumn colAlarmCode;
        private System.Windows.Forms.DataGridViewTextBoxColumn colAlarmMsg;
        private System.Windows.Forms.DataGridViewTextBoxColumn colAlarmType;
        private System.Windows.Forms.DataGridViewTextBoxColumn colAlarmTime;
        private System.Windows.Forms.DataGridViewTextBoxColumn colLogTime;
        private System.Windows.Forms.DataGridViewTextBoxColumn colLogDir;
        private System.Windows.Forms.DataGridViewTextBoxColumn colLogTopic;
        private System.Windows.Forms.DataGridViewTextBoxColumn colLogPayload;
    }
}