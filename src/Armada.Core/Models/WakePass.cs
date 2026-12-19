namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// What one pass of the wake scheduler did.
    /// </summary>
    public class WakePass
    {
        /// <summary>
        /// Whether this process held the lease.
        /// </summary>
        public bool HoldsLease { get; set; } = false;

        /// <summary>
        /// Outcomes a restart left unapplied that were applied when the lease was taken.
        /// </summary>
        public int Recovered { get; set; } = 0;

        /// <summary>
        /// Holds released because their item was answered.
        /// </summary>
        public int Released { get; set; } = 0;

        /// <summary>
        /// Wakes claimed for orders that came due.
        /// </summary>
        public int Claimed { get; set; } = 0;

        /// <summary>
        /// Wakes another Admiral claimed that this one took over.
        /// </summary>
        public int TakenOver { get; set; } = 0;

        /// <summary>
        /// Wakes whose turn or dispatch started.
        /// </summary>
        public int Started { get; set; } = 0;

        /// <summary>
        /// Wakes recorded Skipped: frozen, a guard, a gap, no turns on this server.
        /// </summary>
        public int Skipped { get; set; } = 0;

        /// <summary>
        /// Wakes that wait for the tenant's concurrency limit.
        /// </summary>
        public int Waiting { get; set; } = 0;

        /// <summary>
        /// Tenants whose concurrency limit this pass found reached, so that the other waiting wakes read nothing.
        /// </summary>
        internal HashSet<string> Full { get; } = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>
        /// Running wakes settled because their turn ended without an outcome.
        /// </summary>
        public int Settled { get; set; } = 0;
    }
}
