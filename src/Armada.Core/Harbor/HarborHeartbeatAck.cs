namespace Armada.Core.Harbor
{
    using System.Collections.Generic;

    /// <summary>
    /// Server-to-Harbor reply to a heartbeat that carries a <see cref="HarborHeartbeat.Sequence"/>. The Admiral sends it
    /// as soon as it reads the heartbeat, before any other work, so the Harbor can time the link's round trip. Added to
    /// protocol 1.0 additively: the Admiral sends it only to a Harbor whose heartbeats carry a sequence.
    /// </summary>
    public class HarborHeartbeatAck : HarborMessage
    {
        #region Public-Members

        /// <summary>
        /// The <see cref="HarborHeartbeat.Sequence"/> of the heartbeat being acknowledged.
        /// </summary>
        public long Sequence { get; set; } = 0;

        /// <summary>
        /// The highest <see cref="HarborMessage.OutboxSequence"/> the Admiral has received from this Harbor's job outbox,
        /// or null from an Admiral that does not acknowledge job messages. The Harbor stops keeping job messages up to it
        /// for replay.
        /// </summary>
        public long? LastJobSequence { get; set; } = null;

        /// <summary>
        /// The jobs on this Harbor whose work a freeze holds: they finish, and nothing follows until a person releases the
        /// freeze. The state of the heartbeat before this one, so looking it up does not delay the acknowledgement. Null
        /// from an Admiral that does not say.
        /// </summary>
        public List<string>? HeldJobIds { get; set; } = null;

        /// <summary>
        /// Whether a freeze holds all work of the Harbor's tenant, so nothing new starts on it. As of the heartbeat before this
        /// one, like <see cref="HeldJobIds"/>. Null from an Admiral that does not say.
        /// </summary>
        public bool? AllWorkHeld { get; set; } = null;

        #endregion
    }
}
