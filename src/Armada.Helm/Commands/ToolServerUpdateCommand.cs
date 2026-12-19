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
    using Armada.Helm.Rendering;

    /// <summary>
    /// Change a tool server; an option left out keeps its value.
    /// </summary>
    [Description("Change a tool server; an option left out keeps its value")]
    public class ToolServerUpdateCommand : BaseCommand<ToolServerUpdateSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ToolServerUpdateSettings settings, CancellationToken cancellationToken)
        {
            ToolServer? server = await PutAsync<ToolServer>("/api/v1/tool-servers/" + Uri.EscapeDataString(settings.ToolServer), settings.ToRequest(settings.NewName)).ConfigureAwait(false);
            if (server == null) return 1;
            if (IsJsonMode(settings)) WriteResponseJson(server);
            else AnsiConsole.MarkupLine("[green]Changed[/] " + Markup.Escape(server.Name + " (" + server.Id + "), " + server.EffectClass + ": " + server.Endpoint));
            return 0;
        }
    }
}
