namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// What a Needs You item looks like in a channel (AG-16.10). A decision is made with one of its buttons, by a linked person who
    /// may make it, or in Armada.
    /// </summary>
    public class ChatCard
    {
        /// <summary>
        /// The item.
        /// </summary>
        public string ItemId { get; set; } = String.Empty;

        /// <summary>
        /// Its kind.
        /// </summary>
        public string Kind { get; set; } = String.Empty;

        /// <summary>
        /// What is to be decided.
        /// </summary>
        public string Title { get; set; } = String.Empty;

        /// <summary>
        /// More about it, or null when the channel shows summaries.
        /// </summary>
        public string? Detail { get; set; } = null;

        /// <summary>
        /// Who asks and what waits, one fact a line.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<string> Facts { get; set; } = new List<string>();

        /// <summary>
        /// The answers that can be given with a button.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<ChatCardOption> Options { get; set; } = new List<ChatCardOption>();

        /// <summary>
        /// Address of the item in Armada, or null when this Admiral knows no public address.
        /// </summary>
        public string? Url { get; set; } = null;

        /// <summary>
        /// What became of it, once nothing is left to answer.
        /// </summary>
        public string? Outcome { get; set; } = null;

        /// <summary>
        /// WaitingSinceUtc of the item that the card shows, so that an answer to an older question counts for nothing.
        /// </summary>
        public DateTime? SeenUtc { get; set; } = null;

        /// <summary>
        /// When somebody's answer began to be carried out (UTC), or null.
        /// </summary>
        public DateTime? AnsweringUtc { get; set; } = null;

        /// <summary>
        /// The person whose Needs You the card shows.
        /// </summary>
        public string? ViewerUserId { get; set; } = null;

        /// <summary>
        /// A short hash of what the item asks for that the card does not show, such as the arguments of a proposal, or null.
        /// A click on a card whose item changed only there is refused like any other change.
        /// </summary>
        public string? Basis { get; set; } = null;
    }
}
