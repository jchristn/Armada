namespace Armada.Core.Services.Releases
{
    using System.Collections.Generic;
    using Armada.Core.Models;

    /// <summary>
    /// A command line that Armada runs for a release on the release's host.
    /// </summary>
    public sealed class ReleaseHostCommand
    {
        /// <summary>
        /// Command line.
        /// </summary>
        public string Command { get; init; } = "";

        /// <summary>
        /// Directory on that host.
        /// </summary>
        public string Directory { get; init; } = "";

        /// <summary>
        /// Milliseconds it may run. Zero takes the time of the settings.
        /// </summary>
        public int TimeoutMs { get; set; } = 0;

        /// <summary>
        /// Variables, or null. None of them holds a key.
        /// </summary>
        public Dictionary<string, string>? Environment { get; init; } = null;

        /// <summary>
        /// The registry whose tool runs, or null. It gets a home directory of its own.
        /// </summary>
        public PackageRegistry? Registry { get; init; } = null;

        /// <summary>
        /// Whether the home directory is for a push.
        /// </summary>
        public bool ForPush { get; init; } = false;

        /// <summary>
        /// The key of the registry, or null. The command finds it in the variable of the registry's kind.
        /// </summary>
        public ReleaseKey? Key { get; init; } = null;

        /// <summary>
        /// The mission or release that the key is used for.
        /// </summary>
        public string RunId { get; init; } = "";
    }
}
