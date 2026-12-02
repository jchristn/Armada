namespace Armada.Helm.Commands
{
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;

    /// <summary>
    /// Update an existing captain.
    /// </summary>
    public class CaptainUpdateCommand : BaseCommand<CaptainUpdateSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, CaptainUpdateSettings settings, CancellationToken cancellationToken)
        {
            EnumerationResult<Captain>? captainResult = await GetAsync<EnumerationResult<Captain>>("/api/v1/captains").ConfigureAwait(false);
            List<Captain> captains = captainResult?.Objects ?? new List<Captain>();

            Captain? captain = settings.Captain.StartsWith("cpt_", StringComparison.OrdinalIgnoreCase)
                ? captains.FirstOrDefault(c => c.Id.Equals(settings.Captain, StringComparison.OrdinalIgnoreCase))
                : EntityResolver.ResolveCaptain(captains, settings.Captain);

            if (captain == null)
            {
                HelmConsole.Error.MarkupLine($"[red]Captain not found:[/] {Markup.Escape(settings.Captain)}");
                return 1;
            }

            Captain? current = await GetAsync<Captain>("/api/v1/captains/" + captain.Id).ConfigureAwait(false);
            if (current == null)
            {
                HelmConsole.Error.MarkupLine($"[red]Captain not found:[/] {Markup.Escape(captain.Id)}");
                return 1;
            }

            AgentRuntimeEnum runtime = current.Runtime;
            if (settings.Runtime != null && !AgentRuntimeParser.TryParse(settings.Runtime, out runtime))
            {
                HelmConsole.Error.MarkupLine("[red]" + Markup.Escape(AgentRuntimeParser.DescribeInvalid(settings.Runtime)) + "[/]");
                return 1;
            }

            MuxCaptainOptions muxOptions = current.Runtime == AgentRuntimeEnum.Mux
                ? (CaptainRuntimeOptions.GetMuxOptions(current) ?? new MuxCaptainOptions())
                : new MuxCaptainOptions();

            if (runtime == AgentRuntimeEnum.Mux)
            {
                if (settings.MuxConfigDirectory != null) muxOptions.ConfigDirectory = settings.MuxConfigDirectory;
                if (settings.MuxEndpoint != null) muxOptions.Endpoint = settings.MuxEndpoint;
                if (settings.MuxBaseUrl != null) muxOptions.BaseUrl = settings.MuxBaseUrl;
                if (settings.MuxAdapterType != null) muxOptions.AdapterType = settings.MuxAdapterType;
                if (settings.MuxTemperature.HasValue) muxOptions.Temperature = settings.MuxTemperature;
                if (settings.MuxMaxTokens.HasValue) muxOptions.MaxTokens = settings.MuxMaxTokens;
                if (settings.MuxSystemPromptPath != null) muxOptions.SystemPromptPath = settings.MuxSystemPromptPath;
                if (settings.MuxApprovalPolicy != null) muxOptions.ApprovalPolicy = settings.MuxApprovalPolicy;

                if (String.IsNullOrWhiteSpace(muxOptions.Endpoint))
                {
                    HelmConsole.Error.MarkupLine("[red]Mux captains require --mux-endpoint <name>.[/]");
                    return 1;
                }
            }

            string? modelEndpointId = runtime == AgentRuntimeEnum.ApiEndpoint
                ? (settings.ModelEndpointId ?? current.ModelEndpointId)?.Trim() : null;
            if (runtime == AgentRuntimeEnum.ApiEndpoint && String.IsNullOrWhiteSpace(modelEndpointId))
            {
                HelmConsole.Error.MarkupLine("[red]API captains require --model-endpoint <endpoint-id>.[/]");
                return 1;
            }

            if (settings.HostDefault && !String.IsNullOrWhiteSpace(settings.Login))
            {
                HelmConsole.Error.MarkupLine("[red]Use --login or --host-default, not both.[/]");
                return 1;
            }

            Dictionary<string, object?> body = new Dictionary<string, object?>
            {
                ["Id"] = current.Id,
                ["TenantId"] = current.TenantId,
                ["UserId"] = current.UserId,
                ["Name"] = String.IsNullOrWhiteSpace(settings.Name) ? current.Name : settings.Name.Trim(),
                ["Runtime"] = runtime,
                ["Active"] = settings.Active ?? current.Active,
                ["ModelEndpointId"] = modelEndpointId,
                ["Model"] = settings.Model != null ? (String.IsNullOrWhiteSpace(settings.Model) ? null : settings.Model.Trim()) : current.Model,
                ["SystemInstructions"] = current.SystemInstructions,
                ["AllowedPersonas"] = current.AllowedPersonas,
                ["PreferredPersona"] = current.PreferredPersona,
                ["RuntimeOptionsJson"] = runtime == AgentRuntimeEnum.Mux ? CaptainRuntimeOptions.Serialize(muxOptions) : null
            };

            // LoginId is sent only when it changes: omitted keeps the binding, an empty string returns the captain to
            // the host default login.
            StageTimeFlags stageTime = StageTimeFlags.Parse(settings);
            if (stageTime.Error != null)
            {
                HelmConsole.Error.MarkupLine("[red]" + Markup.Escape(stageTime.Error) + "[/]");
                return 1;
            }

            // Stage time settings (1.7.0) are sent only when a flag is given; omitted keeps them, inherit clears one.
            stageTime.ApplyTo(body);
            if (settings.HostDefault) body["LoginId"] = "";
            else if (!String.IsNullOrWhiteSpace(settings.Login))
            {
                RuntimeLoginLookup lookup = await FindRuntimeLoginAsync(settings.Login, runtime).ConfigureAwait(false);
                if (lookup.Login == null)
                {
                    HelmConsole.Error.MarkupLine("[red]" + Markup.Escape(lookup.Error ?? "Runtime login not found.") + "[/]");
                    return 1;
                }

                body["LoginId"] = lookup.Login.Id;
            }

            Captain? updated = await PutAsync<Captain>("/api/v1/captains/" + current.Id, body).ConfigureAwait(false);
            if (updated == null)
            {
                HelmConsole.Error.MarkupLine($"[red]Failed to update captain:[/] {Markup.Escape(current.Id)}");
                return 1;
            }

            AnsiConsole.MarkupLine($"[green]Captain updated:[/] [bold]{Markup.Escape(updated.Name)}[/] [dim]({Markup.Escape(updated.Id)})[/]");
            // The update reply may carry only LoginId; read the captain back so the confirmation names the login it now
            // runs as instead of claiming the host default.
            if (updated.Login == null && !String.IsNullOrEmpty(updated.LoginId))
                updated = await GetAsync<Captain>("/api/v1/captains/" + updated.Id).ConfigureAwait(false) ?? updated;
            AnsiConsole.MarkupLine("  Login: " + Markup.Escape(updated.Login != null ? RuntimeLoginRendering.SummaryText(updated.Login)
                : String.IsNullOrEmpty(updated.LoginId) ? "host default" : updated.LoginId!));
            return 0;
        }
    }
}
