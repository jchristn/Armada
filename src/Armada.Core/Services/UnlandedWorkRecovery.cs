namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;

    /// <summary>
    /// The single owner of recovery decisions for interrupted and unlanded work (R17-2.3). Every site that finds a
    /// stage stopped without a result, or work that is not landed, asks this class what to do; it evaluates
    /// <see cref="RecoveryDecisionTable"/> against the mission's allowance for the cause, and the site only carries the
    /// action out. Each cause spends only its own allowance (R17-2.4, R17-2.5), and failure reasons name the cause that
    /// ran out with the mission's other recoveries (R17-2.6).
    /// </summary>
    public sealed class UnlandedWorkRecovery
    {
        #region Private-Members

        private readonly ArmadaSettings _Settings;

        private static readonly RecoveryCauseEnum[] _Causes = Enum.GetValues<RecoveryCauseEnum>();

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="settings">Settings holding the allowance of each cause.</param>
        /// <exception cref="ArgumentNullException">Thrown when settings is null.</exception>
        public UnlandedWorkRecovery(ArmadaSettings settings)
        {
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The allowance for a cause. Model timeouts and host losses relaunch the same captain, so they are also capped
        /// by <see cref="ArmadaSettings.MaxRecoveryAttempts"/>, the overall relaunch cap of one captain on one mission.
        /// </summary>
        /// <param name="cause">The cause.</param>
        /// <returns>The limit.</returns>
        public int Limit(RecoveryCauseEnum cause)
        {
            switch (cause)
            {
                case RecoveryCauseEnum.ModelTimeout: return Math.Min(_Settings.MaxModelTimeoutRecoveries, _Settings.MaxRecoveryAttempts);
                case RecoveryCauseEnum.ProcessExit: return _Settings.MaxProcessExitRecoveries;
                case RecoveryCauseEnum.AdmiralRestart: return _Settings.MaxAdmiralRestartRecoveries;
                case RecoveryCauseEnum.HostLost: return Math.Min(_Settings.MaxHostLostRecoveries, _Settings.MaxRecoveryAttempts);
                case RecoveryCauseEnum.NoOp: return _Settings.MaxNoOpRedispatchAttempts;
                default: return 0;
            }
        }

        /// <summary>
        /// Recoveries a mission has spent on a cause.
        /// </summary>
        /// <param name="mission">The mission.</param>
        /// <param name="cause">The cause.</param>
        /// <returns>The count.</returns>
        /// <exception cref="ArgumentNullException">Thrown when mission is null.</exception>
        public static int Used(Mission mission, RecoveryCauseEnum cause)
        {
            ArgumentNullException.ThrowIfNull(mission);
            switch (cause)
            {
                case RecoveryCauseEnum.ModelTimeout: return mission.ModelTimeoutRecoveries;
                case RecoveryCauseEnum.ProcessExit: return mission.ProcessExitRecoveries;
                case RecoveryCauseEnum.AdmiralRestart: return mission.AdmiralRestartRecoveries;
                case RecoveryCauseEnum.HostLost: return mission.HostLostRecoveries;
                case RecoveryCauseEnum.NoOp: return mission.NoOpRedispatchAttempts;
                default: return 0;
            }
        }

        /// <summary>
        /// Count one recovery against a cause. The caller persists the mission with the action it carries out.
        /// </summary>
        /// <param name="mission">The mission.</param>
        /// <param name="cause">The cause.</param>
        /// <exception cref="ArgumentNullException">Thrown when mission is null.</exception>
        public static void Spend(Mission mission, RecoveryCauseEnum cause)
        {
            ArgumentNullException.ThrowIfNull(mission);
            switch (cause)
            {
                case RecoveryCauseEnum.ModelTimeout: mission.ModelTimeoutRecoveries++; break;
                case RecoveryCauseEnum.ProcessExit: mission.ProcessExitRecoveries++; break;
                case RecoveryCauseEnum.AdmiralRestart: mission.AdmiralRestartRecoveries++; break;
                case RecoveryCauseEnum.HostLost: mission.HostLostRecoveries++; break;
                case RecoveryCauseEnum.NoOp: mission.NoOpRedispatchAttempts++; break;
            }
        }

        /// <summary>
        /// Whether the mission has allowance left for a cause.
        /// </summary>
        /// <param name="mission">The mission.</param>
        /// <param name="cause">The cause.</param>
        /// <returns>True when recoveries spent on the cause are below its limit.</returns>
        /// <exception cref="ArgumentNullException">Thrown when mission is null.</exception>
        public bool HasAllowance(Mission mission, RecoveryCauseEnum cause)
        {
            return Used(mission, cause) < Limit(cause);
        }

        /// <summary>
        /// Decide what to do about a mission for a cause.
        /// </summary>
        /// <param name="mission">The mission.</param>
        /// <param name="cause">Why it stopped or lost its landing.</param>
        /// <param name="landingMode">The landing mode that applies to it.</param>
        /// <param name="history">What happened, for the reason (for example "first response over 300 s at 04:28"); optional.</param>
        /// <returns>The verdict.</returns>
        /// <exception cref="ArgumentNullException">Thrown when mission is null.</exception>
        /// <exception cref="InvalidOperationException">Thrown when the mission's status is not one the table covers.</exception>
        public WorkRecoveryVerdict Decide(Mission mission, RecoveryCauseEnum cause, LandingModeEnum landingMode = LandingModeEnum.MergeAndPush, string? history = null)
        {
            ArgumentNullException.ThrowIfNull(mission);
            int used = Used(mission, cause);
            int limit = Limit(cause);
            RecoveryTableKey key = new RecoveryTableKey
            {
                Status = mission.Status,
                LandingMode = landingMode,
                Cause = cause,
                Budget = used < limit ? RecoveryBudgetStateEnum.Within : RecoveryBudgetStateEnum.Exhausted,
                PersonaKind = RecoveryDecisionTable.PersonaKindOf(mission.Persona)
            };
            RecoveryTableRow row = RecoveryDecisionTable.Find(key);
            string? reason = RecoveryDecisionTable.RenderReason(row, cause, used, limit, String.IsNullOrWhiteSpace(history) ? null : ": " + history!.Trim());
            if (reason != null)
            {
                string others = OtherRecoveries(mission, cause);
                if (others.Length > 0) reason += " " + others;
            }
            return new WorkRecoveryVerdict(key, row, used, limit, reason);
        }

        /// <summary>
        /// The mission's recoveries for every cause other than one, for example "Admiral restarts: 1 of 5.", or empty.
        /// </summary>
        /// <param name="mission">The mission.</param>
        /// <param name="except">The cause to leave out.</param>
        /// <returns>The summary.</returns>
        /// <exception cref="ArgumentNullException">Thrown when mission is null.</exception>
        public string OtherRecoveries(Mission mission, RecoveryCauseEnum except)
        {
            ArgumentNullException.ThrowIfNull(mission);
            List<string> parts = new List<string>();
            foreach (RecoveryCauseEnum cause in _Causes)
            {
                if (cause == except) continue;
                int used = Used(mission, cause);
                if (used <= 0) continue;
                parts.Add(RecoveryDecisionTable.CauseLabel(cause) + ": " + used.ToString(CultureInfo.InvariantCulture) + " of " + Limit(cause).ToString(CultureInfo.InvariantCulture) + ".");
            }
            return String.Join(" ", parts);
        }

        #endregion
    }
}
