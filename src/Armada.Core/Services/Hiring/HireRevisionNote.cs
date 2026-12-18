namespace Armada.Core.Services.Hiring
{
    using System.Collections.Generic;
    using Armada.Core.Enums;

    /// <summary>
    /// What revision 1 of an employee that another employee hired records: who hired, why, and the origin the server derived.
    /// </summary>
    internal sealed class HireRevisionNote
    {
        internal string HirerEmployeeId { get; set; } = "";

        internal EmployeeRevisionOriginEnum Origin { get; set; } = EmployeeRevisionOriginEnum.SelfInitiated;

        internal string? DirectedByUserId { get; set; } = null;

        internal string? Reason { get; set; } = null;

        internal List<string> Evidence { get; set; } = new List<string>();
    }
}
