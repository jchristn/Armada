namespace Armada.Tui.Screens.Organization
{
    using System;
    using Armada.Core.Models;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Services;

    /// <summary>
    /// Where an employee came from, in one sentence.
    /// </summary>
    public static class Provenance
    {
        /// <summary>
        /// Who hired or created an employee, and when.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="employee">Employee.</param>
        /// <returns>Sentence, such as "Hired by VP of Product on 12 March".</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string Text(TuiContext context, Employee employee)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(employee);
            string date = EntityUi.Date(context, employee.CreatedUtc);
            string? hirer = context.Names.Employee(employee.CreatedByEmployeeId);
            if (hirer != null) return EntityUi.T(context, "Hired by {{hirer}} on {{date}}", "hirer", hirer, "date", date);
            string? person = context.Names.Person(employee.CreatedByUserId);
            if (person != null) return EntityUi.T(context, "Created by {{person}} on {{date}}", "person", person, "date", date);
            return EntityUi.T(context, "Created on {{date}}", "date", date);
        }
    }
}
