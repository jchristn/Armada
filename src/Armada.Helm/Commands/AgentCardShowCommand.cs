namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Show an employee's Agent Card.
    /// </summary>
    [Description("Show an employee's Agent Card")]
    public class AgentCardShowCommand : EmployeeCommandBase<EmployeeNameSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, EmployeeNameSettings settings, CancellationToken cancellationToken)
        {
            Employee? employee = await ReadEmployeeAsync(settings.Name).ConfigureAwait(false);
            if (employee == null)
            {
                HelmConsole.Error.MarkupLine("[red]Employee not found.[/]");
                return 1;
            }

            AgentCardDetail? detail = await GetAsync<AgentCardDetail>(PathOf(employee) + "/agent-card").ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                if (detail != null) Console.Out.WriteLine(AgentCardService.ToJson(detail.Card));
                return detail == null ? 1 : 0;
            }

            if (detail == null) return 1;
            AgentCardRendering.Write(detail);
            return 0;
        }
    }
}
