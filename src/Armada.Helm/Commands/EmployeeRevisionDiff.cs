namespace Armada.Helm.Commands
{
    using System.Collections.Generic;
    using Armada.Core.Models;

    /// <summary>
    /// What <c>armada employee revisions --diff --json</c> prints: the fields a revision changed from the one before it.
    /// </summary>
    public sealed class EmployeeRevisionDiff
    {
        /// <summary>
        /// Employee id.
        /// </summary>
        public string EmployeeId { get; set; } = "";

        /// <summary>
        /// The revision compared against.
        /// </summary>
        public int FromNumber { get; set; } = 0;

        /// <summary>
        /// The revision shown.
        /// </summary>
        public int ToNumber { get; set; } = 0;

        /// <summary>
        /// Why the shown revision was written, or null.
        /// </summary>
        public string? Reason { get; set; } = null;

        /// <summary>
        /// The fields that differ, in field order.
        /// </summary>
        public List<DefinitionChange> Changes { get; set; } = new List<DefinitionChange>();
    }
}
