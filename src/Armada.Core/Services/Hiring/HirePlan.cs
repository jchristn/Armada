namespace Armada.Core.Services.Hiring
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// What a hire would do, worked out once for the preview and the hire.
    /// </summary>
    internal sealed class HirePlan
    {
        internal Employee Employee { get; set; } = new Employee();

        internal EmployeeTemplate? Template { get; set; } = null;

        internal Employee? Hirer { get; set; } = null;

        internal List<AuthorityItem> HirerItems { get; set; } = new List<AuthorityItem>();

        internal List<Employee> ManagerChain { get; set; } = new List<Employee>();

        internal string? Instructions { get; set; } = null;

        internal List<HireAuthorityLine> Lines { get; set; } = new List<HireAuthorityLine>();

        internal HireRevisionNote? Note { get; set; } = null;

        internal HireGuardFacts? Facts { get; set; } = null;

        internal List<HireGuardLine> Guards { get; set; } = new List<HireGuardLine>();

        internal GuardEvent? Trip { get; set; } = null;

        internal HirePlanFailure? Failure { get; set; } = null;

        internal HirePlan Fail(EmployeeWriteStatusEnum status, string message, string? code = null)
        {
            Failure = new HirePlanFailure { Status = status, Message = message, Code = code };
            return this;
        }
    }
}
