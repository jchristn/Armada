namespace Test.Shared.Infrastructure
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Services;

    /// <summary>
    /// Host command executor that does something else while a command runs, and then lets the command fail.
    /// </summary>
    internal sealed class HookedHostCommands : IHostCommandExecutor
    {
        private readonly Func<Task> _Meanwhile;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="meanwhile">What happens while a command runs.</param>
        internal HookedHostCommands(Func<Task> meanwhile)
        {
            _Meanwhile = meanwhile;
        }

        /// <inheritdoc />
        public async Task<HostCommandResult> RunAsync(HostCommandRequest request, CancellationToken token = default)
        {
            await _Meanwhile().ConfigureAwait(false);
            return new HostCommandResult { ExitCode = 1 };
        }
    }
}
