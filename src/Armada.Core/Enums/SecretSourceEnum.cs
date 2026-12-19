namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// The four ways a secret's value is found (AG-8.2).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum SecretSourceEnum
    {
        /// <summary>
        /// Read from Armada's own encrypted store.
        /// </summary>
        Stored,

        /// <summary>
        /// An environment variable or a file that already exists on the host.
        /// </summary>
        Host,

        /// <summary>
        /// An outside secret manager, asked with the host's own sign-in.
        /// </summary>
        External,

        /// <summary>
        /// A credential minted for one run, valid for at most an hour.
        /// </summary>
        Leased
    }
}
