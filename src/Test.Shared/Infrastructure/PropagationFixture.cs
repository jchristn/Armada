namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Publishing;

    /// <summary>
    /// Vessels that publish and use packages, with a propagation service over the real fleet action runner and a stub that
    /// stands in for the captains.
    /// </summary>
    public sealed class PropagationFixture : IDisposable
    {
        /// <summary>Fleet action parts.</summary>
        public FleetActionTestHarness Harness { get; private set; } = null!;

        /// <summary>Manifests of the vessels.</summary>
        public StubManifestReader Manifests { get; } = new StubManifestReader();

        /// <summary>Database.</summary>
        public DatabaseDriver Db => Harness.Db.Driver;

        /// <summary>Lineages.</summary>
        public LineageContext Lineages { get; private set; } = null!;

        /// <summary>Dependencies.</summary>
        public FleetDependencyService Dependencies { get; private set; } = null!;

        /// <summary>Propagations.</summary>
        public PropagationService Propagations { get; private set; } = null!;

        /// <summary>Vessels by name.</summary>
        public Dictionary<string, Vessel> Vessels { get; } = new Dictionary<string, Vessel>(StringComparer.Ordinal);

        /// <summary>
        /// Create.
        /// </summary>
        /// <returns>The fixture.</returns>
        public static async Task<PropagationFixture> CreateAsync()
        {
            PropagationFixture fx = new PropagationFixture { Harness = await FleetActionTestHarness.CreateAsync().ConfigureAwait(false) };
            fx.Lineages = new LineageContext(fx.Db, fx.Harness.Settings, fx.Harness.Logging);
            fx.Dependencies = new FleetDependencyService(fx.Db, fx.Manifests, fx.Harness.Logging);
            fx.Propagations = fx.NewService();
            return fx;
        }

        /// <summary>
        /// A second service over the same database, as after a restart.
        /// </summary>
        /// <returns>The service.</returns>
        public PropagationService NewService()
        {
            return new PropagationService(Db, Harness.Settings, Harness.Logging, Lineages, Dependencies, Harness.Service);
        }

        /// <summary>
        /// Add a vessel that publishes a package of its own name and uses the packages of others.
        /// </summary>
        /// <param name="name">Name of the vessel and its package.</param>
        /// <param name="uses">Packages it uses.</param>
        /// <returns>The vessel.</returns>
        public async Task<Vessel> VesselAsync(string name, params string[] uses)
        {
            Vessel vessel = await Db.Vessels.CreateAsync(new Vessel(name, "https://example.invalid/" + name + ".git") { TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId }).ConfigureAwait(false);
            Vessels[name] = vessel;
            Manifests.Project(vessel.Id, name, uses);
            return vessel;
        }

        /// <summary>
        /// Store a shipped release of a vessel.
        /// </summary>
        /// <param name="name">Name of the vessel.</param>
        /// <param name="version">Version.</param>
        /// <param name="status">Status.</param>
        /// <returns>The release.</returns>
        public Task<Release> ReleaseAsync(string name, string version = "2.0.0", ReleaseStatusEnum status = ReleaseStatusEnum.Shipped)
        {
            return Db.Releases.CreateAsync(new Release { TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId, VesselId = Vessels[name].Id, Title = name + " " + version, Version = version, TagName = "v" + version, Status = status });
        }

        /// <summary>
        /// Open a propagation.
        /// </summary>
        /// <param name="release">Release.</param>
        /// <param name="cause">Where the run that released stands, or null.</param>
        /// <returns>The propagation.</returns>
        public Task<Propagation> OpenAsync(Release release, LineagePosition? cause = null)
        {
            return Propagations.OpenAsync(new PropagationOpening { TenantId = Constants.DefaultTenantId, ReleaseId = release.Id, UserId = Constants.DefaultUserId, Cause = cause });
        }

        /// <summary>
        /// Run one health check: follow the fleet action runs, then move the propagations forward.
        /// </summary>
        /// <param name="id">Propagation to read afterwards.</param>
        /// <returns>The propagation.</returns>
        public async Task<Propagation> TickAsync(string id)
        {
            await Harness.Runner.SyncMissionRunsAsync().ConfigureAwait(false);
            await Propagations.AdvanceAsync().ConfigureAwait(false);
            return await ReadAsync(id).ConfigureAwait(false);
        }

        /// <summary>
        /// Let every running update end.
        /// </summary>
        /// <param name="outcome">How it ends.</param>
        public void Finish(FleetActionVoyageOutcomeEnum outcome = FleetActionVoyageOutcomeEnum.Succeeded)
        {
            foreach (string voyage in Harness.Dispatcher.RunningVoyages()) Harness.Dispatcher.SetOutcome(voyage, outcome);
        }

        /// <summary>
        /// Read a propagation.
        /// </summary>
        /// <param name="id">Id.</param>
        /// <returns>The propagation.</returns>
        public async Task<Propagation> ReadAsync(string id)
        {
            return (await Db.Propagations.ReadAsync(Constants.DefaultTenantId, id).ConfigureAwait(false))!;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            Harness.Dispose();
        }
    }
}
