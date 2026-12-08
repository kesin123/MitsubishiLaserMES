using System;
using System.Windows.Forms;
using MitsubishiLaserMES.Core.Logging;
using MitsubishiLaserMES.Core.Services.Coordination;
using MitsubishiLaserMES.Core.Services.Eap;
using MitsubishiLaserMES.Core.Services.Opc;
using MitsubishiLaserMES.WinForms.Forms;

namespace MitsubishiLaserMES.WinForms
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // .NET 4.0 中未被觀察的背景 Task 例外會直接終止程式，改為記錄後繼續執行
            TaskScheduler.UnobservedTaskException += (s, e) =>
            {
                e.SetObserved();
                LogService.Instance.Error("BackgroundTask", $"背景工作發生未處理例外: {e.Exception}", "System");
            };

            // 全域未捕捉例外防護
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) =>
            {
                LogService.Instance.Fatal("GlobalException", "應用程式執行緒發生非預期例外", "System", e.Exception);
                MessageBox.Show($"應用程式執行緒發生例外：\n{e.Exception.Message}", "非預期錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
            };
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            {
                if (e.ExceptionObject is Exception ex)
                {
                    LogService.Instance.Fatal("GlobalException", "應用程式網域發生未處理例外", "System", ex);
                    MessageBox.Show($"應用程式發生未處理例外：\n{ex.Message}", "嚴重錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };

            // 讀取設定
            var config = ConfigHelper.LoadConfig();

            // 初始化日誌服務與背景維運服務
            LogService.Instance.UpdateSettings(config.LogSettings);
            LogService.Instance.DefaultEquipmentId = config.Mqtt?.EqID ?? "DR0026";
            using var maintenanceService = new LogMaintenanceService(config.LogSettings);

            LogService.Instance.Info("System", "==== 三菱雷射鑽孔機 MES 中繼軟體啟動 ====");

            // 建立服務實例
            var bufferService = new OfflineBufferService();
            var eapService = new EapMqttService(config.Mqtt, bufferService);
            var opcService = new MitsubishiOpcService(config.Opc);
            using var coordinator = new MesCoordinator(config, eapService, opcService, LogService.Instance);

            // 啟動主視窗
            var mainForm = new MainForm(coordinator, config);
#if DEBUG
            KeepTitleMark(mainForm, " [筆電測試模式 - 虛擬機台]");
#else
            if (config.Opc != null && config.Opc.ReadOnlyMode) KeepTitleMark(mainForm, " [唯讀模式 - 不寫入機台]");
#endif
            Application.Run(mainForm);

            LogService.Instance.Info("System", "==== 三菱雷射鑽孔機 MES 中繼軟體正常結束 ====");
        }

        /// <summary>切換權限或語言會重設標題，須持續保留模式標示以免誤判。</summary>
        private static void KeepTitleMark(Form form, string mark)
        {
            EventHandler apply = (s, e) =>
            {
                if (!form.Text.EndsWith(mark, StringComparison.Ordinal)) form.Text += mark;
            };
            form.TextChanged += apply;
            apply(form, EventArgs.Empty);
        }
    }
}