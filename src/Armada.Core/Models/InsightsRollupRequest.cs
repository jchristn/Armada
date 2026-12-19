namespace Armada.Core.Models
{
    /// <summary>
    /// Days to roll up again.
    /// </summary>
    public class InsightsRollupRequest
    {
        /// <summary>First day, yyyy-MM-dd in the tenant time zone.</summary>
        public string From { get; set; } = "";

        /// <summary>Last day, included.</summary>
        public string To { get; set; } = "";
    }
}
