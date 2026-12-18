namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;
    using Spectre.Console;
    using Spectre.Console.Cli;

    /// <summary>
    /// Show the envelopes of an employee, configured and measured.
    /// </summary>
    [Description("Show the envelopes of an employee, configured and measured")]
    public class EmployeeEnvelopeShowCommand : EmployeeCommandBase<EmployeeNameSettings>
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

            EmployeeEnvelopeView? view = await GetAsync<EmployeeEnvelopeView>(PathOf(employee) + "/envelopes").ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteJson(view);
                return 0;
            }

            if (view == null) return 1;
            EmployeeEnvelopeRendering.Write(view);
            return 0;
        }
    }
}
