namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// <c>armada persona stage-time &lt;name&gt;</c>: show a persona's stage time settings (1.7.0), or set or clear them with
    /// <c>--first-response-timeout</c>, <c>--stage-budget</c> and <c>--overrun-action</c>. Sends only the given fields with
    /// <c>PUT /api/v1/personas/{name}</c>, so every other persona field keeps its stored value.
    /// </summary>
    [Description("Show or set a persona's stage time settings")]
    public class PersonaStageTimeCommand : BaseCommand<PersonaStageTimeSettings>
    {
        /// <summary>
        /// Execute the command.
        /// </summary>
        /// <param name="context">Command context.</param>
        /// <param name="settings">Settings.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Exit code: 0 on success, 1 on a usage error or a missing persona.</returns>
        /// <exception cref="ArgumentNullException">Thrown when settings is null.</exception>
        public override async Task<int> ExecuteAsync(CommandContext context, PersonaStageTimeSettings settings, CancellationToken cancellationToken)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            StageTimeFlags flags = StageTimeFlags.Parse(settings);
            if (flags.Error != null)
            {
                HelmConsole.Error.MarkupLine("[red]" + Markup.Escape(flags.Error) + "[/]");
                return 1;
            }

            string path = "/api/v1/personas/" + Uri.EscapeDataString(settings.Name.Trim());
            Persona? persona = await GetAsync<Persona>(path).ConfigureAwait(false);
            if (persona == null)
            {
                HelmConsole.Error.MarkupLine("[red]Persona not found: " + Markup.Escape(settings.Name) + ". List personas with: armada persona list[/]");
                return 1;
            }

            if (flags.Any)
            {
                Dictionary<string, object?> body = new Dictionary<string, object?>();
                flags.ApplyTo(body);
                persona = await PutAsync<Persona>(path, body).ConfigureAwait(false);
                if (persona == null)
                {
                    HelmConsole.Error.MarkupLine("[red]Failed to update persona: " + Markup.Escape(settings.Name) + "[/]");
                    return 1;
                }
            }

            if (IsJsonMode(settings))
            {
                WriteJson(new { persona.Name, persona.FirstResponseTimeoutMs, persona.StageBudgetMinutes, persona.OverrunAction });
                return 0;
            }

            AnsiConsole.MarkupLine((flags.Any ? "[green]Saved.[/] " : "") + "[bold]" + Markup.Escape(persona.Name) + "[/] stage time: "
                + Markup.Escape(StageTimeFlags.Describe(persona.FirstResponseTimeoutMs, persona.StageBudgetMinutes, persona.OverrunAction)));
            if (!flags.Any) AnsiConsole.MarkupLine("[dim]Set with --first-response-timeout <seconds>, --stage-budget <minutes>, --overrun-action reroute|warn|fail; inherit clears one.[/]");
            return 0;
        }
    }
}
