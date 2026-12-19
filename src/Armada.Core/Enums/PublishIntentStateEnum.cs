namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Where one publish of one version of one package to one registry stands (AG-8.13).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum PublishIntentStateEnum
    {
        /// <summary>
        /// Claimed. Nothing is known to have been pushed.
        /// </summary>
        Intent,

        /// <summary>
        /// The version was pushed, or may have been, and the registry has not confirmed it.
        /// </summary>
        Pushed,

        /// <summary>
        /// The registry holds the version with the digest that was built.
        /// </summary>
        Confirmed,

        /// <summary>
        /// It pushed nothing and was given up, which frees the version.
        /// </summary>
        Abandoned,

        /// <summary>
        /// The version was deleted at a registry that never lets it be published again.
        /// </summary>
        Burned,

        /// <summary>
        /// A publish of several parts pushed some of them.
        /// </summary>
        Partial
    }
}
