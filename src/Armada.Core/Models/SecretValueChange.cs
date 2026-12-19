namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// One write of a secret's value (AG-8.1): when and by whom, never what.
    /// </summary>
    public class SecretValueChange
    {
        /// <summary>
        /// Position in the secret's history, from 1.
        /// </summary>
        public int ChangeNumber { get; set; } = 0;

        /// <summary>
        /// The person who wrote it, or null when the Admiral did or the Harbor does not know.
        /// </summary>
        public string? SetByUserId { get; set; } = null;

        /// <summary>
        /// The Harbor on whose host it was written (hbr_), or null for the Admiral.
        /// </summary>
        public string? HarborId { get; set; } = null;

        /// <summary>
        /// When, in UTC.
        /// </summary>
        public DateTime SetUtc { get; set; } = DateTime.UtcNow;
    }
}
