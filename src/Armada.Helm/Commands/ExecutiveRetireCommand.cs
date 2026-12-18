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
    using Armada.Helm.Rendering;

    /// <summary>
    /// Retire an executive.
    /// </summary>
    [Description("Retire an executive. Its record and conversations stay")]
    public class ExecutiveRetireCommand : ExecutiveCommandBase<ExecutiveRetireSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ExecutiveRetireSettings settings, CancellationToken cancellationToken)
        {
            Employee executive = await ReadExecutiveAsync(settings.Name).ConfigureAwait(false);
            string query = "";
            if (!String.IsNullOrWhiteSpace(settings.Successor))
            {
                Employee? successor = await ReadEmployeeAsync(settings.Successor).ConfigureAwait(false);
                if (successor == null) return 1;
                query = "?successorId=" + Uri.EscapeDataString(successor.Id);
            }

            Employee? retired = await DeleteWithResultAsync<Employee>(OfficeOf(executive) + query).ConfigureAwait(false);
            if (IsJsonMode(settings)) WriteResponseJson(retired);
            else AnsiConsole.MarkupLine("[green]Retired[/] [bold]" + Markup.Escape(executive.Name) + "[/]. Its conversations stay and take no more messages.");
            return 0;
        }
    }
}
