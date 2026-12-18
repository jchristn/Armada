namespace Armada.Core.Services
{
    using System;
    using System.Collections.Concurrent;
    using Armada.Core.Authorization;
    using Armada.Core.Models;
    using Armada.Core.Settings;

    /// <summary>
    /// Per-tenant request budgets for a hosted Admiral (2.0.0): a fixed one-minute window per tenant for its people, and one
    /// for its employees' runs. Thread safe.
    /// </summary>
    public class TenantRequestRateLimiter
    {
        #region Private-Members

        private readonly TenantRateLimitSettings _Settings;
        private readonly ConcurrentDictionary<string, TenantRequestWindow> _Windows = new ConcurrentDictionary<string, TenantRequestWindow>(StringComparer.Ordinal);
        private readonly ConcurrentDictionary<string, TenantRequestWindow> _EmployeeWindows = new ConcurrentDictionary<string, TenantRequestWindow>(StringComparer.Ordinal);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="settings">Limit settings (read on every request, so edits apply at once).</param>
        /// <exception cref="ArgumentNullException">Settings are null.</exception>
        public TenantRequestRateLimiter(TenantRateLimitSettings settings)
        {
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Count one request of a caller in the budget it belongs to: an employee's run in that of the tenant's employees,
        /// anybody else in that of its people. A global admin is not limited, and neither is a caller without a tenant.
        /// </summary>
        /// <param name="caller">Authenticated caller.</param>
        /// <param name="nowUtc">Current time (UTC).</param>
        /// <returns>Null, or the Retry-After interval.</returns>
        /// <exception cref="ArgumentNullException">The caller is missing.</exception>
        public TimeSpan? TryAcquire(AuthContext caller, DateTime nowUtc)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            if (String.IsNullOrEmpty(caller.TenantId)) return null;
            if (CallerKinds.IsRun(caller)) return TryAcquire(_EmployeeWindows, caller.TenantId, _Settings.EmployeeRequestsPerMinute, nowUtc);
            return caller.IsAdmin ? null : TryAcquire(caller.TenantId, nowUtc);
        }

        /// <summary>
        /// Count one request of the tenant's people. Returns null when it is within the budget, or how long to wait.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="nowUtc">Current time (UTC).</param>
        /// <returns>Null, or the Retry-After interval.</returns>
        /// <exception cref="ArgumentNullException">The tenant id is missing.</exception>
        public TimeSpan? TryAcquire(string tenantId, DateTime nowUtc)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            return TryAcquire(_Windows, tenantId, _Settings.RequestsPerMinute, nowUtc);
        }

        #endregion

        #region Private-Methods

        private TimeSpan? TryAcquire(ConcurrentDictionary<string, TenantRequestWindow> windows, string tenantId, int limit, DateTime nowUtc)
        {
            if (!_Settings.Enabled) return null;
            TenantRequestWindow window = windows.GetOrAdd(tenantId, _ => new TenantRequestWindow());
            lock (window)
            {
                if (nowUtc - window.StartUtc >= TimeSpan.FromMinutes(1))
                {
                    window.StartUtc = nowUtc;
                    window.Count = 0;
                }
                if (window.Count >= limit)
                {
                    TimeSpan wait = window.StartUtc.AddMinutes(1) - nowUtc;
                    return wait < TimeSpan.FromSeconds(1) ? TimeSpan.FromSeconds(1) : wait;
                }
                window.Count++;
                return null;
            }
        }

        #endregion
    }
}
