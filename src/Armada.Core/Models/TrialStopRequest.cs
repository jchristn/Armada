namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// Stop a trial or a shadow run early.
    /// </summary>
    public class TrialStopRequest
    {
        /// <summary>
        /// Why.
        /// </summary>
        public string? Reason { get; set; } = null;
    }
}
