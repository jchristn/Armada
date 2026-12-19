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

    /// <summary>
    /// How the keys of registries stand (AG-8.9). It reads dates and never a value.
    /// </summary>
    public sealed class RegistryKeyReader
    {
        private readonly DatabaseDriver _Database;
        private readonly TimeProvider _Time;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="time">Clock, or null for the system's.</param>
        public RegistryKeyReader(DatabaseDriver database, TimeProvider? time = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Time = time ?? TimeProvider.System;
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
                    RegistryKeyStatus? status = await ReadAsync(registry, token).ConfigureAwait(false);
                    if (status == null || status.State != RegistryKeyStateEnum.Suspect && (status.Window == RegistryKeyWindowEnum.None || status.Window == RegistryKeyWindowEnum.Fine)) continue;
                    if (!keys.TryGetValue(status.SecretId, out RegistryKeyStatus? known)) keys[status.SecretId] = known = status;
                    else
                    {
                        if (status.State == RegistryKeyStateEnum.Suspect) { known.State = status.State; known.SuspectReason = status.SuspectReason; }
                        if (status.ExpiresUtc < known.ExpiresUtc || known.ExpiresUtc == null) { known.ExpiresUtc = status.ExpiresUtc; known.Window = status.Window; }
                        known.KeyPageUrl ??= status.KeyPageUrl;
                    }

                    known.RegistryIds.Add(registry.Id);
                    await AddReleasesAsync(known, registry, token).ConfigureAwait(false);
                }

                if (batch.ContinuationToken == null) break;
                query = new EnumerationQuery { MaxResults = CollectionLimits.MaxConfigItems, ContinuationToken = batch.ContinuationToken };
            }

            await AddChatSecretsAsync(keys, tenantId, token).ConfigureAwait(false);
            return keys.Values.OrderBy(k => k.ExpiresUtc ?? DateTime.MaxValue).ToList();
        }

        /// <summary>
        /// How the key of a registry stands, and the releases under way that need it.
        /// </summary>
        /// <param name="registry">Registry.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The status, or null for a registry without a key.</returns>
        public async Task<RegistryKeyStatus?> StatusAsync(PackageRegistry registry, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(registry);
            RegistryKeyStatus? status = await ReadAsync(registry, token).ConfigureAwait(false);
            if (status == null) return null;
            status.RegistryIds.Add(registry.Id);
            await AddReleasesAsync(status, registry, token).ConfigureAwait(false);
            return status;
        }

        // The client secret of a Teams connection runs out like a key does (AG-16.16), on the date a person entered.
        private async Task AddChatSecretsAsync(Dictionary<string, RegistryKeyStatus> keys, string tenantId, CancellationToken token)
        {
            foreach (ChatConnection connection in (await _Database.ChatConnections.EnumerateAsync(new EnumerationQuery { MaxResults = CollectionLimits.MaxConfigItems }, tenantId, ChatProviderEnum.Teams, token).ConfigureAwait(false)).Objects)
            {
                Secret? secret = connection.SecretId == null || !connection.Enabled ? null : await _Database.VaultSecrets.ReadAsync(tenantId, connection.SecretId, token).ConfigureAwait(false);
                if (secret?.ExpiresUtc == null) continue;
                DateTime issued = secret.ValueSetUtc ?? secret.CreatedUtc;
                RegistryKeyWindowEnum window = RegistryKindRules.KeyWindow(secret.ExpiresUtc, issued, Now());
                if (window == RegistryKeyWindowEnum.None || window == RegistryKeyWindowEnum.Fine) continue;
                keys[secret.Id] = new RegistryKeyStatus
                {
                    SecretId = secret.Id, SecretName = connection.Name, ExpiresUtc = secret.ExpiresUtc, IssuedUtc = issued, Window = window, ChatConnectionId = connection.Id,
                    KeyPageUrl = "https://entra.microsoft.com/#view/Microsoft_AAD_RegisteredApps/ApplicationsListBlade"
                };
            }
        }

        private async Task AddReleasesAsync(RegistryKeyStatus status, PackageRegistry registry, CancellationToken token)
        {
            foreach (string vesselId in registry.Packages.Select(p => p.VesselId).Distinct(StringComparer.Ordinal))
            {
                foreach (ReleaseRun run in await _Database.ReleaseRuns.EnumerateOpenForVesselAsync(vesselId, token).ConfigureAwait(false))
                    if (!run.DryRun && !status.BlockedReleaseIds.Contains(run.ReleaseId) && status.BlockedReleaseIds.Count < CollectionLimits.MaxRequestItems) status.BlockedReleaseIds.Add(run.ReleaseId);
            }
        }

        private async Task<RegistryKeyStatus?> ReadAsync(PackageRegistry registry, CancellationToken token)
        {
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

        private DateTime Now()
        {
            return _Time.GetUtcNow().UtcDateTime;
        }
    }
}
