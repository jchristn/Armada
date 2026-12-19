namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// Body of POST /api/v1/chat/links and PUT /api/v1/chat/links/{id}. On a change, a field left out (null) is kept, and the
    /// connection, the channel and the kind stay. Only a signed-in admin of the tenant links a channel.
    /// </summary>
    public class ChatLinkRequest
    {
        /// <summary>
        /// The connection by id (chc_ prefix) or name; required on create.
        /// </summary>
        public string? ConnectionId { get; set; } = null;

        /// <summary>
        /// The channel by the provider's id, the link that the service copies for it, the #name of a Slack channel, or "direct" for direct messages; required on create. The link stores the id.
        /// </summary>
        public string? ChannelId { get; set; } = null;

        /// <summary>
        /// Office, TeamFeed, Lineage or NeedsYou; required on create.
        /// </summary>
        public ChatLinkKindEnum? Kind { get; set; } = null;

        /// <summary>
        /// The executive (Office) or the manager (TeamFeed), by id (emp_ prefix) or name.
        /// </summary>
        public string? Employee { get; set; } = null;

        /// <summary>
        /// The lineage (lin_ prefix), for Lineage.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// LinkedPeople, the default, or NamedPeople.
        /// </summary>
        public ChatPostersEnum? Posters { get; set; } = null;

        /// <summary>
        /// The people named (usr_ prefix), for NamedPeople.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<string>? UserIds { get; set; } = null;

        /// <summary>
        /// Mentions, the default, or Everything.
        /// </summary>
        public ChatListenEnum? Listen { get; set; } = null;

        /// <summary>
        /// Summaries, the default, or Full.
        /// </summary>
        public ChatShowEnum? Show { get; set; } = null;

        /// <summary>
        /// Whether people from outside the organization read the channel.
        /// </summary>
        public bool? HasOutsidePeople { get; set; } = null;

        /// <summary>
        /// Whether what people who are not linked write wakes the employee, for the channel of an Office. False is the default.
        /// </summary>
        public bool? OutsidersMayWake { get; set; } = null;

        /// <summary>
        /// False turns it off.
        /// </summary>
        public bool? Enabled { get; set; } = null;

        /// <summary>
        /// Needs You link: the kinds of items that linked people may answer with a button, or null to keep them. An empty list lets
        /// nobody answer from chat, which is also the default. What only a signed-in person may decide opens Armada in any case.
        /// </summary>
        [CollectionBound(InboxKindCatalog.MaxKinds, Reason = "There are fewer kinds than that")]
        public List<string>? AnswerKinds { get; set; } = null;
    }
}
