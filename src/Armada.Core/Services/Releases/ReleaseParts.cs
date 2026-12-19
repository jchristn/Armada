namespace Armada.Core.Services.Releases
{
    using Armada.Core.Database;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// The services one Admiral releases with. <see cref="ReleasePipelineService"/> builds them.
    /// </summary>
    public sealed class ReleaseParts
    {
        /// <summary>
        /// Database.
        /// </summary>
        public required DatabaseDriver Database { get; init; }

        /// <summary>
        /// Settings.
        /// </summary>
        public required ArmadaSettings Settings { get; init; }

        /// <summary>
        /// Logging.
        /// </summary>
        public required LoggingModule Logging { get; init; }

        /// <summary>
        /// Git.
        /// </summary>
        public required ReleaseGit Git { get; init; }

        /// <summary>
        /// The Admiral's own connections to registries.
        /// </summary>
        public RegistryHttp? Http { get; init; } = null;

        /// <summary>
        /// The computers releases run on.
        /// </summary>
        public required ReleaseHosts Hosts { get; init; }

        /// <summary>
        /// Proposals.
        /// </summary>
        public required ReleaseProposer Proposer { get; init; }

        /// <summary>
        /// Builds and packs.
        /// </summary>
        public required ReleaseBuilder Builder { get; init; }

        /// <summary>
        /// Missions.
        /// </summary>
        public required ReleaseMissions Missions { get; init; }

        /// <summary>
        /// Cards for a person.
        /// </summary>
        public required ReleaseApprovalService Approvals { get; init; }

        /// <summary>
        /// Registries.
        /// </summary>
        public required RegistryService Registries { get; init; }

        /// <summary>
        /// Publish intents.
        /// </summary>
        public required PublishIntentService Intents { get; init; }

        /// <summary>
        /// What must hold before a push.
        /// </summary>
        public required ReleasePreconditions Preconditions { get; init; }

        /// <summary>
        /// Acts at registries.
        /// </summary>
        public required PackagePublisher Publisher { get; init; }

        /// <summary>
        /// Gate of Publish stages.
        /// </summary>
        public required PublishStageGate Gate { get; init; }

        /// <summary>
        /// Events.
        /// </summary>
        public required ReleaseEvents Events { get; init; }

        /// <summary>
        /// Keys of registries.
        /// </summary>
        public required IReleaseKeys Keys { get; init; }
    }
}
