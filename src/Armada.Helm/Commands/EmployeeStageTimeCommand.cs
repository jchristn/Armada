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
    /// <c>armada employee stage-time &lt;name&gt;</c>: show an employee's stage time settings (1.7.0), or set or clear them with
    /// <c>--first-response-timeout</c>, <c>--stage-budget</c> and <c>--overrun-action</c>. Sends only the given fields with
    /// <c>PUT /api/v1/employees/{id}</c>, so every other employee field keeps its stored value.
    /// </summary>
    [Description("Show or set an employee's stage time settings")]
    public class EmployeeStageTimeCommand : EmployeeCommandBase<EmployeeStageTimeSettings>
    {
        /// <summary>
        /// Execute the command.
        /// </summary>
        /// <param name="context">Command context.</param>
        /// <param name="settings">Settings.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Exit code: 0 on success, 1 on a usage error or a missing employee.</returns>
        /// <exception cref="ArgumentNullException">Thrown when settings is null.</exception>
        public override async Task<int> ExecuteAsync(CommandContext context, EmployeeStageTimeSettings settings, CancellationToken cancellationToken)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            StageTimeFlags flags = StageTimeFlags.Parse(settings);
            if (flags.Error != null)
            {
                HelmConsole.Error.MarkupLine("[red]" + Markup.Escape(flags.Error) + "[/]");
                return 1;
            }

            Employee? employee = await ReadEmployeeAsync(settings.Name).ConfigureAwait(false);
            if (employee == null)
            {
                HelmConsole.Error.MarkupLine("[red]Employee not found: " + Markup.Escape(settings.Name) + ". List employees with: armada employee list[/]");
                return 1;
            }

            if (flags.Any)
            {
                Dictionary<string, object?> body = new Dictionary<string, object?>();
                flags.ApplyTo(body);
                employee = await PutAsync<Employee>(PathOf(employee), body).ConfigureAwait(false);
                if (employee == null)
                {
                    HelmConsole.Error.MarkupLine("[red]Failed to update employee: " + Markup.Escape(settings.Name) + "[/]");
                    return 1;
                }
            }

            if (IsJsonMode(settings))
            {
                WriteJson(new { employee.Name, employee.FirstResponseTimeoutMs, employee.StageBudgetMinutes, employee.OverrunAction });
                return 0;
            }

            AnsiConsole.MarkupLine((flags.Any ? "[green]Saved.[/] " : "") + "[bold]" + Markup.Escape(employee.Name) + "[/] stage time: "
                + Markup.Escape(StageTimeFlags.Describe(employee.FirstResponseTimeoutMs, employee.StageBudgetMinutes, employee.OverrunAction)));
            if (!flags.Any) AnsiConsole.MarkupLine("[dim]Set with --first-response-timeout <seconds>, --stage-budget <minutes>, --overrun-action reroute|warn|fail; inherit clears one.[/]");
            return 0;
        }
    }
}
