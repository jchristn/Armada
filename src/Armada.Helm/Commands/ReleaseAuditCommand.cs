namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.IO;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Helm.Rendering;
    using Armada.Tui.Screens.Publishing;
    using Spectre.Console;
    using Spectre.Console.Cli;

    /// <summary>
    /// Show or export who approved, built, verified and published a release.
    /// </summary>
    [Description("Show or export who approved, built, verified and published a release")]
    public class ReleaseAuditCommand : BaseCommand<ReleaseAuditSettings>
    {
        private static readonly JsonSerializerOptions _Export = new JsonSerializerOptions { WriteIndented = true, Converters = { new JsonStringEnumConverter() } };

        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ReleaseAuditSettings settings, CancellationToken cancellationToken)
        {
            ReleaseAudit? audit = await GetAsync<ReleaseAudit>("/api/v1/releases/" + Uri.EscapeDataString(settings.Release.Trim()) + "/audit").ConfigureAwait(false);
            if (audit == null) return 1;
            if (!String.IsNullOrWhiteSpace(settings.Output))
            {
                await File.WriteAllTextAsync(settings.Output, JsonSerializer.Serialize(audit, _Export) + Environment.NewLine, cancellationToken).ConfigureAwait(false);
                if (!IsJsonMode(settings)) AnsiConsole.MarkupLine("Wrote the record of [bold]" + Markup.Escape(audit.ReleaseId) + "[/] to " + Markup.Escape(settings.Output) + ".");
            }

            if (IsJsonMode(settings))
            {
                WriteResponseJson(audit);
                return 0;
            }

            AnsiConsole.MarkupLine("[bold]" + Markup.Escape((audit.VesselName ?? audit.VesselId ?? "-") + " " + (audit.Version ?? "-")) + "[/] " + audit.Status + (audit.PublishedUtc.HasValue ? ", " + audit.PublishedUtc.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm") : ""));
            Table table = TableRenderer.CreateTable("Acts (" + audit.Acts.Count + ")", null);
            table.AddColumn(new TableColumn("When").Width(10));
            table.AddColumn("What");
            table.AddColumn("Who");
            foreach (ReleaseAuditAct act in audit.Acts)
            {
                List<string> what = new List<string> { act.Summary };
                if (act.Outcome != null) what.Add(act.Outcome);
                if (act.SecretName != null) what.Add("Key: " + act.SecretName + (act.GrantId == null ? "" : ", grant " + act.GrantId));
                if (act.Hash != null) what.Add("Hash: " + PublishingText.Short(act.Hash));
                if (act.HostId != null) what.Add("Host: " + act.HostId);
                if (act.Url != null) what.Add(act.Url);
                table.AddRow(ListNotes.When(act.OccurredUtc), Markup.Escape(String.Join("\n", what)), Markup.Escape(act.PersonName ?? act.EmployeeName ?? act.PersonId ?? act.EmployeeId ?? "-"));
            }

            AnsiConsole.Write(table);
            foreach (string missing in audit.Missing) AnsiConsole.MarkupLine("[gold1]Not known:[/] " + Markup.Escape(missing));
            return 0;
        }
    }
}
