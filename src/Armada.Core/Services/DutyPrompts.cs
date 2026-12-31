namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The one place that says which instructions an employee with several duties gets in a stage. An employee has one prompt
    /// template, and it is about the first of its duties. A duty with <see cref="DutyDefinition.KeepsPromptApart"/> takes no
    /// other duty's instructions and gives its own to none, so the Technical Writer never records memories while it writes
    /// documentation, or the other way round. Every other pair of duties shares the employee's template, as before.
    /// </summary>
    public static class DutyPrompts
    {
        /// <summary>
        /// Whether what a person wrote for an employee (its own prompt template, or the overrides of a project profile) is
        /// meant for a stage of a duty.
        /// </summary>
        /// <param name="employee">Employee, or null when none is known, which is not held back.</param>
        /// <param name="duty">Duty of the stage.</param>
        /// <returns>False when an earlier duty of the employee is the one it was written for.</returns>
        public static bool AreFor(Employee? employee, DutyEnum duty)
        {
            if (employee == null) return true;
            foreach (DutyEnum held in employee.Duties)
            {
                if (held == duty) return true;
                if (DutyCatalog.For(held).KeepsPromptApart || DutyCatalog.For(duty).KeepsPromptApart) return false;
            }

            return true;
        }

        /// <summary>
        /// The prompt template a stage takes from its employee, or null for the template of the duty.
        /// </summary>
        /// <param name="employee">Employee, or null.</param>
        /// <param name="duty">Duty of the stage.</param>
        /// <returns>Template name, or null.</returns>
        public static string? TemplateFor(Employee? employee, DutyEnum duty)
        {
            string? own = employee?.PromptTemplateName?.Trim();
            if (String.IsNullOrEmpty(own)) return null;
            List<DutyDefinition> shipped = DutyCatalog.Rows.Where(r => String.Equals(r.PromptTemplateName, own, StringComparison.Ordinal)).ToList();
            // A template Armada ships says itself which duty it is for, whatever duties the employee holds now.
            if (shipped.Count > 0)
                return shipped.Any(r => r.Duty == duty) || !(DutyCatalog.For(duty).KeepsPromptApart || shipped.Any(r => r.KeepsPromptApart)) ? own : null;
            return AreFor(employee, duty) ? own : null;
        }
    }
}
