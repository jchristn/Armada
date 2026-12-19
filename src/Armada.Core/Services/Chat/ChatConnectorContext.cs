namespace Armada.Core.Services.Chat
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// What a connector is made from: the connection and its opened credentials, which are kept in memory only.
    /// </summary>
    public sealed class ChatConnectorContext
    {
        /// <summary>
        /// The connection.
        /// </summary>
        public ChatConnection Connection { get; set; } = new ChatConnection();

        /// <summary>
        /// The bot token (Slack) or the client secret (Teams).
        /// </summary>
        public string Secret { get; set; } = String.Empty;

        /// <summary>
        /// The app-level token (Slack), or empty.
        /// </summary>
        public string AppSecret { get; set; } = String.Empty;

        /// <summary>
        /// Teams: reads where its messages go now, as the last checked activity said, or null.
        /// </summary>
        public Func<CancellationToken, Task<string?>>? ServiceUrl { get; set; } = null;
    }
}
