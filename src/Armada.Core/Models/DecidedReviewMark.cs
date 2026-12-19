namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// Says that the review of a decided finding still has to go on. Stored before the decision is applied.
    /// </summary>
    internal sealed class DecidedReviewMark
    {
        /// <summary>
        /// The dispute that was decided.
        /// </summary>
        public string DisputeId { get; set; } = String.Empty;
    }
}
