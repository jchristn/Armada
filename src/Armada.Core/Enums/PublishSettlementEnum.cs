namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What the probe says about a publish intent (AG-8.13).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum PublishSettlementEnum
    {
        /// <summary>
        /// The registry does not hold the version and nothing was pushed: the push may run.
        /// </summary>
        Publish,

        /// <summary>
        /// The registry holds the version with the digest that was built: go on to Confirm.
        /// </summary>
        AlreadyPublished,

        /// <summary>
        /// The registry holds the version with another digest: a person decides.
        /// </summary>
        WrongDigest,

        /// <summary>
        /// A push may have happened and the registry does not list the version yet: wait and ask it again, never push again.
        /// </summary>
        WaitForRegistry,

        /// <summary>
        /// The version can never be published at this registry.
        /// </summary>
        Burned,

        /// <summary>
        /// The registry gave no answer: ask it again.
        /// </summary>
        Unanswered
    }
}
