namespace Armada.Server
{
    using Armada.Core.Models;
    using Armada.Runtimes.Interfaces;

    /// <summary>
    /// The launch a plan is made for: who runs what, where, and the files the Admiral keeps for it.
    /// </summary>
    internal sealed class AgentLaunchContext
    {
        /// <summary>Runtime chosen by placement. It decides which host the plan is for.</summary>
        public required IAgentRuntime Runtime { get; init; }

        /// <summary>Captain being launched.</summary>
        public required Captain Captain { get; init; }

        /// <summary>Mission it runs.</summary>
        public required Mission Mission { get; init; }

        /// <summary>Dock it runs in.</summary>
        public required Dock Dock { get; init; }

        /// <summary>The mission's vessel, or null.</summary>
        public required Vessel? Vessel { get; init; }

        /// <summary>The prompt, from <see cref="AgentLaunchPlanner.BuildInstructionsAsync"/>.</summary>
        public required string Instructions { get; init; }

        /// <summary>Mission log.</summary>
        public required string LogFilePath { get; init; }

        /// <summary>Where the captain's final message is written.</summary>
        public required string FinalMessageFilePath { get; init; }

        /// <summary>
        /// The granted secrets of the run, or null.
        /// </summary>
        public MissionSecretLaunch? Secrets { get; init; } = null;

        /// <summary>
        /// Whether this is the Publish stage of a release, which runs its release commands and nothing else (AG-8.12).
        /// </summary>
        public bool Publish { get; init; } = false;
    }
}
