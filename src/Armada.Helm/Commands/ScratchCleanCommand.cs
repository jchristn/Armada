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
    using Armada.Helm.Rendering;

    /// <summary>
    /// Delete the directory of a scratch workspace now.
    /// </summary>
    [Description("Delete a scratch workspace's directory now")]
    public class ScratchCleanCommand : BaseCommand<ScratchCleanSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ScratchCleanSettings settings, CancellationToken cancellationToken)
        {
            if (!HelmConfirmation.Ask(settings.Yes, IsJsonMode(settings), "Clean scratch workspace " + settings.Id.Trim() + "?",
                "Its directory and every file in it are deleted now.")) return 1;

            ScratchWorkspace? workspace = await PostAsync<ScratchWorkspace>("/api/v1/scratch-workspaces/" + Uri.EscapeDataString(settings.Id.Trim()) + "/clean", new { }).ConfigureAwait(false);
            if (workspace == null) return 1;
            if (IsJsonMode(settings))
            {
                WriteResponseJson(workspace);
                return 0;
            }

            AnsiConsole.MarkupLine("[green]Cleaned[/] " + Markup.Escape(workspace.Id));
            return 0;
        }
    }
}
