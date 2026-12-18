namespace Armada.Client.Socket
{
    using System;

    /// <summary>
    /// Payload of conversation.work: tracked work changed.
    /// </summary>
    public class TrackedWorkEvent
    {
        #region Public-Members

        /// <summary>
        /// Conversation id.
        /// </summary>
        public string? ConversationId { get; set; } = null;

        /// <summary>
        /// Tracked work id.
        /// </summary>
        public string? TrackedWorkId { get; set; } = null;

        /// <summary>
        /// Live snapshot.
        /// </summary>
        public Armada.Core.Models.TrackedWorkSnapshot? Snapshot { get; set; } = null;

        /// <summary>
        /// Tracked work record.
        /// </summary>
        public Armada.Core.Models.TrackedWork? TrackedWork { get; set; } = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public TrackedWorkEvent()
        {
        }

        #endregion
    }
}
