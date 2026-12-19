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
    /// Remove a tool server and every grant of it.
    /// </summary>
    [Description("Remove a tool server and every grant of it")]
    public class ToolServerRemoveCommand : BaseCommand<ToolServerRemoveSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ToolServerRemoveSettings settings, CancellationToken cancellationToken)
        {
            if (!HelmConfirmation.Ask(settings.Yes, IsJsonMode(settings), "Remove tool server " + settings.ToolServer + "?",
                "Every grant of it goes too. A run that has it keeps it until it ends.")) return 1;

            await DeleteAsync("/api/v1/tool-servers/" + Uri.EscapeDataString(settings.ToolServer)).ConfigureAwait(false);
            if (IsJsonMode(settings)) WriteResponseJson(new { Removed = settings.ToolServer });
            else AnsiConsole.MarkupLine("[green]Removed[/] " + Markup.Escape(settings.ToolServer));
            return 0;
        }
    }
}
