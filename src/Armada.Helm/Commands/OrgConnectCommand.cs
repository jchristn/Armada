namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Connect two teams.
    /// </summary>
    [Description("Connect the teams under two employees, so that their employees reach each other")]
    public class OrgConnectCommand : EmployeeCommandBase<OrgConnectSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, OrgConnectSettings settings, CancellationToken cancellationToken)
        {
            Employee? first = await ReadEmployeeAsync(settings.First).ConfigureAwait(false);
            Employee? second = await ReadEmployeeAsync(settings.Second).ConfigureAwait(false);
            if (first == null || second == null)
            {
                HelmConsole.Error.MarkupLine("[red]Employee not found: " + Markup.Escape(first == null ? settings.First : settings.Second) + "[/]");
                return 1;
            }

            TeamConnectionRequest request = new TeamConnectionRequest
            {
                FirstEmployeeId = first.Id,
                SecondEmployeeId = second.Id,
                Reason = String.IsNullOrWhiteSpace(settings.Reason) ? null : settings.Reason.Trim()
            };
            TeamConnection? connection = await PostAsync<TeamConnection>("/api/v1/team-connections", request).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteJson(connection);
                return connection == null ? 1 : 0;
            }

            if (connection == null) return 1;
            AnsiConsole.MarkupLine("[green]Connected[/] the teams of " + Markup.Escape(first.Name) + " and " + Markup.Escape(second.Name) + " [dim]" + Markup.Escape(connection.Id) + "[/]");
            return 0;
        }
    }
}
