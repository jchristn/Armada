namespace Armada.Tui.Screens.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Screens.Configuration;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Screens.Kit;

    /// <summary>
    /// A revision of an employee as text: to read, and line by line to compare. Thread-safe (stateless).
    /// </summary>
    public static class EmployeeRevisionText
    {
        /// <summary>
        /// Who made a revision.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="revision">Revision.</param>
        /// <returns>The employee, with the person who asked it when there was one; the person; or Armada.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string Author(TuiContext context, EmployeeRevision revision)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(revision);
            string? employee = context.Names.Employee(revision.AuthorEmployeeId);
            string? person = context.Names.Person(revision.DirectedByUserId);
            if (employee != null && person != null) return EntityUi.T(context, "{{name}}, asked by {{person}}", "name", employee, "person", person);
            if (employee != null && revision.Origin == EmployeeRevisionOriginEnum.SelfInitiated) return EntityUi.T(context, "{{name}}, on its own", "name", employee);
            return employee ?? context.Names.Person(revision.AuthorUserId) ?? "Armada";
        }

        /// <summary>
        /// A revision with who made it, why, and the definition it holds.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="revision">Revision.</param>
        /// <param name="captains">Captain names by id.</param>
        /// <returns>Text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string Full(TuiContext context, EmployeeRevision revision, IReadOnlyDictionary<string, string> captains)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(revision);
            List<string> lines = new List<string>();
            lines.Add(Line(context, "State", context.Loc.T(EmployeeRevisionLabels.State(revision.State))));
            lines.Add(Line(context, "Origin", context.Loc.T(EmployeeRevisionLabels.Origin(revision.Origin))));
            lines.Add(Line(context, "Changed by", Author(context, revision)));
            lines.Add(Line(context, "Created", EntityUi.Date(context, revision.CreatedUtc)));
            lines.Add(Line(context, "Reason", revision.Reason));
            if (revision.Evidence.Count > 0) lines.Add(Line(context, "Evidence", String.Join(", ", revision.Evidence)));
            lines.Add(Line(context, "ID", revision.Id));
            lines.Add("");
            return String.Join("\n", lines) + "\n" + Definition(context, revision.Definition, captains);
        }

        /// <summary>
        /// A definition, one field to a line, with the prompt text last.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="definition">Definition.</param>
        /// <param name="captains">Captain names by id.</param>
        /// <returns>Text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string Definition(TuiContext context, EmployeeDefinition definition, IReadOnlyDictionary<string, string> captains)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(definition);
            ArgumentNullException.ThrowIfNull(captains);
            Dictionary<string, string> names = new Dictionary<string, string>(captains, StringComparer.Ordinal);
            string? captain = definition.DefaultCaptainId;
            if (captain != null && names.TryGetValue(captain, out string? captainName)) captain = captainName + " (" + captain + ")";
            bool waits = definition.PriorityAvailability == EmployeePriorityAvailabilityEnum.WaitForFirstPriority;
            List<string> lines = new List<string>
            {
                Line(context, "Description", definition.Description),
                Line(context, "Duties", DutyText.Names(definition.Duties, context.Loc.T)),
                Line(context, "Default Captain", captain),
                Line(context, "Captain priorities", String.Join(" -> ", definition.CaptainPriorities.Select(p => EmployeePriorityEditor.Describe(p, names, context.Loc)))),
                Line(context, "Selection strategy", context.Loc.T(CaptainTargetText.Strategy(definition.SelectionStrategy))),
                Line(context, "When a priority is unavailable", context.Loc.T(waits ? "Wait for the first priority" : "Try lower priorities")),
                Line(context, "When all priorities are unavailable", context.Loc.T(waits || definition.PriorityExhaustion == EmployeePriorityExhaustionEnum.Wait ? "Wait" : "Use any eligible captain")),
                Line(context, "Tier-up ladder", String.Join(" -> ", definition.Ladder.Select(p => EmployeePriorityEditor.Describe(p, names, context.Loc)))),
                Line(context, StageTimeInputs.FirstResponseLabel, definition.FirstResponseTimeoutMs.HasValue ? EntityUi.Duration(definition.FirstResponseTimeoutMs.Value) : null),
                Line(context, StageTimeInputs.BudgetLabel, definition.StageBudgetMinutes?.ToString(CultureInfo.InvariantCulture)),
                Line(context, StageTimeInputs.ActionLabel, definition.OverrunAction?.ToString()),
                Line(context, "Prompt Template", definition.PromptTemplateName),
                "",
                context.Loc.T("Prompt Content") + ":"
            };
            return String.Join("\n", lines) + "\n" + (definition.PromptTemplateContent ?? "").Replace("\r\n", "\n");
        }

        private static string Line(TuiContext context, string label, string? value)
        {
            return context.Loc.T(label) + ": " + (String.IsNullOrEmpty(value) ? "-" : value!.Replace("\r\n", "\n").Replace("\n", " "));
        }
    }
}
