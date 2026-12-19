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
    /// Register a tool server.
    /// </summary>
    [Description("Register a tool server")]
    public class ToolServerAddCommand : BaseCommand<ToolServerAddSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ToolServerAddSettings settings, CancellationToken cancellationToken)
        {
            ToolServer? server = await PostAsync<ToolServer>("/api/v1/tool-servers", settings.ToRequest(settings.Name)).ConfigureAwait(false);
            if (server == null) return 1;
            if (IsJsonMode(settings)) WriteResponseJson(server);
            else AnsiConsole.MarkupLine("[green]Registered[/] " + Markup.Escape(server.Name + " (" + server.Id + "), " + server.EffectClass + ": " + server.Endpoint));
            return 0;
        }
    }
}
