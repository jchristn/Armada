namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// One row of the table that says who does a stage. The first row that applies decides.
    /// </summary>
    internal sealed class StageEmployeeRule
    {
        #region Public-Members

        internal StageEmployeeSourceEnum Source { get; }

        internal string Reason { get; }

        internal Func<StageEmployeeFacts, bool> Applies { get; }

        internal Func<StageEmployeeFacts, Employee?> Employee { get; }

        internal Func<StageEmployeeFacts, string?> Name { get; }

        internal Func<StageEmployeeFacts, DutyEnum?> Duty { get; }

        #endregion

        #region Constructors-and-Factories

        internal StageEmployeeRule(StageEmployeeSourceEnum source, string reason, Func<StageEmployeeFacts, bool> applies,
            Func<StageEmployeeFacts, Employee?> employee, Func<StageEmployeeFacts, string?> name, Func<StageEmployeeFacts, DutyEnum?> duty)
        {
            Source = source;
            Reason = reason;
            Applies = applies;
            Employee = employee;
            Name = name;
            Duty = duty;
        }

        #endregion
    }
}
