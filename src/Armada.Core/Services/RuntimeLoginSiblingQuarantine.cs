namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Protocol;

    /// <summary>
    /// When a captain bound to a runtime login hits its provider usage limit, the limit belongs to the login, not the
    /// captain: the login's other idle captains are quarantined with the same reset time, and captains on other logins (or
    /// on the host default login) are untouched. On Antigravity, whose limits are per model group, captains known to draw on another group are untouched too.
    /// Working siblings are never interrupted; they meet the limit themselves.
    /// Thread safe.
    /// </summary>
    public static class RuntimeLoginSiblingQuarantine
    {
        #region Public-Methods

        /// <summary>
        /// Quarantine the idle captains that share a login with the captain that hit the limit.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="source">The captain that hit the limit (already quarantined by the caller).</param>
        /// <param name="reason">Quarantine reason to record on each sibling.</param>
        /// <param name="untilUtc">When the quarantine ends (the provider reset time when known).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The siblings that were quarantined; empty when the captain has no login or tenant.</returns>
        /// <exception cref="ArgumentNullException">database, source or reason is null.</exception>
        public static async Task<List<Captain>> QuarantineAsync(DatabaseDriver database, Captain source, string reason, DateTime untilUtc, CancellationToken token = default)
        {
            if (database == null) throw new ArgumentNullException(nameof(database));
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (reason == null) throw new ArgumentNullException(nameof(reason));
            List<Captain> quarantined = new List<Captain>();
            if (String.IsNullOrEmpty(source.LoginId) || String.IsNullOrEmpty(source.TenantId)) return quarantined;

            string? group = AntigravityModelGroups.OfModel(source.Model);
            List<Captain> idle = await database.Captains.EnumerateByStateAsync(source.TenantId, CaptainStateEnum.Idle, token).ConfigureAwait(false);
            foreach (Captain sibling in idle)
            {
                token.ThrowIfCancellationRequested();
                if (String.Equals(sibling.Id, source.Id, StringComparison.Ordinal)) continue;
                if (!String.Equals(sibling.LoginId, source.LoginId, StringComparison.Ordinal) || sibling.Runtime != source.Runtime) continue;
                // An Antigravity account has separate limits per model group: a captain known to draw on a group other than the
                // one that was hit (or that may not be the one, when the source names no model) is untouched.
                if (source.Runtime == AgentRuntimeEnum.Antigravity && AntigravityModelGroups.OfModel(sibling.Model) is string other && other != group) continue;
                if (sibling.ActiveMissionCount > 0 || sibling.CurrentSessionId != null) continue;
                if (!await database.Captains.TryReserveAsync(source.TenantId, sibling.Id, CaptainStateEnum.Quarantined, token).ConfigureAwait(false)) continue;

                Captain? reserved = await database.Captains.ReadAsync(sibling.Id, token).ConfigureAwait(false);
                if (reserved == null) continue;
                reserved.QuarantineReason = reason;
                reserved.QuarantineUntilUtc = untilUtc;
                reserved.LastUpdateUtc = DateTime.UtcNow;
                await database.Captains.UpdateAsync(reserved, token).ConfigureAwait(false);
                quarantined.Add(reserved);
            }

            return quarantined;
        }

        #endregion
    }
}
