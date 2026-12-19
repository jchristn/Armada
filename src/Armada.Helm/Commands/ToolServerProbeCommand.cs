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
    /// Ask a tool server for its tools and record its health.
    /// </summary>
    [Description("Ask a tool server for its tools and record its health")]
    public class ToolServerProbeCommand : BaseCommand<ToolServerIdSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ToolServerIdSettings settings, CancellationToken cancellationToken)
        {
            ToolServerProbeResult? result = await PostAsync<ToolServerProbeResult>("/api/v1/tool-servers/" + Uri.EscapeDataString(settings.ToolServer) + "/probe", new { }).ConfigureAwait(false);
            if (result == null) return 1;
            if (IsJsonMode(settings)) WriteResponseJson(result);
            else AnsiConsole.MarkupLine((result.Health == ToolServerHealthEnum.Healthy ? "[green]" : "[yellow]") + result.Health + "[/] " + Markup.Escape(settings.ToolServer + (String.IsNullOrWhiteSpace(result.Message) ? "" : ": " + result.Message) + (result.Tools.Count > 0 ? ". Tools: " + String.Join(", ", result.Tools) : "")));
            return result.Health == ToolServerHealthEnum.Unhealthy ? 1 : 0;
        }
    }
}
