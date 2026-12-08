using System;
using System.Collections.Generic;
using System.Threading;

namespace System.Threading.Tasks
{
    /// <summary>
    /// .NET 4.0 缺少的 Task 功能。兩個目標框架共用同一組名稱，.NET 6 直接轉呼叫內建版本。
    /// </summary>
    public static class TaskCompat
    {
#if NET40
        /// <summary>4.0 的相容層一律在執行緒集區接續，不需此旗標。</summary>
        public const TaskCreationOptions AsyncContinuations = TaskCreationOptions.None;

        // 計時器沒有參考時可能被回收，未到期前須保留
        private static readonly HashSet<Timer> LiveTimers = new HashSet<Timer>();

        public static Task CompletedTask { get { return FromResult(true); } }

        public static Task<T> FromResult<T>(T value)
        {
            var tcs = new TaskCompletionSource<T>();
            tcs.SetResult(value);
            return tcs.Task;
        }

        public static Task Run(Action action, CancellationToken token = default(CancellationToken))
        {
            return Task.Factory.StartNew(action, token, TaskCreationOptions.None, TaskScheduler.Default);
        }

        public static Task<T> Run<T>(Func<T> func, CancellationToken token = default(CancellationToken))
        {
            return Task.Factory.StartNew(func, token, TaskCreationOptions.None, TaskScheduler.Default);
        }

        public static Task Run(Func<Task> func, CancellationToken token = default(CancellationToken))
        {
            return Task.Factory.StartNew(func, token, TaskCreationOptions.None, TaskScheduler.Default).Unwrap();
        }

        public static Task<T> Run<T>(Func<Task<T>> func, CancellationToken token = default(CancellationToken))
        {
            return Task.Factory.StartNew(func, token, TaskCreationOptions.None, TaskScheduler.Default).Unwrap();
        }

        public static Task Delay(TimeSpan delay, CancellationToken token = default(CancellationToken))
        {
            return Delay((int)delay.TotalMilliseconds, token);
        }

        public static Task Delay(int milliseconds, CancellationToken token = default(CancellationToken))
        {
            var tcs = new TaskCompletionSource<bool>();
            if (token.IsCancellationRequested)
            {
                tcs.SetCanceled();
                return tcs.Task;
            }

            Timer timer = CreateTimer(() => tcs.TrySetResult(true));
            CancellationTokenRegistration registration = token.Register(() => tcs.TrySetCanceled());
            tcs.Task.ContinueWith(_ =>
            {
                ReleaseTimer(timer);
                registration.Dispose();
            }, CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default);

            StartTimer(timer, milliseconds);
            return tcs.Task;
        }

        public static Task WhenAll(params Task[] tasks)
        {
            var tcs = new TaskCompletionSource<bool>();
            Task.Factory.ContinueWhenAll(tasks, done =>
            {
                var errors = new List<Exception>();
                bool canceled = false;
                foreach (Task task in done)
                {
                    if (task.IsFaulted) errors.AddRange(task.Exception.InnerExceptions);
                    else if (task.IsCanceled) canceled = true;
                }
                if (errors.Count > 0) tcs.TrySetException(errors);
                else if (canceled) tcs.TrySetCanceled();
                else tcs.TrySetResult(true);
            }, CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default);
            return tcs.Task;
        }

        public static Task<Task> WhenAny(params Task[] tasks)
        {
            return Task.Factory.ContinueWhenAny(tasks, first => first,
                CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default);
        }

        /// <summary>建立逾時自動取消的來源。</summary>
        public static CancellationTokenSource CreateTimeoutSource(int milliseconds)
        {
            var source = new CancellationTokenSource();
            Timer timer = null;
            timer = CreateTimer(() =>
            {
                ReleaseTimer(timer);
                // 呼叫端可能已先 Dispose；計時器執行緒的未處理例外會終止程式
                try { source.Cancel(); }
                catch (ObjectDisposedException) { }
                catch (AggregateException) { }
            });
            StartTimer(timer, milliseconds);
            return source;
        }

        private static Timer CreateTimer(Action callback)
        {
            var timer = new Timer(_ => callback(), null, Timeout.Infinite, Timeout.Infinite);
            lock (LiveTimers) LiveTimers.Add(timer);
            return timer;
        }

        private static void StartTimer(Timer timer, int milliseconds)
        {
            try { timer.Change(milliseconds, Timeout.Infinite); }
            catch (ObjectDisposedException) { /* 已先完成或取消 */ }
        }

        private static void ReleaseTimer(Timer timer)
        {
            lock (LiveTimers) LiveTimers.Remove(timer);
            timer.Dispose();
        }
#else
        public const TaskCreationOptions AsyncContinuations = TaskCreationOptions.RunContinuationsAsynchronously;

        public static Task CompletedTask { get { return Task.CompletedTask; } }
        public static Task<T> FromResult<T>(T value) { return Task.FromResult(value); }
        public static Task Run(Action action, CancellationToken token = default) { return Task.Run(action, token); }
        public static Task<T> Run<T>(Func<T> func, CancellationToken token = default) { return Task.Run(func, token); }
        public static Task Run(Func<Task> func, CancellationToken token = default) { return Task.Run(func, token); }
        public static Task<T> Run<T>(Func<Task<T>> func, CancellationToken token = default) { return Task.Run(func, token); }
        public static Task Delay(TimeSpan delay, CancellationToken token = default) { return Task.Delay(delay, token); }
        public static Task Delay(int milliseconds, CancellationToken token = default) { return Task.Delay(milliseconds, token); }
        public static Task WhenAll(params Task[] tasks) { return Task.WhenAll(tasks); }
        public static Task<Task> WhenAny(params Task[] tasks) { return Task.WhenAny(tasks); }
        public static CancellationTokenSource CreateTimeoutSource(int milliseconds) { return new CancellationTokenSource(milliseconds); }
#endif
    }
}
