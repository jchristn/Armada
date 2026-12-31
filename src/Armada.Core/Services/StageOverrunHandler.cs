namespace Armada.Core.Services
{
    using System;
    using System.Collections.Concurrent;
    using System.IO;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Localization;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Carries out what the recovery owner decided for a stage that overran its time (R17-4.4, R17-4.5, R17-4.6): the
    /// health loop asks it about a running stage's budget, the process exit handler about a first-response timeout.
    /// A reroute keeps the work (committed to the stage's branch), excludes the slow captain for this stage and requeues
    /// it; a tier-up goes through <see cref="MissionTierUpService"/>; a hold leaves the stage Blocked for a person.
    /// </summary>
    internal sealed class StageOverrunHandler
    {
        #region Internal-Members

        internal const string OverBudgetEvent = "mission.stage_over_budget";
        internal const string ReroutedEvent = "mission.stage_rerouted";
        internal const string TieredUpEvent = "mission.stage_tiered_up_for_time";

        // The reason prefix of a stage held for a person; the blocker explainer (Phase 6) reads the failure kind, not this.
        internal const string HeldReasonPrefix = "Over budget: no other captain can take this stage";

        #endregion

        #region Private-Members

        private readonly string _Header = "[StageOverrunHandler] ";
        private readonly AdmiralService _Admiral;
        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;
        private readonly LoggingModule _Logging;
        private readonly IMissionService _Missions;
        private readonly ICaptainService _Captains;
        private readonly StageTimeLookup _Lookup;

        // A WarnOnly overrun is announced once per stage and segment start, not on every health check.
        private readonly ConcurrentDictionary<string, DateTime> _Warned = new ConcurrentDictionary<string, DateTime>(StringComparer.Ordinal);

        private static readonly JsonSerializerOptions _PayloadOptions = new JsonSerializerOptions { WriteIndented = false };

        #endregion

        #region Constructors-and-Factories

        internal StageOverrunHandler(AdmiralService admiral)
        {
            _Admiral = admiral ?? throw new ArgumentNullException(nameof(admiral));
            _Database = admiral.Database;
            _Settings = admiral.Settings;
            _Logging = admiral.Logging;
            _Missions = admiral.Missions;
            _Captains = admiral.Captains;
            _Lookup = new StageTimeLookup(_Database, _Settings, _Logging);
        }

        #endregion

        #region Internal-Methods

        /// <summary>
        /// Health loop (R17-4.4): when a running stage used its budget, stop its process and carry out the overrun action.
        /// </summary>
        /// <returns>True when the stage no longer runs on this captain (rerouted, tiered up, held or failed).</returns>
        internal async Task<bool> CheckBudgetAsync(Captain captain, Mission mission, StageTimeSettings settings, CancellationToken token)
        {
            if (captain == null) throw new ArgumentNullException(nameof(captain));
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            if (!StageBudgetClock.IsRunning(mission.Status)) return false;
            DateTime now = _Admiral.UtcNow();
            if (!StageBudgetClock.IsOverBudget(mission, settings, now)) return false;
            return await OverrunAsync(captain, mission, settings, StageOverrunTriggerEnum.Budget, true, new StageAttemptCapture(), token).ConfigureAwait(false);
        }

        /// <summary>
        /// Resolve a running stage's effective time settings.
        /// </summary>
        internal Task<StageTimeSettings> ResolveAsync(Captain captain, Mission mission, CancellationToken token)
        {
            return _Lookup.ResolveAsync(mission, captain, token);
        }

        /// <summary>
        /// Minutes the stall path waits for an API captain's first output when it has a first-response timeout of its own:
        /// one minute past that timeout, so the runtime reports it first. Zero for other runtimes or when none is set.
        /// </summary>
        internal static int FirstResponseWaitMinutes(Captain captain, StageTimeSettings? settings)
        {
            if (captain == null || settings?.FirstResponseTimeoutMs == null || captain.Runtime != AgentRuntimeEnum.ApiEndpoint) return 0;
            return (int)Math.Ceiling(settings.FirstResponseTimeoutMs.Value / 60000.0) + 1;
        }

        /// <summary>
        /// Process exit handler (R17-4.5): count a first-response timeout on this captain; at the configured count the
        /// stage overruns.
        /// </summary>
        /// <returns>True when the overrun took the stage off this captain; false to let ordinary exit handling continue.</returns>
        internal async Task<bool> HandleFirstResponseTimeoutAsync(Captain captain, Mission mission, StageAttemptCapture capture, CancellationToken token)
        {
            if (captain == null) throw new ArgumentNullException(nameof(captain));
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            mission.FirstResponseTimeouts++;
            if (!await _Database.Missions.TryUpdateIfStatusAsync(mission, new MissionStatusEnum[] { mission.Status }, token).ConfigureAwait(false)) return false;
            StageTimeSettings settings = await _Lookup.ResolveAsync(mission, captain, token).ConfigureAwait(false);
            if (mission.FirstResponseTimeouts < _Settings.FirstResponseTimeoutsPerOverrun)
            {
                _Logging.Info(_Header + "mission " + mission.Id + ": first-response timeout " + mission.FirstResponseTimeouts + " of "
                    + _Settings.FirstResponseTimeoutsPerOverrun + " on captain " + captain.Id);
                return false;
            }
            return await OverrunAsync(captain, mission, settings, StageOverrunTriggerEnum.FirstResponse, false, capture ?? new StageAttemptCapture(), token).ConfigureAwait(false);
        }

        /// <summary>
        /// Continue a budget overrun whose process stop was confirmed late (a Harbor that was unreachable).
        /// </summary>
        internal async Task ContinueAfterConfirmedStopAsync(Captain captain, Mission mission, CancellationToken token)
        {
            StageTimeSettings settings = await _Lookup.ResolveAsync(mission, captain, token).ConfigureAwait(false);
            await OverrunAsync(captain, mission, settings, StageOverrunTriggerEnum.Budget, false, new StageAttemptCapture(), token).ConfigureAwait(false);
        }

        #endregion

        #region Private-Methods

        private async Task<bool> OverrunAsync(Captain captain, Mission mission, StageTimeSettings settings, StageOverrunTriggerEnum trigger, bool stopProcess,
            StageAttemptCapture capture, CancellationToken token)
        {
            DateTime now = _Admiral.UtcNow();
            StageRerouteOptions options = settings.OverrunAction == StageOverrunActionEnum.RerouteThenTierUp
                ? await _Missions.EvaluateRerouteAsync(mission, captain.Id, token).ConfigureAwait(false)
                : new StageRerouteOptions();
            bool canTierUp = settings.OverrunAction == StageOverrunActionEnum.RerouteThenTierUp && !options.AlternativeEligible
                && await _Missions.ChooseTierUpAsync(mission, captain.Id, token).ConfigureAwait(false) != null;
            StageOverrunVerdict verdict = _Admiral.WorkRecovery.DecideOverrun(mission, settings, trigger, options, canTierUp, now);

            // Asked before the stop, while the command that hung still runs.
            string? work = trigger == StageOverrunTriggerEnum.Budget && captain.ProcessId.HasValue ? _Admiral.Processes?.DescribeRunningWork(captain.ProcessId.Value) : null;
            if (work != null) verdict.Reason += ", " + work;

            if (verdict.Action == WorkRecoveryActionEnum.NoAction)
            {
                string key = mission.Id + "|" + trigger;
                DateTime segment = mission.StageSegmentStartedUtc ?? DateTime.MinValue;
                if (_Warned.TryGetValue(key, out DateTime warned) && warned == segment) return false;
                _Warned[key] = segment;
                await EmitAsync(OverBudgetEvent, "Stage over its time (" + verdict.Reason + "); continuing (WarnOnly): " + mission.Title, captain, mission, verdict, null, now, token).ConfigureAwait(false);
                Notify(mission, captain, verdict);
                return false;
            }

            if (stopProcess && !await StopAsync(captain, mission, token).ConfigureAwait(false)) return true;
            await EmitAsync(OverBudgetEvent, "Stage over its time (" + verdict.Reason + "): " + mission.Title, captain, mission, verdict, null, now, token).ConfigureAwait(false);

            switch (verdict.Action)
            {
                case WorkRecoveryActionEnum.Fail:
                    await _Admiral.ProcessExits.HandleTerminalProcessExitFailureAsync(captain, mission, mission.Id, "Stage over its time: " + verdict.Reason + (RecoveryDecisionTable.RunsOnce(mission) ? ". It was not run again: " + RecoveryDecisionTable.RunsOnceReason : ""),
                        RuntimeFailureKindEnum.TaskFailure, token, missionFailureKind: MissionFailureKindEnum.MaxRuntimeExceeded, step: BlackBoxStepEnum.MaxRuntime).ConfigureAwait(false);
                    ArmadaMetrics.MissionRuntimeExceeded.Add(1);
                    Notify(mission, captain, verdict);
                    return true;

                case WorkRecoveryActionEnum.Reroute:
                    if (await RerouteAsync(captain, mission, verdict, options, now, token).ConfigureAwait(false)) return true;
                    break;

                case WorkRecoveryActionEnum.TierUp:
                    if (await TierUpAsync(captain, mission, verdict, capture, now, token).ConfigureAwait(false)) return true;
                    break;
            }

            await HoldAsync(captain, mission, verdict, now, token).ConfigureAwait(false);
            return true;
        }

        private async Task<bool> StopAsync(Captain captain, Mission mission, CancellationToken token)
        {
            if (!captain.ProcessId.HasValue) return true;
            if (_Captains.OnStopAgent == null)
            {
                await _Admiral.LinkMonitor.RecordUnconfirmedStopAsync(captain, mission, CaptainStopPurposeEnum.StageOverrun, null, token).ConfigureAwait(false);
                return false;
            }
            try
            {
                await _Captains.OnStopAgent.Invoke(captain).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
            {
                await _Admiral.LinkMonitor.RecordUnconfirmedStopAsync(captain, mission, CaptainStopPurposeEnum.StageOverrun, ex, token).ConfigureAwait(false);
                return false;
            }
            await _Admiral.CaptainHealth.SettleConfirmedStopAsync(captain, mission, token).ConfigureAwait(false);
            return true;
        }

        private async Task<bool> RerouteAsync(Captain captain, Mission mission, StageOverrunVerdict verdict, StageRerouteOptions options, DateTime now, CancellationToken token)
        {
            // Keep the work so far on the stage's branch before the dock goes; the next captain starts from it.
            Dock? dock = String.IsNullOrEmpty(mission.DockId) ? null : await _Database.Docks.ReadAsync(mission.DockId!, token).ConfigureAwait(false);
            if (dock != null)
            {
                try
                {
                    await _Missions.CommitDockWorkAsync(mission, captain, dock, token).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is InvalidOperationException || ex is IOException || ex is TimeoutException)
                {
                    _Logging.Warn(_Header + "could not commit mission " + mission.Id + "'s work before rerouting: " + ex.Message);
                }
            }

            await _Database.Missions.AddCaptainExclusionAsync(mission.Id, captain.Id, verdict.Reason, token).ConfigureAwait(false);
            MissionStatusEnum observed = mission.Status;
            DateTime version = mission.LastUpdateUtc;
            MissionNotes.Set(mission, MissionNoteKindEnum.Resume, "A previous attempt at this stage on captain " + captain.Name + " was stopped: "
                + verdict.Reason + ". Its committed work is on this branch; continue from it rather than starting over.");
            mission.StageReroutes++;
            mission.FirstResponseTimeouts = 0;
            int elapsedMinutes = ElapsedMinutes(mission, now);
            StartFreshBudget(mission);
            if (String.Equals(mission.RequestedCaptainId, captain.Id, StringComparison.Ordinal)) mission.RequestedCaptainId = null;
            string? dockId = mission.DockId;
            mission.CaptainId = null;
            mission.DockId = null;
            mission.ProcessId = null;
            mission.FailureReason = null;
            mission.FailureKind = null;
            mission.StartedUtc = null;
            mission.CompletedUtc = null;
            mission.AgentOutput = null;
            MissionTransitionRequest requeue = new MissionTransitionRequest { To = MissionStatusEnum.Pending, ExpectedLastUpdateUtc = version };
            requeue.AllowedFrom.Add(observed);
            if (!await _Admiral.Transitions.TryTransitionAsync(mission, requeue, token).ConfigureAwait(false))
            {
                _Logging.Warn(_Header + "mission " + mission.Id + " left " + observed + " while it was rerouted for time; keeping the newer state");
                return true;
            }

            await ReclaimAsync(captain, mission, dockId, token).ConfigureAwait(false);
            await _Captains.ReleaseAsync(captain, token).ConfigureAwait(false);
            _Logging.Warn(_Header + "mission " + mission.Id + " rerouted away from captain " + captain.Id + ": " + verdict.Reason);
            await EmitAsync(ReroutedEvent, "Rerouted from " + captain.Name + ": " + verdict.Reason + ": " + mission.Title, captain, mission, verdict, options.AlternativeCaptainName, now, token, elapsedMinutes).ConfigureAwait(false);
            Notify(mission, captain, verdict);
            _Admiral.RequestDispatch();
            return true;
        }

        private async Task<bool> TierUpAsync(Captain captain, Mission mission, StageOverrunVerdict verdict, StageAttemptCapture capture, DateTime now, CancellationToken token)
        {
            TierUpMemory memory = new TierUpMemory("Stage over its time: " + verdict.Reason, BlackBoxStepEnum.MaxRuntime, MissionFailureKindEnum.MaxRuntimeExceeded);
            mission.FirstResponseTimeouts = 0;
            int elapsedMinutes = ElapsedMinutes(mission, now);
            long elapsedMs = mission.StageElapsedMs;
            DateTime? segmentStarted = mission.StageSegmentStartedUtc;
            StartFreshBudget(mission);
            if (!await _Admiral.ProcessExits.TryTierUpAsync(captain, mission, memory, capture, token).ConfigureAwait(false))
            {
                // Nothing to tier up to: the stage is held with the time it used.
                mission.StageElapsedMs = elapsedMs;
                mission.StageSegmentStartedUtc = segmentStarted;
                return false;
            }
            Mission? tieredUp = await _Database.Missions.ReadAsync(mission.Id, token).ConfigureAwait(false);
            string? toName = null;
            if (!String.IsNullOrEmpty(tieredUp?.RequestedCaptainId))
                toName = (await _Database.Captains.ReadAsync(tieredUp!.RequestedCaptainId!, token).ConfigureAwait(false))?.Name;
            await EmitAsync(TieredUpEvent, "Tiered up for time from " + captain.Name + ": " + verdict.Reason + ": " + mission.Title, captain, tieredUp ?? mission, verdict, toName, now, token, elapsedMinutes).ConfigureAwait(false);
            _Admiral.RequestDispatch();
            return true;
        }

        private async Task HoldAsync(Captain captain, Mission mission, StageOverrunVerdict verdict, DateTime now, CancellationToken token)
        {
            // The stage goes back to Pending (its work committed by the dock reclaim) and is held Blocked until a person
            // extends the budget, chooses a captain, or cancels. Restarting it is the operator's Blocked -> Pending.
            MissionStatusEnum observed = mission.Status;
            string? dockId = mission.DockId;
            mission.ProcessId = null;
            mission.CaptainId = null;
            mission.DockId = null;
            mission.StartedUtc = null;
            mission.FirstResponseTimeouts = 0;
            if (!await _Admiral.Transitions.TryTransitionAsync(mission, new[] { observed }, MissionStatusEnum.Pending, null, token).ConfigureAwait(false)) return;
            await ReclaimAsync(captain, mission, dockId, token).ConfigureAwait(false);
            await _Captains.ReleaseAsync(captain, token).ConfigureAwait(false);
            mission.FailureKind = MissionFailureKindEnum.MaxRuntimeExceeded;
            mission.FailureReason = HeldReasonPrefix + " (" + verdict.Reason + "). Extend the budget, choose a captain, or cancel; restart the stage to continue.";
            if (!await _Admiral.Transitions.TryTransitionAsync(mission, new[] { MissionStatusEnum.Pending }, MissionStatusEnum.Blocked, null, token).ConfigureAwait(false))
            {
                _Logging.Warn(_Header + "mission " + mission.Id + " was dispatched again before it could be held for a person");
                return;
            }
            _Logging.Warn(_Header + "mission " + mission.Id + " held for a person: " + verdict.Reason);
            Notify(mission, captain, verdict);
        }

        // The mission no longer points at the dock once requeued, so the dock is reclaimed through a copy that still does;
        // a refused reclaim (unlanded work under lease) leaves the dock in place, as for a tier-up.
        private async Task ReclaimAsync(Captain captain, Mission mission, string? dockId, CancellationToken token)
        {
            if (String.IsNullOrEmpty(dockId)) return;
            Mission holder = mission.AdmissionView();
            holder.DockId = dockId;
            await _Admiral.Recovery.ReclaimDockAsync(captain, holder, token).ConfigureAwait(false);
        }

        // A reroute or tier-up for time gives the next captain the stage's full budget: the clock covers one captain's
        // attempt (and its relaunches), so a stage that used its budget on one captain is not over budget on the next the
        // moment it starts. Clearing the open segment first keeps the requeue's transition from adding it back.
        private static void StartFreshBudget(Mission mission)
        {
            mission.StageSegmentStartedUtc = null;
            mission.StageElapsedMs = 0;
        }

        private static int ElapsedMinutes(Mission mission, DateTime now)
        {
            return (int)Math.Floor(mission.StageElapsed(now).TotalMinutes);
        }

        private async Task EmitAsync(string eventType, string message, Captain captain, Mission mission, StageOverrunVerdict verdict, string? toCaptainName, DateTime now, CancellationToken token,
            int? elapsedMinutes = null)
        {
            StageTimeEventPayload payload = new StageTimeEventPayload
            {
                Trigger = verdict.Trigger,
                Action = verdict.Action,
                Reason = verdict.Reason,
                FirstResponseTimeoutMs = verdict.Settings.FirstResponseTimeoutMs,
                FirstResponseTimeoutSource = verdict.Settings.FirstResponseTimeoutSource,
                StageBudgetMinutes = verdict.Settings.StageBudgetMinutes,
                StageBudgetSource = verdict.Settings.StageBudgetSource,
                OverrunAction = verdict.Settings.OverrunAction,
                OverrunActionSource = verdict.Settings.OverrunActionSource,
                ElapsedMinutes = elapsedMinutes ?? ElapsedMinutes(mission, now),
                FirstResponseTimeouts = verdict.Trigger == StageOverrunTriggerEnum.FirstResponse ? Math.Max(1, _Settings.FirstResponseTimeoutsPerOverrun) : mission.FirstResponseTimeouts,
                FromCaptainId = captain.Id,
                FromCaptainName = captain.Name,
                ToCaptainName = toCaptainName
            };
            await _Admiral.EmitEventAsync(eventType, message, entityType: "mission", entityId: mission.Id, captainId: captain.Id, missionId: mission.Id,
                vesselId: mission.VesselId, voyageId: mission.VoyageId, token: token, tenantId: mission.TenantId, userId: mission.UserId,
                payload: JsonSerializer.Serialize(payload, _PayloadOptions)).ConfigureAwait(false);
        }

        private void Notify(Mission mission, Captain captain, StageOverrunVerdict verdict)
        {
            try
            {
                _Admiral.Notifications?.StageTimeOverrun(mission, StageOverrunMessages.Title(verdict.Action), StageOverrunMessages.Body(verdict, mission.Title, captain.Name));
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "stage time notification for mission " + mission.Id + " failed: " + ex.Message);
            }
        }

        private static string Quote(string? text)
        {
            return "\"" + (text ?? "") + "\"";
        }

        #endregion
    }
}
