namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Globalization;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;
    using Armada.Helm.Rendering;

    /// <summary>
    /// List login locations on a host that Armada does not track yet. Read-only.
    /// </summary>
    [Description("List untracked login locations on the Admiral host or a Harbor")]
    public class RuntimeLoginDiscoverCommand : RuntimeLoginCommandBase<RuntimeLoginDiscoverSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, RuntimeLoginDiscoverSettings settings, CancellationToken cancellationToken)
        {
            string path = "/api/v1/runtime-logins/discover" + (String.IsNullOrWhiteSpace(settings.Harbor) ? "" : "?harborId=" + Uri.EscapeDataString(settings.Harbor.Trim()));
            RuntimeLoginDiscoveryResult? result = await GetAsync<RuntimeLoginDiscoveryResult>(path).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(result);
                return result == null ? 1 : 0;
            }

            if (result == null) return 1;
            string host = RuntimeLoginRendering.HostLabel(result.HarborId);
            if (result.Candidates.Count == 0)
            {
                AnsiConsole.MarkupLine("[gold1]No untracked logins found on " + Markup.Escape(host) + ".[/]");
                return 0;
            }

            Table table = TableRenderer.CreateTable("Untracked logins on " + host, null);
            table.AddColumn(new TableColumn("Runtime").NoWrap());
            table.AddColumn(new TableColumn("Account").NoWrap());
            table.AddColumn("Mode");
            table.AddColumn("Directory");
            table.AddColumn("Status");
            foreach (RuntimeLoginCandidate candidate in result.Candidates)
            {
                table.AddRow(
                    Markup.Escape(RuntimeLoginRendering.RuntimeText(candidate.Runtime)),
                    String.IsNullOrEmpty(candidate.AccountEmail) ? "[dim]unknown[/]" : Markup.Escape(candidate.AccountEmail),
                    Markup.Escape(RuntimeLoginRendering.ModeText(candidate.Mode)),
                    Markup.Escape(candidate.ConfigDirectory ?? "(CLI default)"),
                    RuntimeLoginRendering.StatusMarkup(candidate.Status));
            }

            AnsiConsole.Write(table);
            AnsiConsole.MarkupLine(result.Candidates.Count.ToString(CultureInfo.InvariantCulture) + " found. Track one with "
                + "[green]armada runtime-login adopt <name> --runtime <runtime> --mode <mode> --config-dir <dir>" + (result.HarborId == null ? "" : " --harbor " + Markup.Escape(result.HarborId)) + "[/].");
            return 0;
        }
    }
}
