namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using System.IO;
    using System.Text.Json;
    using System.Threading;
    using Spectre.Console.Cli;
    using SyslogLogging;
    using Voltaic;
    using Voltaic.Core;
    using Voltaic.Mcp;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using Armada.Helm.Infrastructure;
    using Armada.Runtimes;
    using Armada.Server;
    using Armada.Server.Mcp;

    /// <summary>
    /// Run Armada as an MCP server over stdio (stdin/stdout).
    /// Designed to be launched by Claude Code or other MCP clients as a subprocess.
    /// </summary>
    [Description("Run MCP server over stdio for direct Claude Code integration")]
    public class McpStdioCommand : AsyncCommand<McpStdioSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, McpStdioSettings settings, CancellationToken cancellationToken)
        {
            // Load settings using Armada's configured serializer/options so camelCase settings.json is honored.
            ArmadaSettings armadaSettings = await ArmadaSettings.LoadAsync().ConfigureAwait(false);

            // stdio MCP opens this machine's database directly; a remote target must be reached over HTTP MCP instead
            // (armada mcp install --server ...). Refuse rather than silently serve the local database.
            AdmiralTargetRequest request = new AdmiralTargetRequest { Server = settings.Server, Token = settings.Token, Profile = settings.Profile };
            AdmiralTarget target = await AdmiralTargetResolver.CreateDefault(armadaSettings.AdmiralPort, armadaSettings.ApiKey).ResolveAsync(request, cancellationToken).ConfigureAwait(false);
            if (!target.IsLocal)
            {
                throw new AdmiralTargetException(
                    AdmiralTargetErrorEnum.LocalOnlyCommand,
                    "'armada mcp stdio' acts only on this machine's Admiral (it opens the local database directly), but the target is " + target.Describe()
                    + ". Point the MCP client at the remote Admiral's HTTP MCP endpoint with 'armada mcp install --server <url> --token <bearer>', or pass --profile local.",
                    "mcp stdio");
            }

            armadaSettings.InitializeDirectories();

            // Quiet logging -- stderr only, no console (stdout is the MCP transport)
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            logging.Settings.FileLogging = FileLoggingMode.FileWithDate;
            if (!Directory.Exists(armadaSettings.LogDirectory))
                Directory.CreateDirectory(armadaSettings.LogDirectory);
            logging.Settings.LogFilename = Path.Combine(armadaSettings.LogDirectory, "mcp-stdio.log");

            // Initialize database using DatabaseDriverFactory (supports SQLite and PostgreSQL)
            DatabaseDriver database = DatabaseDriverFactory.Create(armadaSettings.Database, logging);
            await MinimumUpgradeSource.RequireAsync(database, armadaSettings.Database).ConfigureAwait(false);

            // The same protection as the Admiral's start: an MCP client can start this process first after an update.
            await new MigrationBackupService(armadaSettings, logging).MigrateAsync(database, cancellationToken).ConfigureAwait(false);

            // Create stdio MCP server
            McpServer mcpServer = new McpServer();
            mcpServer.ServerName = Constants.ProductName;
            mcpServer.ServerVersion = Constants.ProductVersion;
            // Voltaic 2.1.4+ reports a throwing handler as a generic isError result; surface Armada's
            // exception messages (e.g. "captain not found") so agents can react to them, as before.
            mcpServer.IncludeToolExceptionMessages = true;
            mcpServer.UnknownToolHandler = McpToolCallAdapter.AnswerUnknownToolAsync;

            // Adapt Armada's JsonElement-based tool handlers to Voltaic's RpcParameters API.
            McpToolCallAdapter arguments = new McpToolCallAdapter();
            void RegisterAdapted(string name, string description, object inputSchema, Func<JsonElement?, Task<object>> handler)
            {
                arguments.Declare(name, inputSchema);
                mcpServer.RegisterTool(name, description, inputSchema, async (RpcParameters? parameters) =>
                {
                    JsonElement? args = null;
                    if (parameters != null && parameters.HasValue && !string.IsNullOrEmpty(parameters.RawJson))
                    {
                        using JsonDocument doc = JsonDocument.Parse(parameters.RawJson);
                        args = doc.RootElement.Clone();
                    }

                    // Same as the HTTP server: unknown arguments are refused and typed errors carry isError true.
                    McpToolError? unknown = arguments.RejectUnknownArguments(name, args, out string? ignored);
                    if (unknown != null) return McpToolCallAdapter.ToTransportResult(unknown);
                    if (ignored != null) logging.Warn("[McpStdioCommand] MCP tool " + name + " was called with argument " + ignored + ", which it does not declare");
                    return McpToolCallAdapter.ToTransportResult(await handler(args).ConfigureAwait(false));
                });
            }

            // Register the same tool names as the Admiral's HTTP MCP server (see McpStdioToolSet for the tools that
            // answer Unavailable without the Admiral process).
            using McpStdioToolSet toolSet = new McpStdioToolSet(armadaSettings, logging, database);
            toolSet.Register(RegisterAdapted);

            // AC4 parity with the HTTP MCP server: a usage tool call that omits a declared required argument is a
            // JSON-RPC invalid-params protocol error (-32602), not an isError tool result. Fail loudly on stderr
            // (stdout is the transport) when the library's dispatcher cannot be captured.
            if (!McpRequiredArgumentGuard.Install(mcpServer, Armada.Server.Mcp.Tools.McpUsageTools.ProtocolRequiredArguments))
                Console.Error.WriteLine("[McpStdioCommand] MCP required-argument guard not installed; the MCP library's tools/call dispatcher could not be captured");

            // Run until stdin closes or process is killed
            using CancellationTokenSource cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            Console.CancelKeyPress += (s, e) =>
            {
                e.Cancel = true;
                cts.Cancel();
            };

            await mcpServer.RunAsync(cts.Token).ConfigureAwait(false);

            return 0;
        }
    }
}
