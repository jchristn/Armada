namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Register a peer.
    /// </summary>
    [Description("Register a peer: another agent system that may send tasks to exposed employees")]
    public class PeerAddCommand : BaseCommand<PeerAddSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, PeerAddSettings settings, CancellationToken cancellationToken)
        {
            List<DutyEnum> duties = new List<DutyEnum>();
            foreach (string text in settings.Duties ?? Array.Empty<string>())
            {
                if (!Enum.TryParse(text, true, out DutyEnum duty))
                {
                    HelmConsole.Error.MarkupLine("[red]Unknown duty: " + Markup.Escape(text) + ". Duties: " + String.Join(", ", Enum.GetNames<DutyEnum>()) + "[/]");
                    return 1;
                }

                duties.Add(duty);
            }

            A2APeerRequest request = new A2APeerRequest
            {
                Name = settings.Name.Trim(),
                Description = String.IsNullOrWhiteSpace(settings.Description) ? null : settings.Description.Trim(),
                Employees = settings.Employees?.Select(e => e.Trim()).ToList(),
                Duties = duties.Count == 0 ? null : duties,
                TasksPerHour = settings.PerHour,
                TasksAtOnce = settings.AtOnce,
                TasksPerDay = settings.PerDay
            };
            A2APeerRegistration? created = await PostAsync<A2APeerRegistration>("/api/v1/a2a/peers", request).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteJson(created);
                return created == null ? 1 : 0;
            }

            if (created == null) return 1;
            AnsiConsole.MarkupLine("[green]Registered[/] peer " + Markup.Escape(created.Peer.Name) + " [dim]" + Markup.Escape(created.Peer.Id) + "[/]");
            AnsiConsole.MarkupLine("Its credential, shown only now: [bold]" + Markup.Escape(created.Credential) + "[/]");
            return 0;
        }
    }
}
