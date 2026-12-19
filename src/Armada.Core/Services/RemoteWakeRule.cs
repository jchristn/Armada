namespace Armada.Core.Services
{
    using System;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// What a standing order or a trigger may aim at when employees can be remote (AG-4.13, AG-5.5, AG-5.7): nothing that is
    /// remote. The agent behind a remote employee holds no thread, inbox or wake in Armada and reports no wake outcome, and a
    /// trigger's delivery is never passed to an outside agent without a person or a manager who may consult it.
    /// </summary>
    public static class RemoteWakeRule
    {
        #region Public-Members

        /// <summary>
        /// The code of the refusal.
        /// </summary>
        public const string ErrorCode = "RemoteNotWakeable";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Why an employee cannot be woken, or null when it can.
        /// </summary>
        /// <param name="employee">Employee.</param>
        /// <returns>The reason, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when employee is null.</exception>
        public static string? Refusal(Employee employee)
        {
            ArgumentNullException.ThrowIfNull(employee);
            if (employee.RuntimeKind != EmployeeRuntimeKindEnum.Remote) return null;
            return employee.Name + " is a remote employee: its agent runs outside Armada, and no standing order or trigger can wake it. Aim at the employee it reports to, which can assign it work.";
        }

        #endregion
    }
}
