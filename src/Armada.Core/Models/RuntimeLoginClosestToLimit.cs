namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// The active runtime login with the least allowance left in one usage window, for the summary route. Not thread
    /// safe.
    /// </summary>
    public class RuntimeLoginClosestToLimit
    {
        /// <summary>
        /// The login (account email per <c>RuntimeLogins.IdentityDisplay</c>; never a credential).
        /// </summary>
        public RuntimeLoginSummary Login { get; set; } = new RuntimeLoginSummary();

        /// <summary>
        /// Percent of the window left (100 minus percent used, 0 to 100).
        /// </summary>
        public double LeftPercent { get; set; } = 0;

        /// <summary>
        /// When the window resets (UTC), or null when unknown.
        /// </summary>
        public DateTime? ResetsUtc { get; set; } = null;
    }
}
