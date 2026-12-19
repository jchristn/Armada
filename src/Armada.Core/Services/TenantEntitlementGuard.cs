namespace Armada.Core.Services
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
    /// Checks a tenant's entitlements (2.0.0) before something countable is created. A tenant with no stored
    /// entitlements, or a null limit, is unlimited, so Admirals that never set entitlements behave as before.
    /// </summary>
    public static class TenantEntitlementGuard
    {
        #region Public-Methods

        /// <summary>
        /// Throw when the tenant already has as many of <paramref name="kind"/> as its entitlements allow.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="tenantId">Tenant id; null or empty is not limited.</param>
        /// <param name="kind">What is about to be created.</param>
        /// <param name="token">Cancellation token.</param>
        /// <exception cref="ArgumentNullException">The database is missing.</exception>
        /// <exception cref="TenantLimitExceededException">The tenant is at its limit.</exception>
        public static async Task EnsureCanCreateAsync(DatabaseDriver database, string? tenantId, TenantLimitKindEnum kind, CancellationToken token = default)
        {
            if (database == null) throw new ArgumentNullException(nameof(database));
            if (String.IsNullOrEmpty(tenantId) || String.Equals(tenantId, Constants.SystemTenantId, StringComparison.Ordinal)) return;
            TenantEntitlements? entitlements = await database.Tenants.ReadEntitlementsAsync(tenantId, token).ConfigureAwait(false);
            if (entitlements == null) return;
            int? limit = LimitFor(entitlements, kind);
            if (!limit.HasValue) return;
            int count = await CountAsync(database, tenantId, kind, token).ConfigureAwait(false);
            if (count >= limit.Value) throw new TenantLimitExceededException(tenantId, kind, limit.Value);
        }

        /// <summary>
        /// The limit for <paramref name="kind"/>, or null for unlimited.
        /// </summary>
        /// <param name="entitlements">Entitlements.</param>
        /// <param name="kind">Limit kind.</param>
        /// <returns>The limit or null.</returns>
        /// <exception cref="ArgumentNullException">The entitlements are missing.</exception>
        public static int? LimitFor(TenantEntitlements entitlements, TenantLimitKindEnum kind)
        {
            if (entitlements == null) throw new ArgumentNullException(nameof(entitlements));
            switch (kind)
            {
                case TenantLimitKindEnum.Users: return entitlements.MaxUsers;
                case TenantLimitKindEnum.Captains: return entitlements.MaxCaptains;
                case TenantLimitKindEnum.Harbors: return entitlements.MaxHarbors;
                case TenantLimitKindEnum.Vessels: return entitlements.MaxVessels;
                case TenantLimitKindEnum.Employees: return entitlements.MaxEmployees;
                case TenantLimitKindEnum.Executives: return entitlements.MaxExecutives;
                case TenantLimitKindEnum.ShadowReplays: return entitlements.MaxShadowReplaysPerDay;
                case TenantLimitKindEnum.Peers: return entitlements.MaxPeers;
                case TenantLimitKindEnum.ToolServers: return entitlements.MaxToolServers;
                case TenantLimitKindEnum.Secrets: return entitlements.MaxSecrets;
                case TenantLimitKindEnum.Registries: return entitlements.MaxRegistries;
                case TenantLimitKindEnum.Triggers: return entitlements.MaxTriggers;
                case TenantLimitKindEnum.StandingOrders: return entitlements.MaxStandingOrders;
                case TenantLimitKindEnum.WakesPerDay: return entitlements.MaxWakesPerDay;
                default: return null;
            }
        }

        /// <summary>
        /// How many of <paramref name="kind"/> the tenant has now.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="kind">Limit kind.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The count.</returns>
        /// <exception cref="ArgumentNullException">The database or tenant id is missing.</exception>
        public static async Task<int> CountAsync(DatabaseDriver database, string tenantId, TenantLimitKindEnum kind, CancellationToken token = default)
        {
            if (database == null) throw new ArgumentNullException(nameof(database));
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            switch (kind)
            {
                case TenantLimitKindEnum.Users:
                    List<UserMaster> users = await database.Users.EnumerateAsync(tenantId, token).ConfigureAwait(false);
                    return users.Count(u => !String.Equals(u.Id, Constants.SystemUserId, StringComparison.Ordinal));
                case TenantLimitKindEnum.Captains:
                    return (await database.Captains.EnumerateAsync(tenantId, token).ConfigureAwait(false)).Count;
                case TenantLimitKindEnum.Harbors:
                    return (await database.Harbors.EnumerateAsync(tenantId, token).ConfigureAwait(false)).Count;
                case TenantLimitKindEnum.Vessels:
                    return (await database.Vessels.EnumerateAsync(tenantId, token).ConfigureAwait(false)).Count;
                case TenantLimitKindEnum.Employees:
                case TenantLimitKindEnum.Executives:
                    EmployeeCriteria hired = new EmployeeCriteria { ExcludeRetired = true, IsBuiltIn = false, HasOffice = kind == TenantLimitKindEnum.Executives ? true : null };
                    return (int)(await database.Employees.EnumeratePageAsync(new EnumerationQuery { MaxResults = 1 }, ScopedEnumerationFilter.ForTenant(tenantId), hired, token).ConfigureAwait(false)).TotalRecords;
                case TenantLimitKindEnum.ShadowReplays:
                    return (int)await database.RetuneTrials.CountReplaysSinceAsync(tenantId, DateTime.UtcNow.AddDays(-1), token).ConfigureAwait(false);
                case TenantLimitKindEnum.Peers:
                    return await database.A2APeers.CountLiveAsync(tenantId, token).ConfigureAwait(false);
                case TenantLimitKindEnum.ToolServers:
                    return (int)(await database.ToolServers.EnumerateAsync(new EnumerationQuery { MaxResults = 1 }, tenantId, token).ConfigureAwait(false)).TotalRecords;
                case TenantLimitKindEnum.Secrets:
                    return (int)await database.VaultSecrets.CountAsync(tenantId, token).ConfigureAwait(false);
                case TenantLimitKindEnum.Registries:
                    return (int)(await database.Registries.EnumerateAsync(new EnumerationQuery { MaxResults = 1 }, tenantId, token).ConfigureAwait(false)).TotalRecords;
                case TenantLimitKindEnum.Triggers:
                    return (int)await database.Triggers.CountAsync(tenantId, token).ConfigureAwait(false);
                case TenantLimitKindEnum.StandingOrders:
                    return (int)await database.StandingOrders.CountInForceAsync(tenantId, token).ConfigureAwait(false);
                case TenantLimitKindEnum.WakesPerDay:
                    return (int)await database.Wakes.CountTenantStartedSinceAsync(tenantId, DateTime.UtcNow.AddDays(-1), token).ConfigureAwait(false);
                default:
                    return 0;
            }
        }

        #endregion
    }
}
