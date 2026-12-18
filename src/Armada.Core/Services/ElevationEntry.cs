namespace Armada.Core.Services
{
    using System;

    /// <summary>
    /// The elevation of one session, in memory.
    /// </summary>
    internal sealed class ElevationEntry
    {
        /// <summary>
        /// Hash of the value the client sends.
        /// </summary>
        internal string Hash { get; init; } = "";

        /// <summary>
        /// When it ends, in UTC.
        /// </summary>
        internal DateTime ExpiresUtc { get; set; }
    }
}
