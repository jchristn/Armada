namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// One side of a dispute.
    /// </summary>
    public class DisputePosition
    {
        /// <summary>
        /// The employee.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// What it says.
        /// </summary>
        public string Text { get; set; } = String.Empty;

        /// <summary>
        /// What it points to, or null.
        /// </summary>
        public string? Evidence { get; set; } = null;
    }
}
