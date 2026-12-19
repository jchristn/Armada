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
    using Armada.Helm.Rendering;

    /// <summary>
    /// Take a tool server away from an employee.
    /// </summary>
    [Description("Take a tool server away from an employee")]
    public class ToolServerRevokeCommand : BaseCommand<ToolServerRevokeSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ToolServerRevokeSettings settings, CancellationToken cancellationToken)
        {
            if (!HelmConfirmation.Ask(settings.Yes, IsJsonMode(settings), "Take tool server " + settings.ToolServer + " away from " + settings.Employee + "?",
                "A run that has it keeps it until it ends.")) return 1;

            await DeleteAsync("/api/v1/employees/" + Uri.EscapeDataString(settings.Employee) + "/tool-grants" + "/" + Uri.EscapeDataString(settings.ToolServer)).ConfigureAwait(false);
            if (IsJsonMode(settings)) WriteResponseJson(new { Revoked = settings.ToolServer, Employee = settings.Employee });
            else AnsiConsole.MarkupLine("[green]Revoked[/] " + Markup.Escape(settings.ToolServer + " from " + settings.Employee));
            return 0;
        }
    }
}
