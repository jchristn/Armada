namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json.Serialization;
    using Armada.Core.Services;

    /// <summary>
    /// The data object of a push message: what the app needs to open (and, for actionable kinds, act on) the item.
    /// </summary>
    public class PushMessageData
    {
        #region Public-Members

        /// <summary>
        /// Dashboard-style path the app opens (for example /missions/msn_x or /conversations/ath_x).
        /// </summary>
        [JsonPropertyName("url")]
        public string Url { get; set; } = "/";

        /// <summary>
        /// Kind (see <see cref="PushNotificationKinds"/>; the inbox kinds plus voyage_finished and test).
        /// </summary>
        [JsonPropertyName("kind")]
        public string Kind { get; set; } = String.Empty;

        /// <summary>
        /// Identifier of the entity the push is about (msn_, cpr_, aap_, dpl_, cpt_, vyg_, or pdv_ for a test).
        /// </summary>
        [JsonPropertyName("entityId")]
        public string EntityId { get; set; } = String.Empty;

        /// <summary>
        /// Category name (a PushCategoryEnum value), or "Test".
        /// </summary>
        [JsonPropertyName("category")]
        public string Category { get; set; } = String.Empty;

        /// <summary>
        /// Conversation (ath_ prefix) for Ask proposals and thread CLI permission requests, so the app can call the
        /// conversation-scoped approve and reject routes; null otherwise.
        /// </summary>
        [JsonPropertyName("conversationId")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? ConversationId { get; set; } = null;

        /// <summary>
        /// Identifier (pdv_ prefix) of the registered device the message was built for. An app signed in to more
        /// than one Admiral uses it to tell which server profile a notification belongs to; null when not built for a
        /// registered device.
        /// </summary>
        [JsonPropertyName("deviceId")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? DeviceId { get; set; } = null;

        /// <summary>
        /// Catalog key of the title, so the app can word it in its own language. The message's title and body are the
        /// device's language when the server has the translation, and English otherwise.
        /// </summary>
        [JsonPropertyName("titleKey")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? TitleKey { get; set; } = null;

        /// <summary>
        /// Catalog key of the body.
        /// </summary>
        [JsonPropertyName("messageKey")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? MessageKey { get; set; } = null;

        /// <summary>
        /// Values of the placeholders of the two keys; null when they have none.
        /// </summary>
        [JsonPropertyName("messageParams")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [CollectionBound(CollectionLimits.MaxConfigItems, Reason = "The values of one sentence")]
        public Dictionary<string, string>? MessageParams { get; set; } = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public PushMessageData()
        {
        }

        #endregion
    }
}
