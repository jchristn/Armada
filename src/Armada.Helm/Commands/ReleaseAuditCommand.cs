namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.IO;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Helm.Rendering;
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
            foreach (string column in new[] { "When", "What", "Outcome", "Who", "Grant", "Host", "Hash", "Address" }) table.AddColumn(column);
            foreach (ReleaseAuditAct act in audit.Acts)
                table.AddRow(act.OccurredUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm"), Markup.Escape(act.Summary), Markup.Escape(act.Outcome ?? "-"), Markup.Escape(act.EmployeeName ?? act.PersonName ?? act.EmployeeId ?? act.PersonId ?? "-"), Markup.Escape(act.SecretName ?? act.GrantId ?? "-"), Markup.Escape(act.HostId ?? "-"), Markup.Escape(act.Hash == null ? "-" : act.Hash.Substring(0, Math.Min(12, act.Hash.Length))), Markup.Escape(act.Url ?? "-"));
            AnsiConsole.Write(table);
            foreach (string missing in audit.Missing) AnsiConsole.MarkupLine("[gold1]Not known:[/] " + Markup.Escape(missing));
            return 0;
        }
    }
}
