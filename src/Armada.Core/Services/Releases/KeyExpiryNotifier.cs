namespace Armada.Core.Services.Releases
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Models;

    /// <summary>
    /// Announces a registry key that must be replaced now, once for each value and each reason (AG-8.9). What was announced is
    /// kept as an event, so a restart does not announce it again.
    /// </summary>
    public sealed class KeyExpiryNotifier
    {
        /// <summary>
        /// Event when a key was announced.
        /// </summary>
        public const string KeyDue = "registry.key_due";

        private readonly DatabaseDriver _Database;
        private readonly RegistryKeyReader _Keys;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="time">Clock, or null for the system's.</param>
        public KeyExpiryNotifier(DatabaseDriver database, TimeProvider? time = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Keys = new RegistryKeyReader(database, time);
        }

        /// <summary>
        /// The keys of a tenant that were not announced yet, recorded as announced.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The keys to announce.</returns>
        public async Task<List<RegistryKeyStatus>> DueAsync(string tenantId, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(tenantId);
            List<RegistryKeyStatus> due = new List<RegistryKeyStatus>();
            foreach (RegistryKeyStatus key in (await _Keys.KeysNeedingAttentionAsync(tenantId, token).ConfigureAwait(false)).Where(RegistryKeyMessages.NeedsPush))
            {
                string mark = key.State + " " + key.IssuedUtc.ToString("O", CultureInfo.InvariantCulture);
                List<ArmadaEvent> told = await _Database.Events.EnumerateByEntityAsync(tenantId, "secret", key.SecretId, 50, token).ConfigureAwait(false);
                if (told.Any(e => e.EventType == KeyDue && e.Payload == mark)) continue;
                await _Database.Events.CreateAsync(new ArmadaEvent(KeyDue, key.ChatConnectionId != null ? "The client secret of the Teams connection " + key.SecretName + " must be replaced." : "The key " + (key.SecretName ?? key.SecretId) + " of a registry must be replaced.") { TenantId = tenantId, EntityType = "secret", EntityId = key.SecretId, Payload = mark }, token).ConfigureAwait(false);
                due.Add(key);
            }

            return due;
        }
    }
}
