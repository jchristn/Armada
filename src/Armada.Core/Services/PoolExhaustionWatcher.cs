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
    /// Writes <c>pool.exhausted</c> when a tenant has pending missions and no idle captain, once each time it becomes so, and
    /// <c>pool.recovered</c> when it ends (AG-5.17). An Event trigger on these replaces the PoolExhausted escalation rule.
    /// Runs in the Admiral's health pass. Thread safe.
    /// </summary>
    public sealed class PoolExhaustionWatcher
    {
        #region Public-Members

        /// <summary>
        /// The event written when the pool runs out.
        /// </summary>
        public const string ExhaustedEvent = "pool.exhausted";

        /// <summary>
        /// The event written when it has an idle captain again.
        /// </summary>
        public const string RecoveredEvent = "pool.recovered";

        #endregion

        #region Private-Members

        private readonly DatabaseDriver _Database;
        private readonly object _Lock = new object();
        private readonly HashSet<string> _Exhausted = new HashSet<string>(StringComparer.Ordinal);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <exception cref="ArgumentNullException">The database is null.</exception>
        public PoolExhaustionWatcher(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Look at the pool of each tenant and write an event where it ran out or recovered since the last look.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The number of events written.</returns>
        public async Task<int> ObserveAsync(CancellationToken token = default)
        {
            List<Mission> pending = await _Database.Missions.EnumerateByStatusAsync(MissionStatusEnum.Pending, token).ConfigureAwait(false);
            List<Captain> idle = pending.Count == 0 ? new List<Captain>() : await _Database.Captains.EnumerateByStateAsync(CaptainStateEnum.Idle, token).ConfigureAwait(false);
            Dictionary<string, int> waiting = pending.GroupBy(m => m.TenantId ?? "").ToDictionary(g => g.Key, g => g.Count(), StringComparer.Ordinal);
            HashSet<string> withIdle = new HashSet<string>(idle.Select(c => c.TenantId ?? ""), StringComparer.Ordinal);
            List<ArmadaEvent> events = new List<ArmadaEvent>();
            lock (_Lock)
            {
                foreach (KeyValuePair<string, int> tenant in waiting)
                {
                    if (withIdle.Contains(tenant.Key) || !_Exhausted.Add(tenant.Key)) continue;
                    events.Add(Event(ExhaustedEvent, tenant.Key, "No idle captain; " + tenant.Value + " mission(s) pending."));
                }

                foreach (string tenant in _Exhausted.ToList())
                {
                    if (waiting.ContainsKey(tenant) && !withIdle.Contains(tenant)) continue;
                    _Exhausted.Remove(tenant);
                    events.Add(Event(RecoveredEvent, tenant, waiting.ContainsKey(tenant) ? "A captain is idle again." : "No mission is pending."));
                }
            }

            foreach (ArmadaEvent armadaEvent in events) await _Database.Events.CreateAsync(armadaEvent, token).ConfigureAwait(false);
            return events.Count;
        }

        #endregion

        #region Private-Methods

        private static ArmadaEvent Event(string type, string tenantId, string message)
        {
            return new ArmadaEvent(type, message) { TenantId = tenantId.Length == 0 ? null : tenantId, EntityType = "pool", EntityId = "pool" };
        }

        #endregion
    }
}
