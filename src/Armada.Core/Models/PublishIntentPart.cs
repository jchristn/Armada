namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// One part of a publish that has several (AG-8.13), such as one platform of a container image.
    /// </summary>
    public class PublishIntentPart
    {
        /// <summary>
        /// The intent.
        /// </summary>
        public string IntentId { get; set; } = "";

        /// <summary>
        /// Push order, from 0.
        /// </summary>
        public int Ordinal { get; set; } = 0;

        /// <summary>
        /// The part, for example a platform.
        /// </summary>
        public string Name { get; set; } = "";

        /// <summary>
        /// Where it stands.
        /// </summary>
        public PublishIntentPartStateEnum State { get; set; } = PublishIntentPartStateEnum.Waiting;

        /// <summary>
        /// Digest of the part.
        /// </summary>
        public string? Digest { get; set; } = null;

        /// <summary>
        /// When the registry held it.
        /// </summary>
        public DateTime? PushedUtc { get; set; } = null;
    }
}
