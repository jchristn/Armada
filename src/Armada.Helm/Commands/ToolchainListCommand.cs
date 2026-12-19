namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Helm.Rendering;
    using Spectre.Console;
    using Spectre.Console.Cli;

    /// <summary>
    /// List the tools publishing relies on and their versions on each host.
    /// </summary>
    [Description("List the tools publishing relies on and their versions on each host")]
    public class ToolchainListCommand : BaseCommand<ToolchainListSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ToolchainListSettings settings, CancellationToken cancellationToken)
        {
            if (settings.Probe && await PostAsync<EnumerationResult<HostToolchain>>("/api/v1/toolchains/probe", new { }).ConfigureAwait(false) == null) return 1;
            string host = String.IsNullOrWhiteSpace(settings.Host) ? "" : "?hostId=" + Uri.EscapeDataString(settings.Host.Trim());
            List<HostToolchain> rows = await EnumerateAllAsync<HostToolchain>("/api/v1/toolchains/enumerate" + host).ConfigureAwait(false) ?? new List<HostToolchain>();
            if (IsJsonMode(settings))
            {
                WriteResponseJson(rows);
                return 0;
            }

            if (rows.Count == 0)
            {
                AnsiConsole.MarkupLine("[gold1]No host has said which tools it has.[/] Use [green]armada toolchain list --probe[/] to ask.");
                return 0;
            }

            Table table = TableRenderer.CreateTable("Toolchains (" + rows.Count + ")", null);
            foreach (string column in new[] { "Host", "Tool", "Version", "Asked" }) table.AddColumn(column);
            foreach (HostToolchain row in rows)
                table.AddRow(Markup.Escape(row.HostName), Markup.Escape(row.Tool), row.Available ? Markup.Escape(row.Version ?? "installed") : "[red]missing[/]", row.ProbedUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm"));
            AnsiConsole.Write(table);
            return 0;
        }
    }
}
