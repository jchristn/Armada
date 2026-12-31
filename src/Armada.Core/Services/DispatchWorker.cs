namespace Armada.Core.Services
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Who does the work that a trigger or a standing order dispatches: a pipeline, or an employee, a duty or both. It is checked
    /// by the rules of <see cref="StageEmployeeResolver"/> when it is saved and again when it fires, because the employee may have
    /// been retired or have lost the duty since.
    /// </summary>
    internal sealed class DispatchWorker
    {
        #region Public-Members

        /// <summary>
        /// Pipeline, or null.
        /// </summary>
        internal string? Pipeline { get; private set; }

        /// <summary>
        /// Employee id or name, or null.
        /// </summary>
        internal string? Employee { get; private set; }

        /// <summary>
        /// Duty, or null.
        /// </summary>
        internal DutyEnum? Duty { get; private set; }

        #endregion

        #region Constructors-and-Factories

        internal DispatchWorker(string? pipeline, string? employee, DutyEnum? duty)
        {
            Pipeline = pipeline;
            Employee = employee;
            Duty = duty;
        }

        #endregion

        #region Internal-Methods

        /// <summary>
        /// Apply what a request says. A field left out stays, an empty one is cleared, and a pipeline and an employee or a duty
        /// replace each other.
        /// </summary>
        /// <returns>True when the request names an employee or a duty, which must then be checked.</returns>
        /// <exception cref="ArgumentException">The request names both.</exception>
        internal bool Apply(string? pipeline, string? employee, DutyEnum? duty)
        {
            bool worker = !String.IsNullOrWhiteSpace(employee) || duty.HasValue;
            if (worker && !String.IsNullOrWhiteSpace(pipeline))
                throw new ArgumentException("Name a Pipeline, or a WorkEmployee or WorkDuty, not both: a pipeline of several stages chooses its own employees.", "WorkEmployee");
            if (pipeline != null) Pipeline = Blank(pipeline);
            if (employee != null)
            {
                Employee = Blank(employee);
                Duty = null;
            }

            if (duty.HasValue) Duty = duty;
            if (worker) Pipeline = null;
            else if (Pipeline != null && pipeline != null)
            {
                Employee = null;
                Duty = null;
            }

            return worker;
        }

        /// <summary>
        /// Check that somebody can do the work.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="userId">The person the work is for, who must be able to reach the employee.</param>
        /// <param name="dispatchingEmployeeId">The employee that dispatches.</param>
        /// <param name="employee">Employee id or name, or null.</param>
        /// <param name="duty">Duty, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The employee that would do it.</returns>
        /// <exception cref="ArgumentException">The employee does not exist, is out of reach, is retired, takes no missions or lacks the duty, or
        /// nobody holds the duty.</exception>
        internal static async Task<Employee> CheckAsync(DatabaseDriver database, string tenantId, string? userId, string? dispatchingEmployeeId, string? employee, DutyEnum? duty, CancellationToken token)
        {
            if (duty.HasValue && !Enum.IsDefined(duty.Value)) throw new ArgumentException("There is no duty " + duty.Value + ".", "WorkDuty");
            StageEmployeeResolution found = await new StageEmployeeResolver(database).ResolveAsync(new StageEmployeeRequest
            {
                TenantId = tenantId, UserId = userId, DispatchingEmployeeId = dispatchingEmployeeId, Employee = employee, Duty = duty
            }, token).ConfigureAwait(false);
            if (found.Employee != null) return found.Employee;
            throw new ArgumentException(employee != null ? "Employee " + employee + " was not found. List the employees to see their names and ids."
                : "Nobody holds the duty " + duty + ". Give it to an employee, or name another duty, an employee or a pipeline.", employee != null ? "WorkEmployee" : "WorkDuty");
        }

        /// <summary>
        /// The choice in words, for a log or an explanation.
        /// </summary>
        internal static string Describe(string? pipeline, string? employee, DutyEnum? duty)
        {
            if (employee != null) return "work for " + employee + (duty.HasValue ? " under the duty " + duty : "");
            return duty.HasValue ? "work for the duty " + duty : "pipeline " + pipeline;
        }

        #endregion

        #region Private-Methods

        private static string? Blank(string text)
        {
            return String.IsNullOrWhiteSpace(text) ? null : text.Trim();
        }

        #endregion
    }
}
