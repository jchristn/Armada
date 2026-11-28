namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Models;
    using SyslogLogging;

    /// <summary>
    /// The live caller of <see cref="CaptainService.ApplyUsageQuotaAsync"/>: after a capture commits, each member captain of
    /// the captured account (one runtime login, or the host default login) is evaluated with <see cref="UsageQuotaPolicy"/> and
    /// its quota-owned hold is set, extended or released. Because captures are per login, an exhausted login holds only the
    /// captains bound to it. Working captains are never interrupted. Thread safe.
    /// </summary>
    public class UsageQuotaApplier
    {
        #region Private-Members

        private readonly string _Header = "[UsageQuotaApplier] ";
        private readonly DatabaseDriver _Database;
        private readonly CaptainService _Captains;
        private readonly LoggingModule _Logging;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database, to read member captains.</param>
        /// <param name="captains">Captain service that applies quota decisions.</param>
        /// <param name="logging">Logging module.</param>
        /// <exception cref="ArgumentNullException">Any argument is null.</exception>
        public UsageQuotaApplier(DatabaseDriver database, CaptainService captains, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Captains = captains ?? throw new ArgumentNullException(nameof(captains));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Evaluate and apply one committed observation to the captains it was attributed to.
        /// </summary>
        /// <param name="memberCaptainIds">Captains the observation was attributed to.</param>
        /// <param name="observation">The committed observation.</param>
        /// <param name="effectiveIntervalSeconds">Effective capture interval of the group.</param>
        /// <param name="nowUtc">Current UTC time.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Number of captains whose hold changed (held, extended or released).</returns>
        /// <exception cref="ArgumentNullException">memberCaptainIds or observation is null.</exception>
        public async Task<int> ApplyAsync(IReadOnlyList<string> memberCaptainIds, UsageProbeResult observation, int effectiveIntervalSeconds, DateTime nowUtc, CancellationToken token = default)
        {
            if (memberCaptainIds == null) throw new ArgumentNullException(nameof(memberCaptainIds));
            if (observation == null) throw new ArgumentNullException(nameof(observation));
            int changed = 0;
            foreach (string captainId in memberCaptainIds)
            {
                token.ThrowIfCancellationRequested();
                if (String.IsNullOrWhiteSpace(captainId)) continue;
                Captain? captain = await _Database.Captains.ReadAsync(captainId, token).ConfigureAwait(false);
                if (captain == null) continue;
                UsageQuotaDecision decision = UsageQuotaPolicy.Evaluate(captain, observation, observation.AccountKey, effectiveIntervalSeconds, nowUtc);
                UsageQuotaOutcomeEnum outcome = await _Captains.ApplyUsageQuotaAsync(captain.Id, decision, token).ConfigureAwait(false);
                if (outcome == UsageQuotaOutcomeEnum.Held || outcome == UsageQuotaOutcomeEnum.Extended || outcome == UsageQuotaOutcomeEnum.Released)
                {
                    changed++;
                    _Logging.Info(_Header + "captain " + captain.Id + " quota " + outcome + " from a " + observation.Status + " observation");
                }
            }

            return changed;
        }

        #endregion
    }
}
