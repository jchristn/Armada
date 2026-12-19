namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// One workspace of Slack, or one Teams app of a tenant, that Armada reads and posts in (AG-16.2). Its credentials are
    /// secrets of the vault and are never returned.
    /// </summary>
    public class ChatConnection
    {
        /// <summary>
        /// ID (chc_ prefix).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.ChatConnectionIdPrefix, 24);

        /// <summary>
        /// Tenant.
        /// </summary>
        public string TenantId { get; set; } = String.Empty;

        /// <summary>
        /// Name, unique in the tenant.
        /// </summary>
        public string Name { get; set; } = String.Empty;

        /// <summary>
        /// The chat service. It never changes.
        /// </summary>
        public ChatProviderEnum Provider { get; set; } = ChatProviderEnum.Slack;

        /// <summary>
        /// How messages reach the Admiral.
        /// </summary>
        public ChatDeliveryEnum Delivery { get; set; } = ChatDeliveryEnum.Socket;

        /// <summary>
        /// False turns it off: nothing is read and nothing is posted.
        /// </summary>
        public bool Enabled { get; set; } = true;

        /// <summary>
        /// Where it is.
        /// </summary>
        public ChatConnectionStateEnum State { get; set; } = ChatConnectionStateEnum.Connecting;

        /// <summary>
        /// Why it does not work, in words for a person, or null.
        /// </summary>
        public string? LastError { get; set; } = null;

        /// <summary>
        /// The code of that error, or null.
        /// </summary>
        public string? LastErrorCode { get; set; } = null;

        /// <summary>
        /// Slack: the workspace, learned on connecting. Teams: the Microsoft Entra tenant of the app, required.
        /// </summary>
        public string? WorkspaceId { get; set; } = null;

        /// <summary>
        /// The name of the workspace, when the provider tells it.
        /// </summary>
        public string? WorkspaceName { get; set; } = null;

        /// <summary>
        /// Slack: the app, learned on connecting. Teams: the application (client) id of the bot, required.
        /// </summary>
        public string? AppId { get; set; } = null;

        /// <summary>
        /// The account Armada posts as, learned on connecting.
        /// </summary>
        public string? BotUserId { get; set; } = null;

        /// <summary>
        /// Whether the vault holds its credentials.
        /// </summary>
        public bool HasCredentials { get; set; } = false;

        /// <summary>
        /// Teams: when the client secret runs out, as a person entered it. Microsoft does not tell Armada.
        /// </summary>
        public DateTime? SecretExpiresUtc { get; set; } = null;

        /// <summary>
        /// The permissions that the app was not given, with what does not work without each. Empty when it has all of them or
        /// the service does not say.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxRequestItems)]
        public List<ChatMissingPermission> MissingPermissions { get; set; } = new List<ChatMissingPermission>();

        /// <summary>
        /// The vault secret of the bot token (Slack) or the client secret (Teams).
        /// </summary>
        [JsonIgnore]
        public string? SecretId { get; set; } = null;

        /// <summary>
        /// The vault secret of the app-level token (Slack), or null.
        /// </summary>
        [JsonIgnore]
        public string? AppSecretId { get; set; } = null;

        /// <summary>
        /// Teams: where its messages are sent, as the last checked activity said.
        /// </summary>
        [JsonIgnore]
        public string? ServiceUrl { get; set; } = null;

        /// <summary>
        /// Teams over HTTPS: the path of this Admiral that Microsoft calls. Null for a socket.
        /// </summary>
        public string? InboundPath { get; set; } = null;

        /// <summary>
        /// The Admiral process that holds it, or null.
        /// </summary>
        [JsonIgnore]
        public string? LeaseOwner { get; set; } = null;

        /// <summary>
        /// Until when it is held (UTC).
        /// </summary>
        [JsonIgnore]
        public DateTime? LeaseUntilUtc { get; set; } = null;

        /// <summary>
        /// When it was last connected (UTC).
        /// </summary>
        public DateTime? ConnectedUtc { get; set; } = null;

        /// <summary>
        /// When something last arrived (UTC).
        /// </summary>
        public DateTime? LastEventUtc { get; set; } = null;

        /// <summary>
        /// Who added it.
        /// </summary>
        public string? CreatedByUserId { get; set; } = null;

        /// <summary>
        /// When it was created (UTC).
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When it last changed (UTC).
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;
    }
}
