namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using System.Text.Json;
    using System.Threading;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Enums;
    using Armada.Core.Settings;
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;

    /// <summary>
    /// Interactive first-time setup.
    /// </summary>
    [Description("Interactive first-time setup")]
    public class ConfigInitCommand : BaseCommand<ConfigInitSettings>
    {
        /// <inheritdoc />
        protected override LocalOnlyCommandInfo? LocalOnly
        {
            get { return new LocalOnlyCommandInfo("config init", "it rewrites this machine's settings.json and data directory"); }
        }

        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ConfigInitSettings settings, CancellationToken cancellationToken)
        {
            RequireTarget();

            Program.WriteBanner();
            AnsiConsole.WriteLine();
            AnsiConsole.MarkupLine("[bold dodgerblue1]First-Time Setup[/]");
            AnsiConsole.WriteLine();

            // Check for existing configuration
            bool existingConfig = File.Exists(ArmadaSettings.DefaultSettingsPath);
            bool existingData = Directory.Exists(Core.Constants.DefaultDataDirectory)
                && Directory.GetFiles(Core.Constants.DefaultDataDirectory).Length > 0;

            if (existingConfig || existingData)
            {
                AnsiConsole.MarkupLine("[gold1]Existing configuration detected:[/]");
                if (existingConfig)
                    AnsiConsole.MarkupLine($"  [dim]Settings:[/] {Markup.Escape(ArmadaSettings.DefaultSettingsPath)}");
                if (existingData)
                    AnsiConsole.MarkupLine($"  [dim]Data:[/]     {Markup.Escape(Core.Constants.DefaultDataDirectory)}");
                AnsiConsole.WriteLine();

                bool wipe = AnsiConsole.Confirm(
                    "[bold red]Delete existing configuration and data?[/]",
                    defaultValue: false);

                if (wipe)
                {
                    // Stop embedded server if running (releases DB and file locks)
                    EmbeddedServer.Stop();

                    // Stop a standalone server too, and keep its files if shutdown cannot be proved.
                    bool stopped = await StopLocalServerAndWaitAsync(async () =>
                    {
                        using (HttpClient client = CreateAdminHttpClient(TimeSpan.FromSeconds(3)))
                        using (HttpResponseMessage response = await client.PostAsync(GetLocalBaseUrl() + "/api/v1/server/stop", null).ConfigureAwait(false))
                        {
                            response.EnsureSuccessStatusCode();
                        }
                    }, cancellationToken).ConfigureAwait(false);
                    if (!stopped)
                    {
                        AnsiConsole.MarkupLine("[red]Could not confirm that the Admiral server stopped. Existing configuration was kept.[/]");
                        return 1;
                    }

                    if (existingConfig) File.Delete(ArmadaSettings.DefaultSettingsPath);
                    if (existingData)
                    {
                        try
                        {
                            Core.Services.DirectoryRemoval.Delete(Core.Constants.DefaultDataDirectory);
                        }
                        catch (IOException)
                        {
                            // Retry after a brief delay for file handles to release
                            await Task.Delay(1000).ConfigureAwait(false);
                            try
                            {
                                Core.Services.DirectoryRemoval.Delete(Core.Constants.DefaultDataDirectory);
                            }
                            catch (IOException ex)
                            {
                                HelmConsole.Error.MarkupLine($"[red]Could not delete data directory:[/] {Markup.Escape(ex.Message)}");
                                AnsiConsole.MarkupLine("[gold1]Close any running armada commands (watch, go --log) and try again.[/]");
                                return 1;
                            }
                        }
                        AnsiConsole.MarkupLine("[dim]Previous configuration and data deleted.[/]");
                    }
                    AnsiConsole.WriteLine();
                }
            }

            ArmadaSettings armadaSettings = await ArmadaSettings.LoadAsync().ConfigureAwait(false);

            // Data directory
            string dataDir = AnsiConsole.Ask(
                "[dodgerblue1]Data directory[/]:",
                armadaSettings.DataDirectory);
            armadaSettings.DataDirectory = dataDir;

            // Admiral port
            int admiralPort = AnsiConsole.Ask(
                "[dodgerblue1]Admiral API port[/]:",
                armadaSettings.AdmiralPort);
            armadaSettings.AdmiralPort = admiralPort;

            // MCP port
            int mcpPort = AnsiConsole.Ask(
                "[dodgerblue1]MCP server port[/]:",
                armadaSettings.McpPort);
            armadaSettings.McpPort = mcpPort;

            // Default landing mode
            LandingModeEnum currentLandingMode = armadaSettings.LandingMode ?? LandingModeEnum.MergeAndPush;
            List<LandingModeEnum> landingChoices = new List<LandingModeEnum> { currentLandingMode };
            foreach (LandingModeEnum choice in new[] { LandingModeEnum.MergeAndPush, LandingModeEnum.LocalMerge, LandingModeEnum.PullRequest, LandingModeEnum.MergeQueue, LandingModeEnum.None })
            {
                if (choice != currentLandingMode) landingChoices.Add(choice);
            }

            LandingModeEnum landingMode = AnsiConsole.Prompt(
                new SelectionPrompt<LandingModeEnum>()
                    .Title("[dodgerblue1]Default landing mode for finished missions[/]:")
                    .AddChoices(landingChoices)
                    .UseConverter(DescribeLandingMode));
            armadaSettings.LandingMode = landingMode;

            // Save
            await armadaSettings.SaveAsync().ConfigureAwait(false);
            armadaSettings.InitializeDirectories();

            AnsiConsole.WriteLine();
            AnsiConsole.MarkupLine("[green]Configuration saved![/]");
            AnsiConsole.MarkupLine($"[dim]  Settings: {Markup.Escape(ArmadaSettings.DefaultSettingsPath)}[/]");
            AnsiConsole.MarkupLine($"[dim]  Data:     {Markup.Escape(armadaSettings.DataDirectory)}[/]");
            AnsiConsole.WriteLine();
            AnsiConsole.MarkupLine("Next steps:");
            AnsiConsole.MarkupLine("  [green]armada server start[/]    Start the Admiral server");
            AnsiConsole.MarkupLine("  [green]armada fleet add[/]       Register a fleet");
            AnsiConsole.MarkupLine("  [green]armada vessel add[/]      Register a repository");

            return 0;
        }

        private static string DescribeLandingMode(LandingModeEnum mode)
        {
            switch (mode)
            {
                case LandingModeEnum.MergeAndPush:
                    return "MergeAndPush - verify in the isolated dock, then push the verified commit";
                case LandingModeEnum.LocalMerge:
                    return "LocalMerge - merge into your working directory, no push";
                case LandingModeEnum.PullRequest:
                    return "PullRequest - push the branch and open a pull request";
                case LandingModeEnum.MergeQueue:
                    return "MergeQueue - validated merge through the merge queue";
                case LandingModeEnum.None:
                    return "None - leave the branch for manual integration";
                default:
                    return mode.ToString();
            }
        }
    }
}
