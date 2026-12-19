namespace Armada.Core.Services.Publishing
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Models;
    using SyslogLogging;

    /// <summary>
    /// Keeps which packages each vessel publishes and uses (AG-8.16), read from its committed manifests. Thread safe.
    /// </summary>
    public class FleetDependencyService
    {
        /// <summary>
        /// Most vessels of a tenant that one scan reads.
        /// </summary>
        public const int MaxVessels = 2000;

        /// <summary>
        /// How old a scan may be when a release opens its updates or is previewed. An older one is read again first.
        /// </summary>
        public static readonly TimeSpan FreshFor = TimeSpan.FromMinutes(10);

        /// <summary>
        /// Names packages the manifests do not say, or null.
        /// </summary>
        public IPublishedPackageSource? PublishedPackages { get; set; } = null;

        private const int _Parallel = 4;
        private readonly string _Header = "[FleetDependencyService] ";
        private readonly DatabaseDriver _Database;
        private readonly VesselManifestReader _Reader;
        private readonly LoggingModule _Logging;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="reader">Reads the manifests.</param>
        /// <param name="logging">Logging module.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public FleetDependencyService(DatabaseDriver database, VesselManifestReader reader, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Reader = reader ?? throw new ArgumentNullException(nameof(reader));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        /// <summary>
        /// Read the manifests of a fleet again, or of every vessel of the tenant.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="fleetId">Fleet, or null for every vessel.</param>
        /// <param name="staleBefore">Read only vessels last read before this time, or null for all of them.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What was found. A vessel that could not be read keeps what was known about it and is named.</returns>
        /// <exception cref="ArgumentNullException">tenantId is null or empty.</exception>
        public async Task<FleetDependencyScanResult> ScanAsync(string tenantId, string? fleetId, DateTime? staleBefore = null, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            FleetDependencyScanResult result = new FleetDependencyScanResult { FleetId = fleetId };
            List<Vessel> vessels = (await _Database.Vessels.EnumerateAsync(tenantId, token).ConfigureAwait(false)).Where(v => v.Active && (fleetId == null || v.FleetId == fleetId)).OrderBy(v => v.Name, StringComparer.Ordinal).ToList();
            foreach (Vessel over in vessels.Skip(MaxVessels)) result.Unread.Add(over.Name + ": one scan reads at most " + MaxVessels + " vessels.");
            List<string> scanned = new List<string>();
            await Parallel.ForEachAsync(vessels.Take(MaxVessels), new ParallelOptions { MaxDegreeOfParallelism = _Parallel, CancellationToken = token }, async (Vessel vessel, CancellationToken inner) =>
            {
                if (staleBefore != null && await _Database.FleetDependencies.ReadScannedAsync(tenantId, vessel.Id, inner).ConfigureAwait(false) > staleBefore) return;
                try
                {
                    PackageManifest manifest = await ScanVesselAsync(tenantId, vessel, inner).ConfigureAwait(false);
                    lock (result)
                    {
                        result.Scanned++;
                        result.Packages += manifest.Packages.Count;
                        scanned.Add(vessel.Id);
                        foreach (string problem in manifest.Problems) result.Unread.Add(vessel.Name + ": " + problem);
                    }
                }
                catch (Exception e) when (!(e is OperationCanceledException))
                {
                    _Logging.Warn(_Header + "could not read the manifests of " + vessel.Id + ": " + e.Message);
                    lock (result) result.Unread.Add(vessel.Name + ": " + e.Message);
                }
            }).ConfigureAwait(false);

            result.Dependencies = (await _Database.FleetDependencies.ListInternalAsync(tenantId, token).ConfigureAwait(false)).Count(d => scanned.Contains(d.VesselId));
            result.Unread = result.Unread.OrderBy(u => u, StringComparer.Ordinal).Take(CollectionLimits.MaxLinkedIds).ToList();
            return result;
        }

        /// <summary>
        /// One page of the uses in a fleet of packages that another vessel publishes, each marked when its two vessels are in a circle.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="fleetId">Fleet.</param>
        /// <param name="query">Paging and filters.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        public async Task<EnumerationResult<FleetDependency>> EnumerateAsync(string tenantId, string fleetId, EnumerationQuery query, CancellationToken token = default)
        {
            EnumerationResult<FleetDependency> page = await _Database.FleetDependencies.EnumerateByFleetAsync(tenantId, fleetId, query, token).ConfigureAwait(false);

            // A circle may run through other fleets, so it is looked for in the whole tenant.
            FleetDependencyGraph graph = await GraphAsync(tenantId, token).ConfigureAwait(false);
            foreach (FleetDependency row in page.Objects) row.InCycle = graph.SameCycle(row.VesselId, row.PublisherVesselId!);
            return page;
        }

        /// <summary>
        /// Which vessel of a tenant depends on which.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The graph.</returns>
        public async Task<FleetDependencyGraph> GraphAsync(string tenantId, CancellationToken token = default)
        {
            return new FleetDependencyGraph(await _Database.FleetDependencies.ListInternalAsync(tenantId, token).ConfigureAwait(false));
        }

        // Read one vessel again, however fresh it is: a registry may have named a package since.
        internal async Task RefreshAsync(string tenantId, string vesselId, CancellationToken token)
        {
            Vessel? vessel = await _Database.Vessels.ReadAsync(tenantId, vesselId, token).ConfigureAwait(false);
            if (vessel == null) return;
            try
            {
                await ScanVesselAsync(tenantId, vessel, token).ConfigureAwait(false);
            }
            catch (Exception e) when (!(e is OperationCanceledException))
            {
                _Logging.Warn(_Header + "could not read the manifests of " + vessel.Id + ": " + e.Message);
            }
        }

        private async Task<PackageManifest> ScanVesselAsync(string tenantId, Vessel vessel, CancellationToken token)
        {
            PackageManifest manifest = PackageManifestParser.Parse(await _Reader.ReadAsync(vessel, token).ConfigureAwait(false));
            if (PublishedPackages != null)
            {
                foreach (FleetPackage package in await PublishedPackages.ListAsync(vessel, token).ConfigureAwait(false))
                {
                    string key = PackageNames.KeyOf(package.Ecosystem, package.Name);
                    if (!manifest.Packages.Any(p => p.Ecosystem == package.Ecosystem && PackageNames.KeyOf(p.Ecosystem, p.Name) == key)) manifest.Packages.Add(package);
                }
            }

            await _Database.FleetDependencies.ReplaceForVesselAsync(tenantId, vessel.Id, manifest.Packages, manifest.Dependencies, DateTime.UtcNow, token).ConfigureAwait(false);
            return manifest;
        }
    }
}
