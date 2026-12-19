namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// A permission that the app of a chat connection was not given, and what does not work without it.
    /// </summary>
    public class ChatMissingPermission
    {
        /// <summary>
        /// The permission by the service's name, for example channels:read.
        /// </summary>
        public string Permission { get; set; } = String.Empty;

        /// <summary>
        /// What does not work without it.
        /// </summary>
        public string Effect { get; set; } = String.Empty;
    }
}
