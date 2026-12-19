namespace Armada.Core.Services.Releases
{
    /// <summary>
    /// One command of a Publish stage (AG-8.12): the script that runs it, what the script says and the file it pushes.
    /// </summary>
    public sealed class PublishStep
    {
        /// <summary>
        /// Name of the script in the workspace.
        /// </summary>
        public string Script { get; init; } = "";

        /// <summary>
        /// Text of the script. It names the key's variable and never its value.
        /// </summary>
        public string Content { get; init; } = "";

        /// <summary>
        /// The command it runs.
        /// </summary>
        public string Command { get; init; } = "";

        /// <summary>
        /// The file it pushes.
        /// </summary>
        public string FileName { get; init; } = "";

        /// <summary>
        /// SHA-256 that was verified.
        /// </summary>
        public string Sha256 { get; init; } = "";

        /// <summary>
        /// The package.
        /// </summary>
        public string Package { get; init; } = "";
    }
}
