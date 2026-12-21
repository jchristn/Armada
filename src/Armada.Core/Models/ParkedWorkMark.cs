namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// Says that landing mode None left the finished work of a mission for a person.
    /// </summary>
    internal sealed class ParkedWorkMark
    {
        /// <summary>
        /// When that was decided last (UTC).
        /// </summary>
        public DateTime ParkedUtc { get; set; } = DateTime.UtcNow;
    }
}
