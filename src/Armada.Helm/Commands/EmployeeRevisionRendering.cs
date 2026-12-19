namespace Armada.Helm.Commands
{
    using System;
    using System.Globalization;
    using Spectre.Console;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;
    using Armada.Tui.Screens.Organization;

    /// <summary>
    /// Console rendering for the revisions of an employee.
    /// </summary>
    public static class EmployeeRevisionRendering
    {
        /// <summary>
        /// Write one page of revisions as a table.
        /// </summary>
        /// <param name="employee">The employee.</param>
        /// <param name="page">Its revisions, newest first.</param>
        /// <param name="names">Names of the employees and people in them.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static void WriteList(Employee employee, EnumerationResult<EmployeeRevision> page, EntityNames names)
        {
            ArgumentNullException.ThrowIfNull(employee);
            ArgumentNullException.ThrowIfNull(page);
            Table table = TableRenderer.CreateTable("Revisions of " + employee.Name, null);
            table.AddColumn("#");
            table.AddColumn("State");
            table.AddColumn("Changed by");
            table.AddColumn("When (UTC)");
            table.AddColumn("Reason");
            foreach (EmployeeRevision revision in page.Objects)
            {
                table.AddRow(
                    revision.Number.ToString(CultureInfo.InvariantCulture) + (revision.Id == employee.CurrentRevisionId ? " [green]in use[/]" : ""),
                    EmployeeRevisionLabels.State(revision.State),
                    Markup.Escape(OrganizationWords.ChangedBy(revision, names)),
                    OrganizationWords.Time(revision.CreatedUtc),
                    Markup.Escape(revision.Reason ?? ""));
            }

            AnsiConsole.Write(table);
            TableRenderer.RenderPaginationHeader(page);
        }

        /// <summary>
        /// Write one revision with the definition it holds.
        /// </summary>
        /// <param name="employee">The employee.</param>
        /// <param name="revision">The revision.</param>
        /// <param name="names">Names for the ids the revision holds.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static void Write(Employee employee, EmployeeRevision revision, EntityNames names)
        {
            ArgumentNullException.ThrowIfNull(employee);
            ArgumentNullException.ThrowIfNull(revision);
            EmployeeDefinition definition = revision.Definition;
            Employee then = new Employee(employee.Name, definition.PromptTemplateName) { Id = employee.Id };
            AnsiConsole.MarkupLine("[bold]Revision " + revision.Number.ToString(CultureInfo.InvariantCulture) + " of " + Markup.Escape(employee.Name) + "[/]"
                + (revision.Id == employee.CurrentRevisionId ? " [green]in use[/]" : ""));
            AnsiConsole.MarkupLine("Changed by " + Markup.Escape(OrganizationWords.ChangedBy(revision, names)) + " on " + OrganizationWords.Time(revision.CreatedUtc) + " UTC; "
                + Markup.Escape(EmployeeRevisionLabels.State(revision.State)) + " [dim]" + Markup.Escape(revision.Id) + "[/]");
            if (!String.IsNullOrEmpty(revision.Reason)) AnsiConsole.MarkupLine("Reason: " + Markup.Escape(revision.Reason));
            if (revision.Evidence.Count > 0) AnsiConsole.MarkupLine("Evidence: " + Markup.Escape(String.Join(", ", revision.Evidence)));
            AnsiConsole.MarkupLine("");
            definition.ApplyTo(then);
            then.Status = employee.Status;
            EmployeeRendering.Write(then);
            AnsiConsole.MarkupLine("Stage time: " + Markup.Escape(StageTimeFlags.Describe(definition.FirstResponseTimeoutMs, definition.StageBudgetMinutes, definition.OverrunAction)));
            AnsiConsole.MarkupLine("Default captain: " + Markup.Escape(definition.DefaultCaptainId ?? "none"));
            AnsiConsole.MarkupLine("Prompt template: " + Markup.Escape(definition.PromptTemplateName));
            if (String.IsNullOrEmpty(definition.PromptTemplateContent)) return;
            AnsiConsole.MarkupLine("");
            AnsiConsole.Write(new Text(definition.PromptTemplateContent));
            AnsiConsole.WriteLine();
        }

        /// <summary>
        /// Write what a revision changed from the one before it.
        /// </summary>
        /// <param name="employee">The employee.</param>
        /// <param name="diff">The comparison.</param>
        /// <param name="changedBy">Who made the change, or null when it is not known.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static void WriteDiff(Employee employee, EmployeeRevisionDiff diff, string? changedBy)
        {
            ArgumentNullException.ThrowIfNull(employee);
            ArgumentNullException.ThrowIfNull(diff);
            AnsiConsole.MarkupLine("[bold]Revision " + diff.ToNumber.ToString(CultureInfo.InvariantCulture) + " of " + Markup.Escape(employee.Name) + " against revision "
                + diff.FromNumber.ToString(CultureInfo.InvariantCulture) + "[/]");
            if (changedBy != null) AnsiConsole.MarkupLine("Changed by " + Markup.Escape(changedBy));
            if (!String.IsNullOrEmpty(diff.Reason)) AnsiConsole.MarkupLine("Reason: " + Markup.Escape(diff.Reason));
            if (diff.Changes.Count == 0)
            {
                AnsiConsole.MarkupLine("[dim]The definition is the same.[/]");
                return;
            }

            OrganizationWords.WriteChanges(diff.Changes);
        }

    }
}
