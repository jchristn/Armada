namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Models;

    /// <summary>
    /// Shared-use rules for one runtime login (ML-2.19). Any number of missions may run on a login at once, but sign-in,
    /// import, API key rotation, directory change and delete need the login to be idle. This guard decides that from the
    /// missions and captains the caller read; it does no I/O, so a service or the REST layer can call it before taking the
    /// host-side exclusive lease. Thread safe (stateless).
    /// </summary>
    public static class RuntimeLoginUseGuard
    {
        #region Public-Methods

        /// <summary>
        /// The ids of active missions (see <see cref="MissionStateMachine.IsActive"/>) assigned to captains bound to a login.
        /// </summary>
        /// <param name="loginId">Runtime login identifier.</param>
        /// <param name="captains">Captains to consider (any; only those bound to the login count).</param>
        /// <param name="missions">Missions to consider (any; only active missions of bound captains count).</param>
        /// <returns>Mission ids, in the order given; empty when the login is idle.</returns>
        /// <exception cref="ArgumentNullException">loginId is null or empty.</exception>
        public static List<string> RunningMissionIds(string loginId, IEnumerable<Captain>? captains, IEnumerable<Mission>? missions)
        {
            if (String.IsNullOrWhiteSpace(loginId)) throw new ArgumentNullException(nameof(loginId));
            List<string> ids = new List<string>();
            if (captains == null || missions == null) return ids;

            HashSet<string> bound = new HashSet<string>(
                captains.Where(c => c != null && String.Equals(c.LoginId, loginId, StringComparison.Ordinal)).Select(c => c.Id),
                StringComparer.Ordinal);
            if (bound.Count == 0) return ids;

            foreach (Mission mission in missions)
            {
                if (mission == null || String.IsNullOrEmpty(mission.CaptainId)) continue;
                if (!bound.Contains(mission.CaptainId!)) continue;
                if (!MissionStateMachine.IsActive(mission.Status)) continue;
                if (!ids.Contains(mission.Id)) ids.Add(mission.Id);
            }

            return ids;
        }

        /// <summary>
        /// Refuse an operation that needs the login to be idle when missions are running on it.
        /// </summary>
        /// <param name="loginId">Runtime login identifier.</param>
        /// <param name="operation">The operation, for example "delete" or "rotate API key".</param>
        /// <param name="captains">Captains to consider.</param>
        /// <param name="missions">Missions to consider.</param>
        /// <exception cref="ArgumentNullException">loginId is null or empty.</exception>
        /// <exception cref="RuntimeLoginBusyException">One or more missions are running on the login.</exception>
        public static void EnsureIdle(string loginId, string operation, IEnumerable<Captain>? captains, IEnumerable<Mission>? missions)
        {
            List<string> running = RunningMissionIds(loginId, captains, missions);
            if (running.Count > 0) throw new RuntimeLoginBusyException(loginId, operation, running);
        }

        #endregion
    }
}
