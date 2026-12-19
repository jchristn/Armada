namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Body of POST /api/v1/chat/connections and PUT /api/v1/chat/connections/{id}. On a change, a field left out (null) is
    /// kept. Only a signed-in admin of the tenant adds or changes a connection.
    /// </summary>
    public class ChatConnectionRequest
    {
        /// <summary>
        /// Name, required on create, unique in the tenant, at most 128 characters.
        /// </summary>
        public string? Name { get; set; } = null;

        /// <summary>
        /// Slack or Teams; required on create and never changed.
        /// </summary>
        public ChatProviderEnum? Provider { get; set; } = null;

        /// <summary>
        /// Socket or Https. Slack takes only Socket. Teams takes Https, the default, or Socket, which Microsoft offers as a preview.
        /// </summary>
        public ChatDeliveryEnum? Delivery { get; set; } = null;

        /// <summary>
        /// False turns it off.
        /// </summary>
        public bool? Enabled { get; set; } = null;

        /// <summary>
        /// Teams: the Microsoft Entra tenant id of the app.
        /// </summary>
        public string? WorkspaceId { get; set; } = null;

        /// <summary>
        /// Teams: the application (client) id of the bot.
        /// </summary>
        public string? AppId { get; set; } = null;

        /// <summary>
        /// Slack: the bot token (xoxb-). Stored in the vault and never returned.
        /// </summary>
        public string? BotToken { get; set; } = null;

        /// <summary>
        /// Slack: the app-level token (xapp-) with connections:write. Stored in the vault and never returned.
        /// </summary>
        public string? AppToken { get; set; } = null;

        /// <summary>
        /// Teams: the client secret of the app registration. Stored in the vault and never returned.
        /// </summary>
        public string? ClientSecret { get; set; } = null;

        /// <summary>
        /// Teams: the day the client secret runs out, as Microsoft Entra shows it. Armada then warns before that day. A new
        /// ClientSecret without it clears the date.
        /// </summary>
        public DateTime? SecretExpiresUtc { get; set; } = null;
    }
}
