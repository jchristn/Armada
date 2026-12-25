namespace Armada.Server.Mcp
{
    using System;

    /// <summary>
    /// Arguments of the inbox and proposal tools.
    /// </summary>
    public sealed class InboxToolArgs
    {
        /// <summary>
        /// Inbox item.
        /// </summary>
        public string? ItemId { get; set; } = null;

        /// <summary>
        /// Answer.
        /// </summary>
        public string? Option { get; set; } = null;

        /// <summary>
        /// Why.
        /// </summary>
        public string? Reason { get; set; } = null;

        /// <summary>
        /// What to do when the option leaves a choice.
        /// </summary>
        public string? Choice { get; set; } = null;

        /// <summary>
        /// For a proposal: its ArgumentsBasis as it was read, or null.
        /// </summary>
        public string? ArgumentsBasis { get; set; } = null;

        /// <summary>
        /// Minutes to snooze.
        /// </summary>
        public int? Minutes { get; set; } = null;

        /// <summary>
        /// Proposal to explain.
        /// </summary>
        public string? ProposalId { get; set; } = null;

        /// <summary>
        /// Minutes until an offer lapses.
        /// </summary>
        public int? ExpiresInMinutes { get; set; } = null;
    }
}
