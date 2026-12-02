namespace Armada.Helm.Commands
{
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Threading;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Helm.Rendering;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Add a new captain.
    /// </summary>
    [Description("Add a new captain")]
    public class CaptainAddCommand : BaseCommand<CaptainAddSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, CaptainAddSettings settings, CancellationToken cancellationToken)
        {
            AgentRuntimeEnum runtime = AgentRuntimeEnum.ClaudeCode;
            if (settings.Runtime != null && !AgentRuntimeParser.TryParse(settings.Runtime, out runtime))
            {
                HelmConsole.Error.MarkupLine("[red]" + Markup.Escape(AgentRuntimeParser.DescribeInvalid(settings.Runtime)) + "[/]");
                return 1;
            }

            if (runtime == AgentRuntimeEnum.Mux && String.IsNullOrWhiteSpace(settings.MuxEndpoint))
            {
                HelmConsole.Error.MarkupLine("[red]Mux captains require --mux-endpoint <name>.[/]");
                return 1;
            }

            if (runtime == AgentRuntimeEnum.ApiEndpoint && String.IsNullOrWhiteSpace(settings.ModelEndpointId))
            {
                HelmConsole.Error.MarkupLine("[red]API captains require --model-endpoint <endpoint-id>.[/]");
                return 1;
            }

            string? runtimeOptionsJson = runtime == AgentRuntimeEnum.Mux
                ? CaptainRuntimeOptions.Serialize(new MuxCaptainOptions
                {
                    ConfigDirectory = settings.MuxConfigDirectory,
                    Endpoint = settings.MuxEndpoint,
                    BaseUrl = settings.MuxBaseUrl,
                    AdapterType = settings.MuxAdapterType,
                    Temperature = settings.MuxTemperature,
                    MaxTokens = settings.MuxMaxTokens,
                    SystemPromptPath = settings.MuxSystemPromptPath,
                    ApprovalPolicy = settings.MuxApprovalPolicy
                })
                : null;

            string? loginId = null;
            if (!String.IsNullOrWhiteSpace(settings.Login))
            {
                RuntimeLoginLookup lookup = await FindRuntimeLoginAsync(settings.Login, runtime).ConfigureAwait(false);
                if (lookup.Login == null)
                {
                    HelmConsole.Error.MarkupLine("[red]" + Markup.Escape(lookup.Error ?? "Runtime login not found.") + "[/]");
                    return 1;
                }

                loginId = lookup.Login.Id;
            }

            StageTimeFlags stageTime = StageTimeFlags.Parse(settings);
            if (stageTime.Error != null)
            {
                HelmConsole.Error.MarkupLine("[red]" + Markup.Escape(stageTime.Error) + "[/]");
                return 1;
            }

            Dictionary<string, object?> body = new Dictionary<string, object?>
            {
                ["LoginId"] = loginId,
                ["Name"] = settings.Name,
                ["Runtime"] = runtime,
                ["Active"] = settings.Active ?? true,
                ["ModelEndpointId"] = runtime == AgentRuntimeEnum.ApiEndpoint ? settings.ModelEndpointId?.Trim() : null,
                ["Model"] = String.IsNullOrWhiteSpace(settings.Model) ? null : settings.Model.Trim(),
                ["RuntimeOptionsJson"] = runtimeOptionsJson
            };
            stageTime.ApplyTo(body);

            Captain? captain = await PostAsync<Captain>("/api/v1/captains", body).ConfigureAwait(false);

            if (captain != null)
            {
                AnsiConsole.MarkupLine($"[green]Captain recruited![/] [bold]{Markup.Escape(captain.Name)}[/] [dim]({Markup.Escape(captain.Id)})[/] using [dodgerblue1]{Markup.Escape(RuntimeLoginRendering.RuntimeText(captain.Runtime))}[/]");
                if (captain.Login != null)
                    AnsiConsole.MarkupLine($"  Runs as login [bold]{Markup.Escape(RuntimeLoginRendering.SummaryText(captain.Login))}[/].");
                AnsiConsole.MarkupLine($"  Dispatch work with [green]armada go \"your task\"[/].");
            }

            return 0;
        }
    }
}
