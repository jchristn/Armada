namespace Armada.Tui.Screens.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Who does work that a form dispatches: a pipeline, an employee, or whoever holds a duty. One field offers all three,
    /// because they replace each other (the dashboard's lib/workChoice.ts).
    /// </summary>
    internal sealed class WorkerChoice
    {
        /// <summary>
        /// What a form says about the field. English, for translation.
        /// </summary>
        internal const string Hint = "An employee or a duty does the work in one stage. Only a pipeline adds stages, such as a review.";

        private const string _Holder = "Whoever holds the duty";
        private const string _PipelineValue = "pipeline:";
        private const string _EmployeeValue = "employee:";
        private const string _DutyValue = "duty:";

        /// <summary>
        /// Pipeline id or name, or empty.
        /// </summary>
        internal string Pipeline { get; init; } = "";

        /// <summary>
        /// Employee id, or empty for whoever holds the duty.
        /// </summary>
        internal string Employee { get; init; } = "";

        /// <summary>
        /// Duty, or null for the employee's default one.
        /// </summary>
        internal DutyEnum? Duty { get; init; } = null;

        /// <summary>
        /// The choice as the value of one field; empty when nothing is chosen.
        /// </summary>
        internal string Value
        {
            get
            {
                if (Pipeline.Length > 0) return _PipelineValue + Pipeline;
                if (Employee.Length > 0) return _EmployeeValue + Employee + (Duty.HasValue ? ":" + Duty.Value : "");
                return Duty.HasValue ? _DutyValue + Duty.Value : "";
            }
        }

        /// <summary>
        /// The duties that dispatched work can have: Manage and Converse run as turns.
        /// </summary>
        internal static IEnumerable<DutyEnum> WorkDuties
        {
            get { return Enum.GetValues<DutyEnum>().Where(d => d != DutyEnum.Manage && d != DutyEnum.Converse); }
        }

        /// <summary>
        /// What is stored.
        /// </summary>
        internal static WorkerChoice Of(string? pipeline, string? employee, DutyEnum? duty)
        {
            return new WorkerChoice { Pipeline = pipeline ?? "", Employee = employee ?? "", Duty = duty };
        }

        /// <summary>
        /// What a value of the field says.
        /// </summary>
        internal static WorkerChoice Read(string? value)
        {
            string text = value ?? "";
            if (text.StartsWith(_PipelineValue, StringComparison.Ordinal)) return new WorkerChoice { Pipeline = text.Substring(_PipelineValue.Length) };
            if (text.StartsWith(_DutyValue, StringComparison.Ordinal)) return new WorkerChoice { Duty = Enum.Parse<DutyEnum>(text.Substring(_DutyValue.Length)) };
            if (!text.StartsWith(_EmployeeValue, StringComparison.Ordinal)) return new WorkerChoice();
            string[] parts = text.Substring(_EmployeeValue.Length).Split(':');
            return new WorkerChoice { Employee = parts[0], Duty = parts.Length > 1 ? Enum.Parse<DutyEnum>(parts[1]) : null };
        }

        /// <summary>
        /// The choices: the employees that take missions, once more for each further duty they hold, then the duties somebody
        /// holds, then the pipelines. What is chosen now stays in the list when it is no longer offered.
        /// </summary>
        /// <param name="translate">Translation.</param>
        /// <param name="employees">Employees.</param>
        /// <param name="pipelines">Pipelines; the value is what the record stores.</param>
        /// <param name="current">What is chosen now.</param>
        internal static List<SelectOption<string>> Options(Func<string, string> translate, IEnumerable<Employee> employees, IEnumerable<SelectOption<string>> pipelines, WorkerChoice current)
        {
            List<Employee> workers = employees.Where(e => e.Duties.Count == 0 || e.Duties.Any(d => WorkDuties.Contains(d))).OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase).ToList();
            List<SelectOption<string>> options = new List<SelectOption<string>>();
            foreach (Employee worker in workers)
            {
                List<DutyEnum> duties = worker.Duties.Where(d => WorkDuties.Contains(d)).ToList();
                options.Add(new SelectOption<string>(Of(null, worker.Id, null).Value, worker.Name, DutyText.Names(duties, translate)));
                if (duties.Count < 2) continue;
                foreach (DutyEnum duty in duties) options.Add(new SelectOption<string>(Of(null, worker.Id, duty).Value, worker.Name + ": " + DutyText.Name(duty, translate)));
            }

            foreach (DutyEnum duty in WorkDuties.Where(d => workers.Any(w => w.Duties.Contains(d))))
                options.Add(new SelectOption<string>(Of(null, null, duty).Value, DutyText.Name(duty, translate), translate(_Holder)));
            foreach (SelectOption<string> pipeline in pipelines)
                options.Add(new SelectOption<string>(Of(pipeline.Value, null, null).Value, pipeline.Label, translate("Pipeline")));
            if (current.Value.Length > 0 && !options.Any(o => o.Value == current.Value))
                options.Add(new SelectOption<string>(current.Value, current.Text(translate, id => workers.Find(w => w.Id == id)?.Name)));
            return options;
        }

        /// <summary>
        /// The choice in words; empty when nothing is chosen.
        /// </summary>
        internal string Text(Func<string, string> translate, Func<string, string?> employeeName)
        {
            if (Pipeline.Length > 0) return Pipeline;
            string duty = Duty.HasValue ? DutyText.Name(Duty.Value, translate) : "";
            if (Employee.Length == 0) return duty.Length > 0 ? translate(_Holder) + ": " + duty : "";
            return (employeeName(Employee) ?? Employee) + (duty.Length > 0 ? ": " + duty : "");
        }
    }
}
