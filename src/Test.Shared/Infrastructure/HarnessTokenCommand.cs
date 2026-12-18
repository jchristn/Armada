namespace Test.Shared.Infrastructure
{
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console.Cli;
    using Armada.Helm.Commands;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// <c>armada mcp install</c> up to the point where it has its harness token: it writes no configuration, so it can run in the
    /// test process, where a person answers the password question.
    /// </summary>
    public sealed class HarnessTokenCommand : McpInstallCommand
    {
        /// <summary>
        /// The person at the terminal.
        /// </summary>
        public static FakeElevationPrompt Person { get; } = new FakeElevationPrompt();

        /// <summary>
        /// The token of the last run.
        /// </summary>
        public static string? LastToken { get; private set; } = null;

        /// <inheritdoc />
        protected override IElevationPrompt ElevationPrompt
        {
            get { return Person; }
        }

        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, McpInstallSettings settings, CancellationToken cancellationToken)
        {
            LastToken = null;
            LastToken = await GetHarnessTokenAsync(GetTarget(), settings.McpUrl!, cancellationToken).ConfigureAwait(false);
            return 0;
        }
    }
}
