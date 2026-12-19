namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// The harness session a conversation (or a standing order) last ran in, kept so its next turn can continue it (AG-5.13).
    /// </summary>
    public class RunSession
    {
        /// <summary>
        /// What the session belongs to.
        /// </summary>
        public RunSessionOwnerEnum OwnerKind { get; set; } = RunSessionOwnerEnum.Conversation;

        /// <summary>
        /// The conversation or standing order.
        /// </summary>
        public string OwnerId { get; set; } = "";

        /// <summary>
        /// Tenant.
        /// </summary>
        public string TenantId { get; set; } = "";

        /// <summary>
        /// The captain whose harness holds the session.
        /// </summary>
        public string CaptainId { get; set; } = "";

        /// <summary>
        /// The captain's runtime when the session started.
        /// </summary>
        public AgentRuntimeEnum Runtime { get; set; } = AgentRuntimeEnum.ClaudeCode;

        /// <summary>
        /// The session id the harness knows it by.
        /// </summary>
        public string SessionId { get; set; } = "";

        /// <summary>
        /// Turns run in it.
        /// </summary>
        public int Turns { get; set; } = 0;

        /// <summary>
        /// The sequence of the last conversation message the session has seen, or null.
        /// </summary>
        public long? LastSequence { get; set; } = null;

        /// <summary>
        /// What the harness last reported as the cost of the whole session in US dollars, or null when it reported none. The cost
        /// of the next turn is what comes on top.
        /// </summary>
        public double? ReportedCostUsd { get; set; } = null;

        /// <summary>
        /// When it started.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When a turn last ran in it.
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;
    }
}
