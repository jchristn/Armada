namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What a caller that presents an idempotency key should do.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum IdempotencyOutcomeEnum
    {
        /// <summary>The key is new and is now held for this call. Run it, then complete or release the key.</summary>
        Run,

        /// <summary>The same request was done before. Answer with the stored answer.</summary>
        Replay,

        /// <summary>The key was used for a different request.</summary>
        Conflict,

        /// <summary>The first call is still running after the wait.</summary>
        InProgress,

        /// <summary>The Admiral stopped during the first call, so nobody knows whether it took effect.</summary>
        OutcomeUnknown
    }
}
