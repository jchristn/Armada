namespace Test.Shared.Infrastructure
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Services;

    /// <summary>
    /// Runs nothing and counts what it was asked to run.
    /// </summary>
    public sealed class CountingHostCommandExecutor : IHostCommandExecutor
    {
        private readonly TaskCompletionSource<bool> _Ran = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _Count = 0;

        /// <summary>
        /// Commands asked for.
        /// </summary>
        public int Count => Volatile.Read(ref _Count);

        /// <summary>
        /// Completes with the first command.
        /// </summary>
        public Task Ran => _Ran.Task;

        /// <inheritdoc />
        public Task<HostCommandResult> RunAsync(HostCommandRequest request, CancellationToken token = default)
        {
            Interlocked.Increment(ref _Count);
            _Ran.TrySetResult(true);
            return Task.FromResult(new HostCommandResult { ExitCode = 0 });
        }
    }
}
