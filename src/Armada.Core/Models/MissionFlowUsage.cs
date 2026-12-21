namespace Armada.Core.Models
{
    /// <summary>
    /// Tokens and cost of a run or a stage in a <see cref="MissionFlow"/>.
    /// </summary>
    public class MissionFlowUsage
    {
        #region Public-Members

        /// <summary>Input tokens.</summary>
        public long InputTokens { get; set; } = 0;

        /// <summary>Output tokens.</summary>
        public long OutputTokens { get; set; } = 0;

        /// <summary>Cached input tokens.</summary>
        public long CachedTokens { get; set; } = 0;

        /// <summary>Whether some of the tokens were estimated because the runtime did not report them.</summary>
        public bool Estimated { get; set; } = false;

        /// <summary>Cost and how much of the usage it covers, or null when nothing has a price.</summary>
        public UsageCost? Cost { get; set; } = null;

        #endregion
    }
}
