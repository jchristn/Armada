namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// One finished wake as a desk shows it. The wake scheduler (AG-5.6) provides them through
    /// <see cref="Armada.Core.Services.Interfaces.IDeskWakeReader"/>.
    /// </summary>
    public class DeskWakeOutcome
    {
        /// <summary>
        /// Wake id.
        /// </summary>
        public string WakeId { get; set; } = String.Empty;

        /// <summary>
        /// The standing order it woke for, or null.
        /// </summary>
        public string? StandingOrderId { get; set; } = null;

        /// <summary>
        /// Outcome: Quiet, Acted, Attention, Escalated, Failed, Skipped or Unreported.
        /// </summary>
        public string Outcome { get; set; } = String.Empty;

        /// <summary>
        /// The summary the employee gave, or null.
        /// </summary>
        public string? Summary { get; set; } = null;

        /// <summary>
        /// When it ended, UTC.
        /// </summary>
        public DateTime EndedUtc { get; set; } = DateTime.UtcNow;
    }
}
