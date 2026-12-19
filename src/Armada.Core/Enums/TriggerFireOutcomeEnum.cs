namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// How the endpoint or the event watcher received one delivery (AG-5.7). The metric armada.triggers.fires.total carries it.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum TriggerFireOutcomeEnum
    {
        /// <summary>
        /// Accepted: verified, new, inside the limits.
        /// </summary>
        Accepted,

        /// <summary>
        /// Refused: the signature is missing, malformed, out of tolerance or wrong.
        /// </summary>
        BadSignature,

        /// <summary>
        /// Dropped: the same delivery id arrived before.
        /// </summary>
        Replayed,

        /// <summary>
        /// Refused: the body is over 256 KiB.
        /// </summary>
        TooLarge,

        /// <summary>
        /// Refused: the trigger or its tenant is over its rate.
        /// </summary>
        RateLimited,

        /// <summary>
        /// Refused: the trigger is disabled.
        /// </summary>
        Disabled,

        /// <summary>
        /// Received, but nothing in it is for this trigger: an event type, repository or action it does not take.
        /// </summary>
        Ignored
    }
}
