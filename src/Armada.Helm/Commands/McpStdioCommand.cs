namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.IO;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console.Cli;
    using Armada.Core.Settings;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Connect an MCP client that starts its servers as processes to the running Admiral. Started by the client, never by hand:
    /// standard input and output carry MCP messages.
    /// </summary>
    [Description("Bridge an MCP client's stdin and stdout to the running Admiral's MCP endpoint")]
    public class McpStdioCommand : AsyncCommand<McpStdioSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, McpStdioSettings settings, CancellationToken cancellationToken)
        {
            ArmadaSettings local = await ArmadaSettings.LoadAsync().ConfigureAwait(false);
            AdmiralTargetRequest request = new AdmiralTargetRequest { Server = settings.Server, Token = settings.Token, Profile = settings.Profile };
            AdmiralTarget target = await AdmiralTargetResolver.CreateDefault(local.AdmiralPort).ResolveAsync(request, cancellationToken).ConfigureAwait(false);

            string? runToken = Environment.GetEnvironmentVariable(McpBridgeCredential.RunTokenVariable);
            string? given = target.CredentialSource == AdmiralCredentialSourceEnum.Flag || target.CredentialSource == AdmiralCredentialSourceEnum.Environment ? target.Token : null;
            HarnessTokenRecord? stored = runToken == null && given == null
                ? await HarnessTokenStore.CreateDefault().ReadAsync(target.BaseUrl, cancellationToken).ConfigureAwait(false)
                : null;
            McpBridgeCredential credential = McpBridgeCredential.Select(runToken, given, stored?.Token, target.BaseUrl);

            string? runUrl = credential.IsRunToken ? Environment.GetEnvironmentVariable(McpBridgeCredential.RunUrlVariable) : null;
            string mcpUrl = !String.IsNullOrWhiteSpace(runUrl) ? runUrl : McpEndpoints.Resolve(target, settings.McpUrl, local);
            if (McpEndpoints.IsUnprotected(mcpUrl))
                Console.Error.WriteLine("armada mcp stdio: " + mcpUrl + " is plain HTTP, so the token crosses the network unencrypted. Use https:// through a TLS-terminating proxy.");

            using CancellationTokenSource stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            ConsoleCancelEventHandler onCancel = (object? sender, ConsoleCancelEventArgs e) =>
            {
                e.Cancel = true;
                stop.Cancel();
            };
            Console.CancelKeyPress += onCancel;
            try
            {
                UTF8Encoding encoding = new UTF8Encoding(false);
                using StreamReader input = new StreamReader(Console.OpenStandardInput(), encoding);
                using StreamWriter output = new StreamWriter(Console.OpenStandardOutput(), encoding);
                using McpStdioBridge bridge = new McpStdioBridge(mcpUrl, credential, output, Console.Error);
                await bridge.RunAsync(input, stop.Token).ConfigureAwait(false);
            }
            finally
            {
                Console.CancelKeyPress -= onCancel;
            }

            return 0;
        }
    }
}
