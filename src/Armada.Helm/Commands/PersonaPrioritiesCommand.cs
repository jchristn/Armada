namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Replace a persona's captain priorities (captain, login, runtime, model, endpoint and tier matchers) and set its
    /// selection strategy. The update carries only the fields given, so every other persona field keeps its value.
    /// </summary>
    [Description("Replace a persona's captain priorities, or set its selection strategy")]
    public class PersonaPrioritiesCommand : PersonaMatcherCommandBase<PersonaPrioritiesSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, PersonaPrioritiesSettings settings, CancellationToken cancellationToken)
        {
            bool hasPriorities = settings.Priorities != null && settings.Priorities.Length > 0;
            if (hasPriorities && settings.Clear)
            {
                HelmConsole.Error.MarkupLine("[red]Use --priority or --clear, not both.[/]");
                return 1;
            }

            string path = "/api/v1/personas/" + Uri.EscapeDataString(settings.Name);
            if (!hasPriorities && !settings.Clear && settings.Strategy == null)
            {
                Persona? current = await GetAsync<Persona>(path).ConfigureAwait(false);
                if (IsJsonMode(settings))
                {
                    WriteJson(current?.CaptainPriorities);
                    return 0;
                }

                if (current == null)
                {
                    AnsiConsole.MarkupLine("[red]Persona not found.[/]");
                    return 1;
                }

                PersonaRendering.Write(current, await PersonaLoginAccountsAsync(current).ConfigureAwait(false));
                await WriteMatchesNowAsync(current.Name).ConfigureAwait(false);
                return 0;
            }

            // Only the keys present are sent: an absent CaptainPriorities keeps the list, an explicit null
            // SelectionStrategy returns the persona to the server setting.
            Dictionary<string, object?> body = new Dictionary<string, object?>();
            if (settings.Strategy != null)
            {
                if (String.Equals(settings.Strategy.Trim(), "server", StringComparison.OrdinalIgnoreCase))
                {
                    body["SelectionStrategy"] = null;
                }
                else if (CaptainTargetText.TryParseStrategy(settings.Strategy, out CaptainSelectionStrategyEnum strategy))
                {
                    body["SelectionStrategy"] = strategy;
                }
                else
                {
                    HelmConsole.Error.MarkupLine("[red]--strategy must be one of: " + Markup.Escape(CaptainTargetText.AcceptedStrategies) + ", server.[/]");
                    return 1;
                }
            }

            List<PersonaCaptainPriority>? priorities = null;
            if (hasPriorities)
            {
                priorities = await ParseMatchersAsync("--priority", settings.Priorities!).ConfigureAwait(false);
                if (priorities == null) return 1;
                body["CaptainPriorities"] = priorities;
            }
            else if (settings.Clear)
            {
                priorities = new List<PersonaCaptainPriority>();
                body["CaptainPriorities"] = priorities;
            }

            Persona? updated = await PutAsync<Persona>(path, body).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteJson(updated);
                return 0;
            }

            if (priorities != null)
            {
                AnsiConsole.MarkupLine(priorities.Count == 0
                    ? $"[green]Captain priorities cleared for[/] [bold]{Markup.Escape(settings.Name)}[/]."
                    : $"[green]Captain priorities saved for[/] [bold]{Markup.Escape(settings.Name)}[/] ({priorities.Count} rows).");
            }
            else
            {
                AnsiConsole.MarkupLine($"[green]Selection strategy saved for[/] [bold]{Markup.Escape(settings.Name)}[/].");
            }

            if (updated != null)
            {
                PersonaRendering.Write(updated, await PersonaLoginAccountsAsync(updated).ConfigureAwait(false));
                if (priorities != null && priorities.Count > 0) await WriteMatchesNowAsync(updated.Name).ConfigureAwait(false);
            }

            return 0;
        }

        private async Task WriteMatchesNowAsync(string persona)
        {
            // What each row matches right now, from the same router the Admiral dispatches with; never reserves or
            // launches. A caller without access to the preview still sees the list.
            try
            {
                PersonaPriorityPreviewRequest request = new PersonaPriorityPreviewRequest { Persona = persona };
                PersonaPriorityPreview? preview = await PostAsync<PersonaPriorityPreview>("/api/v1/captain-selection/persona-priorities/preview", request).ConfigureAwait(false);
                if (preview != null) PersonaRendering.WriteMatchesNow(preview);
            }
            catch (System.Net.Http.HttpRequestException ex)
            {
                AnsiConsole.MarkupLine("[dim]Matches now is not available: " + Markup.Escape(ex.Message) + "[/]");
            }
        }
    }
}
