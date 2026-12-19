namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Runtime.CompilerServices;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The one place that writes workflow profiles, one write at a time per database, so that a scope has one default also
    /// when two are saved at once.
    /// </summary>
    public static class WorkflowProfileDefaults
    {
        #region Private-Members

        private const int _MaxPeers = 1000;
        private static readonly ConditionalWeakTable<DatabaseDriver, SemaphoreSlim> _Gates = new ConditionalWeakTable<DatabaseDriver, SemaphoreSlim>();

        #endregion

        #region Public-Methods

        /// <summary>
        /// Store a profile. When it is the default, the other profiles at its scope stop being it.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="profile">The profile.</param>
        /// <param name="create">True to create it, false to update the stored one.</param>
        /// <param name="needed">Checked when nothing else can write any more; false stores nothing. Null to store in any case.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The stored profile, or null when it was not needed.</returns>
        /// <exception cref="ArgumentNullException">Thrown when database or profile is null.</exception>
        public static async Task<WorkflowProfile?> SaveAsync(DatabaseDriver database, WorkflowProfile profile, bool create, Func<Task<bool>>? needed = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            ArgumentNullException.ThrowIfNull(profile);
            SemaphoreSlim gate = _Gates.GetValue(database, _ => new SemaphoreSlim(1, 1));
            await gate.WaitAsync(token).ConfigureAwait(false);
            try
            {
                if (needed != null && !await needed().ConfigureAwait(false)) return null;
                if (profile.IsDefault) await ClearOthersAsync(database, profile, token).ConfigureAwait(false);
                return create ? await database.WorkflowProfiles.CreateAsync(profile, token).ConfigureAwait(false) : await database.WorkflowProfiles.UpdateAsync(profile, token).ConfigureAwait(false);
            }
            finally
            {
                gate.Release();
            }
        }

        /// <summary>
        /// The active defaults that share a scope with another one, which an older release could store. In each group the
        /// first is the one Armada uses; saving it as the default clears the others.
        /// </summary>
        /// <param name="profiles">Profiles.</param>
        /// <returns>The groups; empty when every scope has one default at most.</returns>
        /// <exception cref="ArgumentNullException">Thrown when profiles is null.</exception>
        public static List<List<WorkflowProfile>> Duplicates(IEnumerable<WorkflowProfile> profiles)
        {
            ArgumentNullException.ThrowIfNull(profiles);
            return profiles.Where(p => p.IsDefault && p.Active)
                .GroupBy(p => String.Join("|", p.TenantId, p.Scope, p.Scope == WorkflowProfileScopeEnum.Fleet ? p.FleetId : p.Scope == WorkflowProfileScopeEnum.Vessel ? p.VesselId : ""), StringComparer.Ordinal)
                .Where(g => g.Count() > 1)
                .Select(g => g.OrderByDescending(p => p.LastUpdateUtc).ThenBy(p => p.Id, StringComparer.Ordinal).ToList())
                .ToList();
        }

        #endregion

        #region Private-Methods

        private static async Task ClearOthersAsync(DatabaseDriver database, WorkflowProfile profile, CancellationToken token)
        {
            WorkflowProfileQuery query = new WorkflowProfileQuery { TenantId = profile.TenantId, Scope = profile.Scope, MaxResults = _MaxPeers };
            if (profile.Scope == WorkflowProfileScopeEnum.Fleet) query.FleetId = profile.FleetId;
            if (profile.Scope == WorkflowProfileScopeEnum.Vessel) query.VesselId = profile.VesselId;
            List<WorkflowProfile> peers = await database.WorkflowProfiles.EnumerateAllAsync(query, token).ConfigureAwait(false);
            foreach (WorkflowProfile peer in peers.Where(item => item.IsDefault && !String.Equals(item.Id, profile.Id, StringComparison.Ordinal)))
            {
                peer.IsDefault = false;
                await database.WorkflowProfiles.UpdateAsync(peer, token).ConfigureAwait(false);
            }
        }

        #endregion
    }
}
