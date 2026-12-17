namespace Armada.Core.Services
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

    /// <summary>
    /// The tenant gate of mission admission (2.0.0): a mission of a tenant that is not Active waits as
    /// TenantSuspended, and a mission of a tenant already running its MaxConcurrentMissions waits as
    /// TenantConcurrencyLimit. The tenant and its entitlements are cached for a few seconds, so a dispatch pass over
    /// many pending missions reads them once. Missions with no tenant are never held here.
    /// </summary>
    internal sealed class TenantAdmission
    {
        #region Private-Members

        private static readonly TimeSpan _CacheLifetime = TimeSpan.FromSeconds(5);
        private readonly DatabaseDriver _Database;
        private readonly ConcurrentDictionary<string, CachedTenant> _Cache = new ConcurrentDictionary<string, CachedTenant>(StringComparer.Ordinal);

        #endregion

        #region Constructors-and-Factories

        internal TenantAdmission(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        #endregion

        #region Internal-Methods

        /// <summary>
        /// The blocker for the mission's tenant, or null when its tenant lets it run.
        /// </summary>
        /// <param name="mission">Pending mission.</param>
        /// <param name="captains">Every captain, as the dispatch pass read them (ActiveMissionCount per captain).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Blocker or null.</returns>
        internal async Task<MissionAssignmentBlocker?> EvaluateAsync(Mission mission, List<Captain> captains, CancellationToken token)
        {
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            if (String.IsNullOrEmpty(mission.TenantId)) return null;
            CachedTenant cached = await ReadAsync(mission.TenantId!, token).ConfigureAwait(false);
            if (cached.Tenant == null) return null;
            if (!cached.Tenant.AllowsAccess)
            {
                return new MissionAssignmentBlocker
                {
                    Reason = MissionAssignmentBlockerReasonEnum.TenantSuspended,
                    Summary = "This account is " + (cached.Tenant.State == TenantStateEnum.PendingDeletion ? "pending deletion" : "suspended")
                        + ", so its missions wait until it is active again."
                };
            }
            int? limit = cached.Entitlements?.MaxConcurrentMissions;
            if (!limit.HasValue) return null;
            int running = captains.Where(c => String.Equals(c.TenantId, mission.TenantId, StringComparison.Ordinal)).Sum(c => Math.Max(0, c.ActiveMissionCount));
            if (running < limit.Value) return null;
            return new MissionAssignmentBlocker
            {
                Reason = MissionAssignmentBlockerReasonEnum.TenantConcurrencyLimit,
                Summary = "Waiting for a slot: this account's plan runs at most " + limit.Value + " mission" + (limit.Value == 1 ? "" : "s") + " at once, and " + running + " are running."
            };
        }

        #endregion

        #region Private-Methods

        private async Task<CachedTenant> ReadAsync(string tenantId, CancellationToken token)
        {
            if (_Cache.TryGetValue(tenantId, out CachedTenant? hit) && DateTime.UtcNow - hit.ReadUtc < _CacheLifetime) return hit;
            CachedTenant fresh = new CachedTenant
            {
                Tenant = await _Database.Tenants.ReadAsync(tenantId, token).ConfigureAwait(false),
                Entitlements = await _Database.Tenants.ReadEntitlementsAsync(tenantId, token).ConfigureAwait(false),
                ReadUtc = DateTime.UtcNow
            };
            _Cache[tenantId] = fresh;
            return fresh;
        }

        #endregion
    }
}
