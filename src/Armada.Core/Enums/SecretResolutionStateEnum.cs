namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What came of asking a provider for a secret (AG-8.2).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum SecretResolutionStateEnum
    {
        /// <summary>
        /// The value is there.
        /// </summary>
        Available,

        /// <summary>
        /// The provider answered and has no such value.
        /// </summary>
        NotFound,

        /// <summary>
        /// The value lives on another host, or the reference may not be resolved on this one.
        /// </summary>
        WrongHost,

        /// <summary>
        /// The host is not signed in to the provider, or its account may not read the value.
        /// </summary>
        AccessDenied,

        /// <summary>
        /// The provider's command line tool is not installed on the host.
        /// </summary>
        ToolMissing,

        /// <summary>
        /// The reference itself is not usable, for example it names no key.
        /// </summary>
        Invalid,

        /// <summary>
        /// The provider failed or did not answer in time. Trying again may work.
        /// </summary>
        Failed
    }
}
