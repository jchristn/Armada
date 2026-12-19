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
    using Armada.Helm.Rendering;

    /// <summary>
    /// List tool servers and their last probe.
    /// </summary>
    [Description("List tool servers and their last probe")]
    public class ToolServerListCommand : BaseCommand<OutputSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, OutputSettings settings, CancellationToken cancellationToken)
        {
            List<ToolServer> servers = await EnumerateAllAsync<ToolServer>("/api/v1/tool-servers/enumerate").ConfigureAwait(false) ?? new List<ToolServer>();
            if (IsJsonMode(settings))
            {
                WriteResponseJson(servers);
                return 0;
            }

            if (servers.Count == 0)
            {
                AnsiConsole.MarkupLine("[gold1]No tool servers found.[/] Use [green]armada toolserver add <name> --command <command> --effect ReadOnly[/] to register one.");
                return 0;
            }

            Table table = TableRenderer.CreateTable("Tool servers (" + servers.Count + ")", null);
            table.AddColumn(ListNotes.NamedColumn("Name", servers.Select(s => s.Id)));
            foreach (string column in new[] { "Reached by", "Effect", "Hosts", "Health", "Last probe" }) table.AddColumn(column);
            foreach (ToolServer server in servers)
                table.AddRow(ListNotes.Named(server.Name, server.Id), server.Transport.ToString(), server.EffectClass.ToString(), Markup.Escape(String.Join(", ", server.Hosts)), server.Health.ToString(), server.LastProbeUtc?.ToLocalTime().ToString("yyyy-MM-dd HH:mm") ?? "never");
            AnsiConsole.Write(table);
            return 0;
        }
    }
}
