namespace Armada.Core.Services.Secrets
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Takes the values of a tenant's granted secrets out of a text that is about to leave Armada, whoever wrote it and however long
    /// ago the value was handed out (AG-8.7). <see cref="DeliveredSecrets"/> alone knows the values of the last day. A value that only a
    /// Harbor holds is never known here: its Harbor takes it out of what that Harbor sends. Thread safe.
    /// </summary>
    public sealed class SecretTextRedactor : IOutwardRedactor
    {
        private const int _PageSize = 200;
        private const string _RunPrefix = "granted:";

        private readonly DatabaseDriver _Database;
        private readonly ISecretProvider? _Provider;

        // When each secret's present value was read, so that another secret manager is asked about twice a day and not for every text.
        private readonly ConcurrentDictionary<string, DateTime> _ReadUtc = new ConcurrentDictionary<string, DateTime>(StringComparer.Ordinal);

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="provider">Reads the values this host can read, or null.</param>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public SecretTextRedactor(DatabaseDriver database, ISecretProvider? provider)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Provider = provider;
        }

        /// <summary>
        /// The text without the value of any secret that was granted in the tenant, and without any value handed to a run in the last
        /// day. That covers the run that wrote it, its lineage, and what a later run repeats.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="missionId">The run that wrote it, or null for a turn or a person. It narrows nothing.</param>
        /// <param name="text">The text.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when tenantId is null or empty, or text is null.</exception>
        public async Task<string> RedactAsync(string tenantId, string? missionId, string text, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            ArgumentNullException.ThrowIfNull(text);
            await WatchAsync(tenantId, DateTime.UtcNow, token).ConfigureAwait(false);
            return DeliveredSecrets.Redact(text, out _);
        }

        private async Task WatchAsync(string tenantId, DateTime now, CancellationToken token)
        {
            if (_Provider == null) return;
            SecretGrantQuery query = new SecretGrantQuery { TenantId = tenantId, IncludeRevoked = true, MaxResults = _PageSize, Skip = 0 };
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            while (true)
            {
                EnumerationResult<SecretGrant> page = await _Database.SecretGrants.EnumerateAsync(query, token).ConfigureAwait(false);
                foreach (string secretId in page.Objects.Select(g => g.SecretId).Where(seen.Add)) await WatchSecretAsync(tenantId, secretId, now, token).ConfigureAwait(false);
                if (page.Objects.Count < _PageSize) return;
                query.Skip += _PageSize;
            }
        }

        private async Task WatchSecretAsync(string tenantId, string secretId, DateTime now, CancellationToken token)
        {
            Secret? secret = await _Database.VaultSecrets.ReadAsync(tenantId, secretId, token).ConfigureAwait(false);
            SecretReference? reference = secret?.ToReference();
            if (secret == null || reference == null || reference.Source == SecretSourceEnum.Leased || !_Provider!.Handles(reference)) return;
            string key = secret.Id + "@" + (secret.ValueSetUtc?.Ticks ?? 0);
            if (_ReadUtc.TryGetValue(key, out DateTime read) && now - read < DeliveredSecrets.KeptAfterRun / 2) return;
            SecretResolution resolution = await _Provider.ResolveAsync(reference, new SecretResolutionContext { TenantId = tenantId }, token).ConfigureAwait(false);
            if (!resolution.IsAvailable || resolution.Value == null || resolution.Value.Trim().Length < DeliveredSecretForms.MinLength) return;
            DeliveredSecrets.Register(_RunPrefix + key, resolution.Value, secret.Id);
            DeliveredSecrets.EndRun(_RunPrefix + key, now);
            _ReadUtc[key] = now;
        }
    }
}
