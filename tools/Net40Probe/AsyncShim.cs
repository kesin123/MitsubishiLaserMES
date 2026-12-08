// .NET Framework 4.0 沒有 async/await 所需的型別，由此檔提供，
// 不依賴 Microsoft.Bcl.Async (該套件需要 KB2468871)。
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

namespace System.Runtime.CompilerServices
{
    internal interface IAsyncStateMachine
    {
        void MoveNext();
        void SetStateMachine(IAsyncStateMachine stateMachine);
    }

    internal interface INotifyCompletion
    {
        void OnCompleted(Action continuation);
    }

    internal interface ICriticalNotifyCompletion : INotifyCompletion
    {
        void UnsafeOnCompleted(Action continuation);
    }

    [AttributeUsage(AttributeTargets.Method)]
    internal sealed class AsyncStateMachineAttribute : Attribute
    {
        public AsyncStateMachineAttribute(Type stateMachineType) { StateMachineType = stateMachineType; }
        public Type StateMachineType { get; private set; }
    }

    /// <summary>保存裝箱後的狀態機，確保每次恢復執行的都是同一份。</summary>
    internal sealed class AsyncMethodCore
    {
        private IAsyncStateMachine _machine;

        public Action GetContinuation<T>(ref T machine) where T : IAsyncStateMachine
        {
            if (_machine == null) _machine = machine;
            // 不以 ExecutionContext.Run 接續：4.0 RTM 在結束時會檢查 SynchronizationContext 是否被更換，
            // 不一致即拋出 "The Undo operation encountered a context..."，較新的 4.x 則不檢查而無法發現。
            // 本系統未使用 CallContext 或身分模擬，不需跨 await 傳遞執行內容。
            return _machine.MoveNext;
        }
    }

    internal struct AsyncTaskMethodBuilder<TResult>
    {
        private AsyncMethodCore _core;
        private TaskCompletionSource<TResult> _tcs;

        public static AsyncTaskMethodBuilder<TResult> Create()
        {
            return new AsyncTaskMethodBuilder<TResult>
            {
                _core = new AsyncMethodCore(),
                _tcs = new TaskCompletionSource<TResult>()
            };
        }

        public Task<TResult> Task { get { return _tcs.Task; } }

        public void Start<TMachine>(ref TMachine machine) where TMachine : IAsyncStateMachine { machine.MoveNext(); }
        public void SetStateMachine(IAsyncStateMachine machine) { }
        public void SetResult(TResult result) { _tcs.TrySetResult(result); }

        public void SetException(Exception exception)
        {
            if (exception is OperationCanceledException) _tcs.TrySetCanceled();
            else _tcs.TrySetException(exception);
        }

        public void AwaitOnCompleted<TAwaiter, TMachine>(ref TAwaiter awaiter, ref TMachine machine)
            where TAwaiter : INotifyCompletion where TMachine : IAsyncStateMachine
        {
            awaiter.OnCompleted(_core.GetContinuation(ref machine));
        }

        public void AwaitUnsafeOnCompleted<TAwaiter, TMachine>(ref TAwaiter awaiter, ref TMachine machine)
            where TAwaiter : ICriticalNotifyCompletion where TMachine : IAsyncStateMachine
        {
            awaiter.OnCompleted(_core.GetContinuation(ref machine));
        }
    }

    internal struct AsyncTaskMethodBuilder
    {
        private AsyncTaskMethodBuilder<object> _inner;

        public static AsyncTaskMethodBuilder Create()
        {
            return new AsyncTaskMethodBuilder { _inner = AsyncTaskMethodBuilder<object>.Create() };
        }

        public Task Task { get { return _inner.Task; } }
        public void Start<TMachine>(ref TMachine machine) where TMachine : IAsyncStateMachine { machine.MoveNext(); }
        public void SetStateMachine(IAsyncStateMachine machine) { }
        public void SetResult() { _inner.SetResult(null); }
        public void SetException(Exception exception) { _inner.SetException(exception); }

        public void AwaitOnCompleted<TAwaiter, TMachine>(ref TAwaiter awaiter, ref TMachine machine)
            where TAwaiter : INotifyCompletion where TMachine : IAsyncStateMachine
        {
            _inner.AwaitOnCompleted(ref awaiter, ref machine);
        }

        public void AwaitUnsafeOnCompleted<TAwaiter, TMachine>(ref TAwaiter awaiter, ref TMachine machine)
            where TAwaiter : ICriticalNotifyCompletion where TMachine : IAsyncStateMachine
        {
            _inner.AwaitUnsafeOnCompleted(ref awaiter, ref machine);
        }
    }

    internal struct AsyncVoidMethodBuilder
    {
        private AsyncMethodCore _core;
        private SynchronizationContext _context;

        public static AsyncVoidMethodBuilder Create()
        {
            return new AsyncVoidMethodBuilder
            {
                _core = new AsyncMethodCore(),
                _context = SynchronizationContext.Current
            };
        }

        public void Start<TMachine>(ref TMachine machine) where TMachine : IAsyncStateMachine { machine.MoveNext(); }
        public void SetStateMachine(IAsyncStateMachine machine) { }
        public void SetResult() { }

        public void SetException(Exception exception)
        {
            AwaitHelper.PreserveStack(exception);
            if (_context != null) _context.Post(_ => { throw exception; }, null);
            else ThreadPool.QueueUserWorkItem(_ => { throw exception; });
        }

        public void AwaitOnCompleted<TAwaiter, TMachine>(ref TAwaiter awaiter, ref TMachine machine)
            where TAwaiter : INotifyCompletion where TMachine : IAsyncStateMachine
        {
            awaiter.OnCompleted(_core.GetContinuation(ref machine));
        }

