namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// The built-in persona names of 1.x, their normalization, and the duty each one implies. The upgrade gives a persona's
    /// employee its duty from here. Behavior is never decided by these names: it is decided by the duty's row in
    /// <see cref="Armada.Core.Services.DutyCatalog"/>.
    /// </summary>
    public static class LegacyPersonaDuties
    {
        /// <summary>
        /// Worker persona name.
        /// </summary>
        public const string Worker = "Worker";

        /// <summary>
        /// Architect persona name.
        /// </summary>
        public const string Architect = "Architect";

        /// <summary>
        /// Product manager persona name.
        /// </summary>
        public const string ProductManager = "Product Manager";

        /// <summary>
        /// Usability engineer persona name.
        /// </summary>
        public const string UsabilityEngineer = "Usability Engineer";

        /// <summary>
        /// Canonical test engineer persona name.
        /// </summary>
        public const string TestEngineer = "Test Engineer";

        /// <summary>
        /// Legacy test engineer persona name used by older builds.
        /// </summary>
        public const string LegacyTestEngineer = "TestEngineer";

        /// <summary>
        /// Judge persona name.
        /// </summary>
        public const string Judge = "Judge";

        /// <summary>
        /// Linter persona name. Evaluates the mission's changed code and documentation for style and
        /// correctness, corrects clear in-scope violations, and reports what it found and fixed.
        /// </summary>
        public const string Linter = "Linter";

        /// <summary>
        /// Recorder persona name. Reviews a voyage's conversation and distills durable memories
        /// (episodic/semantic/procedural) into the vessel model context, the Armada memory store, and any
        /// external memory facilities.
        /// </summary>
        public const string Recorder = "Recorder";

        /// <summary>
        /// Normalize a persona name to the canonical built-in display name when applicable.
        /// </summary>
        /// <param name="persona">Persona name.</param>
        /// <returns>Canonical persona name, or the trimmed original name for unknown personas.</returns>
        public static string NormalizeName(string? persona)
        {
            if (String.IsNullOrWhiteSpace(persona)) return String.Empty;

            string trimmed = persona.Trim();
            if (String.Equals(trimmed, LegacyTestEngineer, StringComparison.OrdinalIgnoreCase))
                return TestEngineer;

            return trimmed;
        }

        /// <summary>
        /// Compare two persona names using canonical normalization.
        /// </summary>
        /// <param name="left">First persona name.</param>
        /// <param name="right">Second persona name.</param>
        /// <returns>True if both names refer to the same persona.</returns>
        public static bool Matches(string? left, string? right)
        {
            string normalizedLeft = NormalizeName(left);
            string normalizedRight = NormalizeName(right);

            if (String.IsNullOrEmpty(normalizedLeft) || String.IsNullOrEmpty(normalizedRight))
                return false;

            if (String.Equals(normalizedLeft, normalizedRight, StringComparison.OrdinalIgnoreCase)) return true;

            // A built-in employee's name of today and the one it had before the company structure name the same employee.
            DutyEnum? duty = BuiltInDutyOf(normalizedLeft);
            return duty.HasValue && duty == BuiltInDutyOf(normalizedRight);
        }

        /// <summary>
        /// One key for all names of an employee, to group records by: a built-in employee's records from before the company
        /// structure carry its earlier name and count together with those after it.
        /// </summary>
        /// <param name="name">Name, or null.</param>
        /// <returns>The key, in lower case; empty for a blank name.</returns>
        public static string KeyOf(string? name)
        {
            DutyEnum? duty = BuiltInDutyOf(name);
            return (duty.HasValue ? DutyCatalog.BuiltInEmployeeName(duty.Value) : NormalizeName(name)).ToLowerInvariant();
        }

        /// <summary>
        /// The employee that has a name, or else the built-in one that has it under its earlier or its present name.
        /// </summary>
        /// <param name="name">Name, or null.</param>
        /// <param name="employees">Employees to look among.</param>
        /// <returns>The employee, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when employees is null.</exception>
        public static Employee? Find(string? name, IEnumerable<Employee> employees)
        {
            ArgumentNullException.ThrowIfNull(employees);
            string normalized = NormalizeName(name);
            if (normalized.Length == 0) return null;
            List<Employee> list = employees.ToList();
            return list.FirstOrDefault(e => String.Equals(e.Name, normalized, StringComparison.OrdinalIgnoreCase))
                ?? list.FirstOrDefault(e => e.IsBuiltIn && Matches(e.Name, normalized));
        }

        /// <summary>
        /// The duty of a built-in employee's name: a 1.x persona name or the name the company structure gives it.
        /// </summary>
        /// <param name="name">Name, or null.</param>
        /// <returns>The duty, or null for any other name.</returns>
        public static DutyEnum? BuiltInDutyOf(string? name)
        {
            string normalized = NormalizeName(name);
            if (normalized.Length == 0) return null;
            DutyDefinition? row = DutyCatalog.Rows.FirstOrDefault(r =>
                String.Equals(r.BuiltInEmployeeName, normalized, StringComparison.OrdinalIgnoreCase)
                || String.Equals(r.PreviousBuiltInEmployeeName, normalized, StringComparison.OrdinalIgnoreCase));
            return row?.Duty;
        }

        /// <summary>
        /// The duty a persona name of 1.x implies, for the upgrade. Only the names of 1.x count: a person's own persona that
        /// happens to have a name of the company structure (<c>QA Engineer</c>) stays custom. Running code asks
        /// <see cref="Armada.Core.Services.DutyResolver"/>.
        /// </summary>
        /// <param name="personaName">Persona name, or null.</param>
        /// <returns>The built-in persona's duty, or <see cref="DutyEnum.General"/> for a custom or blank name.</returns>
        public static DutyEnum DutyFor(string? personaName)
        {
            string name = NormalizeName(personaName);
            if (Is(name, Worker)) return DutyEnum.Build;
            if (Is(name, Architect)) return DutyEnum.Plan;
            if (Is(name, ProductManager)) return DutyEnum.Specify;
            if (Is(name, TestEngineer)) return DutyEnum.Test;
            if (Is(name, Linter)) return DutyEnum.Lint;
            if (Is(name, UsabilityEngineer)) return DutyEnum.ReviewUsability;
            if (Is(name, Judge)) return DutyEnum.Judge;
            if (Is(name, Recorder)) return DutyEnum.Record;
            return DutyEnum.General;
        }

        /// <summary>
        /// The duty of a 1.x persona from its name and the prompt template it was built on. A built-in name decides; a
        /// custom persona built on a built-in template (for example <c>persona.worker</c>, the default of 1.x) takes that
        /// template's duty, since it did that work in 1.x. Anything else is <see cref="DutyEnum.General"/>.
        /// </summary>
        /// <param name="personaName">Persona name, or null.</param>
        /// <param name="promptTemplateName">Name of the persona's prompt template, or null.</param>
        /// <returns>The duty.</returns>
        public static DutyEnum DutyFor(string? personaName, string? promptTemplateName)
        {
            DutyEnum byName = DutyFor(personaName);
            return byName != DutyEnum.General ? byName : DutyForTemplate(promptTemplateName);
        }

        /// <summary>
        /// The duty of a built-in persona template of 1.x (<c>persona.worker</c> and so on), also under its 2.0 name
        /// (<c>employee.worker</c>).
        /// </summary>
        /// <param name="promptTemplateName">Template name, or null.</param>
        /// <returns>The template's duty, or <see cref="DutyEnum.General"/> for any other template.</returns>
        public static DutyEnum DutyForTemplate(string? promptTemplateName)
        {
            if (String.IsNullOrWhiteSpace(promptTemplateName)) return DutyEnum.General;
            string name = promptTemplateName.Trim().ToLowerInvariant();
            if (name.StartsWith("persona.", StringComparison.Ordinal)) name = name.Substring("persona.".Length);
            else if (name.StartsWith("employee.", StringComparison.Ordinal)) name = name.Substring("employee.".Length);
            else return DutyEnum.General;

            switch (name)
            {
                case "worker": return DutyEnum.Build;
                case "architect": return DutyEnum.Plan;
                case "product_manager": return DutyEnum.Specify;
                case "test_engineer": return DutyEnum.Test;
                case "linter": return DutyEnum.Lint;
                case "usability_engineer": return DutyEnum.ReviewUsability;
                case "judge": return DutyEnum.Judge;
                case "recorder": return DutyEnum.Record;
                default: return DutyEnum.General;
            }
        }

        private static bool Is(string name, string persona)
        {
            return String.Equals(name, persona, StringComparison.OrdinalIgnoreCase);
        }
    }
}
