namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What came of publishing one package.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum PublishAttemptOutcomeEnum
    {
        /// <summary>
        /// The registry serves the version with the digest that was built.
        /// </summary>
        Published,

        /// <summary>
        /// The registry already held the same content, so nothing was pushed.
        /// </summary>
        AlreadyPublished,

        /// <summary>
        /// The registry holds other content under the version.
        /// </summary>
        VerificationFailed,

        /// <summary>
        /// The push did not finish. The registry is asked what it took.
        /// </summary>
        Failed,

        /// <summary>
        /// The registry's tool tried it without pushing.
        /// </summary>
        DryRun
    }
}