        public void AwaitUnsafeOnCompleted<TAwaiter, TMachine>(ref TAwaiter awaiter, ref TMachine machine)
            where TAwaiter : ICriticalNotifyCompletion where TMachine : IAsyncStateMachine
        {
            awaiter.OnCompleted(_core.GetContinuation(ref machine));
        }
    }

    internal static class AwaitHelper
    {
        public static void PreserveStack(Exception exception)
        {
            // 4.0 沒有 ExceptionDispatchInfo；取不到此內部方法時僅會遺失原始堆疊
            try
            {
                MethodInfo method = typeof(Exception).GetMethod("PrepForRemoting", BindingFlags.Instance | BindingFlags.NonPublic);
                if (method != null) method.Invoke(exception, null);
            }
            catch (Exception) { }
        }

        public static void ThrowIfFailed(Task task)
        {
            if (!task.IsCompleted)
            {
                try { task.Wait(); }
                catch (AggregateException) { }
            }
            if (task.IsCanceled) throw new TaskCanceledException(task);
            if (task.IsFaulted)
            {
                Exception inner = task.Exception.InnerExceptions[0];
                PreserveStack(inner);
                throw inner;
            }
        }

        public static void Continue(Task task, Action continuation, bool captureContext)
        {
            SynchronizationContext context = captureContext ? SynchronizationContext.Current : null;
            if (context != null && context.GetType() != typeof(SynchronizationContext))
            {
                task.ContinueWith(_ => context.Post(__ => continuation(), null),
                    CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
                return;
            }

            task.ContinueWith(_ =>
            {
                // 完成動作若發生在 UI 執行緒，改由執行緒集區接續，避免佔用 UI
                if (SynchronizationContext.Current != null) ThreadPool.QueueUserWorkItem(__ => continuation());
                else continuation();
            }, CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
        }
    }

    internal struct TaskAwaiter : ICriticalNotifyCompletion
    {
        private readonly Task _task;
        private readonly bool _capture;
        public TaskAwaiter(Task task, bool capture) { _task = task; _capture = capture; }
        public bool IsCompleted { get { return _task.IsCompleted; } }
        public void GetResult() { AwaitHelper.ThrowIfFailed(_task); }
        public void OnCompleted(Action continuation) { AwaitHelper.Continue(_task, continuation, _capture); }
        public void UnsafeOnCompleted(Action continuation) { OnCompleted(continuation); }
    }

    internal struct TaskAwaiter<T> : ICriticalNotifyCompletion
    {
        private readonly Task<T> _task;
        private readonly bool _capture;
        public TaskAwaiter(Task<T> task, bool capture) { _task = task; _capture = capture; }
        public bool IsCompleted { get { return _task.IsCompleted; } }
        public T GetResult() { AwaitHelper.ThrowIfFailed(_task); return _task.Result; }
        public void OnCompleted(Action continuation) { AwaitHelper.Continue(_task, continuation, _capture); }
        public void UnsafeOnCompleted(Action continuation) { OnCompleted(continuation); }
    }

    internal struct ConfiguredTask
    {
        private readonly Task _task;
        private readonly bool _capture;
        public ConfiguredTask(Task task, bool capture) { _task = task; _capture = capture; }
        public TaskAwaiter GetAwaiter() { return new TaskAwaiter(_task, _capture); }
    }

    internal struct ConfiguredTask<T>
    {
        private readonly Task<T> _task;
        private readonly bool _capture;
        public ConfiguredTask(Task<T> task, bool capture) { _task = task; _capture = capture; }
        public TaskAwaiter<T> GetAwaiter() { return new TaskAwaiter<T>(_task, _capture); }
    }
}

namespace Net40Probe
{
    internal static class TaskExtensions40
    {
        public static TaskAwaiter GetAwaiter(this Task task) { return new TaskAwaiter(task, true); }
        public static TaskAwaiter<T> GetAwaiter<T>(this Task<T> task) { return new TaskAwaiter<T>(task, true); }
        public static ConfiguredTask ConfigureAwait(this Task task, bool capture) { return new ConfiguredTask(task, capture); }
        public static ConfiguredTask<T> ConfigureAwait<T>(this Task<T> task, bool capture) { return new ConfiguredTask<T>(task, capture); }
    }

    /// <summary>補上 4.0 沒有的 Task.Run / Delay / WhenAll / WhenAny。</summary>
    internal static class Task40
    {
        // 計時器沒有參考時可能被回收，未到期前須保留
        private static readonly HashSet<Timer> LiveTimers = new HashSet<Timer>();

        public static Task<T> Run<T>(Func<T> func)
        {
            return Task.Factory.StartNew(func, CancellationToken.None, TaskCreationOptions.None, TaskScheduler.Default);
        }

        public static Task Delay(int milliseconds, CancellationToken token = default(CancellationToken))
        {
            var tcs = new TaskCompletionSource<bool>();
            if (token.IsCancellationRequested)
            {
                tcs.SetCanceled();
                return tcs.Task;
            }

            var timer = new Timer(_ => tcs.TrySetResult(true), null, Timeout.Infinite, Timeout.Infinite);
            lock (LiveTimers) LiveTimers.Add(timer);
            CancellationTokenRegistration registration = token.Register(() => tcs.TrySetCanceled());
            tcs.Task.ContinueWith(_ =>
            {
                lock (LiveTimers) LiveTimers.Remove(timer);
                timer.Dispose();
                registration.Dispose();
            }, CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default);

            // 清理動作登記完才啟動計時
            try { timer.Change(milliseconds, Timeout.Infinite); }
            catch (ObjectDisposedException) { /* 已先被取消 */ }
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
    }
}
