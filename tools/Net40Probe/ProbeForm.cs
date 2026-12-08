using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Net40Probe
{
    internal sealed class ProbeForm : Form
    {
        private readonly TextBox _output;
        private readonly Button[] _buttons;
        private readonly bool _auto;

        public int FailCount { get; private set; }

        public ProbeForm(bool auto)
        {
            _auto = auto;
            Text = "Net40Probe - CLR " + Environment.Version;
            ClientSize = new Size(900, 560);
            StartPosition = FormStartPosition.CenterScreen;

            _buttons = new[]
            {
                CreateButton("1~3 本機測試", RunLocalAsync),
                CreateButton("4 OPC UA 唯讀", RunOpcAsync),
                CreateButton("5 MQTT 連線", RunMqttAsync)
            };
            var bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(4) };
            bar.Controls.AddRange(_buttons);

            _output = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Both,
                WordWrap = false,
                Font = new Font("Consolas", 10F)
            };
            Controls.Add(_output);
            Controls.Add(bar);

            Append("CLR=" + Environment.Version + ", bits=" + IntPtr.Size * 8 + ", OS=" + Environment.OSVersion);
            Append("啟動時不會連線。OPC / MQTT 請在停機、Idle 時按按鈕測試。");
            Shown += OnShown;
        }

        private async void OnShown(object sender, EventArgs e)
        {
            if (!_auto) return;
            await RunLocalAsync();
            await RunOpcAsync();
            await RunMqttAsync();
            Close();
        }

        private Button CreateButton(string text, Func<Task> action)
        {
            var button = new Button { Text = text, Width = 150, Height = 30 };
            button.Click += async (s, e) =>
            {
                foreach (Button b in _buttons) b.Enabled = false;
                try { await action(); }
                finally { foreach (Button b in _buttons) b.Enabled = true; }
            };
            return button;
        }

        private async Task RunLocalAsync()
        {
            await RunAsync("1 基礎 API", () => Task40.Run(() => LocalTests.BasicApi()));
            await RunAsync("2 async 相容層", AsyncTests.RunAsync);
            await RunAsync("3 JSON", () => Task40.Run(() => LocalTests.Json()));
        }

        private Task RunOpcAsync()
        {
            string endpoint = Settings.Get("OpcEndpoint");
            string node = Settings.Get("OpcNodeId");
            int timeout = Settings.GetInt("TimeoutMs", 10000);
            return RunAsync("4 OPC UA 唯讀 " + endpoint, () => Task40.Run(() => OpcUaProbe.Run(endpoint, node, timeout)));
        }

        private Task RunMqttAsync()
        {
            string host = Settings.Get("MqttServer");
            int port = Settings.GetInt("MqttPort", 1883);
            string user = Settings.Get("MqttUsername");
            string password = Settings.Get("MqttPassword");
            int timeout = Settings.GetInt("TimeoutMs", 10000);
            return RunAsync("5 MQTT 連線 " + host + ":" + port, () => Task40.Run(() =>
            {
                if (host.Length == 0) throw new InvalidOperationException("請先在 Net40Probe.exe.config 填入 MqttServer");
                return MqttProbe.Run(host, port, user, password, timeout);
            }));
        }

        private async Task RunAsync(string name, Func<Task<string>> test)
        {
            try
            {
                string detail = await test();
                Append("[PASS] " + name + " : " + detail);
            }
            catch (Exception ex)
            {
                FailCount++;
                Append("[FAIL] " + name + " : " + ex);
            }
        }

        private void Append(string line)
        {
            _output.AppendText(line + Environment.NewLine);
            try { ProbeLog.Write(line); }
            catch (Exception ex) { _output.AppendText("[LOG 寫入失敗] " + ex.Message + Environment.NewLine); }
        }
    }
}
