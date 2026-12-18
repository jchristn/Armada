namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// Approve a battery pack as an evaluation set for retunes.
    /// </summary>
    public class EvaluationSetApprovalRequest
    {
        /// <summary>
        /// Employee that wrote the pack, if one did.
        /// </summary>
        public string? AuthorEmployeeId { get; set; } = null;

        /// <summary>
        /// Why.
        /// </summary>
        public string? Reason { get; set; } = null;
    }
}
