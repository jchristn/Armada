namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// The five-hour and weekly window of one model group of a login, for a vendor whose account has separate limits per
    /// group (Antigravity). Unknown values are null, never zero.
    /// </summary>
    public class RuntimeLoginUsageGroup
    {
        /// <summary>Group key (gemini or 3p).</summary>
        public string Key { get; set; } = String.Empty;

        /// <summary>Name people see ("Gemini Models").</summary>
        public string Name { get; set; } = String.Empty;

        /// <summary>Percent used of the group's five-hour window (0 to 100), or null when unknown.</summary>
        public double? FiveHourUsedPercent { get; set; } = null;

        /// <summary>When the group's five-hour window resets, or null when not reported.</summary>
        public DateTime? FiveHourResetsUtc { get; set; } = null;

        /// <summary>Percent used of the group's weekly window (0 to 100), or null when unknown.</summary>
        public double? WeeklyUsedPercent { get; set; } = null;

        /// <summary>When the group's weekly window resets, or null when not reported.</summary>
        public DateTime? WeeklyResetsUtc { get; set; } = null;
    }
}
