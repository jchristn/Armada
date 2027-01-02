namespace Armada.Core.Harbor
{
    /// <summary>
    /// Server-to-Harbor confirmation of job messages on a link without heartbeats: the Admiral has handled every job message
    /// up to <see cref="LastJobSequence"/>, and the end of a job among them is stored. Without it such a Harbor would have to
    /// take a message that was written to the link as received. It is sent only to a Harbor that advertised
    /// <see cref="HarborCapabilityFlags.JobAck"/>, because an older one does not know the message type.
    /// </summary>
    public class HarborJobAck : HarborMessage
    {
        #region Public-Members

        /// <summary>
        /// The highest <see cref="HarborMessage.OutboxSequence"/> the Admiral has handled, in the outbox the Harbor named in its
        /// handshake. The Harbor stops keeping job messages up to it for replay.
        /// </summary>
        public long LastJobSequence { get; set; } = 0;

        #endregion
    }
}
