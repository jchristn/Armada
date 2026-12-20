namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using System.Text.Json;
    using System.Threading;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Enums;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;

    /// <summary>
    /// Set a configuration value.
    /// </summary>
    [Description("Set a configuration value")]
    public class ConfigSetCommand : BaseCommand<ConfigSetSettings>
    {
        /// <inheritdoc />
        protected override LocalOnlyCommandInfo? LocalOnly
        {
            get { return new LocalOnlyCommandInfo("config set", "it edits this machine's settings.json; change a remote Admiral's settings in its dashboard (Settings) or with PUT /api/v1/settings"); }
        }

        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ConfigSetSettings settings, CancellationToken cancellationToken)
        {
            RequireTarget();

            ArmadaSettings armadaSettings = await ArmadaSettings.LoadAsync().ConfigureAwait(false);

            string key = settings.Key.ToLowerInvariant();
            string value = settings.Value;
            string? restart = null;

            switch (key)
            {
                case "datadirectory":
                    armadaSettings.DataDirectory = value;
                    break;
                case "databasepath":
                    armadaSettings.DatabasePath = value;
                    break;
                case "logdirectory":
                    armadaSettings.LogDirectory = value;
                    break;
                case "docksdirectory":
                    armadaSettings.DocksDirectory = value;
                    break;
                case "reposdirectory":
                    armadaSettings.ReposDirectory = value;
                    break;
                case "admiralport":
                    if (!int.TryParse(value, out int admiralPort))
                    {
                        HelmConsole.Error.MarkupLine("[red]Invalid port number.[/]");
                        return 1;
                    }
                    armadaSettings.AdmiralPort = admiralPort;
                    break;
                case "mcpport":
                    if (!int.TryParse(value, out int mcpPort))
                    {
                        HelmConsole.Error.MarkupLine("[red]Invalid port number.[/]");
                        return 1;
                    }
                    armadaSettings.McpPort = mcpPort;
                    break;
                case "heartbeatintervalseconds":
                    if (!int.TryParse(value, out int hbInterval))
                    {
                        HelmConsole.Error.MarkupLine("[red]Invalid number.[/]");
                        return 1;
                    }
                    armadaSettings.HeartbeatIntervalSeconds = hbInterval;
                    break;
                case "stallthresholdminutes":
                    if (!int.TryParse(value, out int stallThreshold))
                    {
                        HelmConsole.Error.MarkupLine("[red]Invalid number.[/]");
                        return 1;
                    }
                    armadaSettings.StallThresholdMinutes = stallThreshold;
                    break;
                case "stagechecktimeoutminutes":
                    if (!int.TryParse(value, out int stageCheckTimeout) || stageCheckTimeout < 1 || stageCheckTimeout > 240)
                    {
                        HelmConsole.Error.MarkupLine("[red]Invalid number. Use 1 to 240.[/]");
                        return 1;
                    }
                    armadaSettings.StageCheckTimeoutMinutes = stageCheckTimeout;
                    break;
                case "landingmode":
                    if (!Enum.TryParse<LandingModeEnum>(value.Trim(), true, out LandingModeEnum landingMode)
                        || !Enum.IsDefined(typeof(LandingModeEnum), landingMode))
                    {
                        HelmConsole.Error.MarkupLine("[red]Invalid landing mode. Use one of: " + String.Join(", ", Enum.GetNames(typeof(LandingModeEnum))) + ".[/]");
                        return 1;
                    }
                    armadaSettings.LandingMode = landingMode;
                    break;
                case "apikey":
                    HelmConsole.Error.MarkupLine("[red]apiKey was removed in 2.0.0.[/] Sign in with [green]armada login[/], or create a personal token with [green]armada token create[/].");
                    return 1;
                case "defaultruntime":
                    if (!AgentRuntimeParser.TryParse(value, out AgentRuntimeEnum defaultRuntime))
                    {
                        HelmConsole.Error.MarkupLine("[red]" + Markup.Escape(AgentRuntimeParser.DescribeInvalid(value)) + "[/]");
                        return 1;
                    }
                    armadaSettings.DefaultRuntime = defaultRuntime.ToString();
                    break;
                case "notifications":
                    if (!bool.TryParse(value, out bool notif))
                    {
                        HelmConsole.Error.MarkupLine("[red]Invalid boolean. Use true or false.[/]");
                        return 1;
                    }
                    armadaSettings.Notifications = notif;
                    break;
                case "terminalbell":
                    if (!bool.TryParse(value, out bool bell))
                    {
                        HelmConsole.Error.MarkupLine("[red]Invalid boolean. Use true or false.[/]");
                        return 1;
                    }
                    armadaSettings.TerminalBell = bell;
                    break;
                case "maxcaptains":
                    if (!int.TryParse(value, out int maxCaptains))
                    {
                        HelmConsole.Error.MarkupLine("[red]Invalid number.[/]");
                        return 1;
                    }
                    armadaSettings.MaxCaptains = maxCaptains;
                    break;
                case "messagetemplates.enablecommitmetadata":
                    if (!bool.TryParse(value, out bool enableCommit))
                    {
                        HelmConsole.Error.MarkupLine("[red]Invalid boolean. Use true or false.[/]");
                        return 1;
                    }
                    armadaSettings.MessageTemplates.EnableCommitMetadata = enableCommit;
                    break;
                case "messagetemplates.enableprmetadata":
                    if (!bool.TryParse(value, out bool enablePr))
                    {
                        HelmConsole.Error.MarkupLine("[red]Invalid boolean. Use true or false.[/]");
                        return 1;
                    }
                    armadaSettings.MessageTemplates.EnablePrMetadata = enablePr;
                    break;
                case "messagetemplates.commitmessagetemplate":
                    armadaSettings.MessageTemplates.CommitMessageTemplate = value;
                    break;
                case "messagetemplates.prdescriptiontemplate":
                    armadaSettings.MessageTemplates.PrDescriptionTemplate = value;
                    break;
                case "messagetemplates.mergecommittemplate":
                    armadaSettings.MessageTemplates.MergeCommitTemplate = value;
                    break;
                case "a2a.publicbaseurl":
                    try
                    {
                        armadaSettings.A2A.PublicBaseUrl = value;
                    }
                    catch (ArgumentException ex)
                    {
                        HelmConsole.Error.MarkupLine("[red]" + Markup.Escape(ex.Message.Split(" (Parameter", 2)[0]) + "[/]");
                        return 1;
                    }

                    value = armadaSettings.A2A.PublicBaseUrl ?? "";
                    restart = "The Admiral reads settings.json when it starts: restart it to use the new address.";
                    break;
                default:
                    Armada.Core.ApiSurface.RetiredSurfaceEntry? removed = Armada.Core.ApiSurface.RetiredSurface.FindSetting(settings.Key);
                    if (removed != null)
                    {
                        HelmConsole.Error.MarkupLine("[red]" + Markup.Escape(Armada.Core.ApiSurface.RemovedNotice.FromEntry(removed).ToMessage()) + "[/]");
                        return 1;
                    }
                    HelmConsole.Error.MarkupLine($"[red]Unknown configuration key:[/] [bold]{Markup.Escape(settings.Key)}[/]");
                    AnsiConsole.MarkupLine("[dim]Valid keys: dataDirectory, databasePath, logDirectory, docksDirectory, reposDirectory, admiralPort, mcpPort, heartbeatIntervalSeconds, stallThresholdMinutes, stageCheckTimeoutMinutes, landingMode, apiKey, defaultRuntime, notifications, terminalBell, maxCaptains, messageTemplates.enableCommitMetadata, messageTemplates.enablePrMetadata, messageTemplates.commitMessageTemplate, messageTemplates.prDescriptionTemplate, messageTemplates.mergeCommitTemplate, a2a.publicBaseUrl[/]");
                    return 1;
            }

            await armadaSettings.SaveAsync().ConfigureAwait(false);
            AnsiConsole.MarkupLine($"[green]Set[/] [bold]{Markup.Escape(settings.Key)}[/] = [bold]{Markup.Escape(value)}[/]");
            if (restart != null) AnsiConsole.MarkupLine("[dim]" + Markup.Escape(restart) + "[/]");

            return 0;
        }
    }
}
