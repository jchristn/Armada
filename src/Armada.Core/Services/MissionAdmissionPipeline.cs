namespace Armada.Core.Services
{
    using System.Text;
    using System.Text.Json;
    using Armada.Core;
    using Armada.Core.BlackBox;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Decides whether a pending mission may be admitted now: safety, readiness, global and captain gates, and the typed blocker when it may not.
    /// </summary>
    internal sealed class MissionAdmissionPipeline
    {
        #region Private-Members

        private readonly MissionService _Service;
        private readonly MissionServiceContext _Context;
        private readonly SemaphoreSlim _CapacityLock;
        private readonly DatabaseDriver _Database;
        private readonly MissionLaunchBackoff _LaunchBackoff;
        private readonly ArmadaSettings _Settings;
        private readonly UsageSelectionBlockerStore _UsageSelection;
        private readonly VesselAdmissionLockRegistry _VesselAdmissionLocks;
        private readonly TenantAdmission _TenantAdmission;
        private readonly Armada.Core.Services.Routing.DispatchParallelAdmission _DispatchParallel;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="service">The mission service facade.</param>
        /// <param name="context">State and services shared by the mission services.</param>
        /// <exception cref="ArgumentNullException">A parameter is null.</exception>
        internal MissionAdmissionPipeline(MissionService service, MissionServiceContext context)
        {
            _Service = service ?? throw new ArgumentNullException(nameof(service));
            _Context = context ?? throw new ArgumentNullException(nameof(context));
            _CapacityLock = context.CapacityLock;
            _Database = context.Database;
            _LaunchBackoff = context.LaunchBackoff;
            _Settings = context.Settings;
            _UsageSelection = context.UsageSelection;
            _VesselAdmissionLocks = context.VesselAdmissionLocks;
            _TenantAdmission = new TenantAdmission(context.Database);
            _DispatchParallel = new Armada.Core.Services.Routing.DispatchParallelAdmission(context.Database);
        }

        #endregion

        #region Internal-Methods

        internal async Task<MissionAssignmentBlocker?> GetAssignmentBlockerCoreAsync(Mission mission, CancellationToken token,
            Action<CaptainAdmissionSelection>? observeSelection = null)
        {
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            // It waits for the same answer as the slices that have not started, and the same words say so.
            if (mission.Status == MissionStatusEnum.AwaitingAmendment) return await _Context.PlanAmendments.FindHoldAsync(mission, token).ConfigureAwait(false);
            if (mission.Status != MissionStatusEnum.Pending) return null;

            MissionAssignmentBlocker blocker = new MissionAssignmentBlocker();

            Vessel? vessel = String.IsNullOrEmpty(mission.VesselId) ? null : await _Database.Vessels.ReadAsync(mission.VesselId, token).ConfigureAwait(false);
            // Only a mission that works in a dock needs a vessel (AG-6.7); the others are admitted on a stand-in.
            if (vessel == null && mission.WorkspaceKind != WorkspaceKindEnum.Dock) vessel = WorkspaceVessel.For(mission);
            if (vessel == null)
            {
                blocker.Reason = MissionAssignmentBlockerReasonEnum.VesselMissing;
                blocker.Summary = String.IsNullOrEmpty(mission.VesselId)
                    ? "This mission has no vessel, so it cannot be assigned. Create it again on a vessel, or as work without a repository (workspace kind Scratch or None)."
                    : "This mission's vessel no longer exists, so it cannot be assigned.";
                return blocker;
            }

            if (MissionCaptainRouter.UsesSharedLocalAndWorkingDirectory(vessel))
            {
                blocker.Reason = MissionAssignmentBlockerReasonEnum.VesselMisconfigured;
                blocker.Summary = "Vessel " + vessel.Name + " uses the same directory for its local repository and working directory, so a dock cannot be provisioned. Change the vessel's working directory.";
                return blocker;
            }

            if (_LaunchBackoff.TryGet(mission.Id, out MissionLaunchFailure? launchFailure)) return MissionWaitCoordinator.LaunchFailingBlocker(launchFailure);

            ReadinessAdmissionOutcome readiness = await EvaluateReadinessAdmissionAsync(mission, token).ConfigureAwait(false);
            if (readiness.Blocker != null) return readiness.Blocker;

            MissionAssignmentBlocker? admission = await EvaluateSafetyAdmissionAsync(mission, vessel, token).ConfigureAwait(false);
            if (admission != null) return admission;
            MissionAssignmentBlocker? globalAdmission = await _Context.MissionCaptainRouter.EvaluateGlobalAdmissionAsync(token).ConfigureAwait(false);
            if (globalAdmission != null) return globalAdmission;
            MissionAssignmentBlocker? parallel = await _DispatchParallel.EvaluateAsync(mission, token).ConfigureAwait(false);
            if (parallel != null) return parallel;

            if (_Settings.EffectiveUsageSelection.Mode != UsageSelectionModeEnum.Disabled
                && _UsageSelection.TryGetBlocker(mission.Id, out UsageSelectionTransientBlocker? usageFailure)
                && usageFailure.PolicyKey == _Context.MissionUsageSelector.UsagePolicyKey() && usageFailure.RetryUtc > DateTime.UtcNow) return usageFailure.Blocker;

            CaptainAdmissionSelection selection = await SelectCaptainAdmissionAsync(mission, token).ConfigureAwait(false);
            MissionAssignmentBlocker? allowedSet = AllowedSetBlocker(selection);
            if (allowedSet != null)
            {
                observeSelection?.Invoke(selection);
                await _Context.MissionCaptainRouter.DescribeCaptainsAsync(allowedSet, selection.Visible, selection.Mission, token).ConfigureAwait(false);
                return allowedSet;
            }
            if (_Settings.EffectiveUsageSelection.Mode == UsageSelectionModeEnum.Enforce && selection.Visible.Count > 0 && !String.IsNullOrWhiteSpace(mission.TenantId))
            {
                try
                {
                    UsageSelectionSnapshot usage = await _Context.MissionUsageSelector.BuildUsageSelectionAsync(selection, _Settings.EffectiveUsageSelection.Copy(), token).ConfigureAwait(false);
                    if (usage.Evaluation.SelectedCaptainId == null)
                        return MissionUsageSelector.AddRecoveryAdvice(new MissionAssignmentBlocker { Reason = MissionAssignmentBlockerReasonEnum.NoEligibleCaptain,
                            SelectionReasonCode = usage.Evaluation.ReasonCode, Summary = "No captain currently satisfies the configured usage policy.",
                            SelectionNextReconsiderUtc = usage.Evaluation.Candidates.FirstOrDefault()?.NextReconsiderUtc }, mission, usage);
                    selection.Selected = selection.Visible.Single(c => c.Id == usage.Evaluation.SelectedCaptainId);
                }
                catch (System.Data.Common.DbException)
                { return new MissionAssignmentBlocker { Reason = MissionAssignmentBlockerReasonEnum.NoEligibleCaptain, SelectionReasonCode = "SelectionPersistenceUnavailable", Summary = "Selection evidence is temporarily unavailable." }; }
            }
            observeSelection?.Invoke(selection);
            blocker = CaptainGateBlocker(mission, selection, out List<Captain> full);
            switch (blocker.Reason)
            {
                case MissionAssignmentBlockerReasonEnum.NoEligibleCaptain when !selection.CapacityExclusions.Values.Contains(blocker):
                    await _Context.MissionCaptainRouter.DescribeCaptainsAsync(blocker, selection.Visible, selection.Mission, token).ConfigureAwait(false);
                    break;
                case MissionAssignmentBlockerReasonEnum.NoIdleCaptain:
                case MissionAssignmentBlockerReasonEnum.CaptainConcurrencyLimit:
                    await _Context.MissionCaptainRouter.DescribeCaptainsAsync(blocker, selection.Visible, selection.Mission, token).ConfigureAwait(false);
                    if (blocker.Reason == MissionAssignmentBlockerReasonEnum.NoIdleCaptain && blocker.CaptainCount == 1 && blocker.Captains.Count == 1)
                        blocker.Summary = "Waiting for a captain: " + (blocker.Captains[0].CaptainName ?? blocker.Captains[0].CaptainId) + " is " + blocker.Captains[0].Detail + ".";
                    break;
            }
            return blocker;
        }

        // AG-2.17: the mission may use only the captains its dispatcher was given, and none of them can take it. One that is
        // busy, or held by its login, has a reason of its own to wait for.
        internal static MissionAssignmentBlocker? AllowedSetBlocker(CaptainAdmissionSelection selection)
        {
            if (selection.Eligibility.AllowedCaptainIds == null || selection.Selected != null) return null;
            List<string> reasons = new List<string>();
            foreach (Captain captain in selection.Visible)
            {
                CaptainEligibilityFailure? failure = MissionCaptainRouter.EvaluateCaptainIneligibility(captain, selection.Mission, selection.Eligibility);
                if (failure == null) return null;
                bool loginWait = failure.Code == UsageSelectionReasonCodes.LoginConcurrencyLimit || failure.Code == UsageSelectionReasonCodes.HarborLacksRuntimeLogins || failure.Code == UsageSelectionReasonCodes.LoginInactive;
                if (loginWait && MissionCaptainRouter.TargetAdmits(captain, selection.Mission, selection.Eligibility)) return null;
                reasons.Add(captain.Name + " (" + failure.Summary + ")");
            }

            MissionAssignmentBlocker blocker = new MissionAssignmentBlocker
            {
                Reason = MissionAssignmentBlockerReasonEnum.NoCaptainInAllowedSet,
                Summary = "Waiting for a captain: " + (reasons.Count == 0 ? "the employee that asked for this mission may use no captain that exists now."
                    : "none of the captains the employee that asked for it may use can take it: " + String.Join("; ", reasons.Take(MissionAssignmentBlocker.MaxListed)) + ".")
            };
            blocker.Advice.Add(new AssignmentBlockerAdvice { Text = "Restart the mission with a captain you choose to lift the limit.", TargetType = "mission", TargetId = selection.Mission.Id });
            return blocker;
        }

        // The captain gate (routing, eligibility, captain capacity, placement) as one typed reason (RS-4.6). Dispatch
        // records it as is; the read-only assignment blocker adds per-captain detail on top.
        internal MissionAssignmentBlocker CaptainGateBlocker(Mission mission, CaptainAdmissionSelection selection, out List<Captain> full)
        {
            MissionAssignmentBlocker blocker = new MissionAssignmentBlocker();
            Mission routingView = selection.Mission;
            List<Captain> allCaptains = selection.Visible;
            full = new List<Captain>();
            if (allCaptains.Count == 0)
            {
                blocker.Reason = MissionAssignmentBlockerReasonEnum.NoCaptains;
                blocker.Summary = "Waiting for a captain: there are no captains. Create one to run missions.";
                blocker.Advice.Add(new AssignmentBlockerAdvice { Text = "Add an eligible captain to run this mission.", Action = AssignmentBlockerActionEnum.AddCaptain, TargetType = "captain" });
                return blocker;
            }
            if (selection.Selected != null)
            {
                // Placement and launch policy are dispatch-only gates; the last dispatch result is their answer.
                if (_Context.MissionWaitCoordinator.GetAdmissionResult(mission.Id)?.Blocker is MissionAssignmentBlocker placementWait
                    && placementWait.Reason == MissionAssignmentBlockerReasonEnum.PlacementWaiting)
                {
                    blocker.Reason = MissionAssignmentBlockerReasonEnum.PlacementWaiting;
                    blocker.Summary = placementWait.Summary;
                }
                else
                {
                    blocker.Reason = MissionAssignmentBlockerReasonEnum.AwaitingDispatch;
                    blocker.Summary = "A captain is free; the mission is assigned on the next dispatch cycle.";
                }
                return blocker;
            }
            if (selection.RoutingEligible.Count > 0 && selection.CapacityExclusions.Count == selection.RoutingEligible.Count)
            {
                MissionAssignmentBlocker capacity = selection.CapacityExclusions[selection.RoutingEligible[0].Id];
                foreach (AssignmentBlockerAdvice advice in selection.CapacityExclusions.Values.SelectMany(item => item.Advice)
                    .DistinctBy(item => new { item.Action, item.TargetId, item.Setting }).Take(MissionAssignmentBlocker.MaxListed).ToList())
                    if (!capacity.Advice.Contains(advice)) capacity.Advice.Add(advice);
                return capacity;
            }
            full = allCaptains.Where(c => ((c.State == CaptainStateEnum.Working && c.ActiveMissionCount > 0) || (c.ActiveTurnCount > 0 && (c.State == CaptainStateEnum.Idle || c.State == CaptainStateEnum.Working)))
                && c.CurrentSessionId == null && MissionCaptainRouter.CaptainIneligibilityReason(c, routingView, selection.Eligibility) == null).ToList();
            if (full.Count == 0 && selection.Available.Count > 0)
            {
                MissionAssignmentBlocker? loginHold = LoginConcurrencyBlocker(routingView, selection) ?? LoginHostBlocker(routingView, selection);
                if (loginHold != null) return loginHold;
                blocker.Reason = MissionAssignmentBlockerReasonEnum.NoEligibleCaptain;
                blocker.Summary = "Waiting for a captain: no available captain may take this mission"
                    + (!String.IsNullOrEmpty(routingView.EmployeeName) ? " (employee " + routingView.EmployeeName + ")" : "")
                    + (routingView.Tier.HasValue ? " (tier " + routingView.Tier.Value + " or higher)" : "")
                    + ". Check the employee's captain priorities and the captains' allowed employees and tiers."
                    + (selection.Eligibility.ExcludedAuthors.Count > 0 && selection.Available.Any(c => selection.Eligibility.ExcludedAuthors.Contains(c.Id))
                        ? " Available captains that ran an earlier stage of the reviewed work are excluded because ExcludeReviewAuthorsFromJudge is on." : "");
                if (selection.Eligibility.EnvelopeGate != null && !selection.Eligibility.EnvelopeGate.AnyCompatibleCaptain())
                    blocker.Summary = "Waiting for a captain: no captain meets the Worker eligibility envelope or may run the Worker employee. "
                        + WorkerEnvelopeRules.Describe(selection.Eligibility.EnvelopeGate.Envelope)
                        + " Give a captain a model profile that meets it, or change the vessel's envelope.";
                ApplyRoutingRuleBlocker(blocker, routingView, selection);
                return blocker;
            }
            blocker.Reason = full.Count > 0 ? MissionAssignmentBlockerReasonEnum.CaptainConcurrencyLimit : MissionAssignmentBlockerReasonEnum.NoIdleCaptain;
            if (full.Count > 0)
            {
                blocker.SetBlockingMissions(full.SelectMany(c => c.ActiveMissionIds));
                AddCaptainCapacityAdvice(blocker, full);
            }
            List<DateTime> quarantineEnds = allCaptains
                .Where(c => c.State == CaptainStateEnum.Quarantined && c.QuarantineUntilUtc.HasValue)
                .Select(c => c.QuarantineUntilUtc!.Value)
                .ToList();
            if (allCaptains.All(c => c.State == CaptainStateEnum.Quarantined) && quarantineEnds.Count > 0) blocker.UntilUtc = quarantineEnds.Min();
            blocker.Summary = full.Count > 0
                ? "Eligible captains have no free mission slots: " + String.Join("; ", full.Take(MissionAssignmentBlocker.MaxListed)
                    .Select(c => c.Name + " " + (c.ActiveMissionCount + c.ActiveTurnCount) + " running / limit " + c.MaxConcurrency
                        + (c.ActiveMissionCount > c.MaxConcurrency ? " (limit below current usage; running work continues)" : ""))) + "."
                : "Waiting for a captain: every captain is busy.";
            return blocker;
        }

        // 2.0.0: a suspended tenant's missions wait, and a tenant at its MaxConcurrentMissions waits for a slot.
        internal async Task<MissionAssignmentBlocker?> EvaluateTenantAdmissionAsync(Mission mission, CancellationToken token)
        {
            if (String.IsNullOrEmpty(mission.TenantId)) return null;
            List<Captain> captains = await _Context.MissionDispatchPass.PassCaptainsAsync(token).ConfigureAwait(false);
            return await _TenantAdmission.EvaluateAsync(mission, captains, token).ConfigureAwait(false);
        }

        internal async Task<MissionAssignmentBlocker?> EvaluateSafetyAdmissionAsync(Mission mission, Vessel vessel, CancellationToken token, bool dispatching = false)
        {
            MissionAssignmentBlocker? tenantBlocker = await EvaluateTenantAdmissionAsync(mission, token).ConfigureAwait(false);
            if (tenantBlocker != null) return tenantBlocker;

            // A scratch or workspace-less mission holds no dock: the vessel's locks and limits guard its repository, so
            // they neither hold such a mission back nor count one that runs.
            if (mission.WorkspaceKind != WorkspaceKindEnum.Dock) return null;
            List<Mission> running = (await _Context.MissionCaptainRouter.ActiveMissionsOnVesselAsync(vessel.Id, token).ConfigureAwait(false))
                .Where(m => m.WorkspaceKind == WorkspaceKindEnum.Dock && m.Id != mission.Id && (m.Status == MissionStatusEnum.Assigned || m.Status == MissionStatusEnum.InProgress || m.Status == MissionStatusEnum.Verifying)).ToList();
            BranchHolder? held = await _Context.BranchHolds.FindAsync(mission, vessel, dispatching, token).ConfigureAwait(false);
            MissionAssignmentBlocker? safety = MissionAdmissionEvaluator.RunningLocks(mission, vessel, running,
                running.Where(_Context.MissionScopeGuard.IsBroadScope).ToList(), _Context.MissionScopeGuard.IsBroadScope(mission), held);
            return safety ?? await _Context.MissionCaptainRouter.EvaluateVesselAdmissionAsync(mission, vessel, token).ConfigureAwait(false);
        }

        internal static MissionAssignmentBlocker EndpointUnavailable(ModelEndpoint endpoint, string reason)
        {
            MissionAssignmentBlocker result = new MissionAssignmentBlocker { Reason = MissionAssignmentBlockerReasonEnum.EndpointUnavailable,
                Summary = "Endpoint " + endpoint.Name + " is " + reason + ". Increasing concurrency will not make it available." };
            result.Advice.Add(new AssignmentBlockerAdvice { Text = "Review the endpoint's enabled state and health before retrying.",
                Action = AssignmentBlockerActionEnum.EditEndpoint, TargetType = "endpoint", TargetId = endpoint.Id });
            return result;
        }

        internal async Task<CaptainAdmissionSelection> SelectCaptainAdmissionAsync(Mission mission, CancellationToken token, bool recordEnvelope = false)
        {
            Mission view = mission.AdmissionView();
            if (!String.IsNullOrEmpty(view.TenantId))
                view.UsageRecovery = await _Database.CaptainSelections.ReadRecoveryAsync(view.TenantId, view.Id, token).ConfigureAwait(false);
            await _Context.MissionCaptainRouter.ResolvePreferredCaptainAsync(view, token, persist: false).ConfigureAwait(false);
            CaptainEligibilityContext context = await _Context.MissionCaptainRouter.BuildCaptainEligibilityContextAsync(view, token).ConfigureAwait(false);
            List<Captain> visible = (await _Context.MissionDispatchPass.PassCaptainsAsync(token).ConfigureAwait(false))
                .Where(c => MissionCaptainRouter.CaptainVisibleToMission(c, view) && (context.AllowedCaptainIds == null || context.AllowedCaptainIds.Contains(c.Id))).ToList();
            foreach (Captain captain in visible) captain.MaxConcurrency = ConcurrencyClamp.CaptainLimit(captain.MaxConcurrency, _Settings.Concurrency.MaxCaptainConcurrency);
            CaptainAdmissionSelection selection = new()
            {
                Mission = view, Eligibility = context, Visible = visible,
                Available = visible.Where(c => c.HasMissionCapacity).ToList()
            };
            WorkerEnvelopeGate? envelope = context.EnvelopeGate;
            selection.Selected = await _Context.MissionCaptainRouter.FindRoutedCaptainAsync(view, envelope, selection, token).ConfigureAwait(false);
            WorkerEnvelopeOutcomeEnum outcome = WorkerEnvelopeOutcomeEnum.Assigned;
            if (selection.Selected == null && envelope != null)
            {
                selection.Selected = envelope.SelectTierUp(view);
                if (selection.Selected != null) selection.RoutingBuckets.Add(new CaptainRoutingBucket { ReasonCode = "WorkerEnvelopeTierUp", Captains = new List<Captain> { selection.Selected } });
                outcome = selection.Selected != null ? WorkerEnvelopeOutcomeEnum.TieredUp
                    : envelope.AnyCompatibleCaptain() ? WorkerEnvelopeOutcomeEnum.Waiting : WorkerEnvelopeOutcomeEnum.NoEligibleCaptain;
            }
            if (recordEnvelope && envelope != null)
                await _Context.WorkerEnvelopeService.RecordWorkerEnvelopeDecisionAsync(view, envelope, outcome, selection.Selected, token).ConfigureAwait(false);
            return selection;
        }

        // Readiness never claims capacity or mutates missions. Dispatch alone applies a failed-slice
        // transition; diagnostics use the exact same observation without side effects.
        internal async Task<ReadinessAdmissionOutcome> EvaluateReadinessAdmissionAsync(
            Mission mission, CancellationToken token)
        {
            FreezeHold? hold = await _Context.Lineages.Gate.FindHoldAsync(mission.TenantId ?? "", mission.EmployeeId, mission.LineageId, token).ConfigureAwait(false);
            if (hold != null)
                return new ReadinessAdmissionOutcome(new MissionAssignmentBlocker
                {
                    Reason = MissionAssignmentBlockerReasonEnum.Frozen,
                    Summary = "Freeze " + hold.FreezeId + " holds this mission" + (String.IsNullOrWhiteSpace(hold.Reason) ? "." : ": " + hold.Reason!.Trim().TrimEnd('.') + ".") + " It starts when the freeze is released."
                });

            MissionAssignmentBlocker? amendment = await _Context.PlanAmendments.FindHoldAsync(mission, token).ConfigureAwait(false);
            if (amendment != null) return new ReadinessAdmissionOutcome(amendment);

            if (!String.IsNullOrEmpty(mission.DependsOnMissionId))
            {
                Mission? dependency = await _Database.Missions.ReadAsync(mission.DependsOnMissionId, token).ConfigureAwait(false);
                MissionAssignmentBlocker? dependencyBlocker = MissionAdmissionEvaluator.Dependency(mission, dependency,
                    dependency != null && MissionHandoffService.IsPipelineHandoffPrepared(mission, dependency));
                if (dependencyBlocker != null)
                {
                    string? ended = await EndedDependency.ReasonAsync(_Database, mission, dependency, token).ConfigureAwait(false);
                    if (ended != null)
                    {
                        dependencyBlocker.Reason = MissionAssignmentBlockerReasonEnum.DependencyNotFinished;
                        dependencyBlocker.Summary = ended + " This mission waits for that change. Restart the other mission, or answer the question in Needs You whether this one may start without it."
                            + " When it only waits because both touch the same files, Armada releases it by itself.";
                    }
                    return new ReadinessAdmissionOutcome(dependencyBlocker);
                }
            }

            HierarchyReadiness hierarchy = await _Context.MissionHierarchyService.EvaluateParentReadinessAsync(mission, token).ConfigureAwait(false);
            if (hierarchy.Blocker != null) return new ReadinessAdmissionOutcome(hierarchy.Blocker);

            IntegrationBarrierState barrier = await _Context.IntegrationBarrierService.EvaluateIntegrationBarrierAsync(mission, token).ConfigureAwait(false);
            if (barrier.FailedMission != null)
            {
                Mission failed = barrier.FailedMission;
                string transition = _Settings.BlockDependentsOfFailedStages ? "blocked" : "cancelled";
                MissionAssignmentBlocker blocker = new MissionAssignmentBlocker
                {
                    Reason = MissionAssignmentBlockerReasonEnum.WaitingForVoyageWorkers,
                    Summary = "Mission '" + failed.Title + "' in another slice ended " + failed.Status
                        + "; this integration will not run without it and is " + transition
                        + " on the next dispatch pass. Restart that mission to continue."
                };
                blocker.SetBlockingMissions(new[] { failed.Id });
                return new ReadinessAdmissionOutcome(blocker, failed);
            }
            if (barrier.Waiting)
                return new ReadinessAdmissionOutcome(new MissionAssignmentBlocker
                {
                    Reason = MissionAssignmentBlockerReasonEnum.WaitingForVoyageWorkers,
                    Summary = barrier.WaitingSummary ?? "Waiting for the voyage's other implementation pipelines, including reviews and checks, to settle."
                });
            return ReadinessAdmissionOutcome.Ready;
        }

        /// <inheritdoc />
        internal async Task<bool> TryAdmitVerificationResumeAsync(Mission mission, Captain captain, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(mission.VesselId)) return false;
            Vessel? vessel = await _Database.Vessels.ReadAsync(mission.VesselId, token).ConfigureAwait(false);
            if (vessel == null) return false;
            if (!String.IsNullOrEmpty(mission.VoyageId))
            {
                Voyage? voyage = await _Database.Voyages.ReadAsync(mission.VoyageId, token).ConfigureAwait(false);
                if (MissionVoyageRunnability.StopsMission(mission, voyage)) return false;
            }
            TimeSpan timeout = TimeSpan.FromSeconds(_Settings.Concurrency.AdmissionLockTimeoutSeconds);
            using IDisposable? vesselLease = await _VesselAdmissionLocks.TryEnterAsync(vessel.Id, timeout, token).ConfigureAwait(false);
            if (vesselLease == null || await EvaluateSafetyAdmissionAsync(mission, vessel, token).ConfigureAwait(false) != null) return false;
            if (!await _CapacityLock.WaitAsync(timeout, token).ConfigureAwait(false)) return false;
            try
            {
                _Context.MissionDispatchPass.PassRevalidateUnderLock();
                if (await _Context.MissionCaptainRouter.EvaluateGlobalAdmissionAsync(token).ConfigureAwait(false) != null) return false;
                Captain? current = await _Database.Captains.ReadAsync(captain.Id, token).ConfigureAwait(false);
                if (current == null || !current.HasMissionCapacity || !MissionCaptainRouter.CaptainVisibleToMission(current, mission)
                    || current.QuarantineUntilUtc > DateTime.UtcNow) return false;
                Mission routingView = mission.AdmissionView();
                if (!String.IsNullOrEmpty(mission.TenantId)) routingView.UsageRecovery = await _Database.CaptainSelections.ReadRecoveryAsync(mission.TenantId, mission.Id, token).ConfigureAwait(false);
                await _Context.MissionCaptainRouter.ResolvePreferredCaptainAsync(routingView, token, persist: false).ConfigureAwait(false);
                CaptainEligibilityContext eligibility = await _Context.MissionCaptainRouter.BuildCaptainEligibilityContextAsync(routingView, token).ConfigureAwait(false);
                if (MissionCaptainRouter.CaptainIneligibilityReason(current, routingView, eligibility) != null) return false;
                List<Captain> admitted = await _Context.MissionLauncher.ApplyCapacityLimitsAsync(new List<Captain> { current }, routingView, token).ConfigureAwait(false);
                if (admitted.Count == 0) return false;
                if (_Service.CanAssignMissionAsync != null && !await _Service.CanAssignMissionAsync(routingView, current).ConfigureAwait(false)) return false;
                if (_Settings.EffectiveUsageSelection.Mode == UsageSelectionModeEnum.Enforce && String.IsNullOrWhiteSpace(mission.TenantId)) return false;
                if (_Settings.EffectiveUsageSelection.Mode != UsageSelectionModeEnum.Disabled && !String.IsNullOrEmpty(mission.TenantId))
                {
                    CaptainAdmissionSelection repair = new CaptainAdmissionSelection { Mission = routingView, Eligibility = eligibility,
                        Visible = new List<Captain> { current }, Available = new List<Captain> { current }, Selected = current,
                        RoutingBuckets = new List<CaptainRoutingBucket> { new CaptainRoutingBucket { ReasonCode = "RepairCaptain", Captains = new List<Captain> { current } } } };
                    UsageSelectionSnapshot snapshot = await _Context.MissionUsageSelector.BuildUsageSelectionAsync(repair, _Settings.EffectiveUsageSelection.Copy(), token).ConfigureAwait(false);
                    if (snapshot.Settings.Mode == UsageSelectionModeEnum.Enforce && snapshot.Evaluation.SelectedCaptainId != current.Id) return false;
                    if (_Context.MissionUsageSelector.UsagePolicyKey() != System.Text.Json.JsonSerializer.Serialize(snapshot.Settings)) return false;
                    string? executionHost = mission.AssignedHarborId ?? _Service.UsageSelectionLocalHostId;
                    UsageSelectionCandidate? repairUsage = snapshot.Evaluation.Candidates.SingleOrDefault(c => c.Candidate.CaptainId == current.Id)?.Candidate;
                    if (snapshot.Settings.Mode == UsageSelectionModeEnum.Enforce && (String.IsNullOrWhiteSpace(executionHost)
                        || repairUsage?.IdentityVerified == true && repairUsage.ConfigurationMatches && snapshot.Evidence.TryGetValue(current.Id, out UsageSelectionAccountEvidence? observed) && observed.HostId != executionHost)) return false;
                    CaptainSelectionRecordSet records = UsageSelectionRecordBuilder.Build(snapshot, mission, CaptainSelectionTriggers.Repair, admitted: true);
                    records.AdmissionHostId = executionHost;
                    using CaptainSelectionStage admissionStage = CaptainSelectionTelemetry.Stage("transaction", mission.Id);
                    CaptainSelectionAdmissionReceipt receipt = snapshot.Settings.Mode == UsageSelectionModeEnum.Enforce
                        ? await _Database.CaptainSelections.TryAdmitEnforcedRepairAsync(records, mission.LastUpdateUtc, _Settings.Concurrency.MaxCaptainConcurrency, token).ConfigureAwait(false)
                        : await _Database.CaptainSelections.TryAdmitObservedRepairAsync(records, mission.LastUpdateUtc, _Settings.Concurrency.MaxCaptainConcurrency, token).ConfigureAwait(false);
                    MissionUsageSelector.RecordAdmissionTelemetry(mission, admissionStage, snapshot, records, receipt);
                    if (receipt.Claimed) _Context.MissionUsageSelector.NotifySelectionChanged(mission, records.Decision.Id, CaptainSelectionOutcomes.Admitted);
                    return receipt.Claimed;
                }
                return await _Database.CaptainSelections.TryAdmitLegacyRepairAsync(current.Id, mission.Id, mission.LastUpdateUtc, mission.AssignedHarborId ?? _Service.UsageSelectionLocalHostId,
                    _Settings.Concurrency.MaxCaptainConcurrency, token).ConfigureAwait(false);
            }
            finally { _Context.MissionDispatchPass.NoteClaimAttempt(); _CapacityLock.Release(); }
        }

        #endregion

        #region Private-Methods

        // RS-8.4, RS-8.7: when every available captain is excluded by the same hard routing rule, the blocker names it with a
        // selection reason code (context_too_small or judge_strength) and says what would let the mission run.
        private static void ApplyRoutingRuleBlocker(MissionAssignmentBlocker blocker, Mission mission, CaptainAdmissionSelection selection)
        {
            List<string?> codes = selection.Available.Select(c => MissionCaptainRouter.EvaluateCaptainIneligibility(c, mission, selection.Eligibility)?.Code).ToList();
            if (codes.Count == 0) return;
            if (codes.All(c => c == "JudgeStrength" || c == "JudgeDetection") && codes.Contains("JudgeDetection"))
            {
                blocker.SelectionReasonCode = JudgeStrengthRule.BlockerCode;
                blocker.Summary = "Waiting for a Judge: no available captain meets the pipeline's Judge strength rule for work of tier " + selection.Eligibility.JudgeRequiredTier + ". "
                    + String.Join(" ", selection.Available.Where(c => selection.Eligibility.DetectionRefusals.ContainsKey(c.Id)).Take(3).Select(c => c.Name + " " + selection.Eligibility.DetectionRefusals[c.Id] + "."))
                    + " Use another captain or employee for the review, lower verification.minDetectionRate for the tier, or set the pipeline's judgeStrength to ProceedAndFlag.";
            }
            else if (codes.All(c => c == "JudgeStrength"))
            {
                blocker.SelectionReasonCode = JudgeStrengthRule.BlockerCode;
                blocker.Summary = "Waiting for a Judge: the pipeline's Judge strength rule needs a captain of tier " + selection.Eligibility.JudgeRequiredTier
                    + " or higher (the highest tier among the stages it reviews), and no available captain has it. A stronger captain takes it when"
                    + " one is free; set the pipeline's judgeStrength to ProceedAndFlag to run it on the best available Judge instead.";
            }
            else if (codes.All(c => c == "ContextTooSmall"))
            {
                blocker.SelectionReasonCode = MissionPromptFit.BlockerCode;
                blocker.Summary = "Waiting for a captain: no available captain's served context can hold this mission's prompt (description, output"
                    + " contract and handoff). Use a captain with a larger context, raise the endpoint's context length, or shorten the description.";
            }
        }

        // ML-2.9: when no captain may take the mission and some are held only because their runtime login already runs its
        // MaxConcurrentMissions, the mission waits for a login slot (a capacity hold), not for an eligible captain.
        internal static MissionAssignmentBlocker? LoginConcurrencyBlocker(Mission mission, CaptainAdmissionSelection selection)
        {
            List<Captain> held = selection.Available
                .Where(c => MissionCaptainRouter.EvaluateCaptainIneligibility(c, mission, selection.Eligibility)?.Code == UsageSelectionReasonCodes.LoginConcurrencyLimit
                    && MissionCaptainRouter.TargetAdmits(c, mission, selection.Eligibility))
                .ToList();
            if (held.Count == 0) return null;

            List<RuntimeLoginRoutingFact> logins = held
                .Select(c => selection.Eligibility.LoginFacts.TryGetValue(c.LoginId!, out RuntimeLoginRoutingFact? fact) ? fact : null)
                .Where(f => f != null && f.MaxConcurrentMissions.HasValue)
                .Select(f => f!)
                .GroupBy(f => f.LoginId, StringComparer.Ordinal)
                .Select(g => g.First())
                .OrderBy(f => f.LoginId, StringComparer.Ordinal)
                .ToList();
            if (logins.Count == 0) return null;

            HashSet<string> loginIds = new HashSet<string>(logins.Select(f => f.LoginId), StringComparer.Ordinal);
            return LoginConcurrencyBlocker(logins, selection.Visible.Where(c => c.LoginId != null && loginIds.Contains(c.LoginId)).SelectMany(c => c.ActiveMissionIds));
        }

        // The LoginConcurrencyLimit hold for logins at their MaxConcurrentMissions, naming the missions that hold the slots.
        // Shared by admission and by the claim transaction's re-check (a claim refused because a concurrent dispatch took
        // the login's last slot).
        internal static MissionAssignmentBlocker LoginConcurrencyBlocker(List<RuntimeLoginRoutingFact> logins, IEnumerable<string> blockingMissionIds)
        {
            MissionAssignmentBlocker blocker = new MissionAssignmentBlocker
            {
                Reason = MissionAssignmentBlockerReasonEnum.LoginConcurrencyLimit,
                SelectionReasonCode = UsageSelectionReasonCodes.LoginConcurrencyLimit,
                Summary = "Waiting for a runtime login slot: " + String.Join("; ", logins.Take(MissionAssignmentBlocker.MaxListed)
                    .Select(f => "login " + f.Label + " runs " + f.ActiveMissionCount + " / limit " + f.MaxConcurrentMissions!.Value))
                    + ". A slot opens when a mission on the login finishes."
            };
            blocker.SetBlockingMissions(blockingMissionIds);
            foreach (RuntimeLoginRoutingFact login in logins.Take(MissionAssignmentBlocker.MaxListed))
            {
                int limit = login.MaxConcurrentMissions!.Value;
                int? suggested = limit < 64 ? Math.Min(64, Math.Max(limit, login.ActiveMissionCount) + 1) : null;
                blocker.Advice.Add(new AssignmentBlockerAdvice
                {
                    Text = suggested.HasValue
                        ? "To admit one more mission on login " + login.Label + " now, raise its MaxConcurrentMissions from " + limit + " to " + suggested + ", or bind another login."
                        : "Wait for a mission on login " + login.Label + " to finish, or bind another login.",
                    TargetType = "runtime_login",
                    TargetId = login.LoginId,
                    Setting = "MaxConcurrentMissions",
                    CurrentValue = limit,
                    SuggestedValue = suggested
                });
            }
            return blocker;
        }

        // ML-2.7 and ML-2.19: when no captain may take the mission and some are held only because their runtime login's
        // Harbor predates runtime logins, or because the login is inactive (drained), the mission is held with that typed
        // reason and the action that clears it, instead of the generic "no eligible captain" (or a launch failure).
        internal static MissionAssignmentBlocker? LoginHostBlocker(Mission mission, CaptainAdmissionSelection selection)
        {
            List<Captain> oldHarbor = HeldBy(mission, selection, UsageSelectionReasonCodes.HarborLacksRuntimeLogins);
            if (oldHarbor.Count > 0)
            {
                List<RuntimeLoginRoutingFact> logins = FactsOf(oldHarbor, selection);
                List<string> harbors = logins.Where(f => !String.IsNullOrEmpty(f.HarborId)).Select(f => f.HarborId!).Distinct(StringComparer.Ordinal)
                    .OrderBy(h => h, StringComparer.Ordinal).ToList();
                MissionAssignmentBlocker blocker = new MissionAssignmentBlocker
                {
                    Reason = MissionAssignmentBlockerReasonEnum.HarborLacksRuntimeLogins,
                    SelectionReasonCode = UsageSelectionReasonCodes.HarborLacksRuntimeLogins,
                    Summary = "Waiting for a Harbor update: " + String.Join("; ", logins.Take(MissionAssignmentBlocker.MaxListed)
                        .Select(f => "login " + f.Label + " is on Harbor " + (f.HarborId ?? "(unknown)")))
                        + ", which does not support runtime logins (capability '" + Armada.Core.Harbor.HarborCapabilityFlags.RuntimeLogins
                        + "'). Update the Harbor, or bind the captain to a login it can run."
                };
                foreach (string harbor in harbors.Take(MissionAssignmentBlocker.MaxListed))
                {
                    blocker.Advice.Add(new AssignmentBlockerAdvice
                    {
                        Text = "Update the Harbor " + harbor + " to Armada 1.6.0 or later so it can run captains as their runtime logins.",
                        TargetType = "harbor",
                        TargetId = harbor
                    });
                }
                return blocker;
            }

            List<Captain> inactive = HeldBy(mission, selection, UsageSelectionReasonCodes.LoginInactive);
            if (inactive.Count > 0)
            {
                List<RuntimeLoginRoutingFact> logins = FactsOf(inactive, selection);
                HashSet<string> loginIds = new HashSet<string>(logins.Select(f => f.LoginId), StringComparer.Ordinal);
                MissionAssignmentBlocker blocker = new MissionAssignmentBlocker
                {
                    Reason = MissionAssignmentBlockerReasonEnum.LoginInactive,
                    SelectionReasonCode = UsageSelectionReasonCodes.LoginInactive,
                    Summary = "Waiting for a runtime login: " + String.Join("; ", logins.Take(MissionAssignmentBlocker.MaxListed)
                        .Select(f => "login " + f.Label + " is inactive (drained)" + (f.ActiveMissionCount > 0 ? ", " + f.ActiveMissionCount + " mission(s) still running" : ", idle")))
                        + ". Reactivate the login, or bind its captains to another login."
                };
                blocker.SetBlockingMissions(selection.Visible.Where(c => c.LoginId != null && loginIds.Contains(c.LoginId)).SelectMany(c => c.ActiveMissionIds));
                foreach (RuntimeLoginRoutingFact login in logins.Take(MissionAssignmentBlocker.MaxListed))
                {
                    blocker.Advice.Add(new AssignmentBlockerAdvice
                    {
                        Text = "Reactivate login " + login.Label + " (update it with Active true) once its maintenance is done, or bind another login.",
                        TargetType = "runtime_login",
                        TargetId = login.LoginId,
                        Setting = "Active"
                    });
                }
                return blocker;
            }

            return null;
        }

        private static List<Captain> HeldBy(Mission mission, CaptainAdmissionSelection selection, string code)
        {
            return selection.Available
                .Where(c => MissionCaptainRouter.EvaluateCaptainIneligibility(c, mission, selection.Eligibility)?.Code == code && MissionCaptainRouter.TargetAdmits(c, mission, selection.Eligibility))
                .ToList();
        }

        private static List<RuntimeLoginRoutingFact> FactsOf(List<Captain> held, CaptainAdmissionSelection selection)
        {
            return held
                .Select(c => selection.Eligibility.LoginFacts.TryGetValue(c.LoginId!, out RuntimeLoginRoutingFact? fact) ? fact : null)
                .Where(f => f != null)
                .Select(f => f!)
                .GroupBy(f => f.LoginId, StringComparer.Ordinal)
                .Select(g => g.First())
                .OrderBy(f => f.LoginId, StringComparer.Ordinal)
                .ToList();
        }

        private void AddCaptainCapacityAdvice(MissionAssignmentBlocker blocker, List<Captain> full)
        {
            blocker.Advice.Add(new AssignmentBlockerAdvice { Text = "Add another eligible captain to run work in parallel.",
                Action = AssignmentBlockerActionEnum.AddCaptain, TargetType = "captain" });
            foreach (Captain captain in full.Take(MissionAssignmentBlocker.MaxListed - 1))
            {
                if (captain.Runtime != AgentRuntimeEnum.Mux && captain.Runtime != AgentRuntimeEnum.ApiEndpoint) continue;
                int effective = Math.Min(captain.MaxConcurrency, _Settings.Concurrency.MaxCaptainConcurrency);
                AssignmentBlockerAdvice advice = MissionAdmissionEvaluator.Capacity(MissionAssignmentBlockerReasonEnum.CaptainConcurrencyLimit,
                    captain.Name, captain.ActiveMissionCount + captain.ActiveTurnCount, effective, AssignmentBlockerActionEnum.EditCaptain,
                    "captain", captain.Id, "MaxConcurrency", _Settings.Concurrency.MaxCaptainConcurrency).Advice[0];
                advice.Text = captain.Name + ": " + advice.Text;
                if (!advice.SuggestedValue.HasValue && effective == _Settings.Concurrency.MaxCaptainConcurrency)
                {
                    advice.Text = captain.Name + " is capped by the server's MaxCaptainConcurrency (" + effective + "). Update settings.json or add a captain.";
                    advice.Action = null;
                    advice.Setting = "Concurrency.MaxCaptainConcurrency";
                }
                blocker.Advice.Add(advice);
            }
        }

        #endregion
    }
}
