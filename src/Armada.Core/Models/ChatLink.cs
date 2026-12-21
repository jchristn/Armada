namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// Ties a channel, or the direct messages people send the app, to an office, a team, a piece of work or Needs You
    /// (AG-16.3). A channel without a link is never read.
    /// </summary>
    public class ChatLink
    {
        /// <summary>
        /// ID (chl_ prefix).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.ChatLinkIdPrefix, 24);

        /// <summary>
        /// Tenant.
        /// </summary>
        public string TenantId { get; set; } = String.Empty;

        /// <summary>
        /// The connection (chc_ prefix).
        /// </summary>
        public string ConnectionId { get; set; } = String.Empty;

        /// <summary>
        /// The channel, by the provider's id. "direct" for the direct messages people send the app.
        /// </summary>
        public string ChannelId { get; set; } = String.Empty;

        /// <summary>
        /// The channel's name, when the provider tells it.
        /// </summary>
        public string? ChannelName { get; set; } = null;

        /// <summary>
        /// What the channel is tied to.
        /// </summary>
        public ChatLinkKindEnum Kind { get; set; } = ChatLinkKindEnum.Office;

        /// <summary>
        /// The executive of an office, or the manager whose team is shown.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// The lineage, for a piece of work.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// Who may post. Everybody else is text from outside.
        /// </summary>
        public ChatPostersEnum Posters { get; set; } = ChatPostersEnum.LinkedPeople;

        /// <summary>
        /// The people named, for NamedPeople.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<string> UserIds { get; set; } = new List<string>();

        /// <summary>
        /// Which messages count.
        /// </summary>
        public ChatListenEnum Listen { get; set; } = ChatListenEnum.Mentions;

        /// <summary>
        /// How much of a text is shown.
        /// </summary>
        public ChatShowEnum Show { get; set; } = ChatShowEnum.Summaries;

        /// <summary>
        /// Whether people from outside the organization read the channel. An admin says so, or the provider does.
        /// </summary>
        public bool HasOutsidePeople { get; set; } = false;

        /// <summary>
        /// Whether what people who are not linked write wakes the employee of an office. It reads that as information, never as
        /// an order.
        /// </summary>
        public bool OutsidersMayWake { get; set; } = false;

        /// <summary>
        /// False turns it off: the channel is neither read nor posted in.
        /// </summary>
        public bool Enabled { get; set; } = true;

        /// <summary>
        /// Who made it.
        /// </summary>
        public string? CreatedByUserId { get; set; } = null;

        /// <summary>
        /// Needs You link: the kinds of items that a linked person may answer with a button. None unless an admin names some.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems, Reason = "One per kind of answer")]
        public List<string> AnswerKinds { get; set; } = new List<string>();

        /// <summary>
        /// When it was created (UTC).
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When it last changed (UTC).
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// The channel id that stands for the direct messages people send the app.
        /// </summary>
        public const string Direct = "direct";
    }
}
