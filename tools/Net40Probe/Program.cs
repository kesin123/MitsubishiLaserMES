using System;
using System.Configuration;
using System.IO;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Net40Probe
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            // 4.0 中未被觀察的 Task 例外會直接終止程式
            TaskScheduler.UnobservedTaskException += (s, e) => e.SetObserved();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            bool auto = Array.IndexOf(args, "--auto") >= 0;
            if (auto && !IsLocalOnly())
            {
                ProbeLog.Write("--auto 僅供開發機使用，設定含非本機位址，已拒絕執行。");
                return 100;
            }

            var form = new ProbeForm(auto);
            Application.Run(form);
            return form.FailCount;
        }

        /// <summary>自動模式會主動連線，因此限定本機位址，避免誤連實機。</summary>
        private static bool IsLocalOnly()
        {
            Uri uri;
            return Uri.TryCreate(Settings.Get("OpcEndpoint"), UriKind.Absolute, out uri)
                && IsLoopback(uri.Host)
                && IsLoopback(Settings.Get("MqttServer"));
        }

        private static bool IsLoopback(string host)
        {
            IPAddress address;
            return IPAddress.TryParse(host, out address) && IPAddress.IsLoopback(address);
        }
    }

    internal static class Settings
    {
        public static string Get(string key) { return (ConfigurationManager.AppSettings[key] ?? string.Empty).Trim(); }

        public static int GetInt(string key, int fallback)
        {
            int value;
            return int.TryParse(Get(key), out value) && value > 0 ? value : fallback;
        }
    }

    internal static class ProbeLog
    {
        private static readonly string FilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "probe.log");

        public static void Write(string message)
        {
            File.AppendAllText(FilePath,
                DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " " + message + Environment.NewLine, Encoding.UTF8);
        }
    }
}
