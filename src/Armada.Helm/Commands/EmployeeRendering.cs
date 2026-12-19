namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using Spectre.Console;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;

    /// <summary>
    /// Console rendering for an employee's routing lists.
    /// </summary>
    public static class EmployeeRendering
    {
        /// <summary>
        /// What a duty is, in the words every client uses.
        /// </summary>
        public const string DutyExplanation = "A duty is the kind of work a stage asks for. It decides what the employee must submit, which tools it gets and how Armada recovers a failed stage.";

        /// <summary>
        /// Write the employee's name, captain priorities and tier-up ladder.
        /// </summary>
        /// <param name="employee">Employee to render.</param>
        /// <param name="loginAccounts">Accounts by login ID, shown dim after a row's copyable <c>login=</c> spec; null
        /// <param name="names">Names of its manager and of who hired it; null leaves title, manager and origin out.</param>
        /// shows the spec alone.</param>
        /// <exception cref="ArgumentNullException">When employee is null.</exception>
        public static void Write(Employee employee, IReadOnlyDictionary<string, string>? loginAccounts = null, EntityNames? names = null)
        {
            if (employee == null) throw new ArgumentNullException(nameof(employee));
            AnsiConsole.MarkupLine($"[bold]{Markup.Escape(employee.Name)}[/]" + (String.IsNullOrEmpty(employee.Description) ? "" : " " + Markup.Escape(employee.Description!)));
            AnsiConsole.MarkupLine(Markup.Escape(employee.Id) + "; " + employee.Status + "; duties: " + OrganizationWords.Duties(employee.Duties));
            if (names != null)
            {
                AnsiConsole.MarkupLine("Title: " + Markup.Escape(employee.Title ?? "-") + "; reports to: " + Markup.Escape(names.Of(employee.ParentEmployeeId) ?? "nobody, it is at the top of the tree"));
                AnsiConsole.MarkupLine(Markup.Escape(OrganizationWords.Provenance(employee, names)));
            }

            if (employee.Duties.Contains(DutyEnum.General)) AnsiConsole.MarkupLine("[gold1]General has no output contract, so Armada cannot check what this employee hands in. Edit the employee in the dashboard and choose the duty that fits its work.[/]");
            AnsiConsole.MarkupLine("When a priority is unavailable: " + Markup.Escape(employee.PriorityAvailability == EmployeePriorityAvailabilityEnum.FallThrough ? "try lower priorities" : "wait for the first priority")
                + "; when all are unavailable: " + Markup.Escape(employee.PriorityExhaustion == EmployeePriorityExhaustionEnum.Wait ? "wait" : "use any eligible captain"));
            AnsiConsole.MarkupLine("Selection strategy: " + Markup.Escape(employee.SelectionStrategy.HasValue ? CaptainTargetText.StrategyLabel(employee.SelectionStrategy.Value) : "server setting"));
            WriteList("Captain priorities", employee.CaptainPriorities, "none (default captain order)", loginAccounts);
            WriteList("Tier-up ladder", employee.Ladder, "none (tier-up uses the next tier up)", loginAccounts);
        }

        /// <summary>
        /// Write what each captain priority matches right now: captains matched, how many pass the router's rules, how
        /// many have a free slot, and why a row cannot run now.
        /// </summary>
        /// <param name="preview">Preview from the Admiral.</param>
        /// <exception cref="ArgumentNullException">When preview is null.</exception>
        public static void WriteMatchesNow(EmployeePriorityPreview preview)
        {
            if (preview == null) throw new ArgumentNullException(nameof(preview));
            if (preview.Priorities.Count == 0) return;
            Table table = TableRenderer.CreateTable("Matches now", null);
            table.AddColumn("#");
            table.AddColumn("Captains");
            table.AddColumn("Can run");
            table.AddColumn("Free");
            table.AddColumn("Why not now");
            foreach (EmployeePriorityMatch row in preview.Priorities)
            {
                string selected = preview.SelectedIndex.HasValue && preview.SelectedIndex.Value == row.Index ? " [green]<- next[/]" : "";
                table.AddRow((row.Index + 1).ToString(CultureInfo.InvariantCulture) + selected,
                    row.MatchCount.ToString(CultureInfo.InvariantCulture),
                    row.EligibleCount.ToString(CultureInfo.InvariantCulture),
                    row.FreeCount.ToString(CultureInfo.InvariantCulture),
                    Markup.Escape(ReasonText(row.ReasonCode)));
            }

            AnsiConsole.Write(table);
            if (preview.GeneralFallback) AnsiConsole.MarkupLine("[dim]No priority can run now; the employee falls back to any eligible captain.[/]");
        }

        /// <summary>
        /// Write what an employee has done, how its findings were settled, and how many seeded defects it catches. Writes nothing for an
        /// employee with no record.
        /// </summary>
        /// <param name="record">Track record from the Admiral.</param>
        /// <exception cref="ArgumentNullException">When record is null.</exception>
        public static void WriteTrackRecord(EmployeeTrackRecordReport record)
        {
            if (record == null) throw new ArgumentNullException(nameof(record));
            long attempts = record.Records.Sum(r => r.SampleCount);
            if (attempts > 0) AnsiConsole.MarkupLine("Track record: " + Markup.Escape(RateText(TrackRecordRate.From(record.Records.Sum(r => r.SuccessCount), attempts))) + " attempts succeeded");
            if (record.Findings.Raised > 0) AnsiConsole.MarkupLine("Findings upheld: " + Markup.Escape(RateText(record.Precision)));
            if (record.Detection.Count == 0) return;
            Table table = TableRenderer.CreateTable("Seeded defects", null);
            table.AddColumn("Captain");
            table.AddColumn("Model");
            table.AddColumn("Defects found");
            table.AddColumn("Clean changes stopped");
            foreach (ReviewerDetection row in record.Detection)
                table.AddRow(Markup.Escape(row.CaptainId), Markup.Escape(row.ModelIdentity), Markup.Escape(RateText(row.DetectionRate)), Markup.Escape(RateText(row.FalsePositiveRate)));
            AnsiConsole.Write(table);
        }

        private static string RateText(TrackRecordRate rate)
        {
            if (!rate.Rate.HasValue) return "not measured";
            return Percent(rate.Rate) + " (" + rate.Count.ToString(CultureInfo.InvariantCulture) + " of " + rate.Of.ToString(CultureInfo.InvariantCulture) + ", 95% " + Percent(rate.Lower) + " to " + Percent(rate.Upper) + ")";
        }

        private static string Percent(double? share)
        {
            return Math.Round((share ?? 0) * 100).ToString(CultureInfo.InvariantCulture) + "%";
        }

        private static string ReasonText(string? code)
        {
            switch (code)
            {
                case null:
                case "": return "-";
                case "NoMatchingCaptain": return "No captain matches this row";
                case "NotConsidered": return "Not reached: the employee waits for the first priority";
                case "NoIdleCaptain": return "Every matching captain is busy";
                default: return SelectionReasonText.For(code);
            }
        }

        private static void WriteList(string heading, List<EmployeeCaptainPriority> rungs, string empty, IReadOnlyDictionary<string, string>? loginAccounts)
        {
            AnsiConsole.MarkupLine($"[dodgerblue1]{Markup.Escape(heading)}:[/]" + (rungs.Count == 0 ? " " + Markup.Escape(empty) : ""));
            for (int i = 0; i < rungs.Count; i++)
            {
                // The spec stays copyable as a --priority or --rung value; the account follows it, dim.
                string account = "";
                if (loginAccounts != null && !String.IsNullOrEmpty(rungs[i].LoginId) && loginAccounts.TryGetValue(rungs[i].LoginId!, out string? found) && !String.IsNullOrEmpty(found))
                    account = " [dim]" + Markup.Escape(found) + "[/]";
                AnsiConsole.MarkupLine("  " + (i + 1).ToString(CultureInfo.InvariantCulture) + ". " + Markup.Escape(EmployeeRungParser.Describe(rungs[i])) + account);
            }
        }
    }
}
