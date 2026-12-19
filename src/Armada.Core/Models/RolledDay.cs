namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// One day of a tenant that was rolled up, and in which time zone.
    /// </summary>
    internal sealed class RolledDay
    {
        internal string Day { get; set; } = "";

        internal string TimeZone { get; set; } = "";

        internal DateTime RolledUtc { get; set; } = DateTime.MinValue;
    }
}
