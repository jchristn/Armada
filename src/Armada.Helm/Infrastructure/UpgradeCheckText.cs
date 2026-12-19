namespace Armada.Helm.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The report of <c>armada doctor --upgrade-check</c> as plain lines. Stateless and thread safe.
    /// </summary>
    public static class UpgradeCheckText
    {
        /// <summary>
        /// Render a report.
        /// </summary>
        /// <param name="report">Report.</param>
        /// <returns>The lines.</returns>
        /// <exception cref="ArgumentNullException">The report is missing.</exception>
        public static List<string> Lines(UpgradeCheckReport report)
        {
            ArgumentNullException.ThrowIfNull(report);
            List<string> lines = new List<string>();
            if (report.CurrentSchemaVersion == 0)
            {
                lines.Add("There is no database to upgrade yet.");
                return lines;
            }

            lines.Add("Database schema: " + report.CurrentSchemaVersion + ", this build: " + report.TargetSchemaVersion);
            List<UpgradeFinding> blockers = report.Blockers();
            if (!report.UpgradePending && blockers.Count == 0)
            {
                lines.Add("The upgrade to 2.0 has nothing left to do.");
                return lines;
            }

            Section(lines, "Would move", report.Moves.Select(m => m.Count + " " + m.Name));
            Section(lines, "Would drop, after moving what 2.0 still uses", report.Drops);
            Section(lines, "Blockers: fix these first", blockers.Select(f => f.Message));
            Section(lines, "To look at", Of(report, UpgradeFindingSeverityEnum.Warning));
            Section(lines, "Good to know", Of(report, UpgradeFindingSeverityEnum.Info));
            lines.Add("");
            lines.Add(blockers.Count > 0 ? "The upgrade would not start." : "The upgrade can start. Nothing was changed.");
            return lines;
        }

        private static IEnumerable<string> Of(UpgradeCheckReport report, UpgradeFindingSeverityEnum severity)
        {
            return report.Findings.Where(f => f.Severity == severity).Select(f => f.Subject + ": " + f.Message);
        }

        private static void Section(List<string> lines, string title, IEnumerable<string> items)
        {
            List<string> rows = items.ToList();
            if (rows.Count == 0) return;
            lines.Add("");
            lines.Add(title);
            lines.AddRange(rows.Select(row => "  - " + row));
        }
    }
}
