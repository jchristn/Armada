namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// Start a trial or a shadow run of a draft revision of an employee.
    /// </summary>
    public class TrialStartRequest
    {
        /// <summary>
        /// Number of the draft revision to try.
        /// </summary>
        public int RevisionNumber { get; set; } = 0;

        /// <summary>
        /// Kind and size.
        /// </summary>
        public RetuneTrialOptions Options { get; set; } = new RetuneTrialOptions();

        /// <summary>
        /// Why.
        /// </summary>
        public string? Reason { get; set; } = null;
    }
}
