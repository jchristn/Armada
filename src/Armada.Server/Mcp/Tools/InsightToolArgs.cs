namespace Armada.Server.Mcp.Tools
{
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Arguments of the Insights tools.
    /// </summary>
    public class InsightToolArgs : InsightsQuery
    {
        /// <summary>
        /// Instantiate, with ten rows per table.
        /// </summary>
        public InsightToolArgs()
        {
            Limit = 10;
        }

        /// <summary>
        /// View to read.
        /// </summary>
        public InsightViewEnum? View { get; set; } = null;

        /// <summary>
        /// Revision to compare.
        /// </summary>
        public int? Revision { get; set; } = null;

        /// <summary>
        /// Revision to compare with, or null for the one before.
        /// </summary>
        public int? Against { get; set; } = null;

        /// <summary>
        /// Lineage to summarize.
        /// </summary>
        public string? LineageId { get; set; } = null;
    }
}
