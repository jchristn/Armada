namespace Armada.Core.Models
{
    /// <summary>
    /// What a rerun of the rollup did.
    /// </summary>
    public class InsightsRollupResult
    {
        /// <summary>Days that were written.</summary>
        public int Days { get; set; } = 0;

        /// <summary>First day.</summary>
        public string From { get; set; } = "";

        /// <summary>Last day.</summary>
        public string To { get; set; } = "";

        /// <summary>Time zone of the days.</summary>
        public string TimeZone { get; set; } = "UTC";
    }
}
