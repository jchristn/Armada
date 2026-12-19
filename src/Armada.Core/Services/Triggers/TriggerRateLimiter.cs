namespace Armada.Core.Services.Triggers
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Models;

    /// <summary>
    /// Counts the deliveries of each trigger, and in hosted mode of each tenant, in one-minute windows (AG-5.7, AG-5.16). A
    /// delivery over either count is RateLimited. The counts live in memory: a restart starts them again. Thread safe.
    /// </summary>
    public sealed class TriggerRateLimiter
    {
        #region Public-Members

        /// <summary>
        /// Deliveries a hosted tenant's triggers accept together per minute.
        /// </summary>
        public const int TenantPerMinute = 600;

        #endregion

        #region Private-Members

        private readonly TimeProvider _Time;
        private readonly object _Lock = new object();
        private readonly Dictionary<string, Window> _Windows = new Dictionary<string, Window>(StringComparer.Ordinal);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="time">Clock, or null for the system clock.</param>
        public TriggerRateLimiter(TimeProvider? time = null)
        {
            _Time = time ?? TimeProvider.System;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Count a delivery, unless the trigger or its tenant is over its rate.
        /// </summary>
        /// <param name="trigger">The trigger.</param>
        /// <param name="perTenant">True in hosted mode, where the tenant's triggers share one rate as well.</param>
        /// <returns>True when the delivery is inside both rates.</returns>
        /// <exception cref="ArgumentNullException">The trigger is null.</exception>
        public bool TryAcquire(Trigger trigger, bool perTenant)
        {
            ArgumentNullException.ThrowIfNull(trigger);
            long minute = _Time.GetUtcNow().ToUnixTimeSeconds() / 60;
            lock (_Lock)
            {
                if (_Windows.Count > 10000) Prune(minute);
                Window own = Get("t:" + trigger.Id, minute);
                Window? tenant = perTenant ? Get("n:" + trigger.TenantId, minute) : null;
                if (own.Count >= Math.Max(1, trigger.RatePerMinute)) return false;
                if (tenant != null && tenant.Count >= TenantPerMinute) return false;
                own.Count++;
                if (tenant != null) tenant.Count++;
                return true;
            }
        }

        #endregion

        #region Private-Methods

        private Window Get(string key, long minute)
        {
            if (!_Windows.TryGetValue(key, out Window? window) || window.Minute != minute)
            {
                window = new Window { Minute = minute };
                _Windows[key] = window;
            }

            return window;
        }

        private void Prune(long minute)
        {
            List<string> old = new List<string>();
            foreach (KeyValuePair<string, Window> pair in _Windows) if (pair.Value.Minute != minute) old.Add(pair.Key);
            foreach (string key in old) _Windows.Remove(key);
        }

        #endregion

        private sealed class Window
        {
            internal long Minute { get; set; }

            internal int Count { get; set; }
        }
    }
}
