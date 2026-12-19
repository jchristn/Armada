namespace Armada.Core.Services.Chat.Teams
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// A conversation.
    /// </summary>
    internal sealed class TeamsConversation
    {
        /// <summary>Id.</summary>
        [JsonPropertyName("id")]
        public string? Id { get; set; } = null;

        /// <summary>personal, groupChat or channel.</summary>
        [JsonPropertyName("conversationType")]
        public string? ConversationType { get; set; } = null;

        /// <summary>Tenant.</summary>
        [JsonPropertyName("tenantId")]
        public string? TenantId { get; set; } = null;
    }
}
