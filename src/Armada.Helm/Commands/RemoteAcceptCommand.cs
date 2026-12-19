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
    /// Accept a remote employee's changed Agent Card, or an agent a peer announced.
    /// </summary>
    [Description("Accept a remote employee's changed Agent Card, or accept an agent a peer announced into a tree")]
    public class RemoteAcceptCommand : EmployeeCommandBase<RemoteEmployeeCommandSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, RemoteEmployeeCommandSettings settings, CancellationToken cancellationToken)
        {
            string path = "/api/v1/remote-employees/" + Uri.EscapeDataString(settings.Employee.Trim());
            RemoteEmployee? current = await GetAsync<RemoteEmployee>(path).ConfigureAwait(false);
            if (current == null) return 1;
            RemoteEmployee? accepted;
            if (current.Agent.AcceptedUtc == null)
            {
                List<DutyEnum>? duties = RemoteCommandText.Duties(settings.Duties);
                if (duties == null) return 1;
                string? managerId = null;
                if (!String.IsNullOrWhiteSpace(settings.Manager))
                {
                    Employee? manager = await ReadEmployeeAsync(settings.Manager).ConfigureAwait(false);
                    if (manager == null)
                    {
                        HelmConsole.Error.MarkupLine("[red]Employee not found: " + Markup.Escape(settings.Manager) + "[/]");
                        return 1;
                    }

                    managerId = manager.Id;
                }

                accepted = await PostAsync<RemoteEmployee>(path + "/hire", new RemoteHireRequest { ParentEmployeeId = managerId, Duties = duties.Count == 0 ? null : duties }).ConfigureAwait(false);
            }
            else
            {
                // Only a card whose changes were read is accepted: the one just shown, or the one named.
                string? card = settings.Card;
                if (String.IsNullOrWhiteSpace(card) && current.PendingCardHash != null)
                {
                    if (!IsJsonMode(settings)) RemoteCommandText.Write("Changed", current);
                    if (IsJsonMode(settings) || !HelmSecretInput.CanPrompt())
                    {
                        HelmConsole.Error.MarkupLine("[red]Not accepted.[/] Name the changed card you read with --card <HASH>; remote refresh prints it.");
                        return 1;
                    }

                    if (!HelmConfirmation.Ask(false, false, "Accept the changed card of " + current.Employee.Name + "?", "It takes work again.")) return 1;
                    card = current.PendingCardHash;
                }

                accepted = await PostAsync<RemoteEmployee>(path + "/accept-card", new RemoteCardAcceptRequest { PendingCardHash = card }).ConfigureAwait(false);
            }

            if (IsJsonMode(settings))
            {
                WriteJson(accepted);
                return accepted == null ? 1 : 0;
            }

            if (accepted == null) return 1;
            RemoteCommandText.Write("Accepted", accepted);
            return 0;
        }
    }
}
