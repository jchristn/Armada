namespace Armada.Server.Mcp.Tools
{
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Arguments of the tools dispose_finding and verify_finding.
    /// </summary>
    internal sealed class FindingToolArgs : FindingDisposeRequest
    {
        /// <summary>
        /// The finding.
        /// </summary>
        public string? FindingId { get; set; } = null;

        /// <summary>
        /// What its author says about the answer.
        /// </summary>
        public FindingVerificationEnum? Result { get; set; } = null;

        /// <summary>
        /// What the author checked.
        /// </summary>
        public string? Evidence { get; set; } = null;
    }
}
