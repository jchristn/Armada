namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Releases;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// A vessel whose verified release stands before its push, with an employee that publishes, one that verified, and
    /// registries on this computer only.
    /// </summary>
    public sealed class ReleaseWorld : IDisposable
    {
        #region Public-Members

        /// <summary>
        /// The approved version of every release here.
        /// </summary>
        public const string Version = "1.2.0";

        /// <summary>
        /// The people and employees.
        /// </summary>
        public AuthorityFixture Org { get; private set; } = null!;

        /// <summary>
        /// The registries.
        /// </summary>
        public LocalRegistryHost Host { get; } = new LocalRegistryHost();

        /// <summary>
        /// Settings. Registries off this computer are refused.
        /// </summary>
        public ArmadaSettings Settings { get; } = new ArmadaSettings();

        /// <summary>
        /// Clock of the services.
        /// </summary>
        public SettableTimeProvider Clock { get; } = new SettableTimeProvider();

        /// <summary>
        /// The keys.
        /// </summary>
        public StandingReleaseKeys Keys { get; } = new StandingReleaseKeys();

        /// <summary>
        /// The services.
        /// </summary>
        public ReleaseServices Now { get; private set; } = null!;

        /// <summary>
        /// The database.
        /// </summary>
        public DatabaseDriver Db => Org.Db;

        #endregion

        #region Private-Members

        private readonly LoggingModule _Logging = LocalLogging.Create(true);

        #endregion

        #region Constructors-and-Factories

        private ReleaseWorld()
        {
        }

        /// <summary>
        /// Create it.
        /// </summary>
        /// <returns>The world.</returns>
        public static async Task<ReleaseWorld> CreateAsync()
        {
            ReleaseWorld world = new ReleaseWorld();
            world._Logging.Settings.EnableConsole = false;
            world.Clock.Advance(DateTimeOffset.UtcNow - world.Clock.GetUtcNow());
            world.Settings.DataDirectory = TestTemp.NewDirectory("release-world");
            world.Settings.Publishing.LoopbackOnly = true;
            world.Org = await AuthorityFixture.CreateAsync().ConfigureAwait(false);
            await world.DutyAsync(world.Org.Builder, DutyEnum.Release).ConfigureAwait(false);
            await world.DutyAsync(world.Org.Other, DutyEnum.Judge).ConfigureAwait(false);
            world.Restart();
            return world;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the services again over the same database, as a restart does.
        /// </summary>
        public void Restart()
        {
            Now = new ReleaseServices(Db, Settings, _Logging, Org.Authority, Keys, Clock);
        }

        /// <summary>
        /// Give an employee one duty.
        /// </summary>
        /// <param name="employee">Employee.</param>
        /// <param name="duty">Duty.</param>
        /// <returns>A task.</returns>
        public async Task DutyAsync(Employee employee, DutyEnum duty)
        {
            employee.Duties = new List<DutyEnum> { duty };
            await Db.Employees.UpdateAsync(employee).ConfigureAwait(false);
        }

        /// <summary>
        /// Add a registry that holds one package of the vessel, and let the publisher publish to it.
        /// </summary>
        /// <param name="kind">Kind.</param>
        /// <param name="package">Package.</param>
        /// <param name="change">Changes it before it is stored.</param>
        /// <param name="authority">Whether the employee gets Publish for it.</param>
        /// <returns>The registry.</returns>
        public async Task<PackageRegistry> RegistryAsync(RegistryKindEnum kind, string package, Action<PackageRegistry>? change = null, bool authority = true)
        {
            string url = kind == RegistryKindEnum.Npm ? Host.NpmUrl : kind == RegistryKindEnum.PyPi ? Host.PythonUrl : kind == RegistryKindEnum.Oci ? Host.ImageUrl : TestTemp.NewDirectory("nuget-feed");
            PackageRegistry registry = new PackageRegistry
            {
                TenantId = EmployeeFixture.TenantA, Name = kind + " " + package, Kind = kind, Url = url, PublishUrl = kind == RegistryKindEnum.PyPi ? Host.PythonUploadUrl : null, Brokered = true,
                Packages = new List<RegistryPackage> { new RegistryPackage { VesselId = Org.Vessel1.Id, TenantId = EmployeeFixture.TenantA, Package = package, PublishCommand = kind == RegistryKindEnum.PyPi ? "curl --silent --fail --upload-file \"{artifact}\" \"{url}/{artifact}\"" : null } }
            };
            change?.Invoke(registry);
            await Db.Registries.CreateAsync(registry).ConfigureAwait(false);
            if (authority)
                await Org.GrantAsync(Org.Builder, AuthorityKindEnum.Publish, null, new AuthorityScope(AuthorityScopeKindEnum.Registry, registry.Id), new AuthorityScope(AuthorityScopeKindEnum.Vessel, Org.Vessel1.Id)).ConfigureAwait(false);
            return registry;
        }

        /// <summary>
        /// A verified release that stands in its Publish stage and holds its intents.
        /// </summary>
        /// <param name="registry">Registry.</param>
        /// <param name="files">File names and content.</param>
        /// <returns>The release.</returns>
        public async Task<ReleaseRun> ReleaseAsync(PackageRegistry registry, Dictionary<string, byte[]> files)
        {
            Release release = await Db.Releases.CreateAsync(new Release { TenantId = EmployeeFixture.TenantA, UserId = Org.Admin.UserId, VesselId = Org.Vessel1.Id, Title = "Release", Version = Version, TagName = "v" + Version }).ConfigureAwait(false);
            ReleaseRun run = new ReleaseRun
            {
                ReleaseId = release.Id, TenantId = EmployeeFixture.TenantA, UserId = Org.Admin.UserId, VesselId = Org.Vessel1.Id, EmployeeId = Org.Builder.Id, VerifierEmployeeId = Org.Other.Id, Stage = ReleaseStageEnum.Publish,
                ApprovedVersion = Version, ApprovedByUserId = Org.Admin.UserId, ReleaseCommit = new string('a', 40), VerifiedCommit = new string('a', 40)
            };
            foreach (KeyValuePair<string, byte[]> file in files)
            {
                Artifact artifact = await Now.Artifacts.PutAsync(Org.Admin, new ArtifactPutRequest { Name = file.Key, ContentBase64 = Convert.ToBase64String(file.Value) }).ConfigureAwait(false);
                run.Packages.Add(new ReleasePackage
                {
                    ReleaseId = release.Id, Ordinal = run.Packages.Count, RegistryId = registry.Id, Package = registry.Packages[0].Package, FileName = file.Key, ArtifactId = artifact.Id, Sha256 = artifact.Sha256,
                    Digest = ReleaseArtifactDigests.Of(registry.Kind, file.Value), SizeBytes = file.Value.Length, Verified = true
                });
            }

            await Db.ReleaseRuns.CreateAsync(run).ConfigureAwait(false);
            return run;
        }

        /// <summary>
        /// Claim the package of a release.
        /// </summary>
        /// <param name="run">Release.</param>
        /// <param name="registry">Registry.</param>
        /// <returns>The claim.</returns>
        public async Task<PublishClaim> ClaimAsync(ReleaseRun run, PackageRegistry registry)
        {
            RegistryKindRule rule = RegistryKindRules.For(registry.Kind);
            List<PublishIntentPart> parts = new List<PublishIntentPart>();
            if (rule.ManyFiles) parts = run.Packages.Select((p, i) => new PublishIntentPart { Ordinal = i, Name = p.FileName, Digest = p.Digest }).ToList();
            else if (rule.IndexLast) parts = await Now.Publisher.PlatformsAsync(run, run.Packages[0]).ConfigureAwait(false);
            PublishClaim claim = await Now.Intents.ClaimAsync(run, registry, run.Packages[0].Package, rule.ManyFiles ? null : run.Packages[0].Digest, parts, run.EmployeeId).ConfigureAwait(false);
            if (!claim.Held) return claim;
            foreach (ReleasePackage package in run.Packages) package.PublishIntentId = claim.Intent.Id;
            await Db.ReleaseRuns.UpdateAsync(run).ConfigureAwait(false);
            return claim;
        }

        /// <summary>
        /// Ask the registry and act on the answer, as the Publish stage does before every push.
        /// </summary>
        /// <param name="intentId">Intent.</param>
        /// <param name="registry">Registry.</param>
        /// <param name="consent">Whether a person said to go on.</param>
        /// <returns>The decision.</returns>
        public async Task<PublishDecision> SettleAsync(string intentId, PackageRegistry registry, bool consent = false)
        {
            PublishIntent intent = (await Db.PublishIntents.ReadAsync(intentId).ConfigureAwait(false))!;
            RegistryProbeResult probe = await Now.Registries.ProbeAsync(registry, intent.Package, intent.Version, intent.ReleaseId).ConfigureAwait(false);
            return await Now.Intents.SettleAsync(intent, registry, probe, consent).ConfigureAwait(false);
        }

        /// <summary>
        /// Let Armada push.
        /// </summary>
        /// <param name="releaseId">Release.</param>
        /// <param name="registry">Registry.</param>
        /// <param name="intentId">Intent.</param>
        /// <returns>What it said.</returns>
        public async Task<string> PushAsync(string releaseId, PackageRegistry registry, string intentId)
        {
            ReleaseRun run = (await Db.ReleaseRuns.ReadAsync(releaseId).ConfigureAwait(false))!;
            return await Now.Publisher.PushAsync(run, registry, (await Db.PublishIntents.ReadAsync(intentId).ConfigureAwait(false))!, "msn_publish").ConfigureAwait(false);
        }

        /// <summary>
        /// Let the settle time pass.
        /// </summary>
        public void Later()
        {
            Clock.Advance(TimeSpan.FromMinutes(Settings.Publishing.SettleMinutes + 1));
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            Host.Dispose();
            Org.Dispose();
        }

        #endregion
    }
}
