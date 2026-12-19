namespace Armada.Core.Services.Chat
{
    using Armada.Core.Models;
    using System;

    /// <summary>
    /// A person of Armada, found by a chat account they linked.
    /// </summary>
    public sealed class ChatSpeaker
    {
        /// <summary>
        /// The linked account.
        /// </summary>
        public ChatPerson Person { get; set; } = new ChatPerson();

        /// <summary>
        /// What the person may do now. It is no sign-in: no act that is kept for a signed-in person passes with it.
        /// </summary>
        public AuthContext Caller { get; set; } = new AuthContext();

        /// <summary>
        /// Their name in Armada.
        /// </summary>
        public string Name { get; set; } = String.Empty;
    }
}
