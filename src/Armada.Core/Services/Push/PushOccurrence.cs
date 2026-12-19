namespace Armada.Core.Services.Push
{
    using System;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Localization;

    /// <summary>
    /// Something that may need a user, turned into pushes by <see cref="PushNotificationService"/>: its category and
    /// kind, the entity, the tenant and owner used to pick recipients, and the already-sanitized title, body, and deep
    /// link.
    /// </summary>
    public class PushOccurrence
    {
        #region Public-Members

        /// <summary>
        /// Category.
        /// </summary>
        public PushCategoryEnum Category { get; set; } = PushCategoryEnum.MissionFailed;

        /// <summary>
        /// Kind (see <see cref="PushNotificationKinds"/>).
        /// </summary>
        public string Kind { get; set; } = String.Empty;

        /// <summary>
        /// Entity identifier.
        /// </summary>
        public string EntityId { get; set; } = String.Empty;

        /// <summary>
        /// Tenant of the entity. Occurrences without a tenant reach nobody.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Owning user of the entity (mission, voyage, captain, deployment, thread, or permission request owner).
        /// </summary>
        public string? OwnerUserId { get; set; } = null;

        /// <summary>
        /// Title, a declared server message.
        /// </summary>
        public ServerMessage? TitleMessage { get; set; } = null;

        /// <summary>
        /// Body, a declared server message.
        /// </summary>
        public ServerMessage? BodyMessage { get; set; } = null;

        /// <summary>
        /// English title.
        /// </summary>
        public string Title => TitleMessage?.Text ?? String.Empty;

        /// <summary>
        /// English body.
        /// </summary>
        public string Body => BodyMessage?.Text ?? String.Empty;

        /// <summary>
        /// Deep link for the owner (dashboard-style path).
        /// </summary>
        public string Url { get; set; } = "/";

        /// <summary>
        /// Deep link for recipients other than the owner, or null to use <see cref="Url"/> (for example a thread CLI
        /// permission request opens the conversation for its owner and the CLI permissions page for admins).
        /// </summary>
        public string? ApproverUrl { get; set; } = null;

        /// <summary>
        /// Conversation, for Ask proposals and thread CLI permission requests.
        /// </summary>
        public string? ConversationId { get; set; } = null;

        /// <summary>
        /// The permission request, for CLI permission occurrences (who may decide is computed per recipient).
        /// </summary>
        public CliPermissionRequest? CliPermission { get; set; } = null;

        /// <summary>
        /// The lineage it belongs to, or null. Its people are told.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// The executive it belongs to, or null. The approvers of its office are told.
        /// </summary>
        public string? ExecutiveId { get; set; } = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public PushOccurrence()
        {
        }

        #endregion
    }
}
