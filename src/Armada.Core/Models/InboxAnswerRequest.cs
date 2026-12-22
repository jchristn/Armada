namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// A person's answer to an inbox item.
    /// </summary>
    public sealed class InboxAnswerRequest
    {
        /// <summary>
        /// One of the options of the item's kind.
        /// </summary>
        public string Option { get; set; } = "";

        /// <summary>
        /// Why, for the one who asked to read, or null.
        /// </summary>
        public string? Reason { get; set; } = null;

        /// <summary>
        /// What to do when the option leaves a choice, for example which suggested action of a model alert to apply.
        /// </summary>
        public string? Choice { get; set; } = null;

        /// <summary>
        /// The WaitingSinceUtc of the item that was read, or null. When a review was asked anew since, the answer is refused
        /// with the code Stale and nothing is applied. Other kinds check what they were based on themselves.
        /// </summary>
        public DateTime? SeenUtc { get; set; } = null;

        /// <summary>
        /// For a proposal: its ArgumentsBasis as the person read it, or null. When the proposal asks for something else by now,
        /// the approval is refused with the code ProposalChanged and nothing runs. Every Armada client sends it.
        /// </summary>
        public string? ArgumentsBasis { get; set; } = null;

        /// <summary>
        /// True when the person read what approve_and_allow creates and wants it.
        /// </summary>
        public bool Confirm { get; set; } = false;

        /// <summary>
        /// When the authority of approve_and_allow ends, or null for no end.
        /// </summary>
        public DateTime? ExpiresUtc { get; set; } = null;
    }
}
