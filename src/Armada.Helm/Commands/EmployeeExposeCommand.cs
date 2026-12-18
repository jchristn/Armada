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
    /// <c>armada employee expose &lt;name&gt; &lt;None|Tenant|Public&gt;</c>: set who may reach an employee over A2A.
    /// </summary>
    [Description("Set who outside the tree may reach an employee over A2A (raising it is a person's act)")]
    public class EmployeeExposeCommand : EmployeeCommandBase<EmployeeExposeSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, EmployeeExposeSettings settings, CancellationToken cancellationToken)
        {
            Employee? employee = await ReadEmployeeAsync(settings.Name).ConfigureAwait(false);
            if (employee == null)
            {
                HelmConsole.Error.MarkupLine("[red]Employee not found.[/]");
                return 1;
            }

            Employee? updated = await PutAsync<Employee>(PathOf(employee) + "/exposure", new EmployeeExposureRequest { Exposure = settings.Exposure }).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(updated);
                return updated == null ? 1 : 0;
            }

            if (updated == null) return 1;
            AnsiConsole.MarkupLine(Markup.Escape(updated.Name) + " is exposed to " + updated.Exposure + (updated.Handle == null ? "" : " as " + Markup.Escape(updated.Handle)) + ".");
            return 0;
        }
    }
}
