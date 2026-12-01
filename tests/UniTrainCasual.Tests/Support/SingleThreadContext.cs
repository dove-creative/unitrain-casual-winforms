using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;

namespace BlackThunder.UniTrainCasual.Tests
{
    // Runs asynchronous work on the calling thread. Inline UniTest work continues after Task.Yield, which
    // would otherwise go to the thread pool, so candidates sharing the global game state could overlap.
    internal sealed class SingleThreadContext : SynchronizationContext
    {
        // Internal
        private readonly BlockingCollection<(SendOrPostCallback Callback, object? State)> _queue = new();


        // Content
        public static T Run<T>(Func<Task<T>> work)
        {
            var previous = Current;
            var context = new SingleThreadContext();
            SetSynchronizationContext(context);
            try
            {
                var task = work();
                task.ContinueWith(_ => context._queue.CompleteAdding(), TaskScheduler.Default);
                foreach (var (callback, state) in context._queue.GetConsumingEnumerable())
                    callback(state);

                return task.GetAwaiter().GetResult();
            }
            finally
            {
                SetSynchronizationContext(previous);
            }
        }

        public override void Post(SendOrPostCallback callback, object? state)
        {
            try
            {
                _queue.Add((callback, state));
            }
            catch (InvalidOperationException)
            {
                // The work has finished; a late continuation runs on the thread pool.
                ThreadPool.QueueUserWorkItem(_ => callback(state));
            }
        }

        public override void Send(SendOrPostCallback callback, object? state) =>
            throw new NotSupportedException("Synchronous calls into the test context are not supported.");
    }
}
