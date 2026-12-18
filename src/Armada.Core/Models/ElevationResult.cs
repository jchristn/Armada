namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// An elevation of a session. The client holds it in memory, sends it in the X-Armada-Elevation header beside the
    /// session, and never writes it to disk.
    /// </summary>
    public class ElevationResult
    {
        /// <summary>
        /// The value of the X-Armada-Elevation header.
        /// </summary>
        public string Elevation { get; set; } = "";

        /// <summary>
        /// When it ends unless it is used before, in UTC.
        /// </summary>
        public DateTime ExpiresUtc { get; set; }

        /// <summary>
        /// Minutes it lasts after its last use.
        /// </summary>
        public int Minutes { get; set; } = 15;
    }
}
