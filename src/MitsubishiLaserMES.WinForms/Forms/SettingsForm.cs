using System;
using System.Windows.Forms;
using MitsubishiLaserMES.Core.Models.Config;

namespace MitsubishiLaserMES.WinForms.Forms
{
    public partial class SettingsForm : Form
    {
        private readonly AppConfig _config;

        public SettingsForm()
        {
            InitializeComponent();
        }

        public SettingsForm(AppConfig config) : this()
        {
            _config = config ?? new AppConfig();
            LoadConfigToUI();
#if DEBUG
            // 筆電測試模式固定使用虛擬機台，不提供變更
            btnSave.Enabled = false;
            Text += " [筆電測試模式，不可儲存]";
#endif
        }

        private void LoadConfigToUI()
        {
            if (_config == null) return;

            txtMqttServer.Text = _config.Mqtt.Server;
            numMqttPort.Value = _config.Mqtt.Port;
            txtClientId.Text = _config.Mqtt.ClientId;
            txtFactory.Text = _config.Mqtt.Factory;
            txtFloor.Text = _config.Mqtt.Floor;
            txtArea.Text = _config.Mqtt.Area;
            txtEqId.Text = _config.Mqtt.EqID;
            numTimeoutT1.Value = _config.Mqtt.TimeoutT1Ms / 1000;

            chkUseVirtual.Checked = _config.Opc.UseVirtualSimulator;
            txtOpcEndpoint.Text = _config.Opc.EndpointUrl;
            chkOpcSecurity.Checked = _config.Opc.UseSecurity;
            txtRecipeDir.Text = _config.Opc.RecipeDirectory ?? @"c:\uPOL\Auto\";
            chkAppendExt.Checked = _config.Opc.AppendProgramExtension;
            txtProgramExt.Text = string.IsNullOrWhiteSpace(_config.Opc.ProgramFileExtension) ? ".prg" : _config.Opc.ProgramFileExtension;
            txtProgramExt.Enabled = chkAppendExt.Checked;
            chkStripExt.Checked = _config.Opc.StripRecipeFileExtension;

            if (_config.Measurement == null) _config.Measurement = new MeasurementConfig();
            chkRequireMeasurement.Checked = _config.Measurement.RequireCompleteBeforeTrackOut;
        }

        /// <summary>僅在開啟補副檔名時才能編輯副檔名。</summary>
        private void ChkAppendExt_CheckedChanged(object sender, EventArgs e)
        {
            txtProgramExt.Enabled = chkAppendExt.Checked;
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            if (_config == null) return;

            _config.Mqtt.Server = txtMqttServer.Text.Trim();
            _config.Mqtt.Port = (int)numMqttPort.Value;
            _config.Mqtt.ClientId = txtClientId.Text.Trim();
            _config.Mqtt.Factory = txtFactory.Text.Trim();
            _config.Mqtt.Floor = txtFloor.Text.Trim();
            _config.Mqtt.Area = txtArea.Text.Trim();
            _config.Mqtt.EqID = txtEqId.Text.Trim();
            _config.Mqtt.TimeoutT1Ms = (int)numTimeoutT1.Value * 1000;

            _config.Opc.UseVirtualSimulator = chkUseVirtual.Checked;
            _config.Opc.EndpointUrl = txtOpcEndpoint.Text.Trim();
            _config.Opc.UseSecurity = chkOpcSecurity.Checked;
            _config.Opc.RecipeDirectory = txtRecipeDir.Text.Trim();
            _config.Opc.AppendProgramExtension = chkAppendExt.Checked;
            _config.Opc.ProgramFileExtension = txtProgramExt.Text.Trim();
            _config.Opc.StripRecipeFileExtension = chkStripExt.Checked;

            // Coordinator 與主畫面共用同一份設定物件，存檔後下一次出站即生效
            _config.Measurement.RequireCompleteBeforeTrackOut = chkRequireMeasurement.Checked;

            ConfigHelper.SaveConfig(_config);
            Close();
        }
    }
}
