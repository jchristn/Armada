namespace Armada.Server
{
    using Armada.Core.Services.Chat;
    using Armada.Core.Services.Chat.Teams;

    /// <summary>
    /// The chat services of one Admiral.
    /// </summary>
    internal sealed class ChatComponents
    {
        /// <summary>Connections and their credentials.</summary>
        internal ChatConnectionService Connections { get; init; } = null!;

        /// <summary>Links of channels.</summary>
        internal ChatLinkService Links { get; init; } = null!;

        /// <summary>Who a chat account is.</summary>
        internal ChatPeopleService People { get; init; } = null!;

        /// <summary>Posts.</summary>
        internal ChatOutbox Outbox { get; init; } = null!;

        /// <summary>The list of posts, and tests of links.</summary>
        internal ChatPostService Posts { get; init; } = null!;

        /// <summary>Events.</summary>
        internal ChatIntake Intake { get; init; } = null!;

        /// <summary>The connections this Admiral holds open.</summary>
        internal ChatHost Host { get; init; } = null!;

        /// <summary>Takes the calls of Microsoft Teams.</summary>
        internal TeamsInbound Teams { get; init; } = null!;

        /// <summary>What opens a connection to the services.</summary>
        internal ChatConnectorFactory Services { get; init; } = null!;

        /// <summary>
        /// Lets employees write first.
        /// </summary>
        internal ChatVoice Voice { get; set; } = null!;
    }
}
