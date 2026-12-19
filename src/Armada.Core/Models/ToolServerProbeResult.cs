namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// What a probe of a tool server found (AG-6.10). The server's own record keeps the latest.
    /// </summary>
    public class ToolServerProbeResult
    {
        /// <summary>
        /// The server.
        /// </summary>
        public string ToolServerId { get; set; } = "";

        /// <summary>
        /// What was found.
        /// </summary>
        public ToolServerHealthEnum Health { get; set; } = ToolServerHealthEnum.Unknown;

        /// <summary>
        /// What happened, for a person.
        /// </summary>
        public string? Message { get; set; } = null;

        /// <summary>
        /// The tools it listed.
        /// </summary>
        [CollectionBound(ToolServer.MaxProbedTools, Reason = "A probe keeps the first MaxProbedTools")]
        public List<string> Tools { get; set; } = new List<string>();

        /// <summary>
        /// When.
        /// </summary>
        public DateTime ProbedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// How long it took.
        /// </summary>
        public long DurationMs { get; set; } = 0;
    }
}
