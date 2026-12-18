namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Where the Admiral keeps its master key, the key that encrypts the copies of stored tokens.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum MasterKeySourceEnum
    {
        /// <summary>
        /// The operating system's credential store (macOS Keychain, Windows Credential Manager, libsecret). Where there is
        /// none, the key goes to the file of <see cref="File"/>.
        /// </summary>
        CredentialStore,

        /// <summary>
        /// A file only the Admiral's account can read.
        /// </summary>
        File
    }
}
