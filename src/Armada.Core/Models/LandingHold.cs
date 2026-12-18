namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// A landing that waits for the release of a freeze.
    /// </summary>
    public class LandingHold
    {
        /// <summary>
        /// The freeze that held it first.
        /// </summary>
        public string FreezeId { get; set; } = "";

        /// <summary>
        /// Since when it waits (UTC).
        /// </summary>
        public DateTime HeldUtc { get; set; } = DateTime.UtcNow;
    }
}
