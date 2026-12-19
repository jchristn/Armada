namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// What a person gives a chat service to create Armada's app there.
    /// </summary>
    public class ChatAppManifest
    {
        /// <summary>
        /// Chat service.
        /// </summary>
        public ChatProviderEnum Provider { get; set; } = ChatProviderEnum.Slack;

        /// <summary>
        /// The manifest, as indented JSON to copy.
        /// </summary>
        public string Content { get; set; } = String.Empty;

        /// <summary>
        /// Where the service takes it.
        /// </summary>
        public string CreateUrl { get; set; } = String.Empty;

        /// <summary>
        /// Teams: the address to enter as the bot's messaging endpoint, or null when the connection uses a socket or no public
        /// address is known.
        /// </summary>
        public string? MessagingEndpoint { get; set; } = null;

        /// <summary>
        /// Teams: the app package (a zip with the manifest and two icons), in base64. Slack needs none.
        /// </summary>
        public string? Package { get; set; } = null;

        /// <summary>
        /// Name for the file of the package.
        /// </summary>
        public string? PackageFileName { get; set; } = null;

        /// <summary>
        /// What is missing before the service can reach Armada, or null.
        /// </summary>
        public string? Note { get; set; } = null;
    }
}
