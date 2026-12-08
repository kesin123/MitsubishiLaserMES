using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Linq;

namespace Net40Probe
{
    internal static class Check
    {
        public static void That(bool condition, string what)
        {
            if (!condition) throw new InvalidOperationException("檢查失敗: " + what);
        }
    }

    internal static class LocalTests
    {
        public static string BasicApi()
        {
            Check.That(DateTime.UtcNow.Year > 2000 && DateTime.Now.Year > 2000, "DateTime");
            Check.That(DateTimeOffset.Now.Year > 2000, "DateTimeOffset");
            Check.That(Path.GetTempPath().Length > 0, "TempPath");

            const string text = "三菱雷射 配方路徑 ①②③";
            string file = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "probe_rw.txt");
            File.WriteAllText(file, text, Encoding.UTF8);
            Check.That(File.ReadAllText(file, Encoding.UTF8) == text, "UTF-8 檔案讀寫");
            File.Delete(file);

            using (var fired = new ManualResetEvent(false))
            using (new Timer(_ => fired.Set(), null, 50, Timeout.Infinite))
            {
                Check.That(fired.WaitOne(3000), "Timer");
            }

            var map = new ConcurrentDictionary<string, int>();
            Check.That(map.TryAdd("a", 1), "ConcurrentDictionary");
            return "時間、暫存路徑、UTF-8 讀寫、Timer、ConcurrentDictionary";
        }

        private enum CommandKind { PP_SELECT, START, STOP }

        private sealed class Sample
        {
            [JsonProperty("CMD")] public string Command { get; set; }
            [JsonConverter(typeof(StringEnumConverter))] public CommandKind Kind { get; set; }
            public DateTime Time { get; set; }
            public List<string> WorkOrder { get; set; }
        }

        public static string Json()
        {
            var source = new Sample
            {
                Command = "測試",
                Kind = CommandKind.STOP,
                Time = new DateTime(2026, 12, 1, 9, 17, 0, DateTimeKind.Utc),
                WorkOrder = new List<string> { "LOT-1", "批號二" }
            };
            string json = JsonConvert.SerializeObject(source);
            var copy = JsonConvert.DeserializeObject<Sample>(json);
            Check.That(copy.Command == source.Command && copy.Kind == source.Kind && copy.Time == source.Time, "欄位還原");
            Check.That(copy.WorkOrder.Count == 2 && copy.WorkOrder[1] == "批號二", "清單還原");
            Check.That((string)JObject.Parse(json)["Kind"] == "STOP", "JObject");
            return json;
        }
    }

    internal static class AsyncTests
    {
        /// <summary>必須由 UI 執行緒呼叫，才能驗證接續是否回到 UI。</summary>
        public static async Task<string> RunAsync()
        {
            int ui = Thread.CurrentThread.ManagedThreadId;

            int worker = await Task40.Run(() => Thread.CurrentThread.ManagedThreadId);
            Check.That(worker != ui, "Run 應在背景執行緒");
            Check.That(Thread.CurrentThread.ManagedThreadId == ui, "await 後應回到 UI 執行緒");

            Check.That(await LeavesUiAsync(ui), "ConfigureAwait(false) 應離開 UI 且不再被帶回");
            Check.That(Thread.CurrentThread.ManagedThreadId == ui, "內層離開 UI 不應影響外層");

            await Task40.WhenAll(Task40.Delay(20), Task40.Delay(40));
            Task slow = Task40.Delay(5000);
            Task fast = Task40.Delay(30);
            Check.That(await Task40.WhenAny(slow, fast) == fast, "WhenAny 逾時判斷");

            bool caught = false;
            try { await ThrowAsync(); }
            catch (InvalidOperationException ex) { caught = ex.Message == "expected"; }
            Check.That(caught, "例外應為原始型別而非 AggregateException");

            bool canceled = false;
            using (var cts = new CancellationTokenSource())
            {
                Task waiting = Task40.Delay(60000, cts.Token);
                cts.Cancel();
                try { await waiting; }
                catch (OperationCanceledException) { canceled = true; }
            }
            Check.That(canceled, "取消");

            int sum = 0;
            for (int i = 0; i < 200; i++) sum += await AddAsync(i);
            Check.That(sum == 19900, "迴圈內區域變數保存");

            int finallyCount = 0;
            try { await Task40.Delay(1); }
            finally
            {
                await Task40.Delay(1);
                finallyCount++;
            }
            Check.That(finallyCount == 1, "finally 內 await");

            return "UI 接續、ConfigureAwait、WhenAll/WhenAny、例外、取消、迴圈、finally";
        }

        private static async Task<bool> LeavesUiAsync(int ui)
        {
            await Task40.Delay(20).ConfigureAwait(false);
            bool first = Thread.CurrentThread.ManagedThreadId != ui && SynchronizationContext.Current == null;
            await Task40.Delay(20);
            return first && Thread.CurrentThread.ManagedThreadId != ui && SynchronizationContext.Current == null;
        }

        private static async Task ThrowAsync()
        {
            await Task40.Delay(5);
            throw new InvalidOperationException("expected");
        }

        private static async Task<int> AddAsync(int value)
        {
            if (value % 10 == 0) await Task40.Delay(1).ConfigureAwait(false);
            return value;
        }
    }
}
