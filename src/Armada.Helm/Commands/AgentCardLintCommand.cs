namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Lint an employee's Agent Card.
    /// </summary>
    [Description("Check what an employee's Agent Card lacks")]
    public class AgentCardLintCommand : EmployeeCommandBase<EmployeeNameSettings>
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

            AgentCardLint? lint = await GetAsync<AgentCardLint>(PathOf(employee) + "/agent-card/lint").ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteJson(lint);
                return lint != null && lint.Passed ? 0 : 1;
            }

            if (lint == null) return 1;
            AgentCardRendering.WriteLint(lint);
            return lint.Passed ? 0 : 1;
        }
    }
}
