namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// The structured answer of a call of an employee tool (AG-4.15).
    /// </summary>
    public class EmployeeToolAnswer
    {
        /// <summary>
        /// The task the call created (tsk_ prefix).
        /// </summary>
        public string TaskId { get; set; } = String.Empty;

        /// <summary>
        /// Its state when the call returned.
        /// </summary>
        public string State { get; set; } = String.Empty;

        /// <summary>
        /// Its result, when it completed.
        /// </summary>
        public string? Result { get; set; } = null;

        /// <summary>
        /// Its error, when it failed.
        /// </summary>
        public string? Error { get; set; } = null;
    }
}
