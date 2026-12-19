namespace Armada.Core.Services.Chat
{
    using System.Collections.Generic;

    /// <summary>
    /// Who Armada is at a provider.
    /// </summary>
    public sealed class ChatIdentity
    {
        /// <summary>
        /// The workspace or tenant.
        /// </summary>
        public string? WorkspaceId { get; set; } = null;

        /// <summary>
        /// Its name.
        /// </summary>
        public string? WorkspaceName { get; set; } = null;

        /// <summary>
        /// The app.
        /// </summary>
        public string? AppId { get; set; } = null;

        /// <summary>
        /// The account Armada posts as.
        /// </summary>
        public string? BotUserId { get; set; } = null;

        /// <summary>
        /// The permissions that the app was not given, or null when the service did not say.
        /// </summary>
        public List<string>? MissingPermissions { get; set; } = null;
    }
}
