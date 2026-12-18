namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// The client that opened a session, as it named itself when its person signed in.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum CredentialClientEnum
    {
        /// <summary>
        /// The client did not say. Treated like a client that keeps its session on disk.
        /// </summary>
        Unknown,

        /// <summary>
        /// The web dashboard.
        /// </summary>
        Dashboard,

        /// <summary>
        /// The armada command line, which keeps its session on disk.
        /// </summary>
        Cli,

        /// <summary>
        /// The terminal UI, which keeps its session on disk.
        /// </summary>
        Tui,

        /// <summary>
        /// The Harbor desktop app.
        /// </summary>
        Harbor,

        /// <summary>
        /// The mobile app.
        /// </summary>
        Mobile,

        /// <summary>
        /// The VS Code extension.
        /// </summary>
        VSCode
    }
}
