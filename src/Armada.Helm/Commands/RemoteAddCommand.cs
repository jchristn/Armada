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
    /// Add a remote employee.
    /// </summary>
    [Description("Hire an agent outside Armada as a remote employee")]
    public class RemoteAddCommand : EmployeeCommandBase<RemoteAddSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, RemoteAddSettings settings, CancellationToken cancellationToken)
        {
            RemoteProtocolEnum protocol = RemoteProtocolEnum.A2A;
            if (!String.IsNullOrWhiteSpace(settings.Protocol) && !Enum.TryParse(settings.Protocol, true, out protocol))
            {
                HelmConsole.Error.MarkupLine("[red]Protocol is A2A or Mcp.[/]");
                return 1;
            }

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

            RemoteEmployeeRequest request = new RemoteEmployeeRequest
            {
                Protocol = protocol,
                Endpoint = settings.Endpoint.Trim(),
                Name = String.IsNullOrWhiteSpace(settings.Name) ? null : settings.Name.Trim(),
                McpTool = String.IsNullOrWhiteSpace(settings.McpTool) ? null : settings.McpTool.Trim(),
                CredentialSecretId = String.IsNullOrWhiteSpace(settings.CredentialSecret) ? null : settings.CredentialSecret.Trim(),
                Duties = duties.Count == 0 ? null : duties,
                ParentEmployeeId = managerId
            };
            RemoteEmployee? added = await PostAsync<RemoteEmployee>("/api/v1/remote-employees", request).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteJson(added);
                return added == null ? 1 : 0;
            }

            if (added == null) return 1;
            RemoteCommandText.Write("Added", added);
            return 0;
        }
    }
}
