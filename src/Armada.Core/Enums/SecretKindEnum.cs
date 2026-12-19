namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What a secret in the vault is (AG-4.1). The kind says how the Admiral uses the value. It never changes how the value is
    /// stored.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum SecretKindEnum
    {
        /// <summary>
        /// A bearer token or API key the Admiral sends to another service.
        /// </summary>
        Token,

        /// <summary>
        /// A password.
        /// </summary>
        Password,

        /// <summary>
        /// A private key the Admiral signs with, for example an Agent Card signing key.
        /// </summary>
        SigningKey,

        /// <summary>
        /// The shared secret that signs webhook requests.
        /// </summary>
        WebhookSecret,

        /// <summary>
        /// The credential a peer presents to this Admiral. It is also stored as a hash, so that it is found by its value.
        /// </summary>
        PeerCredential,

        /// <summary>
        /// A key that publishes to a package registry.
        /// </summary>
        RegistryKey,

        /// <summary>
        /// The text of a file, for example a configuration file that holds credentials.
        /// </summary>
        File,

        /// <summary>
        /// A private key together with its public key, for example an SSH key.
        /// </summary>
        KeyPair,

        /// <summary>
        /// Anything else.
        /// </summary>
        Other
    }
}
