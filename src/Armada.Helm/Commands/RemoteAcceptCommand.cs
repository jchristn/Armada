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
                accepted = await PostAsync<RemoteEmployee>(path + "/accept-card", new { }).ConfigureAwait(false);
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
