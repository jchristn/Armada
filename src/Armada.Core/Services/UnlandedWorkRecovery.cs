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
                case RecoveryCauseEnum.RemoteUnavailable: return _Settings.RemoteEmployees.MaxRecoveries;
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
                case RecoveryCauseEnum.RemoteUnavailable: return mission.RemoteUnavailableRecoveries;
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
                case RecoveryCauseEnum.RemoteUnavailable: mission.RemoteUnavailableRecoveries++; break;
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
        /// <param name="admission">Whether a freeze holds the stage. A site that passes <see cref="RecoveryAdmissionStateEnum.Frozen"/>
        /// carries out <see cref="WorkRecoveryActionEnum.HoldWhileFrozen"/>.</param>
        /// <returns>The verdict.</returns>
        /// <exception cref="ArgumentNullException">Thrown when mission is null.</exception>
        /// <exception cref="InvalidOperationException">Thrown when the mission's status is not one the table covers.</exception>
        public WorkRecoveryVerdict Decide(Mission mission, RecoveryCauseEnum cause, LandingModeEnum landingMode = LandingModeEnum.MergeAndPush, string? history = null,
            RecoveryAdmissionStateEnum admission = RecoveryAdmissionStateEnum.Open)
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
                DutyKind = RecoveryDecisionTable.KindOf(DutyResolver.Of(mission)),
                Admission = admission,
                Workspace = mission.WorkspaceKind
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
        /// Decide what to do about a WorkProduced mission whose landing was lost (an Admiral restart cuts it off). The
        /// restart allowance applies, and so does the per-landing cap (<see cref="ArmadaSettings.MergeQueueRequeueLimit"/>
        /// runs of the same landing); whichever is used up first holds the work for a person.
        /// </summary>
        /// <param name="mission">The mission.</param>
        /// <param name="landingMode">The landing mode that applies to it.</param>
        /// <param name="landingRuns">Times this landing was already run again or requeued.</param>
        /// <returns>The verdict.</returns>
        /// <exception cref="ArgumentNullException">Thrown when mission is null.</exception>
        /// <exception cref="InvalidOperationException">Thrown when the mission's status is not one the table covers.</exception>
        public WorkRecoveryVerdict DecideLostLanding(Mission mission, LandingModeEnum landingMode, int landingRuns)
        {
            ArgumentNullException.ThrowIfNull(mission);
            WorkRecoveryVerdict verdict = Decide(mission, RecoveryCauseEnum.AdmiralRestart, landingMode);
            int runLimit = _Settings.MergeQueueRequeueLimit;
            string? reason = verdict.Reason;
            if (verdict.Action == WorkRecoveryActionEnum.ResumeLanding && landingRuns >= runLimit)
            {
                RecoveryTableKey key = new RecoveryTableKey
                {
                    Status = verdict.Key.Status, LandingMode = landingMode, Cause = RecoveryCauseEnum.AdmiralRestart,
                    Budget = RecoveryBudgetStateEnum.Exhausted, DutyKind = verdict.Key.DutyKind, Workspace = verdict.Key.Workspace
                };
                RecoveryTableRow held = RecoveryDecisionTable.Find(key);
                reason = "The landing did not finish and was not run again: landing runs used up ("
                    + landingRuns.ToString(CultureInfo.InvariantCulture) + " of " + runLimit.ToString(CultureInfo.InvariantCulture)
                    + ", MergeQueueRequeueLimit). Inspect the preserved branch and retry landing.";
                // The reason names landing runs, not a cause, so every cause the mission spent is listed.
                string others = Recoveries(mission, null);
                if (others.Length > 0) reason += " " + others;
                verdict = new WorkRecoveryVerdict(key, held, landingRuns, runLimit, null);
            }
            if (reason != null) reason = reason.Replace("The landing did not finish", "The " + landingMode + " landing did not finish", StringComparison.Ordinal);
            return new WorkRecoveryVerdict(verdict.Key, verdict.Row, verdict.Used, verdict.Limit, reason);
        }

        /// <summary>
        /// Decide what an overrunning stage does (R17-4.5, decision D2). <c>WarnOnly</c> keeps it running; <c>Fail</c> fails
        /// it; <c>RerouteThenTierUp</c> reroutes to another eligible captain, else tiers up one tier when the employee
        /// allows, else holds it for a person. A reroute spends no recovery allowance: its first-response timeouts were
        /// already counted where they happened, so nothing is counted twice.
        /// </summary>
        /// <param name="mission">The stage.</param>
        /// <param name="settings">Its effective time settings.</param>
        /// <param name="trigger">What made it overrun.</param>
        /// <param name="options">Where it could go.</param>
        /// <param name="canTierUp">Whether a tier-up is available (employee allows, a stronger captain exists).</param>
        /// <param name="utcNow">Current time, for the elapsed time in the reason.</param>
        /// <returns>The verdict.</returns>
        /// <exception cref="ArgumentNullException">Thrown when mission, settings or options is null.</exception>
        public StageOverrunVerdict DecideOverrun(Mission mission, StageTimeSettings settings, StageOverrunTriggerEnum trigger, StageRerouteOptions options, bool canTierUp, DateTime utcNow)
        {
            ArgumentNullException.ThrowIfNull(mission);
            ArgumentNullException.ThrowIfNull(settings);
            ArgumentNullException.ThrowIfNull(options);
            StageOverrunVerdict verdict = new StageOverrunVerdict { Trigger = trigger, Settings = settings, Reason = OverrunReason(mission, settings, trigger, utcNow), ElapsedMinutes = (int)Math.Floor(mission.StageElapsed(utcNow).TotalMinutes) };
            // AG-8.13: a release stage that ran over may have published, so no other captain takes it up. The same holds for an
            // Operate stage, whose commands may have taken effect.
            bool once = RecoveryDecisionTable.KindOf(DutyResolver.Of(mission)) is RecoveryDutyKindEnum.Release or RecoveryDutyKindEnum.Operate;
            switch (once && settings.OverrunAction != StageOverrunActionEnum.WarnOnly ? StageOverrunActionEnum.Fail : settings.OverrunAction)
            {
                case StageOverrunActionEnum.WarnOnly:
                    verdict.Action = WorkRecoveryActionEnum.NoAction;
                    break;
                case StageOverrunActionEnum.Fail:
                    verdict.Action = WorkRecoveryActionEnum.Fail;
                    break;
                default:
                    if (!options.Strict && options.AlternativeEligible) verdict.Action = WorkRecoveryActionEnum.Reroute;
                    else if (canTierUp) verdict.Action = WorkRecoveryActionEnum.TierUp;
                    else verdict.Action = WorkRecoveryActionEnum.HoldForPerson;
                    break;
            }
            return verdict;
        }

        /// <summary>
        /// The overrun reason, for example "no first response in 300 s, 2 times" or "over its 20 min budget (Stage) after
        /// 21 min".
        /// </summary>
        /// <param name="mission">The stage.</param>
        /// <param name="settings">Its effective time settings.</param>
        /// <param name="trigger">What made it overrun.</param>
        /// <param name="utcNow">Current time.</param>
        /// <returns>The reason.</returns>
        /// <exception cref="ArgumentNullException">Thrown when mission or settings is null.</exception>
        public string OverrunReason(Mission mission, StageTimeSettings settings, StageOverrunTriggerEnum trigger, DateTime utcNow)
        {
            ArgumentNullException.ThrowIfNull(mission);
            ArgumentNullException.ThrowIfNull(settings);
            if (trigger == StageOverrunTriggerEnum.FirstResponse)
            {
                int seconds = (settings.FirstResponseTimeoutMs ?? 0) / 1000;
                int times = Math.Max(mission.FirstResponseTimeouts, 1);
                return "no first response in " + seconds.ToString(CultureInfo.InvariantCulture) + " s, " + times.ToString(CultureInfo.InvariantCulture)
                    + (times == 1 ? " time" : " times");
            }
            int elapsed = (int)Math.Floor(mission.StageElapsed(utcNow).TotalMinutes);
            return "over its " + (settings.StageBudgetMinutes ?? 0).ToString(CultureInfo.InvariantCulture) + " min budget (" + settings.StageBudgetSource
                + ") after " + elapsed.ToString(CultureInfo.InvariantCulture) + " min";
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
            return Recoveries(mission, except);
        }

        #endregion

        #region Private-Methods

        private string Recoveries(Mission mission, RecoveryCauseEnum? except)
        {
            List<string> parts = new List<string>();
            foreach (RecoveryCauseEnum cause in _Causes)
            {
                if (except.HasValue && cause == except.Value) continue;
                int used = Used(mission, cause);
                if (used <= 0) continue;
                parts.Add(RecoveryDecisionTable.CauseLabel(cause) + ": " + used.ToString(CultureInfo.InvariantCulture) + " of " + Limit(cause).ToString(CultureInfo.InvariantCulture) + ".");
            }
            return String.Join(" ", parts);
        }

        #endregion
    }
}
