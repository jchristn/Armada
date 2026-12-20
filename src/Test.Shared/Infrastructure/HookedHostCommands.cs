namespace Test.Shared.Infrastructure
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Services;

    /// <summary>
    /// Host command executor that does something else while a command runs, and then lets the command fail, or that
    /// answers each command as the test says.
    /// </summary>
    internal sealed class HookedHostCommands : IHostCommandExecutor
    {
        private readonly Func<HostCommandRequest, CancellationToken, Task<HostCommandResult>> _Answer;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="meanwhile">What happens while a command runs.</param>
        internal HookedHostCommands(Func<Task> meanwhile)
        {
            _Answer = async (request, token) =>
            {
                await meanwhile().ConfigureAwait(false);
                return new HostCommandResult { ExitCode = 1 };
            };
        }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="answer">Answers each command.</param>
        internal HookedHostCommands(Func<HostCommandRequest, CancellationToken, Task<HostCommandResult>> answer)
        {
            _Answer = answer;
        }

        /// <inheritdoc />
        public Task<HostCommandResult> RunAsync(HostCommandRequest request, CancellationToken token = default)
        {
            return _Answer(request, token);
        }
    }
}
