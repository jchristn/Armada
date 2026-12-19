namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using Spectre.Console;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Console rendering of an employee's track record and of what a reviewer battery runs. Lines, not tables, so that a rate
    /// keeps its counts and its likely range at 80 columns.
    /// </summary>
    public static class TrackRecordRendering
    {
        /// <summary>
        /// Write how well an employee catches planted defects, how its findings fared and how its own work went. What nobody
        /// measured is said in words.
        /// </summary>
        /// <param name="employee">Employee.</param>
        /// <param name="record">Track record from the Admiral.</param>
        /// <param name="names">Names of the captains.</param>
        /// <exception cref="ArgumentNullException">When an argument is null.</exception>
        public static void Write(Employee employee, EmployeeTrackRecordReport record, EntityNames names)
        {
            ArgumentNullException.ThrowIfNull(employee);
            ArgumentNullException.ThrowIfNull(record);
            ArgumentNullException.ThrowIfNull(names);
            bool checks = TrackRecordWords.ChecksWork(employee);
            long attempts = record.Records.Sum(r => r.SampleCount);
            AnsiConsole.MarkupLine("[dodgerblue1]Track record:[/]");
            if (checks && record.Detection.Count == 0) Line("Nobody has measured yet how well this employee catches defects. Measure it with: armada battery reviewers --employee " + Argument(employee.Name));
            if (!checks && record.Findings.Raised == 0 && attempts == 0) Line("This employee has finished no work yet, so there is nothing to show.");
            foreach (ReviewerDetection row in record.Detection)
            {
                bool earlier = !String.IsNullOrEmpty(row.RevisionId) && !String.IsNullOrEmpty(employee.CurrentRevisionId) && row.RevisionId != employee.CurrentRevisionId;
                Line("On " + (names.Of(row.CaptainId) ?? row.CaptainId) + ", " + (TrackRecordWords.Model(row.ModelIdentity) ?? "default model") + (earlier ? " (an earlier definition)" : "") + ", " + row.LastReviewUtc.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                Line("  Planted defects found: " + Rate(row.DetectionRate));
                Line("  Clean changes stopped by mistake: " + Rate(row.FalsePositiveRate));
                if (row.Unreviewed > 0) Line("  Changes without an answer: " + Number(row.Unreviewed) + ". They count in neither number.");
            }

            if (record.Findings.Raised > 0)
            {
                Line("Findings that held up: " + Rate(record.Precision));
                if (record.Findings.Unsettled > 0) Line("  Not settled yet: " + Number(record.Findings.Unsettled) + ". Until then they count as not held up.");
            }

            if (attempts > 0) Line("Attempts that succeeded: " + Number(record.Records.Sum(r => r.SuccessCount)) + " of " + Number(attempts));
        }

        /// <summary>
        /// Write what a reviewer battery runs and roughly what it uses.
        /// </summary>
        /// <param name="plan">Answer of the Admiral.</param>
        /// <exception cref="ArgumentNullException">When plan is null.</exception>
        public static void WritePlan(ReviewerBatteryResult plan)
        {
            ArgumentNullException.ThrowIfNull(plan);
            AnsiConsole.MarkupLine("[dodgerblue1]What runs:[/]");
            foreach (ReviewerBatteryRun run in plan.Runs)
            {
                if (run.SkippedReason != null) Line(run.EmployeeName + ": left out, it uses no captain by name. Name one with --captain.");
                else Line(run.EmployeeName + " on " + (run.CaptainName ?? run.CaptainId) + ": " + (run.EstimatedTokens.HasValue ? "about " + Number(run.EstimatedTokens.Value) + " tokens" : "tokens not known yet") + (run.RunId == null ? "" : " (" + run.RunId + ")"));
            }

            List<ReviewerBatteryRun> runs = plan.Runs.Where(r => r.SkippedReason == null).ToList();
            if (runs.Count == 0) return;
            List<ReviewerBatteryRun> known = runs.Where(r => r.EstimatedTokens.HasValue).ToList();
            string uses = known.Count == 0 ? "Nobody can tell yet how many tokens this uses: there is no earlier measurement on these captains."
                : "About " + Number(known.Sum(r => r.EstimatedTokens ?? 0)) + " tokens, judged by earlier measurements" + (known.Count < runs.Count ? ", and more for the captains without one." : ".");
            Line("Reviews in all: " + Number((long)runs.Count * plan.ReviewsPerRun) + ". " + uses);
            Line("They run as real missions and count against the allowance of these captains.");
        }

        /// <summary>
        /// A rate in words: one number when enough was counted, the likely range when it was not.
        /// </summary>
        /// <param name="rate">Measured rate.</param>
        /// <returns>Text.</returns>
        /// <exception cref="ArgumentNullException">When rate is null.</exception>
        public static string Rate(TrackRecordRate rate)
        {
            ArgumentNullException.ThrowIfNull(rate);
            if (!rate.Rate.HasValue) return "not measured";
            string range = TrackRecordWords.Percent(rate.Lower ?? 0) + " to " + TrackRecordWords.Percent(rate.Upper ?? 1);
            string counts = Number(rate.Count) + " of " + Number(rate.Of);
            return TrackRecordWords.IsFew(rate) ? range + " (" + counts + ", too few to be sure)" : TrackRecordWords.Percent(rate.Rate.Value) + " (" + counts + ", likely " + range + ")";
        }

        /// <summary>
        /// A name as it is typed in a command.
        /// </summary>
        /// <param name="name">Name.</param>
        /// <returns>The name, in quotes when it has a space.</returns>
        /// <exception cref="ArgumentNullException">When name is null.</exception>
        public static string Argument(string name)
        {
            ArgumentNullException.ThrowIfNull(name);
            return name.Contains(' ') ? "\"" + name + "\"" : name;
        }

        private static void Line(string text)
        {
            AnsiConsole.MarkupLine("  " + Markup.Escape(text));
        }

        private static string Number(long value)
        {
            return value.ToString("N0", CultureInfo.InvariantCulture);
        }
    }
}
