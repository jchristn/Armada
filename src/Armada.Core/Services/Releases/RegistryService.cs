namespace Armada.Core.Services.Releases
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// The registries of a tenant (AG-8.9): what vessels publish where, which secret opens each, and when that key expires.
    /// No answer holds the value of a secret.
    /// </summary>
    public sealed class RegistryService
    {
        #region Public-Members

        /// <summary>
        /// Reads the key of a registry that answers nobody without one, or null to ask without keys only.
        /// </summary>
        public IReleaseKeys? Keys { get; set; } = null;

        #endregion

        #region Private-Members

        private const string _Header = "[RegistryService] ";
        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;
        private readonly RegistryProbe _Probe;
        private readonly LoggingModule _Logging;
        private readonly TimeProvider _Time;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="settings">Settings.</param>
        /// <param name="probe">Probe.</param>
        /// <param name="logging">Logging.</param>
        /// <param name="time">Clock, or null for the system's.</param>
        public RegistryService(DatabaseDriver database, ArmadaSettings settings, RegistryProbe probe, LoggingModule logging, TimeProvider? time = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Probe = probe ?? throw new ArgumentNullException(nameof(probe));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Time = time ?? TimeProvider.System;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Add a registry.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="registry">Registry.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The stored registry.</returns>
        /// <exception cref="ArgumentException">Thrown when a field is wrong.</exception>
        public async Task<PackageRegistry> CreateAsync(AuthContext caller, PackageRegistry registry, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(registry);
            registry.Id = Constants.IdGenerator.GenerateKSortable(Constants.RegistryIdPrefix, 24);
            registry.TenantId = TenantOf(caller);
            registry.KeyState = RegistryKeyStateEnum.Unknown;
            registry.KeySuspectReason = null;
            registry.CreatedUtc = Now();
            registry.LastUpdateUtc = registry.CreatedUtc;
            await ValidateAsync(registry, token).ConfigureAwait(false);
            if (await _Database.Registries.ReadByNameAsync(registry.TenantId, registry.Name, token).ConfigureAwait(false) != null) throw new ArgumentException("A registry named " + registry.Name + " exists already.", nameof(registry));
            await _Database.Registries.CreateAsync(registry, token).ConfigureAwait(false);
            _Logging.Info(_Header + "added registry " + registry.Id + " (" + registry.Name + ", " + registry.Kind + ") in tenant " + registry.TenantId);
            return await FillAsync(registry, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Replace a registry. Its kind and its address stay while a release has a claim on a version there.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Registry.</param>
        /// <param name="changed">New values.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The stored registry.</returns>
        /// <exception cref="KeyNotFoundException">Thrown when it does not exist.</exception>
        public async Task<PackageRegistry> UpdateAsync(AuthContext caller, string id, PackageRegistry changed, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(changed);
            PackageRegistry stored = await _Database.Registries.ReadAsync(TenantOf(caller), id, token).ConfigureAwait(false) ?? throw new KeyNotFoundException("Registry " + id + " not found.");
            changed.Id = stored.Id;
            changed.TenantId = stored.TenantId;
            changed.CreatedUtc = stored.CreatedUtc;
            if (changed.Kind != stored.Kind || !String.Equals(changed.Url, stored.Url, StringComparison.Ordinal))
            {
                ReleaseRun? open = await OpenReleaseAsync(stored, token).ConfigureAwait(false);
                if (open != null) throw new InvalidOperationException("Release " + open.ReleaseId + " publishes to " + stored.Name + " now, so its kind and address cannot change.");
            }

            if (changed.Kind != stored.Kind) throw new ArgumentException("The kind of a registry does not change. Add another registry.", nameof(changed));
            bool keyChanged = !String.Equals(changed.SecretId, stored.SecretId, StringComparison.Ordinal);
            bool replaced = keyChanged || (await StatusAsync(stored, token).ConfigureAwait(false))?.State != RegistryKeyStateEnum.Suspect;
            changed.KeyState = keyChanged ? RegistryKeyStateEnum.Unknown : replaced && stored.KeyState == RegistryKeyStateEnum.Suspect ? RegistryKeyStateEnum.Unknown : stored.KeyState;
            changed.KeySuspectReason = changed.KeyState == RegistryKeyStateEnum.Suspect ? stored.KeySuspectReason : null;
            await ValidateAsync(changed, token).ConfigureAwait(false);
            PackageRegistry? named = await _Database.Registries.ReadByNameAsync(changed.TenantId, changed.Name, token).ConfigureAwait(false);
            if (named != null && named.Id != changed.Id) throw new ArgumentException("A registry named " + changed.Name + " exists already.", nameof(changed));
            await _Database.Registries.UpdateAsync(changed, token).ConfigureAwait(false);
            return await FillAsync(changed, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Remove a registry. What was published there stays, and so do the publish intents that record it.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Registry.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it was there.</returns>
        /// <exception cref="InvalidOperationException">Thrown when a release publishes there now.</exception>
        public async Task<bool> DeleteAsync(AuthContext caller, string id, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            PackageRegistry? stored = await _Database.Registries.ReadAsync(TenantOf(caller), id, token).ConfigureAwait(false);
            if (stored == null) return false;
            ReleaseRun? open = await OpenReleaseAsync(stored, token).ConfigureAwait(false);
            if (open != null) throw new InvalidOperationException("Release " + open.ReleaseId + " publishes to " + stored.Name + " now. Cancel it first.");
            return await _Database.Registries.DeleteAsync(stored.TenantId, id, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Read a registry.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Registry.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The registry, or null.</returns>
        public async Task<PackageRegistry?> ReadAsync(AuthContext caller, string id, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            PackageRegistry? registry = await _Database.Registries.ReadAsync(TenantOf(caller), id, token).ConfigureAwait(false);
            return registry == null ? null : await FillAsync(registry, token).ConfigureAwait(false);
        }

        /// <summary>
        /// A page of registries.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="query">Page.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        public async Task<EnumerationResult<PackageRegistry>> EnumerateAsync(AuthContext caller, EnumerationQuery query, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            EnumerationResult<PackageRegistry> page = await _Database.Registries.EnumerateAsync(query, TenantOf(caller), token).ConfigureAwait(false);
            foreach (PackageRegistry registry in page.Objects) await FillAsync(registry, token).ConfigureAwait(false);
            return page;
        }

        /// <summary>
        /// Ask a registry whether it holds a version. It is asked without its key first, and with it only when it answers nobody else.
        /// </summary>
        /// <param name="registry">Registry.</param>
        /// <param name="package">Package.</param>
        /// <param name="version">Version.</param>
        /// <param name="runId">The run it is for.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The answer.</returns>
        public async Task<RegistryProbeResult> ProbeAsync(PackageRegistry registry, string package, string version, string runId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(registry);
            using System.Diagnostics.Activity? span = PublishTelemetry.StartSpan("probe", null, registry.Name, package);
            RegistryProbeResult result = await _Probe.CheckAsync(registry, package, version, null, token).ConfigureAwait(false);
            if (result.State == RegistryVersionStateEnum.NeedsCredential && registry.SecretId != null && Keys != null)
            {
                SecretResolution key = await Keys.ResolveAsync(registry, runId, null, token).ConfigureAwait(false);
                if (key.IsAvailable && key.Value != null) result = await _Probe.CheckAsync(registry, package, version, key.Value, token).ConfigureAwait(false);
                else result.Message += " The key could not be used: " + key.Message;
            }

            PublishTelemetry.Probed(registry.Kind, result.State);
            return result;
        }

        /// <summary>
        /// Ask a registry about a version on behalf of a caller.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Registry.</param>
        /// <param name="package">Package.</param>
        /// <param name="version">Version.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The answer.</returns>
        /// <exception cref="KeyNotFoundException">Thrown when the registry does not exist.</exception>
        public async Task<RegistryProbeResult> ProbeAsync(AuthContext caller, string id, string package, string version, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            PackageRegistry registry = await _Database.Registries.ReadAsync(TenantOf(caller), id, token).ConfigureAwait(false) ?? throw new KeyNotFoundException("Registry " + id + " not found.");
            return await ProbeAsync(registry, package, version, caller.MissionId ?? registry.Id, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Record what a registry said about its key.
        /// </summary>
        /// <param name="registry">Registry.</param>
        /// <param name="good">Whether it was accepted.</param>
        /// <param name="reason">Why not.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A task.</returns>
        public async Task RecordKeyUseAsync(PackageRegistry registry, bool good, string? reason, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(registry);
            if (registry.SecretId == null) return;
            if (!good)
            {
                PublishTelemetry.KeySuspect(registry.Kind);
                _Logging.Warn(_Header + "registry " + registry.Name + " refused its key: " + reason);
            }

            await _Database.Registries.SetKeyStateAsync(registry.Id, good ? RegistryKeyStateEnum.Good : RegistryKeyStateEnum.Suspect, good ? null : reason, token).ConfigureAwait(false);
        }

        /// <summary>
        /// The keys that need a person: one entry for each key, however many registries use it, from the last quarter of its life,
        /// and any key a registry refused.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The keys, soonest first.</returns>
        public async Task<List<RegistryKeyStatus>> KeysNeedingAttentionAsync(string tenantId, CancellationToken token = default)
        {
            Dictionary<string, RegistryKeyStatus> keys = new Dictionary<string, RegistryKeyStatus>(StringComparer.Ordinal);
            EnumerationQuery query = new EnumerationQuery { MaxResults = CollectionLimits.MaxConfigItems };
            while (true)
            {
                EnumerationResult<PackageRegistry> batch = await _Database.Registries.EnumerateAsync(query, tenantId, token).ConfigureAwait(false);
                foreach (PackageRegistry registry in batch.Objects)
                {
                    RegistryKeyStatus? status = await StatusAsync(registry, token).ConfigureAwait(false);
                    if (status == null || status.State != RegistryKeyStateEnum.Suspect && (status.Window == RegistryKeyWindowEnum.None || status.Window == RegistryKeyWindowEnum.Fine)) continue;
                    if (!keys.TryGetValue(status.SecretId, out RegistryKeyStatus? known)) keys[status.SecretId] = known = status;
                    else
                    {
                        if (status.State == RegistryKeyStateEnum.Suspect) { known.State = status.State; known.SuspectReason = status.SuspectReason; }
                        if (status.ExpiresUtc < known.ExpiresUtc || known.ExpiresUtc == null) { known.ExpiresUtc = status.ExpiresUtc; known.Window = status.Window; }
                        known.KeyPageUrl ??= status.KeyPageUrl;
                    }

                    known.RegistryIds.Add(registry.Id);
                    foreach (string vesselId in registry.Packages.Select(p => p.VesselId).Distinct(StringComparer.Ordinal))
                    {
                        foreach (ReleaseRun run in await _Database.ReleaseRuns.EnumerateOpenForVesselAsync(vesselId, token).ConfigureAwait(false))
                            if (!run.DryRun && !known.BlockedReleaseIds.Contains(run.ReleaseId) && known.BlockedReleaseIds.Count < CollectionLimits.MaxRequestItems) known.BlockedReleaseIds.Add(run.ReleaseId);
                    }
                }

                if (batch.ContinuationToken == null) break;
                query = new EnumerationQuery { MaxResults = CollectionLimits.MaxConfigItems, ContinuationToken = batch.ContinuationToken };
            }

            return keys.Values.OrderBy(k => k.ExpiresUtc ?? DateTime.MaxValue).ToList();
        }

        /// <summary>
        /// How the key of a registry stands.
        /// </summary>
        /// <param name="registry">Registry.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The status, or null for a registry without a key.</returns>
        public async Task<RegistryKeyStatus?> StatusAsync(PackageRegistry registry, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(registry);
            if (registry.SecretId == null) return null;
            Secret? secret = await _Database.VaultSecrets.ReadAsync(registry.TenantId, registry.SecretId, token).ConfigureAwait(false);
            DateTime issued = secret?.ValueSetUtc ?? registry.KeyIssuedUtc ?? registry.CreatedUtc;
            // A date on the registry that the present value outlived was the old key's.
            DateTime? expires = secret?.ExpiresUtc ?? (registry.KeyExpiresUtc.HasValue && secret?.ValueSetUtc > registry.KeyExpiresUtc ? null : registry.KeyExpiresUtc);
            bool suspect = registry.KeyState == RegistryKeyStateEnum.Suspect && !(secret?.ValueSetUtc > registry.LastUpdateUtc);
            return new RegistryKeyStatus
            {
                SecretId = registry.SecretId, SecretName = secret?.Name, ExpiresUtc = expires, IssuedUtc = registry.KeyIssuedUtc.HasValue && registry.KeyIssuedUtc > issued ? registry.KeyIssuedUtc.Value : issued,
                Window = RegistryKindRules.KeyWindow(expires, issued, Now()), State = suspect ? RegistryKeyStateEnum.Suspect : registry.KeyState == RegistryKeyStateEnum.Suspect ? RegistryKeyStateEnum.Unknown : registry.KeyState,
                SuspectReason = suspect ? registry.KeySuspectReason : null, KeyPageUrl = RegistryKindRules.KeyPage(registry)
            };
        }

        #endregion

        #region Private-Methods

        private DateTime Now()
        {
            return _Time.GetUtcNow().UtcDateTime;
        }

        private static string TenantOf(AuthContext caller)
        {
            return String.IsNullOrEmpty(caller.TenantId) ? Constants.DefaultTenantId : caller.TenantId;
        }

        private async Task<PackageRegistry> FillAsync(PackageRegistry registry, CancellationToken token)
        {
            registry.Key = await StatusAsync(registry, token).ConfigureAwait(false);
            return registry;
        }

        private async Task<ReleaseRun?> OpenReleaseAsync(PackageRegistry registry, CancellationToken token)
        {
            foreach (string vesselId in registry.Packages.Select(p => p.VesselId).Distinct(StringComparer.Ordinal))
            {
                ReleaseRun? run = (await _Database.ReleaseRuns.EnumerateOpenForVesselAsync(vesselId, token).ConfigureAwait(false)).FirstOrDefault(r => r.Stage >= ReleaseStageEnum.BuildAndTest);
                if (run != null) return run;
            }

            return null;
        }

        private async Task ValidateAsync(PackageRegistry registry, CancellationToken token)
        {
            registry.Name = (registry.Name ?? "").Trim();
            registry.Url = (registry.Url ?? "").Trim();
            registry.Key = null;
            registry.SecretId = String.IsNullOrWhiteSpace(registry.SecretId) ? null : registry.SecretId.Trim();
            if (registry.Name.Length == 0 || registry.Name.Length > 128) throw new ArgumentException("A registry needs a name of 1 to 128 characters.", nameof(registry));
            if (!Enum.IsDefined(registry.Kind)) throw new ArgumentException("Kind must be one of " + String.Join(", ", Enum.GetNames<RegistryKindEnum>()) + ".", nameof(registry));
            foreach (string? url in new[] { registry.Url, registry.PublishUrl })
            {
                if (url == registry.PublishUrl && String.IsNullOrWhiteSpace(url)) continue;
                string? problem = await RegistryHttp.ProblemAsync(_Settings, url, token).ConfigureAwait(false);
                if (problem != null) throw new ArgumentException(problem, nameof(registry));
                RegistryKindRules.Plain(url!, "url");
            }

            if (RegistryHttp.FolderOf(registry.Url) != null && registry.Kind != RegistryKindEnum.NuGet) throw new ArgumentException("Only a NuGet feed can be a folder.", nameof(registry));
            if (registry.KeyPageUrl != null && (!Uri.TryCreate(registry.KeyPageUrl, UriKind.Absolute, out Uri? page) || page.Scheme != Uri.UriSchemeHttps && page.Scheme != Uri.UriSchemeHttp)) throw new ArgumentException("KeyPageUrl must be an http or https address.", nameof(registry));
            if (registry.SecretId != null && await _Database.VaultSecrets.ReadAsync(registry.TenantId, registry.SecretId, token).ConfigureAwait(false) == null) throw new ArgumentException("Secret " + registry.SecretId + " not found. Store the key in the vault first; a registry names the secret and never takes its value.", nameof(registry));
            registry.Packages ??= new List<RegistryPackage>();
            CollectionLimits.RequireConfigItems(registry.Packages, "Packages");
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (RegistryPackage package in registry.Packages)
            {
                package.Package = (package.Package ?? "").Trim();
                package.ArtifactPattern = String.IsNullOrWhiteSpace(package.ArtifactPattern) ? "*" : package.ArtifactPattern.Trim().Replace('\\', '/');
                RegistryKindRules.Plain(RegistryKindRules.NormalizePackage(registry.Kind, package.Package), "package");
                if (package.ArtifactPattern.StartsWith('/') || package.ArtifactPattern.Split('/').Contains("..")) throw new ArgumentException("ArtifactPattern " + package.ArtifactPattern + " must stay inside the repository.", nameof(registry));
                if (await _Database.Vessels.ReadAsync(registry.TenantId, package.VesselId, token).ConfigureAwait(false) == null) throw new ArgumentException("Vessel " + package.VesselId + " not found.", nameof(registry));
                // Two vessels that publish one package would each think the other's versions are theirs.
                if (!seen.Add(RegistryKindRules.NormalizePackage(registry.Kind, package.Package))) throw new ArgumentException("Package " + package.Package + " is listed twice.", nameof(registry));
            }
        }

        #endregion
    }
}
