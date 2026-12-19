namespace Armada.Core.Services.Secrets
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Records secret.expiring once for each stage a secret enters on the way to its expiry (AG-8.1, AG-8.25). The stage is kept
    /// on the secret, so a restart records nothing twice, and a new value starts over.
    /// </summary>
    public sealed class SecretExpiryWatch
    {
        private readonly DatabaseDriver _Database;
        private readonly TimeProvider _Time;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="time">Clock, or null for the system's.</param>
        /// <exception cref="ArgumentNullException">Thrown when the database is null.</exception>
        public SecretExpiryWatch(DatabaseDriver database, TimeProvider? time = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Time = time ?? TimeProvider.System;
        }

        /// <summary>
        /// Record the secrets that entered a stage since the last call.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The recorded events.</returns>
        public async Task<List<ArmadaEvent>> RecordAsync(CancellationToken token = default)
        {
            DateTime now = _Time.GetUtcNow().UtcDateTime;
            List<ArmadaEvent> recorded = new List<ArmadaEvent>();
            foreach (Secret secret in await _Database.VaultSecrets.EnumerateExpiringAsync(now.AddDays(92), token).ConfigureAwait(false))
            {
                SecretExpiryStageEnum stage = SecretExpiry.StageOf(secret, now);
                if (stage <= secret.ExpiryStage) continue;
                string date = secret.ExpiresUtc!.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                ArmadaEvent evt = new ArmadaEvent(Secret.ExpiringEventType, "The secret " + secret.Name + (stage == SecretExpiryStageEnum.Expired ? " expired on " : " expires on ") + date + ".")
                {
                    TenantId = secret.TenantId, EntityType = "secret", EntityId = secret.Id, Payload = stage.ToString()
                };
                await _Database.Events.CreateAsync(evt, token).ConfigureAwait(false);
                await _Database.VaultSecrets.MarkExpiryStageAsync(secret.Id, stage, token).ConfigureAwait(false);
                recorded.Add(evt);
            }

            return recorded;
        }
    }
}
