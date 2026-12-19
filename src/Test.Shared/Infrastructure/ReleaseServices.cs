namespace Test.Shared.Infrastructure
{
    using Armada.Core.Database;
    using Armada.Core.Services;
    using Armada.Core.Services.Authority;
    using Armada.Core.Services.Releases;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// The publishing services over one database. Building them again is what a restart of the Admiral does.
    /// </summary>
    public sealed class ReleaseServices
    {
        /// <summary>
        /// The registries.
        /// </summary>
        public RegistryService Registries { get; }

        /// <summary>
        /// The publish intents.
        /// </summary>
        public PublishIntentService Intents { get; }

        /// <summary>
        /// The conditions before a push.
        /// </summary>
        public ReleasePreconditions Preconditions { get; }

        /// <summary>
        /// The pushes.
        /// </summary>
        public PackagePublisher Publisher { get; }

        /// <summary>
        /// The stored files.
        /// </summary>
        public ArtifactService Artifacts { get; }

        /// <summary>
        /// Build them.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="settings">Settings.</param>
        /// <param name="logging">Logging.</param>
        /// <param name="authority">Authority.</param>
        /// <param name="keys">Keys.</param>
        /// <param name="time">Clock.</param>
        public ReleaseServices(DatabaseDriver database, ArmadaSettings settings, LoggingModule logging, AuthorityService authority, IReleaseKeys keys, System.TimeProvider time)
        {
            LocalHostCommandExecutor commands = new LocalHostCommandExecutor();
            RegistryHttp http = new RegistryHttp(settings);
            WorkflowProfileService profiles = new WorkflowProfileService(database, logging);
            ReleaseCommands runner = new ReleaseCommands(settings, commands, new CheckRunService(database, profiles, new VesselReadinessService(database, profiles, logging), logging));
            Artifacts = new ArtifactService(database, settings, logging);
            Registries = new RegistryService(database, settings, new RegistryProbe(settings, http), logging, time) { Keys = keys };
            Preconditions = new ReleasePreconditions(database, settings, authority, Registries) { Keys = keys };
            Intents = new PublishIntentService(database, settings, new ReleaseEvents(database, logging), time);
            ReleaseBuilder builder = new ReleaseBuilder(settings, new ReleaseGit(database, settings, new GitService(logging), commands), runner, profiles, Artifacts);
            Publisher = new PackagePublisher(database, Preconditions, Intents, Registries, http, Artifacts, builder, runner, keys);
        }
    }
}
