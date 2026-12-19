namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;
    using Armada.Core.Services.Chat.Teams;

    /// <summary>
    /// The Teams bots that an Admiral takes calls for over HTTPS, so that the proxy can check a call before it relays it.
    /// </summary>
    public class RemoteTunnelChatBots
    {
        /// <summary>
        /// Most bots one answer names.
        /// </summary>
        public const int MaxBots = 1000;

        /// <summary>
        /// The bots. No name and no credential is among them.
        /// </summary>
        [CollectionBound(MaxBots, Reason = "Capped by TeamsBotReader")]
        public List<TeamsBot> Bots { get; set; } = new List<TeamsBot>();
    }
}
