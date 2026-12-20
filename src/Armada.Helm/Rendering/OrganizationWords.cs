namespace Armada.Helm.Rendering
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using Armada.Client.Localization;
    using Spectre.Console;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;
    using Armada.Tui.Services;

    /// <summary>
    /// The words the employee and organization commands share, in the wording of the other clients, and the table they list with.
    /// </summary>
    public static class OrganizationWords
    {
        #region Public-Members

        /// <summary>
        /// English, for text shared with the terminal UI.
        /// </summary>
        public static ITextLocalizer English { get; } = new LocalizationService();

        #endregion

        #region Public-Methods

        /// <summary>
        /// A table whose last column, the ID, is never broken over two lines, so that it can be copied.
        /// </summary>
        /// <param name="title">Title, or null for none.</param>
        /// <param name="columns">Column headers, the ID last.</param>
        /// <returns>The table.</returns>
        /// <exception cref="ArgumentNullException">Thrown when columns is null.</exception>
        public static Table TableWithId(string? title, params string[] columns)
        {
            ArgumentNullException.ThrowIfNull(columns);
            Table table = title == null ? new Table() : TableRenderer.CreateTable(title, null);
            for (int i = 0; i < columns.Length; i++)
            {
                TableColumn column = new TableColumn(columns[i]);
                if (i == columns.Length - 1) column.NoWrap();
                table.AddColumn(column);
            }

            return table;
        }

        /// <summary>
        /// The name of an enum value as words: "NeedsApproval" reads "Needs approval".
        /// </summary>
        /// <param name="value">Value.</param>
        /// <returns>The words.</returns>
        public static string Say(Enum? value)
        {
            return value == null ? "-" : EnumWords.Say(English, value.ToString());
        }

        /// <summary>
        /// Duties for a person: "Build, Test", or a dash for none.
        /// </summary>
        /// <param name="duties">Duties.</param>
        /// <returns>The text.</returns>
        public static string Duties(IReadOnlyCollection<DutyEnum>? duties)
        {
            return duties == null || duties.Count == 0 ? "-" : String.Join(", ", duties);
        }

        /// <summary>
        /// A time as the commands print it, in UTC.
        /// </summary>
        /// <param name="utc">Time.</param>
        /// <returns>The text.</returns>
        public static string Time(DateTime utc)
        {
            return utc.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Who changed an employee: the person, or the employee with the person who asked for it.
        /// </summary>
        /// <param name="revision">The revision.</param>
        /// <param name="names">Names.</param>
        /// <returns>The text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string ChangedBy(EmployeeRevision revision, EntityNames names)
        {
            ArgumentNullException.ThrowIfNull(revision);
            ArgumentNullException.ThrowIfNull(names);
            string? employee = names.Of(revision.AuthorEmployeeId);
            string? person = names.Of(revision.DirectedByUserId);
            if (employee != null && person != null) return employee + ", asked by " + person;
            if (employee != null && revision.Origin == EmployeeRevisionOriginEnum.SelfInitiated) return employee + ", on its own";
            return employee ?? names.Of(revision.AuthorUserId) ?? "Armada";
        }

        /// <summary>
        /// Where an employee came from: who hired or created it, and when.
        /// </summary>
        /// <param name="employee">The employee.</param>
        /// <param name="names">Names.</param>
        /// <returns>The text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string Provenance(Employee employee, EntityNames names)
        {
            ArgumentNullException.ThrowIfNull(employee);
            ArgumentNullException.ThrowIfNull(names);
            string on = " on " + Time(employee.CreatedUtc) + " UTC";
            if (employee.CreatedByEmployeeId != null) return "Hired by " + names.Of(employee.CreatedByEmployeeId) + on;
            return "Created" + (employee.CreatedByUserId == null ? "" : " by " + names.Of(employee.CreatedByUserId)) + on;
        }

        /// <summary>
        /// A field of an employee's definition, in words.
        /// </summary>
        /// <param name="field">Field name.</param>
        /// <returns>The words.</returns>
        public static string Field(string field)
        {
            switch (field)
            {
                case "PromptTemplateContent": return "Instructions";
                case "PromptTemplateName": return "Prompt template";
                case "DefaultCaptainId": return "Default captain";
                case "CaptainPriorities": return "Captain priorities";
                case "Ladder": return "Tier-up ladder";
                case "SelectionStrategy": return "Selection strategy";
                case "PriorityAvailability": return "When a priority is unavailable";
                case "PriorityExhaustion": return "When all priorities are unavailable";
                case "FirstResponseTimeoutMs": return "First-response timeout (ms)";
                case "StageBudgetMinutes": return "Stage budget (minutes)";
                case "OverrunAction": return "When the stage budget runs out";
                case "TurnSettings": return "Turn settings";
                default: return field;
            }
        }

        /// <summary>
        /// Write what changed in a definition: each field in words, then the removed lines and the added ones.
        /// </summary>
        /// <param name="changes">Changes.</param>
        /// <exception cref="ArgumentNullException">Thrown when changes is null.</exception>
        public static void WriteChanges(IEnumerable<DefinitionChange> changes)
        {
            ArgumentNullException.ThrowIfNull(changes);
            foreach (DefinitionChange change in changes)
            {
                string[] before = Lines(change.Before);
                string[] after = Lines(change.After);
                AnsiConsole.MarkupLine("");
                AnsiConsole.MarkupLine("[gold1]" + Markup.Escape(Field(change.Field)) + "[/]");
                int start = 0;
                while (start < before.Length && start < after.Length && before[start] == after[start]) start++;
                int end = 0;
                while (end < before.Length - start && end < after.Length - start && before[before.Length - 1 - end] == after[after.Length - 1 - end]) end++;
                if (start > 0) AnsiConsole.MarkupLine("[dim]  " + (start > 1 ? "... " : "") + Markup.Escape(before[start - 1]) + "[/]");
                foreach (string line in before.Skip(start).Take(before.Length - start - end)) AnsiConsole.MarkupLine("[red]- " + Markup.Escape(line) + "[/]");
                foreach (string line in after.Skip(start).Take(after.Length - start - end)) AnsiConsole.MarkupLine("[green]+ " + Markup.Escape(line) + "[/]");
                if (end > 0) AnsiConsole.MarkupLine("[dim]  " + Markup.Escape(before[before.Length - end]) + (end > 1 ? " ..." : "") + "[/]");
            }
        }

        /// <summary>
        /// Write a trial: what is tried, how it goes against the revision in use, and what the server says about it.
        /// </summary>
        /// <param name="trial">The trial.</param>
        /// <param name="names">Names.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static void WriteTrial(RetuneTrial trial, EntityNames names)
        {
            ArgumentNullException.ThrowIfNull(trial);
            ArgumentNullException.ThrowIfNull(names);
            AnsiConsole.MarkupLine("[bold]" + (trial.Kind == RetuneTrialKindEnum.Shadow ? "Shadow run" : "Trial") + " of revision " + trial.RevisionNumber + " of " + Markup.Escape(names.Of(trial.EmployeeId) ?? "-") + "[/]: "
                + TrialState(trial) + " [dim]" + Markup.Escape(trial.Id) + "[/]");
            AnsiConsole.MarkupLine("  New revision: " + Passed(trial.CandidatePassed, trial.CandidateRuns) + ". Revision in use: " + Passed(trial.BaselinePassed, trial.BaselineRuns) + ".");
            if (trial.Summary != null) AnsiConsole.MarkupLine("  " + Markup.Escape(trial.Summary));
            if (trial.Reason != null) AnsiConsole.MarkupLine("  Reason: " + Markup.Escape(trial.Reason));
        }

        /// <summary>
        /// The state of a trial with its outcome: "Finished: better".
        /// </summary>
        /// <param name="trial">The trial.</param>
        /// <returns>The text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when trial is null.</exception>
        public static string TrialState(RetuneTrial trial)
        {
            ArgumentNullException.ThrowIfNull(trial);
            if (!trial.Outcome.HasValue || trial.Outcome == RetuneTrialOutcomeEnum.Stopped) return trial.State.ToString();
            return trial.State + ": " + trial.Outcome.Value.ToString().ToLowerInvariant();
        }

        #endregion

        #region Private-Methods

        private static string Passed(int passed, int runs)
        {
            return runs == 0 ? "no missions yet" : passed + " of " + runs + " missions passed";
        }

        private static string[] Lines(string? text)
        {
            return String.IsNullOrEmpty(text) ? Array.Empty<string>() : text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        }

        #endregion
    }
}
