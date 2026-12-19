namespace Test.Shared.Infrastructure
{
    using System.Collections.Concurrent;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Services;

    /// <summary>
    /// Records the commands it is given and lets the one named "wait" run until it is cancelled.
    /// </summary>
    public sealed class WaitingHostCommandExecutor : IHostCommandExecutor
    {
        /// <summary>What happened, in order.</summary>
        public ConcurrentQueue<string> Events { get; } = new ConcurrentQueue<string>();

        /// <inheritdoc />
        public async Task<HostCommandResult> RunAsync(HostCommandRequest request, CancellationToken token = default)
        {
            Events.Enqueue(request.Executable);
            try
            {
                if (request.Executable == "wait") await Task.Delay(Timeout.Infinite, token).ConfigureAwait(false);
            }
            catch (TaskCanceledException)
            {
                Events.Enqueue("stopped");
                throw;
            }

            return new HostCommandResult { ExitCode = 0 };
        }
    }
}
