namespace Armada.Server.Mcp.Tools
{
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Arguments of the freeze tools.
    /// </summary>
    internal sealed class FreezeToolArgs : FreezeRequest
    {
        /// <summary>
        /// Freeze to release.
        /// </summary>
        public string? FreezeId { get; set; } = null;

        /// <summary>
        /// What becomes of a lineage that a guard froze.
        /// </summary>
        public FreezeReleaseActionEnum Action { get; set; } = FreezeReleaseActionEnum.Release;

        /// <summary>
        /// A higher limit for that lineage.
        /// </summary>
        public long? Limit { get; set; } = null;
    }
}
