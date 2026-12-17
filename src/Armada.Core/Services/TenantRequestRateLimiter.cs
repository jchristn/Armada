namespace Armada.Core.Services
{
    using System;
    using System.Collections.Concurrent;
    using Armada.Core.Settings;

    /// <summary>
    /// Per-tenant request budget for a hosted Admiral (2.0.0): a fixed one-minute window per tenant. Thread safe. Global
    /// admins are never passed to it.
    /// </summary>
    public class TenantRequestRateLimiter
    {
        #region Private-Members

        private readonly TenantRateLimitSettings _Settings;
        private readonly ConcurrentDictionary<string, TenantRequestWindow> _Windows = new ConcurrentDictionary<string, TenantRequestWindow>(StringComparer.Ordinal);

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
        /// Count one request for the tenant. Returns null when it is within the budget, or how long to wait.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="nowUtc">Current time (UTC).</param>
        /// <returns>Null, or the Retry-After interval.</returns>
        /// <exception cref="ArgumentNullException">The tenant id is missing.</exception>
        public TimeSpan? TryAcquire(string tenantId, DateTime nowUtc)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (!_Settings.Enabled) return null;
            TenantRequestWindow window = _Windows.GetOrAdd(tenantId, _ => new TenantRequestWindow());
            lock (window)
            {
                if (nowUtc - window.StartUtc >= TimeSpan.FromMinutes(1))
                {
                    window.StartUtc = nowUtc;
                    window.Count = 0;
                }
                if (window.Count >= _Settings.RequestsPerMinute)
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
