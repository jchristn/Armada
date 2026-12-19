namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// The messages of one channel that its employee has not read yet.
    /// </summary>
    public class ChatHeard
    {
        /// <summary>
        /// Tenant.
        /// </summary>
        public string TenantId { get; set; } = String.Empty;

        /// <summary>
        /// The link they came through (chl_ prefix).
        /// </summary>
        public string LinkId { get; set; } = String.Empty;

        /// <summary>
        /// When the oldest arrived (UTC).
        /// </summary>
        public DateTime FirstUtc { get; set; } = DateTime.MinValue;

        /// <summary>
        /// When the newest arrived (UTC).
        /// </summary>
        public DateTime LastUtc { get; set; } = DateTime.MinValue;
    }
}
