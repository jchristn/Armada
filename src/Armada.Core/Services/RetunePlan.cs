namespace Armada.Core.Services
{
    using Armada.Core.Models;

    /// <summary>
    /// What RetuneService worked out for one retune before it writes anything.
    /// </summary>
    internal sealed class RetunePlan
    {
        internal Employee Before { get; set; } = new Employee();

        internal RetunePreview Preview { get; } = new RetunePreview();

        internal EmployeeUpdateRequest Update { get; set; } = new EmployeeUpdateRequest();

        internal EmployeeChangeNote? Note { get; set; } = null;

        internal GuardEvent? Trip { get; set; } = null;
    }
}
