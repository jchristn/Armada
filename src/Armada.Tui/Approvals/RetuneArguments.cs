namespace Armada.Tui.Approvals
{
    using Armada.Core.Models;

    /// <summary>
    /// A retune request as its proposal stores it: the change, with the employee it changes.
    /// </summary>
    public class RetuneArguments : RetuneRequest
    {
        /// <summary>
        /// Id of the employee to change.
        /// </summary>
        public string? EmployeeId { get; set; } = null;
    }
}
