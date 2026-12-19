namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.BlackBox;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Usage-based captain selection: policy evaluation, selection waits, and selection telemetry.
    /// </summary>
    internal sealed class MissionUsageSelector
    {
        #region Private-Members

        private readonly MissionService _Service;
        private readonly MissionServiceContext _Context;
        private readonly DatabaseDriver _Database;
        private readonly string _Header;
        private readonly MissionLaunchBackoff _LaunchBackoff;
        private readonly LoggingModule _Logging;
        private readonly ArmadaSettings _Settings;
        private readonly UsageSelectionBlockerStore _UsageSelection;
        private readonly CaptainFreeSlotEstimator _FreeSlots;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="service">The mission service facade.</param>
        /// <param name="context">State and services shared by the mission services.</param>
        /// <exception cref="ArgumentNullException">A parameter is null.</exception>
        internal MissionUsageSelector(MissionService service, MissionServiceContext context)
        {
            _Service = service ?? throw new ArgumentNullException(nameof(service));
            _Context = context ?? throw new ArgumentNullException(nameof(context));
            _Database = context.Database;
            _Header = context.Header;
            _LaunchBackoff = context.LaunchBackoff;
            _Logging = context.Logging;
            _Settings = context.Settings;
            _UsageSelection = context.UsageSelection;
            _FreeSlots = new CaptainFreeSlotEstimator(context.Database);
        }

        #endregion

        #region Internal-Methods

        /// <inheritdoc />
        internal void ReconsiderCaptainSelection(Mission mission)
        {
            ArgumentNullException.ThrowIfNull(mission);
            _UsageSelection.ClearBlocker(mission.Id);
            NotifySelectionChanged(mission, null, CaptainSelectionOutcomes.RecoveryAuthorized);
        }

        // A mission pinned to a captain that cannot run now says what an administrator can authorize: fallback to another
        // captain (when others were excluded only for needing that permission) or a soft-reserve exception for the pinned one.
        internal static MissionAssignmentBlocker AddRecoveryAdvice(MissionAssignmentBlocker blocker, Mission mission, UsageSelectionSnapshot usage)
        {
            if (usage.Settings.Mode != UsageSelectionModeEnum.Enforce || String.IsNullOrEmpty(mission.RequestedCaptainId)) return blocker;
            if (mission.UsageRecovery?.AllowFallback != true && usage.Evaluation.Candidates.Any(c => c.ReasonCode == UsageSelectionReasonCodes.FallbackPermissionRequired))
                blocker.Advice.Add(new AssignmentBlockerAdvice { Text = "An administrator can allow fallback to another eligible captain in this mission's captain-selection recovery permissions.",
                    Action = AssignmentBlockerActionEnum.OpenMission, TargetType = "mission", TargetId = mission.Id });
            UsageSelectionCandidateResult? pinned = usage.Evaluation.Candidates.FirstOrDefault(c => c.Candidate.CaptainId == mission.RequestedCaptainId);
            if (mission.UsageRecovery?.ReserveException != true && pinned?.ReasonCode == UsageSelectionReasonCodes.BelowReserve)
                blocker.Advice.Add(new AssignmentBlockerAdvice { Text = "An administrator can grant the requested captain a soft-reserve exception in this mission's captain-selection recovery permissions.",
                    Action = AssignmentBlockerActionEnum.OpenMission, TargetType = "mission", TargetId = mission.Id });
            return blocker;
        }

        internal void NotifySelectionChanged(Mission mission, string? decisionId, string outcome)
        {
            if (_Service.OnCaptainSelectionChanged == null || String.IsNullOrEmpty(mission.TenantId)) return;
            try
            {
                _Service.OnCaptainSelectionChanged(new CaptainSelectionChange { TenantId = mission.TenantId, UserId = mission.UserId,
                    MissionId = mission.Id, VoyageId = mission.VoyageId, DecisionId = decisionId, Outcome = outcome });
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "selection change notification failed for mission " + mission.Id + ": " + ex.Message);
            }
        }

        internal string UsagePolicyKey() => System.Text.Json.JsonSerializer.Serialize(_Settings.EffectiveUsageSelection);

        internal bool UsageRetryPending(Mission mission)
        {
            return _UsageSelection.TryGetBlocker(mission.Id, out UsageSelectionTransientBlocker? failure)
                && failure.PolicyKey == UsagePolicyKey() && failure.RetryUtc > DateTime.UtcNow;
        }

        internal static MissionAssignmentBlocker UsageBlocker(string? code, string summary)
            => new MissionAssignmentBlocker { Reason = MissionAssignmentBlockerReasonEnum.NoEligibleCaptain, SelectionReasonCode = code, Summary = summary };

        internal void UsageWait(Mission mission, string code, string summary)
        {
            _Context.MissionWaitCoordinator.NoteWait(mission, UsageBlocker(code, summary), MissionWaitGateEnum.CaptainSlot, code);
            _UsageSelection.SetBlockerBounded(mission.Id, new UsageSelectionTransientBlocker
            {
                PolicyKey = UsagePolicyKey(), RetryUtc = DateTime.UtcNow.AddSeconds(_Settings.EffectiveUsageSelection.UnknownRetrySeconds),
                Blocker = new MissionAssignmentBlocker { Reason = MissionAssignmentBlockerReasonEnum.NoEligibleCaptain,
                    SelectionReasonCode = code, Summary = summary }
            }, WorkerEnvelopeService._MaxEnvelopeDecisionsTracked);
        }

        /// <summary>Read-only current-state selection preview using shared readiness, eligibility and routing rules.</summary>
        /// <param name="mission">An already-authorized mission; its tenant/user scope bounds candidate evidence.</param>
        /// <param name="page">Comparison page, or null for the first 25.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Authorized candidate explanations without account keys or writes.</returns>
        internal async Task<CaptainSelectionPreview> PreviewCaptainSelectionAsync(Mission mission, PagedQuery? page = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(mission);
            page ??= new PagedQuery(25);
            page.BindTo(mission.Id);
            UsageSelectionSettings settings = _Settings.EffectiveUsageSelection.Copy();
            CaptainSelectionPreview preview = new CaptainSelectionPreview { MissionId = mission.Id, Mode = settings.Mode,
                Strategy = settings.Strategy, AlgorithmVersion = UsageSelectionPolicy.AlgorithmVersion, EvaluatedUtc = DateTime.UtcNow };
            string? readiness = null;
            if (mission.Status != MissionStatusEnum.Pending) readiness = UsageSelectionReasonCodes.MissionNotPending;
            else if (String.IsNullOrEmpty(mission.TenantId)) readiness = UsageSelectionReasonCodes.MissionScopeUnavailable;
            else if (_LaunchBackoff.TryGet(mission.Id, out MissionLaunchFailure? backoff) && DateTime.UtcNow < backoff.NextAttemptUtc
                && !await _Context.MissionLauncher.HasUntriedIdleCaptainAsync(mission, backoff, token).ConfigureAwait(false)) readiness = UsageSelectionReasonCodes.LaunchRetryPending;
            else if (!String.IsNullOrWhiteSpace(mission.VoyageId))
            {
                Voyage? voyage = await _Database.Voyages.ReadAsync(mission.VoyageId, token).ConfigureAwait(false);
                if (MissionVoyageRunnability.StopsMission(mission, voyage))
                    readiness = UsageSelectionReasonCodes.VoyageNotRunnable;
            }
            if (readiness == null)
            {
                Vessel? vessel = String.IsNullOrEmpty(mission.VesselId) ? null : await _Database.Vessels.ReadAsync(mission.VesselId, token).ConfigureAwait(false);
                if (vessel == null) readiness = UsageSelectionReasonCodes.VesselMissing;
                else if (MissionCaptainRouter.UsesSharedLocalAndWorkingDirectory(vessel)) readiness = UsageSelectionReasonCodes.VesselMisconfigured;
                else
                {
                    MissionAssignmentBlocker? blocker = (await _Context.MissionAdmissionPipeline.EvaluateReadinessAdmissionAsync(mission, token).ConfigureAwait(false)).Blocker
                        ?? await _Context.MissionAdmissionPipeline.EvaluateSafetyAdmissionAsync(mission, vessel, token).ConfigureAwait(false)
                        ?? await _Context.MissionCaptainRouter.EvaluateGlobalAdmissionAsync(token).ConfigureAwait(false);
                    readiness = blocker?.Reason.ToString();
                }
            }
            if (readiness != null)
            {
                preview.ReasonCode = readiness;
                preview.Candidates = EnumerationResult<CaptainSelectionCandidateView>.Create(page, new List<CaptainSelectionCandidateView>(), 0);
                return preview;
            }
            CaptainAdmissionSelection selection = await _Context.MissionAdmissionPipeline.SelectCaptainAdmissionAsync(mission, token).ConfigureAwait(false);
            UsageSelectionSnapshot snapshot = await BuildUsageSelectionAsync(selection, settings, token).ConfigureAwait(false);
            if (settings.Mode == UsageSelectionModeEnum.Enforce
                || (snapshot.Routing.ExplicitStrategy && snapshot.ActualCaptainId != null && snapshot.Evaluation.SelectedCaptainId != null))
                snapshot.ActualCaptainId = snapshot.Evaluation.SelectedCaptainId;
            bool placementWaiting = snapshot.ActualCaptainId != null && _Service.CanAssignMissionAsync != null
                && !await _Service.CanAssignMissionAsync(selection.Mission, snapshot.Captains[snapshot.ActualCaptainId]).ConfigureAwait(false);
            if (placementWaiting) snapshot.ActualCaptainId = null;
            preview.EvaluatedUtc = snapshot.EvaluatedUtc; preview.ActualCaptainId = snapshot.ActualCaptainId;
            preview.HypotheticalCaptainId = snapshot.Evaluation.SelectedCaptainId; preview.ReasonCode = placementWaiting ? UsageSelectionReasonCodes.PlacementWaiting : snapshot.Evaluation.ReasonCode;
            FillPreview(preview, snapshot, page);
            return preview;
        }

        /// <summary>
        /// Preview a dispatch without a mission (ML-5.9): who would be picked now for a target and employee, and the
        /// runner-up. Uses the same routing, eligibility and usage ranking as admission; never writes or launches.
        /// </summary>
        /// <param name="request">Target, employee and scope.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The preview; MissionId is empty.</returns>
        /// <exception cref="ArgumentNullException">The request is null.</exception>
        /// <exception cref="ArgumentException">The target is invalid.</exception>
        internal async Task<CaptainSelectionPreview> PreviewCaptainTargetAsync(CaptainTargetPreviewRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            Mission mission = new Mission("Captain selection preview");
            mission.TenantId = request.TenantId;
            mission.UserId = request.UserId;
            // No user scope (a tenant or global administrator): every captain in the tenant counts, not only unowned ones.
            mission.PreviewAnyUser = request.UserId == null;
            if (request.Employee != null || request.Duty.HasValue)
            {
                StageEmployeeResolution employee = await new StageEmployeeResolver(_Context.Database).ResolveAsync(new StageEmployeeRequest
                {
                    TenantId = request.TenantId, UserId = request.UserId, Employee = request.Employee, Duty = request.Duty
                }, token).ConfigureAwait(false);
                employee.ApplyTo(mission);
            }
            mission.VesselId = request.VesselId;
            mission.Tier = request.Tier;
            mission.CaptainTarget = request.Target?.Copy();
            CaptainTargetResolver.Normalize(mission);
            UsageSelectionSettings settings = _Settings.EffectiveUsageSelection.Copy();
            CaptainSelectionPreview preview = new CaptainSelectionPreview { MissionId = String.Empty, Mode = settings.Mode,
                Strategy = settings.Strategy, AlgorithmVersion = UsageSelectionPolicy.AlgorithmVersion, EvaluatedUtc = DateTime.UtcNow };
            CaptainAdmissionSelection selection = await _Context.MissionAdmissionPipeline.SelectCaptainAdmissionAsync(mission, token).ConfigureAwait(false);
            if (settings.Mode == UsageSelectionModeEnum.Disabled || String.IsNullOrEmpty(mission.TenantId))
            {
                // Routing only: no usage evidence is read without a tenant scope or with usage selection disabled.
                CaptainRoutingResolution routing = selection.Eligibility.Routing;
                List<Captain> ordered = selection.RoutingBuckets.SelectMany(b => b.Captains).ToList();
                preview.ActualCaptainId = selection.Selected?.Id;
                preview.HypotheticalCaptainId = selection.Selected?.Id;
                preview.RunnerUpCaptainId = ordered.Select(c => c.Id).FirstOrDefault(id => id != selection.Selected?.Id);
                preview.Target = routing.Target?.Copy();
                preview.TargetSource = routing.Target != null || routing.TargetSource == CaptainTargetSourceEnum.Employee ? routing.TargetSource : null;
                preview.EffectiveStrategy = routing.Strategy;
                preview.StrategySource = routing.StrategySource;
                preview.SelectedLoginId = selection.Selected?.LoginId;
                preview.SelectedRoutingBucket = selection.RoutingBuckets.FirstOrDefault(b => b.Captains.Any(c => c.Id == selection.Selected?.Id))?.ReasonCode;
                preview.ReasonCode = selection.Selected != null ? UsageSelectionReasonCodes.SelectedByRouting : UsageSelectionReasonCodes.NoEligibleCaptain;
                List<CaptainSelectionCandidateView> routed = ordered.Select((c, index) => new CaptainSelectionCandidateView
                {
                    CaptainId = c.Id, CaptainAvailable = true, CaptainName = UsageSelectionEvidenceSanitizer.Label(c.Name)!, Model = UsageSelectionEvidenceSanitizer.Label(c.Model),
                    ActiveMissionCount = c.ActiveMissionCount, MaxConcurrency = c.MaxConcurrency,
                    Band = UsageSelectionBandEnum.Unknown, ReasonCode = UsageSelectionReasonCodes.SelectedByRouting, CanSelect = true, Rank = index + 1, LoginId = c.LoginId,
                    ActualSelection = c.Id == selection.Selected?.Id, HypotheticalSelection = c.Id == selection.Selected?.Id,
                    LossReasonCode = c.Id == selection.Selected?.Id ? null : UsageSelectionReasonCodes.LowerRoutingPreference
                }).ToList();
                preview.Candidates = EnumerationResult<CaptainSelectionCandidateView>.Page(request, routed);
                preview.CandidateCount = routed.Count;
                preview.EligibleCount = routed.Count(row => row.CanSelect);
                return preview;
            }
            UsageSelectionSnapshot snapshot = await BuildUsageSelectionAsync(selection, settings, token).ConfigureAwait(false);
            if (settings.Mode == UsageSelectionModeEnum.Enforce
                || (snapshot.Routing.ExplicitStrategy && snapshot.ActualCaptainId != null && snapshot.Evaluation.SelectedCaptainId != null))
                snapshot.ActualCaptainId = snapshot.Evaluation.SelectedCaptainId;
            preview.EvaluatedUtc = snapshot.EvaluatedUtc;
            preview.ActualCaptainId = snapshot.ActualCaptainId;
            preview.HypotheticalCaptainId = snapshot.Evaluation.SelectedCaptainId;
            preview.ReasonCode = snapshot.Evaluation.ReasonCode;
            FillPreview(preview, snapshot, request);
            return preview;
        }

        internal async Task<bool> RecordUsageSelectionWaitAsync(UsageSelectionSnapshot snapshot, Mission mission, CancellationToken token, string? reason = null)
        {
            try
            {
                CaptainSelectionRecordSet waiting = UsageSelectionRecordBuilder.Build(snapshot, mission, CaptainSelectionOutcomes.Waiting, admitted: false);
                if (reason != null)
                {
                    waiting.Decision.PrimaryReasonCode = reason;
                    waiting.Decision.EvidenceFingerprint = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
                        System.Text.Encoding.UTF8.GetBytes(waiting.Decision.EvidenceFingerprint + ":" + reason))).ToLowerInvariant();
                }
                EnumerationResult<CaptainSelectionDecision> history = await _Database.CaptainSelections.EnumerateHistoryAsync(mission.TenantId!, mission.Id, mission.UserId, new CaptainSelectionHistoryQuery { MaxResults = 1 }, token).ConfigureAwait(false);
                CaptainSelectionDecision? previous = history.Objects.FirstOrDefault();
                if (previous == null || previous.EvidenceFingerprint != waiting.Decision.EvidenceFingerprint || previous.Outcome != CaptainSelectionOutcomes.Waiting)
                {
                    waiting.Decision.PreviousDecisionId = previous?.Id;
                    CaptainSelectionDecision stored = await _Database.CaptainSelections.CreateDecisionAsync(waiting, token).ConfigureAwait(false);
                    CaptainSelectionTelemetry.Decision(snapshot.Settings.Mode, CaptainSelectionOutcomes.Waiting, waiting.Decision.Trigger, snapshot.Routing.Target?.Kind, snapshot.Routing.Strategy);
                    CaptainSelectionTelemetry.Wait(snapshot.Settings.Mode, stored.PrimaryReasonCode);
                    LineageTrace.Record(LineageTrace.SelectionSpan, RunWork.Of(mission), stored.CreatedUtc, DateTime.UtcNow, CaptainSelectionOutcomes.Waiting, "armada.selection.id", stored.Id);
                    NotifySelectionChanged(mission, stored.Id, CaptainSelectionOutcomes.Waiting);
                    await RecordSelectionWaitingEventAsync(mission, stored, token).ConfigureAwait(false);
                }
                return true;
            }
            catch (Exception ex) when (ex is System.Data.Common.DbException || Armada.Core.Database.TransientDatabaseError.IsTransient(ex))
            {
                CaptainSelectionTelemetry.PersistenceFailure("History");
                UsageWait(mission, UsageSelectionReasonCodes.SelectionPersistenceUnavailable, "Selection history could not be recorded. Armada will retry without starting a process.");
                return false;
            }
        }

        internal async Task<bool> OwnsSelectionCleanupAsync(Mission mission)
        {
            if (String.IsNullOrEmpty(mission.TenantId) || String.IsNullOrEmpty(mission.UsageAdmissionExecutionKey)) return true;
            try
            {
                string? current = await _Database.CaptainSelections.ReadUsageExecutionKeyAsync(mission.TenantId, mission.Id, CancellationToken.None).ConfigureAwait(false);
                if (current == mission.UsageAdmissionExecutionKey) return true;
                _Logging.Info(_Header + "ignoring late assignment cleanup for a superseded execution of mission " + mission.Id);
                return false;
            }
            catch (System.Data.Common.DbException) { return true; }
        }

        internal async Task ReleaseSelectionIfUnstartedAsync(Mission mission, Captain captain)
        {
            if (String.IsNullOrEmpty(mission.UsageAdmissionExecutionKey)) return;
            try { await _Database.CaptainSelections.ReleaseUnstartedAsync(mission.TenantId!, mission.Id, captain.Id, mission.UsageAdmissionExecutionKey, CancellationToken.None).ConfigureAwait(false); }
            catch (System.Data.Common.DbException) { _Logging.Warn(_Header + "unstarted usage release could not be persisted for mission " + mission.Id + "; retaining conservative debt"); }
        }

        internal async Task RecordSelectionExecutionStartedAsync(Mission mission, CancellationToken token)
        {
            if (String.IsNullOrWhiteSpace(mission.TenantId)) return;
            try
            {
                CaptainSelectionDecision? decision = await _Database.CaptainSelections.ReadCurrentDecisionAsync(mission.TenantId, mission.Id, token: token).ConfigureAwait(false);
                if (decision == null) return;
                await _Database.CaptainSelections.AppendExecutionEventAsync(new CaptainSelectionExecutionEvent
                {
                    TenantId = decision.TenantId, UserId = decision.UserId, DecisionId = decision.Id,
                    ExecutionAttemptId = decision.ExecutionAttemptId, EventKind = CaptainSelectionEventKinds.ExecutionStarted,
                    ReportingSource = "MissionLifecycle", OccurredUtc = DateTime.UtcNow
                }, token).ConfigureAwait(false);
            }
            catch (Exception)
            { _Logging.Warn(_Header + "selection execution evidence could not be recorded for mission " + mission.Id); }
        }

        internal async Task RecordSelectionModelReportAsync(Mission mission, string? reportedModel, CancellationToken token)
        {
            if (String.IsNullOrWhiteSpace(mission.TenantId) || String.IsNullOrWhiteSpace(reportedModel)) return;
            string? sanitized = UsageSelectionEvidenceSanitizer.Label(reportedModel);
            // A redacted/truncated value is not a model identity. Never substitute the configured model.
            if (sanitized != reportedModel) return;
            try
            {
                CaptainSelectionDecision? decision = await _Database.CaptainSelections.ReadCurrentDecisionAsync(mission.TenantId, mission.Id, token: token).ConfigureAwait(false);
                if (decision == null) return;
                await _Database.CaptainSelections.AppendExecutionEventAsync(new CaptainSelectionExecutionEvent
                {
                    TenantId = decision.TenantId, UserId = decision.UserId, DecisionId = decision.Id,
                    ExecutionAttemptId = decision.ExecutionAttemptId, EventKind = CaptainSelectionEventKinds.ActualModelReported, ActualModel = sanitized,
                    ReportingSource = "RuntimeReport", OccurredUtc = DateTime.UtcNow
                }, token).ConfigureAwait(false);
            }
            catch (System.Data.Common.DbException)
            {
                _Logging.Warn(_Header + "selection model evidence could not be recorded for mission " + mission.Id);
            }
        }

        // Admission outcome labels: Admitted, Replayed (already committed) or Conflict (slot, revision or evidence changed).
        internal static void RecordAdmissionTelemetry(Mission mission, CaptainSelectionStage stage, UsageSelectionSnapshot snapshot, CaptainSelectionRecordSet records, CaptainSelectionAdmissionReceipt receipt)
        {
            string outcome = receipt.Claimed ? CaptainSelectionOutcomes.Admitted : receipt.AlreadyCommitted ? "Replayed" : "Conflict";
            stage.Complete(outcome);
            if (!receipt.Claimed) return;
            CaptainSelectionTelemetry.Decision(snapshot.Settings.Mode, CaptainSelectionOutcomes.Admitted, records.Decision.Trigger, snapshot.Routing.Target?.Kind, snapshot.Routing.Strategy);
            LineageTrace.Record(LineageTrace.SelectionSpan, RunWork.Of(mission), records.Decision.CreatedUtc, DateTime.UtcNow, CaptainSelectionOutcomes.Admitted, "armada.selection.id", records.Decision.Id);
            if (snapshot.Settings.Mode == UsageSelectionModeEnum.Observe && !String.Equals(records.Decision.HypotheticalCaptainId, snapshot.ActualCaptainId, StringComparison.Ordinal))
                CaptainSelectionTelemetry.ObserveDivergence(snapshot.Settings.Strategy);
        }

        internal async Task<UsageSelectionSnapshot> BuildUsageSelectionAsync(CaptainAdmissionSelection selection, UsageSelectionSettings settings, CancellationToken token)
        {
            UsageSelectionSnapshot snapshot = new UsageSelectionSnapshot { Settings = settings, Recovery = selection.Mission.UsageRecovery, EvaluatedUtc = DateTime.UtcNow,
                ActualCaptainId = selection.Selected?.Id, CaptureEnabled = _Settings.UsageCapture.EffectiveEnabled, Captains = selection.Visible.ToDictionary(c => c.Id, StringComparer.Ordinal),
                CarriedExecutionAttemptId = _UsageSelection.GetCarry(selection.Mission.Id), Routing = selection.Eligibility.Routing,
                BucketReasons = selection.RoutingBuckets.Select(b => b.ReasonCode).ToList() };
            if (selection.Visible.Count > settings.MaximumCandidates)
            {
                snapshot.Evaluation = new UsageSelectionEvaluation { CandidateLimitExceeded = true, ReasonCode = UsageSelectionReasonCodes.CandidateLimitExceeded };
                return snapshot;
            }
            List<string> ids = selection.Visible.Select(c => c.Id).ToList();
            List<UsageSelectionAccountEvidence> evidence = new List<UsageSelectionAccountEvidence>();
            List<UsageSelectionBudgetTotals> totals = new List<UsageSelectionBudgetTotals>();
            Dictionary<string, DateTime> lastAssigned = new Dictionary<string, DateTime>(StringComparer.Ordinal);
            using (CaptainSelectionStage evidenceStage = CaptainSelectionTelemetry.Stage("evidence", selection.Mission.Id))
            {
                for (int offset = 0; offset < ids.Count; offset += 1000)
                {
                    List<string> batch = ids.Skip(offset).Take(1000).ToList();
                    evidence.AddRange(await _Database.CaptainSelections.ReadAccountEvidenceAsync(selection.Mission.TenantId!, batch, token).ConfigureAwait(false));
                    totals.AddRange(await _Database.CaptainSelections.ReadBudgetTotalsAsync(selection.Mission.TenantId!, batch, token, snapshot.CarriedExecutionAttemptId).ConfigureAwait(false));
                    foreach (KeyValuePair<string, DateTime> row in await _Database.CaptainSelections.ReadLastAssignedAsync(selection.Mission.TenantId!, batch, token).ConfigureAwait(false))
                        lastAssigned[row.Key] = row.Value;
                }
                evidenceStage.Complete();
            }
            foreach (IGrouping<string, UsageSelectionAccountEvidence> group in evidence.GroupBy(row => row.CaptainId, StringComparer.Ordinal))
                if (group.Count() == 1) snapshot.Evidence[group.Key] = group.Single();
            Dictionary<string, int> buckets = new Dictionary<string, int>(StringComparer.Ordinal);
            Dictionary<string, int> ranks = new Dictionary<string, int>(StringComparer.Ordinal);
            int order = 0;
            for (int bucket = 0; bucket < selection.RoutingBuckets.Count; bucket++)
                foreach (Captain captain in selection.RoutingBuckets[bucket].Captains)
                { buckets[captain.Id] = bucket; ranks[captain.Id] = order++; }
            List<UsageSelectionCandidate> inputs = new List<UsageSelectionCandidate>();
            foreach (Captain captain in selection.Visible)
            {
                UsageSelectionCandidate candidate = new UsageSelectionCandidate { CaptainId = captain.Id, Model = captain.Model,
                    Capacity = captain.MaxConcurrency, OccupiedSlots = captain.ActiveMissionCount, LastAssignedUtc = lastAssigned.TryGetValue(captain.Id, out DateTime assignedUtc) ? assignedUtc : null,
                    RoutingBucket = buckets.TryGetValue(captain.Id, out int bucket) ? bucket : Int32.MaxValue,
                    FirstAvailableRank = ranks.TryGetValue(captain.Id, out int rank) ? rank : Int32.MaxValue,
                    StageP50Ms = selection.Eligibility.StageSpeeds.TryGetValue(captain.Id, out long p50) ? p50 : null,
                    HasAuthoritativeQuotaHold = captain.QuarantineUntilUtc > snapshot.EvaluatedUtc && UsageQuotaHold.IsQuotaOwned(captain.QuarantineReason) };
                CaptainEligibilityFailure? failure = MissionCaptainRouter.EvaluateCaptainIneligibility(captain, selection.Mission, selection.Eligibility);
                candidate.IneligibilityReason = failure?.Code;
                if (selection.CapacityExclusions.TryGetValue(captain.Id, out MissionAssignmentBlocker? capacity)) candidate.IneligibilityReason = capacity.Reason.ToString();
                if (candidate.IneligibilityReason == null && !buckets.ContainsKey(captain.Id))
                {
                    // R17-1.4: a full captain that routing would choose from if it had a free slot is waited on for
                    // capacity, not excluded by routing.
                    candidate.IneligibilityReason = selection.CapacityRoutable.Contains(captain.Id)
                        ? UsageSelectionReasonCodes.AtCapacity : UsageSelectionReasonCodes.RoutingPreferenceExcluded;
                }
                if (candidate.IneligibilityReason == UsageSelectionReasonCodes.AtCapacity
                    || (candidate.IneligibilityReason == null && candidate.OccupiedSlots >= candidate.Capacity))
                    candidate.ExpectedFreeUtc = await EstimateFreeSlotAsync(captain, snapshot.EvaluatedUtc, token).ConfigureAwait(false);
                UsageSelectionEvidenceBuilder.MarkCaptureOff(candidate, captain, _Settings.UsageCapture.EffectiveEnabled);
                if (snapshot.Evidence.TryGetValue(captain.Id, out UsageSelectionAccountEvidence? account))
                {
                    UsageSelectionEvidenceBuilder.Apply(candidate, captain, account, totals, selection.Mission.TenantId!, _Settings.UsageCapture.EffectiveEnabled);
                }
                // ML-5.7: captains are grouped by login (the runtime login, else the usage account of a host default login).
                candidate.LoginId = captain.LoginId;
                candidate.LoginKey = CaptainTargetResolver.LoginKey(captain, account?.AccountKey);
                if (!String.IsNullOrEmpty(captain.LoginId) && selection.Eligibility.LoginFacts.TryGetValue(captain.LoginId, out RuntimeLoginRoutingFact? login))
                {
                    candidate.IsApiKeyLogin = login.IsApiKey;
                    candidate.ApiKeyTokensInWindow = login.ApiKeyTokensInWindow;
                }
                inputs.Add(candidate);
            }
            // ML-0.9: an explicit strategy (mission, voyage, stage or employee) ranks by usage in any mode except Disabled;
            // the reserve and cooldown gates apply only in Enforce. The policy revision keeps the server settings.
            UsageSelectionSettings evaluationSettings = settings;
            UsageSelectionRankingOptions? ranking = null;
            if (snapshot.Routing.ExplicitStrategy)
            {
                evaluationSettings = settings.Copy();
                evaluationSettings.Strategy = snapshot.Routing.Strategy;
                ranking = new UsageSelectionRankingOptions { ExplicitStrategy = true, GatesApply = settings.Mode == UsageSelectionModeEnum.Enforce };
            }
            using (CaptainSelectionStage evaluation = CaptainSelectionTelemetry.Stage("evaluation", selection.Mission.Id))
            {
                snapshot.Evaluation = UsageSelectionPolicy.Evaluate(inputs, evaluationSettings, snapshot.EvaluatedUtc, snapshot.Recovery?.ReserveException == true, ranking);
                evaluation.Complete(snapshot.Evaluation.SelectedCaptainId == null ? CaptainSelectionOutcomes.Waiting : CaptainSelectionOutcomes.Selected);
            }
            return snapshot;
        }

        #endregion

        #region Private-Methods

        private async Task<DateTime?> EstimateFreeSlotAsync(Captain captain, DateTime nowUtc, CancellationToken token)
        {
            try
            {
                return await _FreeSlots.EstimateAsync(captain, nowUtc, token).ConfigureAwait(false);
            }
            catch (System.Data.Common.DbException ex)
            {
                _Logging.Debug(_Header + "no free slot estimate for captain " + captain.Id + ": " + ex.Message);
                return null;
            }
        }

        private static void FillPreview(CaptainSelectionPreview preview, UsageSelectionSnapshot snapshot, PagedQuery page)
        {
            CaptainSelectionDecision explained = new CaptainSelectionDecision { SelectedCaptainId = snapshot.ActualCaptainId ?? snapshot.Evaluation.SelectedCaptainId };
            UsageSelectionRecordBuilder.ExplainRouting(explained, snapshot);
            preview.Target = explained.Target;
            preview.TargetSource = explained.TargetSource;
            preview.EffectiveStrategy = explained.EffectiveStrategy;
            preview.StrategySource = explained.StrategySource;
            preview.SelectedLoginId = explained.SelectedLoginId;
            preview.SelectedBand = explained.SelectedBand;
            preview.SelectedAvailablePercent = explained.SelectedAvailablePercent;
            preview.SelectedRoutingBucket = explained.SelectedRoutingBucket;
            string? picked = explained.SelectedCaptainId;
            preview.RunnerUpCaptainId = snapshot.Evaluation.Candidates.Where(c => c.CanSelect && c.Candidate.CaptainId != picked).Select(c => c.Candidate.CaptainId).FirstOrDefault();
            List<CaptainSelectionCandidateView> rows = snapshot.Evaluation.Candidates.Select((result, index) => new CaptainSelectionCandidateView
            {
                CaptainId = result.Candidate.CaptainId, CaptainAvailable = true, CaptainName = UsageSelectionEvidenceSanitizer.Label(snapshot.Captains[result.Candidate.CaptainId].Name)!,
                Model = UsageSelectionEvidenceSanitizer.Label(result.Candidate.Model), Band = result.Band, ReasonCode = result.ReasonCode, CanSelect = result.CanSelect,
                AvailablePercent = result.AvailablePercent, CapturedUtc = result.Candidate.CapturedUtc,
                NextReconsiderUtc = result.NextReconsiderUtc, Rank = index + 1,
                ActiveMissionCount = result.Candidate.OccupiedSlots, MaxConcurrency = result.Candidate.Capacity,
                StageP50Ms = result.Candidate.StageP50Ms,
                ActualSelection = result.Candidate.CaptainId == snapshot.ActualCaptainId,
                HypotheticalSelection = result.Candidate.CaptainId == snapshot.Evaluation.SelectedCaptainId,
                LoginId = result.Candidate.LoginId, LossReasonCode = result.LossReasonCode
            }).ToList();
            preview.Candidates = EnumerationResult<CaptainSelectionCandidateView>.Page(page, rows);
            preview.CandidateCount = rows.Count;
            preview.EligibleCount = rows.Count(row => row.CanSelect);
        }

        // Material waiting states are already deduplicated by fingerprint, so this records one event per state change.
        private async Task RecordSelectionWaitingEventAsync(Mission mission, CaptainSelectionDecision decision, CancellationToken token)
        {
            try
            {
                ArmadaEvent evt = new ArmadaEvent(MissionService.SelectionWaitingEventType, "Waiting for captain selection: " + UsageSelectionText.ForReason(decision.PrimaryReasonCode));
                evt.TenantId = mission.TenantId;
                evt.UserId = mission.UserId;
                evt.EntityType = "mission";
                evt.EntityId = mission.Id;
                evt.MissionId = mission.Id;
                evt.VesselId = mission.VesselId;
                evt.VoyageId = mission.VoyageId;
                evt.Payload = System.Text.Json.JsonSerializer.Serialize(new CaptainSelectionWaitingEvent
                {
                    DecisionId = decision.Id, Mode = decision.Mode, ReasonCode = decision.PrimaryReasonCode, NextReconsiderUtc = decision.NextReconsiderUtc
                });
                await _Database.Events.CreateAsync(evt, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
            {
                _Logging.Warn(_Header + "could not record the selection waiting event for mission " + mission.Id + ": " + ex.Message);
            }
        }

        #endregion
    }
}
