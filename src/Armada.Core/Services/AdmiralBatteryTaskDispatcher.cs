namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using SyslogLogging;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Real battery dispatch: one voyage on the fixture vessel under the built-in ModelEvaluation pipeline with the
    /// task's employee, pinned to the captain for every stage (strict) and landing mode None, so the work stays in its
    /// dock for grading. It then polls the mission until it finishes (WorkProduced, Review, Complete, Failed,
    /// LandingFailed, Cancelled or Blocked) or the timeout passes, which cancels it.
    /// </summary>
    public class AdmiralBatteryTaskDispatcher : IBatteryTaskDispatcher
    {
        #region Public-Members

        /// <summary>
        /// Mission statuses after which a battery task is graded.
        /// </summary>
        public static readonly IReadOnlyList<MissionStatusEnum> FinishedStatuses = new List<MissionStatusEnum>
        {
            MissionStatusEnum.WorkProduced, MissionStatusEnum.Review, MissionStatusEnum.Complete, MissionStatusEnum.Failed,
            MissionStatusEnum.LandingFailed, MissionStatusEnum.Cancelled, MissionStatusEnum.Blocked
        };

        /// <summary>
        /// Resolves the host of a mission's dock (set by the server; null means the Admiral's machine).
        /// </summary>
        public DockHostResolver? DockHosts { get; set; } = null;

        /// <summary>
        /// Returns a dispatcher to use instead of real dispatch, or null (test hosts set a canned dispatcher).
        /// </summary>
        public Func<IBatteryTaskDispatcher?>? OverrideSource { get; set; } = null;

        /// <summary>
        /// Title prefix of every voyage a battery task creates.
        /// </summary>
        public const string VoyageTitlePrefix = "Battery: ";

        #endregion

        #region Private-Members

        private readonly string _Header = "[AdmiralBatteryTaskDispatcher] ";
        private readonly IAdmiralService _Admiral;
        private readonly DatabaseDriver _Database;
        private readonly LoggingModule _Logging;
        private readonly TimeSpan _PollInterval;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Whether a battery voyage can only move on if a person acts: a mission is held in Review, none is running, and
        /// nothing in the voyage changed for <see cref="ReviewHoldGrace"/>. Public for tests.
        /// </summary>
        /// <param name="missions">The voyage's missions.</param>
        /// <param name="nowUtc">Current time.</param>
        /// <returns>True when the voyage is held for review.</returns>
        public static bool HeldForReview(IReadOnlyList<Mission> missions, DateTime nowUtc)
        {
            if (missions == null || missions.Count == 0) return false;
            if (!missions.Any(m => m.Status == MissionStatusEnum.Review)) return false;
            if (missions.Any(m => !FinishedStatuses.Contains(m.Status) && m.Status != MissionStatusEnum.Pending)) return false;
            DateTime lastChange = missions.Max(m => m.LastUpdateUtc);
            return nowUtc - lastChange >= ReviewHoldGrace;
        }

        /// <summary>
        /// How long a battery voyage must sit unchanged behind a review before the task is graded as it stands.
        /// </summary>
        public static readonly TimeSpan ReviewHoldGrace = TimeSpan.FromMinutes(2);

        /// <summary>
        /// How long <see cref="ReleaseAsync"/> waits for a voyage whose stages have all finished to settle before it
        /// cancels the ones that still hold its slot. A task is graded as soon as its last stage produced work, and the
        /// voyage settles a moment later.
        /// </summary>
        public TimeSpan ReleaseSettleGrace { get; set; } = TimeSpan.FromSeconds(10);

        /// <inheritdoc />
        public async Task<int> CancelOrphanedAsync(CancellationToken token = default)
        {
            IBatteryTaskDispatcher? replacement = OverrideSource?.Invoke();
            if (replacement != null) return await replacement.CancelOrphanedAsync(token).ConfigureAwait(false);
            int cancelled = 0;
            foreach (VoyageStatusEnum status in new[] { VoyageStatusEnum.Open, VoyageStatusEnum.InProgress })
            {
                foreach (Voyage voyage in await _Database.Voyages.EnumerateByStatusAsync(status, token).ConfigureAwait(false))
                {
                    if (!voyage.IsEvaluation || voyage.Title == null || !voyage.Title.StartsWith(VoyageTitlePrefix, StringComparison.Ordinal)) continue;
                    foreach (Mission open in (await _Database.Missions.EnumerateByVoyageAsync(voyage.Id, token).ConfigureAwait(false)).Where(m => VoyageSlotPolicy.HoldsVoyage(m.Status)))
                    {
                        try
                        {
                            await _Admiral.CancelMissionAsync(open, token).ConfigureAwait(false);
                            cancelled++;
                        }
                        catch (Exception ex) when (!(ex is OperationCanceledException))
                        {
                            _Logging.Warn(_Header + "could not cancel orphaned battery mission " + open.Id + ": " + ex.Message);
                        }
                    }
                }
            }

            if (cancelled > 0) _Logging.Info(_Header + "cancelled " + cancelled + " mission(s) of battery voyages left by an earlier Admiral process");
            return cancelled;
        }

        /// <inheritdoc />
        public async Task<int> ReleaseAsync(string voyageId, CancellationToken token = default)
        {
            IBatteryTaskDispatcher? replacement = OverrideSource?.Invoke();
            if (replacement != null) return await replacement.ReleaseAsync(voyageId, token).ConfigureAwait(false);
            if (String.IsNullOrEmpty(voyageId)) return 0;

            // A Complete voyage holds no slot (VoyageSlotPolicy.Runnable leaves it out), and under landing mode None its
            // stages end in WorkProduced: cancelling them would mark the stages that produced the graded work Cancelled.
            // The last stage is graded as soon as it produced work, and the voyage settles a moment later: while every stage
            // has finished, wait for that instead of cancelling them.
            Stopwatch settling = Stopwatch.StartNew();
            TimeSpan settlePoll = _PollInterval < TimeSpan.FromMilliseconds(250) ? _PollInterval : TimeSpan.FromMilliseconds(250);
            List<Mission> missions;
            while (true)
            {
                Voyage? voyage = await _Database.Voyages.ReadAsync(voyageId, token).ConfigureAwait(false);
                if (voyage != null && voyage.Status == VoyageStatusEnum.Complete) return 0;
                missions = await _Database.Missions.EnumerateByVoyageAsync(voyageId, token).ConfigureAwait(false);
                bool allFinished = missions.All(m => m.Status == MissionStatusEnum.WorkProduced || !VoyageSlotPolicy.HoldsVoyage(m.Status));
                if (!allFinished || settling.Elapsed >= ReleaseSettleGrace) break;
                await Task.Delay(settlePoll, token).ConfigureAwait(false);
            }

            int cancelled = 0;
            foreach (Mission open in missions.Where(m => VoyageSlotPolicy.HoldsVoyage(m.Status)))
            {
                try
                {
                    await _Admiral.CancelMissionAsync(open, token).ConfigureAwait(false);
                    cancelled++;
                }
                catch (Exception ex) when (!(ex is OperationCanceledException))
                {
                    _Logging.Warn(_Header + "could not release graded battery mission " + open.Id + ": " + ex.Message);
                }
            }

            if (cancelled > 0) _Logging.Info(_Header + "released battery voyage " + voyageId + ": cancelled " + cancelled + " mission(s) still holding its slot");
            return cancelled;
        }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="admiral">Admiral service (dispatch and cancel).</param>
        /// <param name="database">Database driver.</param>
        /// <param name="logging">Logging module.</param>
        /// <param name="pollInterval">How often to read the mission, or null for 5 seconds.</param>
        /// <exception cref="ArgumentNullException">Thrown when admiral, database or logging is null.</exception>
        public AdmiralBatteryTaskDispatcher(IAdmiralService admiral, DatabaseDriver database, LoggingModule logging, TimeSpan? pollInterval = null)
        {
            _Admiral = admiral ?? throw new ArgumentNullException(nameof(admiral));
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _PollInterval = pollInterval ?? TimeSpan.FromSeconds(5);
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task<BatteryDispatchResult> RunAsync(BatteryDispatchRequest request, CancellationToken token = default)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            IBatteryTaskDispatcher? replacement = OverrideSource?.Invoke();
            if (replacement != null) return await replacement.RunAsync(request, token).ConfigureAwait(false);
            BatteryDispatchResult result = new BatteryDispatchResult();

            // A pipeline run staffs each employee from its overrides and lets the pipeline create the stages; the default
            // run sends one mission to one captain under the ModelEvaluation pipeline.
            bool pipelineRun = !String.IsNullOrWhiteSpace(request.Pipeline) && request.CaptainOverrides != null && request.CaptainOverrides.Count > 0;
            List<CaptainAssignmentOverride> overrides = pipelineRun
                ? request.CaptainOverrides!.Select(o => new CaptainAssignmentOverride(o.EmployeeName, o.CaptainId, o.FallbackTier) { StrictCaptain = true, PromptVariant = o.PromptVariant ?? request.PromptVariant }).ToList()
                : new List<CaptainAssignmentOverride>
                {
                    new CaptainAssignmentOverride("*", request.Captain.Id, null) { StrictCaptain = true, PromptVariant = request.PromptVariant }
                };
            MissionDescription mission = pipelineRun
                ? new MissionDescription(request.Title, request.Description)
                : new MissionDescription(request.Title, request.Description)
                {
                    RequestedCaptainId = request.Captain.Id,
                    Employee = request.EmployeeId ?? request.EmployeeName,
                    Duty = request.EmployeeId == null ? null : request.Duty
                };

            Voyage voyage;
            try
            {
                voyage = await _Admiral.CreateVoyageAsync(null, new VoyageCreationRequest
                {
                    Title = VoyageTitlePrefix + request.Title,
                    Description = request.Description,
                    VesselId = request.Vessel.Id,
                    Missions = new List<MissionDescription> { mission },
                    PipelineId = pipelineRun ? request.Pipeline! : BatteryFixtureService.PipelineName,
                    CaptainOverrides = overrides,
                    LandingMode = LandingModeEnum.None,
                    IsEvaluation = true
                }, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                result.FailureReason = "Dispatch failed: " + ex.Message;
                return result;
            }

            result.VoyageId = voyage.Id;
            DateTime deadline = DateTime.UtcNow.AddMilliseconds(Math.Max(1000, request.TimeoutMs));
            Mission? current = null;
            while (true)
            {
                List<Mission> missions = await _Database.Missions.EnumerateByVoyageAsync(voyage.Id, CancellationToken.None).ConfigureAwait(false);
                current = missions.OrderBy(m => m.CreatedUtc).LastOrDefault();
                if (current != null && missions.All(m => FinishedStatuses.Contains(m.Status)) && !await ChecksRunningAsync(missions).ConfigureAwait(false))
                {
                    // Read again: the missions read above may predate what the checks wrote before they ended.
                    List<Mission> checkedMissions = await _Database.Missions.EnumerateByVoyageAsync(voyage.Id, CancellationToken.None).ConfigureAwait(false);
                    current = checkedMissions.OrderBy(m => m.CreatedUtc).LastOrDefault() ?? current;
                    break;
                }
                if (HeldForReview(missions, DateTime.UtcNow))
                {
                    // A stage went to a person (a Judge's SPEC_CONFLICT, a review gate) and everything else waits behind it.
                    // An evaluation run has no person to answer, so waiting only burns the task's whole time limit: stop the
                    // waiting stages and grade the work that exists.
                    _Logging.Info(_Header + "battery voyage " + voyage.Id + " is held for review with nothing running; grading what it produced");
                    foreach (Mission open in missions.Where(m => !FinishedStatuses.Contains(m.Status)))
                    {
                        try { await _Admiral.CancelMissionAsync(open, CancellationToken.None).ConfigureAwait(false); }
                        catch (Exception ex) { _Logging.Warn(_Header + "could not cancel mission " + open.Id + " waiting behind a review: " + ex.Message); }
                    }

                    List<Mission> settled = await _Database.Missions.EnumerateByVoyageAsync(voyage.Id, CancellationToken.None).ConfigureAwait(false);
                    current = settled.Where(m => !String.IsNullOrEmpty(m.DockId) && m.Status != MissionStatusEnum.Cancelled).OrderBy(m => m.CreatedUtc).LastOrDefault()
                        ?? settled.OrderBy(m => m.CreatedUtc).LastOrDefault();
                    break;
                }

                bool cancelled = token.IsCancellationRequested;
                if (cancelled || DateTime.UtcNow >= deadline)
                {
                    // Timed out or cancelled (a Full Evaluate stopping): cancel what is still open so its dock and captain
                    // are released, then report what is there.
                    if (cancelled) result.Cancelled = true;
                    else result.TimedOut = true;
                    foreach (Mission open in missions.Where(m => !FinishedStatuses.Contains(m.Status)))
                    {
                        try
                        {
                            await _Admiral.CancelMissionAsync(open, CancellationToken.None).ConfigureAwait(false);
                        }
                        catch (Exception ex)
                        {
                            _Logging.Warn(_Header + "could not cancel " + (cancelled ? "stopped" : "timed-out") + " mission " + open.Id + ": " + ex.Message);
                        }
                    }

                    if (cancelled)
                    {
                        List<Mission> after = await _Database.Missions.EnumerateByVoyageAsync(voyage.Id, CancellationToken.None).ConfigureAwait(false);
                        current = after.OrderBy(m => m.CreatedUtc).LastOrDefault() ?? current;
                    }

                    break;
                }

                try
                {
                    await Task.Delay(_PollInterval, token).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    // Checked at the top of the next pass, which cancels the open missions.
                }
            }

            result.Mission = current;
            if (current != null && !String.IsNullOrEmpty(current.DockId))
            {
                Dock? dock = await _Database.Docks.ReadAsync(current.DockId!, CancellationToken.None).ConfigureAwait(false);
                if (dock != null && !String.IsNullOrWhiteSpace(dock.WorktreePath))
                {
                    DockHost host = DockHosts != null ? DockHosts.ForDock(dock) : new DockHostResolver(new GitService(_Logging), _Logging, null).Local;
                    result.Workspace = new DockBatteryWorkspace(host, dock.WorktreePath!);
                }
            }

            return result;
        }

        #endregion

        #region Private-Methods

        // A mission is WorkProduced from the start of its completion checks: the handler stores a completion mark, moves the
        // mission, and only then commits, captures the diff and the output, and appends the submitted result. Grading it
        // before the mark is gone reads an output that is not there yet.
        private async Task<bool> ChecksRunningAsync(List<Mission> missions)
        {
            if (_Database.RecoveryState == null) return false;
            foreach (Mission mission in missions.Where(m => m.Status == MissionStatusEnum.WorkProduced))
            {
                if (await _Database.RecoveryState.ReadAsync(RecoveryStateKinds.Completion, mission.Id, CancellationToken.None).ConfigureAwait(false) != null) return true;
            }

            return false;
        }

        #endregion
    }
}
