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
    /// Routes a mission to a captain: eligibility, persona and tier rules, preferred captains, and routing notes.
    /// </summary>
    internal sealed class MissionCaptainRouter
    {
        #region Private-Members

        private readonly MissionServiceContext _Context;
        private readonly DatabaseDriver _Database;
        private readonly string _Header;
        private readonly MissionLaunchBackoff _LaunchBackoff;
        private readonly LoggingModule _Logging;
        private readonly ArmadaSettings _Settings;

        private PersonaOutcomeStatsService? _OutcomeStats = null;

        /// <summary>Event recorded when observed stage speed decided which captain took a stage (R17-5.19).</summary>
        internal const string SpeedRankedEventType = "mission.routing_speed";

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="service">The mission service facade.</param>
        /// <param name="context">State and services shared by the mission services.</param>
        /// <exception cref="ArgumentNullException">A parameter is null.</exception>
        internal MissionCaptainRouter(MissionService service, MissionServiceContext context)
        {
            if (service == null) throw new ArgumentNullException(nameof(service));
            _Context = context ?? throw new ArgumentNullException(nameof(context));
            _Database = context.Database;
            _Header = context.Header;
            _LaunchBackoff = context.LaunchBackoff;
            _Logging = context.Logging;
            _Settings = context.Settings;
        }

        #endregion

        #region Internal-Methods

        /// <summary>
        /// The persona a mission is routed as: its own, or Worker for a mission dispatched without one (a plain dispatch
        /// with no pipeline, create_mission, a fleet action), so persona captain priorities and voyage captain
        /// assignments apply to it like any Worker stage.
        /// </summary>
        internal static string RoutingPersona(Mission mission)
        {
            return String.IsNullOrWhiteSpace(mission.Persona) ? PersonaCatalog.Worker : mission.Persona!.Trim();
        }

        internal async Task<bool> HasStrictCaptainOverrideAsync(Mission mission, CancellationToken token)
        {
            // The voyage assignments are read only when the mission has no target of its own.
            if (CaptainTargetResolver.MissionTarget(mission) != null) return IsStrictCaptainOverride(mission, new List<CaptainAssignmentOverride>());
            List<CaptainAssignmentOverride> overrides = await ReadVoyageCaptainOverridesAsync(mission.VoyageId, token).ConfigureAwait(false);
            return IsStrictCaptainOverride(mission, overrides);
        }

        internal static bool IsStrictCaptainOverride(Mission mission, List<CaptainAssignmentOverride> overrides)
        {
            // A mission's own target wins over the voyage assignment (ML-5.5); a strict Captain target pins its captain.
            CaptainTarget? own = CaptainTargetResolver.MissionTarget(mission);
            if (own != null)
                return own.Kind == CaptainTargetKindEnum.Captain && own.Strict && !String.IsNullOrEmpty(own.CaptainId)
                    && String.Equals(own.CaptainId, mission.RequestedCaptainId, StringComparison.Ordinal);
            CaptainAssignmentOverride? chosen = CaptainTargetResolver.ChooseAssignment(overrides, RoutingPersona(mission));
            return chosen?.StrictCaptain == true && !String.IsNullOrEmpty(chosen.CaptainId);
        }

        /// <summary>
        /// Why an idle captain may not take a mission, or null when it may. Uses the same rules as the assignment
        /// blocker's eligibility check, so the two cannot disagree.
        /// </summary>
        /// <param name="captain">Captain, assumed idle.</param>
        /// <param name="mission">Mission.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A short English reason, or null when the captain is eligible.</returns>
        /// <exception cref="ArgumentNullException">The captain or mission is null.</exception>
        internal async Task<string?> CaptainIneligibilityReasonAsync(Captain captain, Mission mission, CancellationToken token = default)
        {
            if (captain == null) throw new ArgumentNullException(nameof(captain));
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            mission = mission.AdmissionView();
            await ResolvePreferredCaptainAsync(mission, token, persist: false).ConfigureAwait(false);
            CaptainEligibilityContext context = await BuildCaptainEligibilityContextAsync(mission, token).ConfigureAwait(false);
            return CaptainIneligibilityReason(captain, mission, context);
        }

        internal async Task<CaptainEligibilityContext> BuildCaptainEligibilityContextAsync(Mission mission, CancellationToken token)
        {
            CaptainEligibilityContext context = new CaptainEligibilityContext();
            context.RoutingPersona = RoutingPersona(mission);
            if (!String.IsNullOrEmpty(mission.RequestedCaptainId))
            {
                Captain? requested = await _Context.MissionDispatchPass.PassCaptainAsync(mission.RequestedCaptainId, token).ConfigureAwait(false);
                context.InactiveRequestedCaptain = requested?.Active == false;
            }
            List<Captain> visible = (await _Context.MissionDispatchPass.PassCaptainsAsync(token).ConfigureAwait(false)).Where(c => CaptainVisibleToMission(c, mission)).ToList();
            // Review authors only change eligibility when they are excluded; otherwise they are merely less preferred. Both the
            // exclusion and the Judge strength rule compare models, so another captain on an author's model counts as an author.
            await AddJudgeRulesAsync(context, mission, visible, token).ConfigureAwait(false);
            await AddStageExclusionsAsync(context, mission, token).ConfigureAwait(false);
            await AddContextFitAsync(context, mission, visible, token).ConfigureAwait(false);
            await AddOutcomeScoresAsync(context, mission, visible, token).ConfigureAwait(false);
            await AddStageSpeedsAsync(context, mission, token).ConfigureAwait(false);
            context.EscalatedToRequestedCaptain = !String.IsNullOrEmpty(mission.RequestedCaptainId) && (IntegrationBarrier.IsEscalatedRework(mission)
                || mission.EscalationCount > 0);
            context.UsageFallbackAuthorized = _Settings.EffectiveUsageSelection.Mode == UsageSelectionModeEnum.Enforce && mission.UsageRecovery?.AllowFallback == true;
            context.UsageFallbackRequired = _Settings.EffectiveUsageSelection.Mode == UsageSelectionModeEnum.Enforce
                && !String.IsNullOrEmpty(mission.RequestedCaptainId) && mission.UsageRecovery?.AllowFallback != true;
            // One read of the voyage assignments serves the strict-pin check and the target resolution below.
            List<CaptainAssignmentOverride> assignments = await ReadVoyageCaptainOverridesAsync(mission.VoyageId, token).ConfigureAwait(false);
            context.StrictCaptainOverride = IsStrictCaptainOverride(mission, assignments);
            if (String.IsNullOrEmpty(mission.RequestedCaptainId))
            {
                context.DefaultCaptainId = await PersonaDefaultCaptainIdAsync(mission, context.RoutingPersona, token).ConfigureAwait(false);
                context.Persona = await _Context.MissionDispatchPass.PassPersonaAsync(mission.TenantId, context.RoutingPersona, mission.UserId, token).ConfigureAwait(false);
            }
            context.EnvelopeGate = await _Context.WorkerEnvelopeService.BuildWorkerEnvelopeGateAsync(mission, token).ConfigureAwait(false);

            // ML-5.5: one resolution of target and strategy precedence, shared by eligibility, buckets and usage ranking.
            CaptainAssignmentOverride? assignment = CaptainTargetResolver.ChooseAssignment(assignments, context.RoutingPersona);
            // Without a requested captain the persona was read above, and a null result means it does not exist.
            Persona? routingPersona = String.IsNullOrEmpty(mission.RequestedCaptainId) ? context.Persona
                : await _Context.MissionDispatchPass.PassPersonaAsync(mission.TenantId, context.RoutingPersona, mission.UserId, token).ConfigureAwait(false);
            context.Routing = CaptainTargetResolver.Resolve(mission, assignment, routingPersona, _Settings.EffectiveUsageSelection.Strategy);
            context.LoginFacts = await ReadLoginFactsAsync(mission.TenantId, visible, token).ConfigureAwait(false);
            context.EvaluatedUtc = DateTime.UtcNow;
            return context;
        }

        internal async Task<Dictionary<string, RuntimeLoginRoutingFact>> ReadLoginFactsAsync(string? tenantId, IEnumerable<Captain> captains, CancellationToken token)
        {
            List<string> loginIds = captains.Where(c => !String.IsNullOrEmpty(c.LoginId)).Select(c => c.LoginId!).Distinct(StringComparer.Ordinal).ToList();
            if (loginIds.Count == 0) return new Dictionary<string, RuntimeLoginRoutingFact>(StringComparer.Ordinal);
            try
            {
                Dictionary<string, RuntimeLoginRoutingFact> facts = await _Context.RuntimeLoginFacts.ReadAsync(tenantId, loginIds, token).ConfigureAwait(false);
                return facts ?? new Dictionary<string, RuntimeLoginRoutingFact>(StringComparer.Ordinal);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
            {
                // Facts are advisory: an unavailable source never blocks routing, it only drops the login constraints.
                _Logging.Warn(_Header + "runtime login facts unavailable; routing without login constraints: " + ex.Message);
                return new Dictionary<string, RuntimeLoginRoutingFact>(StringComparer.Ordinal);
            }
        }

        internal static string? CaptainIneligibilityReason(Captain captain, Mission mission, CaptainEligibilityContext context)
            => EvaluateCaptainIneligibility(captain, mission, context)?.Summary;

        internal static CaptainEligibilityFailure? EvaluateCaptainIneligibility(Captain captain, Mission mission, CaptainEligibilityContext context)
        {
            CaptainEligibilityFailure Failure(string code, string summary) => new CaptainEligibilityFailure { Code = code, Summary = summary };
            // The selector, diagnostics and repair admission all apply this predicate. Requested and persona-default
            // captains bypass the ordinary persona/tier fence; safety, scope, authorship and envelopes still apply.
            if (context.InactiveRequestedCaptain && (!context.UsageFallbackAuthorized || captain.Id == mission.RequestedCaptainId)) return Failure("RequestedCaptainInactive", "requested captain is inactive; enable Active before assigning new work");
            if (!captain.Active) return Failure("CaptainInactive", "inactive; enable Active before assigning new work");
            if (context.ExcludedAuthors.Contains(captain.Id)) return Failure("ReviewAuthorExcluded", "authored an earlier stage");
            if (context.StageExclusions.TryGetValue(captain.Id, out string? rerouteReason)) return Failure("StageRerouted", "this stage was rerouted away from it (" + rerouteReason + ")");
            if (!CaptainVisibleToMission(captain, mission)) return Failure("CaptainScopeMismatch", "belongs to another tenant or user");
            if (captain.QuarantineUntilUtc.HasValue && captain.QuarantineUntilUtc > DateTime.UtcNow) return Failure(UsageQuotaHold.IsQuotaOwned(captain.QuarantineReason) ? "AccountQuotaExhausted" : "CaptainQuarantined", "quarantined");
            if (!String.IsNullOrEmpty(captain.LoginId) && context.LoginFacts.TryGetValue(captain.LoginId, out RuntimeLoginRoutingFact? login))
            {
                string? loginReason = login.BlockingReason(context.EvaluatedUtc);
                if (loginReason != null) return Failure(loginReason, LoginBlockSummary(loginReason, login));
            }
            if (context.EnvelopeGate != null && context.EnvelopeGate.Exclusions.TryGetValue(captain.Id, out string? envelopeReason)) return Failure("WorkerEnvelopeIncompatible", envelopeReason);
            if (context.ContextExclusions.TryGetValue(captain.Id, out string? contextReason)) return Failure("ContextTooSmall", contextReason);
            if (!String.IsNullOrEmpty(mission.RequestedCaptainId) && captain.Id == mission.RequestedCaptainId) return null;
            if (context.EscalatedToRequestedCaptain) return Failure("RequestedCaptainEscalation", "escalated to another captain");
            if (context.StrictCaptainOverride) return Failure("StrictCaptainOverride", "the voyage requires another captain");
            if (context.UsageFallbackRequired) return Failure("FallbackPermissionRequired", "preferred captain fallback requires administrator authorization");
            if (context.JudgePolicy == JudgeStrengthPolicyEnum.Wait && !JudgeStrengthRule.Meets(captain, context.JudgeRequiredTier))
                return Failure("JudgeStrength", "tier " + CaptainTierSelector.EffectiveTier(captain) + " is below the reviewed work's tier " + context.JudgeRequiredTier!.Value + " (Judge strength rule)");
            // ML-5.6: a Login or Runtime target is an explicit choice like a requested captain, so a matching captain
            // bypasses the persona and tier fences; a strict target admits nothing else.
            CaptainTarget? target = String.IsNullOrEmpty(mission.RequestedCaptainId) ? context.Routing.BucketTarget : null;
            if (target != null)
            {
                string? mismatch = CaptainTargetResolver.MismatchReason(target, captain);
                if (mismatch == null) return null;
                if (target.Strict) return Failure(mismatch, "not " + target.Describe() + " (strict " + context.Routing.TargetSource.ToString().ToLowerInvariant() + " target)");
            }
            if (context.DefaultCaptainId != null && captain.Id == context.DefaultCaptainId) return null;
            if (!String.IsNullOrEmpty(captain.AllowedPersonas) && !CaptainAllowsPersona(captain, context.RoutingPersona)) return Failure("PersonaNotAllowed", "persona not allowed");
            if (mission.Tier.HasValue && !CaptainTierSelector.CanHandle(captain, mission.Tier.Value)) return Failure("TierBelowRequirement", "tier below " + mission.Tier.Value);
            if (context.Persona != null && context.Persona.CaptainPriorities.Count > 0
                && !PersonaCaptainPrioritySelector.AllowsGeneralFallback(context.Persona)
                && PersonaCaptainPrioritySelector.Select(context.Persona, new List<Captain> { captain }) == null
                && !(context.EnvelopeGate != null && context.EnvelopeGate.CanEscalateTo(captain, mission)))
                return Failure("PersonaPriorityMismatch", "not in persona " + context.Persona.Name + "'s captain priorities");
            return null;
        }

        // Whether the mission's strict pin (a strict Captain target or voyage assignment, an escalation to the requested
        // captain, or a strict Login or Runtime target) lets this captain take it at all. EvaluateCaptainIneligibility
        // reports a login hold before the pin, so a hold built from login reasons (an older Harbor, a full login) must skip
        // captains the pin rules out: freeing their login would not start the mission.
        internal static bool TargetAdmits(Captain captain, Mission mission, CaptainEligibilityContext context)
        {
            if (!String.IsNullOrEmpty(mission.RequestedCaptainId))
                return captain.Id == mission.RequestedCaptainId || !(context.StrictCaptainOverride || context.EscalatedToRequestedCaptain);
            CaptainTarget? target = context.Routing.BucketTarget;
            return target == null || !target.Strict || CaptainTargetResolver.MismatchReason(target, captain) == null;
        }

        internal static bool CaptainVisibleToMission(Captain captain, Mission mission)
        {
            return captain.TenantId == mission.TenantId && (captain.UserId == null || mission.PreviewAnyUser || captain.UserId == mission.UserId);
        }

        /// <summary>
        /// Add what each of the mission's tenant's captains is doing to a blocker (the first
        /// <see cref="MissionAssignmentBlocker.MaxListed"/> by name; the full count goes in CaptainCount). Idle captains
        /// also say whether they may take the mission, for example "idle (not assigned: persona not allowed)".
        /// </summary>
        /// <param name="blocker">Blocker to add captain statuses to.</param>
        /// <param name="captains">Captains to describe.</param>
        /// <param name="mission">Mission the blocker explains.</param>
        /// <param name="token">Cancellation token.</param>
        /// <exception cref="ArgumentNullException">The blocker, captains or mission is null.</exception>
        internal async Task DescribeCaptainsAsync(MissionAssignmentBlocker blocker, List<Captain> captains, Mission mission, CancellationToken token = default)
        {
            if (blocker == null) throw new ArgumentNullException(nameof(blocker));
            if (captains == null) throw new ArgumentNullException(nameof(captains));
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            mission = mission.AdmissionView();
            await ResolvePreferredCaptainAsync(mission, token, persist: false).ConfigureAwait(false);
            // Only captains in the mission's tenant are described, so the explanation never names another tenant's work.
            string? tenantId = mission.TenantId;
            IEnumerable<Captain> visible = String.IsNullOrEmpty(tenantId)
                ? captains
                : captains.Where(c => String.Equals(c.TenantId, tenantId, StringComparison.Ordinal));
            CaptainEligibilityContext? eligibility = null;
            List<Captain> ordered = visible.OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase).ThenBy(c => c.Id, StringComparer.Ordinal).ToList();
            blocker.CaptainCount = ordered.Count;
            foreach (Captain captain in ordered.Take(MissionAssignmentBlocker.MaxListed))
            {
                MissionAssignmentCaptainStatus status = new MissionAssignmentCaptainStatus
                {
                    CaptainId = captain.Id,
                    CaptainName = captain.Name,
                    State = captain.State
                };

                switch (captain.State)
                {
                    case CaptainStateEnum.Idle:
                        if (eligibility == null) eligibility = await BuildCaptainEligibilityContextAsync(mission, token).ConfigureAwait(false);
                        string? ineligibleReason = CaptainIneligibilityReason(captain, mission, eligibility);
                        status.EligibleForMission = ineligibleReason == null;
                        status.Detail = ineligibleReason == null ? "idle (assigned)" : "idle (not assigned: " + ineligibleReason + ")";
                        break;
                    case CaptainStateEnum.Working:
                        status.MissionId = captain.ActiveMissionIds.Count == 1 ? captain.ActiveMissionIds[0] : null;
                        Mission? current = status.MissionId == null ? null : await _Database.Missions.ReadAsync(status.MissionId, token).ConfigureAwait(false);
                        status.Detail = current != null ? "working on mission '" + current.Title + "'" : "working on another mission";
                        break;
                    case CaptainStateEnum.Planning:
                        PlanningSession? planning = !String.IsNullOrEmpty(captain.CurrentSessionId)
                            ? await _Database.PlanningSessions.ReadAsync(captain.CurrentSessionId, token).ConfigureAwait(false)
                            : (await _Database.PlanningSessions.EnumerateByCaptainAsync(captain.Id, token).ConfigureAwait(false))
                            .Where(p => p.Status == PlanningSessionStatusEnum.Created || p.Status == PlanningSessionStatusEnum.Active || p.Status == PlanningSessionStatusEnum.Responding || p.Status == PlanningSessionStatusEnum.Stopping)
                            .OrderByDescending(p => p.LastUpdateUtc)
                            .FirstOrDefault();
                        if (planning != null && (planning.CaptainId != captain.Id || planning.TenantId != mission.TenantId || (planning.UserId != null && planning.UserId != mission.UserId))) planning = null;
                        status.PlanningSessionId = planning?.Id;
                        status.Detail = planning != null ? "in planning session '" + planning.Title + "'" : "reserved by a planning session";
                        break;
                    case CaptainStateEnum.Refining:
                        ObjectiveRefinementSession? refinement = !String.IsNullOrEmpty(captain.CurrentSessionId)
                            ? await _Database.ObjectiveRefinementSessions.ReadAsync(captain.CurrentSessionId, token).ConfigureAwait(false)
                            : (await _Database.ObjectiveRefinementSessions.EnumerateByCaptainAsync(captain.Id, token).ConfigureAwait(false))
                            .Where(r => r.Status == ObjectiveRefinementSessionStatusEnum.Created || r.Status == ObjectiveRefinementSessionStatusEnum.Active || r.Status == ObjectiveRefinementSessionStatusEnum.Responding || r.Status == ObjectiveRefinementSessionStatusEnum.Stopping)
                            .OrderByDescending(r => r.LastUpdateUtc)
                            .FirstOrDefault();
                        if (refinement != null && (refinement.CaptainId != captain.Id || refinement.TenantId != mission.TenantId || (refinement.UserId != null && refinement.UserId != mission.UserId))) refinement = null;
                        status.RefinementSessionId = refinement?.Id;
                        status.ObjectiveId = refinement?.ObjectiveId;
                        Objective? objective = refinement == null || String.IsNullOrEmpty(refinement.ObjectiveId) ? null : await _Database.Objectives.ReadAsync(refinement.ObjectiveId, token).ConfigureAwait(false);
                        status.Detail = objective != null
                            ? "refining backlog item '" + objective.Title + "' (stop the refinement session to free it)"
                            : "reserved by a backlog refinement session (stop the session to free it)";
                        break;
                    case CaptainStateEnum.Quarantined:
                        status.QuarantineUntilUtc = captain.QuarantineUntilUtc;
                        status.QuarantineReason = captain.QuarantineReason;
                        status.Detail = "quarantined"
                            + (!String.IsNullOrEmpty(captain.QuarantineReason) ? " (" + captain.QuarantineReason + ")" : "")
                            + (captain.QuarantineUntilUtc.HasValue ? " until " + captain.QuarantineUntilUtc.Value.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture) + " UTC" : "")
                            + "; release it from the captain page to use it sooner";
                        break;
                    case CaptainStateEnum.Stalled:
                        status.Detail = "stalled and awaiting recovery";
                        break;
                    case CaptainStateEnum.Stopping:
                        status.Detail = "stopping";
                        break;
                    case CaptainStateEnum.Analyzing:
                        status.Detail = "analyzing a vessel";
                        break;
                    default:
                        status.Detail = captain.State.ToString();
                        break;
                }

                if (captain.State == CaptainStateEnum.Working && captain.ActiveMissionCount > 0)
                {
                    status.Detail = captain.ActiveMissionCount + " / " + captain.MaxConcurrency + " mission slots in use";
                    if (captain.HasMissionCapacity)
                    {
                        eligibility ??= await BuildCaptainEligibilityContextAsync(mission, token).ConfigureAwait(false);
                        string? reason = CaptainIneligibilityReason(captain, mission, eligibility);
                        status.EligibleForMission = reason == null;
                        status.Detail += reason == null ? " (available for this mission)" : " (not assigned: " + reason + ")";
                    }
                }
                blocker.Captains.Add(status);
            }
        }

        internal async Task<Captain?> FindRoutedCaptainAsync(Mission mission, WorkerEnvelopeGate? envelopeGate, CaptainAdmissionSelection selection, CancellationToken token)
        {
            string? persona = RoutingPersona(mission);
            CaptainTierEnum? requiredTier = mission.Tier;
            string? requestedCaptainId = mission.RequestedCaptainId;
            CaptainEligibilityContext context = selection.Eligibility;
            List<Captain> idleCaptains = selection.Available.Where(c => CaptainIneligibilityReason(c, mission, context) == null).ToList();
            selection.RoutingEligible = idleCaptains.ToList();
            HashSet<string> reviewAuthors = await ReviewAuthorCaptainIdsAsync(mission, token).ConfigureAwait(false);
            bool? strictCache = null;
            async Task<bool> StrictRequestAsync()
            {
                strictCache ??= !String.IsNullOrEmpty(requestedCaptainId)
                    && (IntegrationBarrier.IsEscalatedRework(mission) || mission.EscalationCount > 0
                        || await HasStrictCaptainOverrideAsync(mission, token).ConfigureAwait(false));
                return strictCache.Value;
            }

            // R17-1.4: a captain whose own slots are all in use is not in any bucket below, so the explanation used to
            // read "routing excludes this captain". Route the full captains as though they were free: those that would
            // be in a bucket are waited on for capacity, not excluded.
            List<Captain> fullEligible = selection.Visible.Where(c => IsAtOwnCapacity(c) && CaptainIneligibilityReason(c, mission, context) == null).ToList();
            if (fullEligible.Count > 0)
            {
                List<Captain> pool = selection.RoutingEligible.Concat(fullEligible).ToList();
                bool strictRequest = await StrictRequestAsync().ConfigureAwait(false);
                foreach (CaptainRoutingBucket bucket in AssembleRoutingBuckets(mission, persona, requiredTier, requestedCaptainId, strictRequest, pool, reviewAuthors, context, _Settings.ExcludeReviewAuthorsFromJudge))
                    foreach (Captain captain in bucket.Captains)
                        if (IsAtOwnCapacity(captain)) selection.CapacityRoutable.Add(captain.Id);
            }

            idleCaptains = await _Context.MissionLauncher.ApplyCapacityLimitsAsync(idleCaptains, mission, token, selection.CapacityExclusions).ConfigureAwait(false);
            if (envelopeGate != null) envelopeGate.IdlePool = idleCaptains;
            if (idleCaptains.Count == 0)
                return null;

            // A captain that already failed to start this mission is used again only when no other idle captain could
            // take it (a single-captain setup keeps retrying with backoff). A strict assignment names its only captain.
            if (_LaunchBackoff.TryGet(mission.Id, out MissionLaunchFailure? priorFailures)
                && !(!String.IsNullOrEmpty(requestedCaptainId) && await HasStrictCaptainOverrideAsync(mission, token).ConfigureAwait(false)))
            {
                List<Captain> untried;
                lock (priorFailures.FailedCaptainIds) untried = idleCaptains.Where(c => !priorFailures.FailedCaptainIds.Contains(c.Id)).ToList();
                if (untried.Count > 0 && untried.Count < idleCaptains.Count)
                {
                    _Logging.Info(_Header + "mission " + mission.Id + " skips " + (idleCaptains.Count - untried.Count) + " captain(s) that already failed to start it");
                    idleCaptains = untried;
                    if (envelopeGate != null) envelopeGate.IdlePool = idleCaptains;
                }
            }

            bool strict = await StrictRequestAsync().ConfigureAwait(false);
            selection.RoutingBuckets.AddRange(AssembleRoutingBuckets(mission, persona, requiredTier, requestedCaptainId, strict, idleCaptains, reviewAuthors, context, _Settings.ExcludeReviewAuthorsFromJudge));
            return selection.RoutingBuckets.FirstOrDefault()?.Captains.FirstOrDefault();
        }

        // A captain running as many missions as its limit allows (not one that is idle, inactive or in a session).
        internal static bool IsAtOwnCapacity(Captain captain)
        {
            return captain.Active && captain.CurrentSessionId == null && captain.ActiveMissionCount > 0
                && captain.ActiveMissionCount >= captain.MaxConcurrency;
        }

        // The ordered routing buckets for a pool of eligible captains: requested captain or target, persona default,
        // Judge rules, then persona priorities, tiers and the rest. A strict request or strict target has no fallback
        // buckets. Pure: the same pool always yields the same buckets.
        private static List<CaptainRoutingBucket> AssembleRoutingBuckets(Mission mission, string? persona, CaptainTierEnum? requiredTier,
            string? requestedCaptainId, bool strictRequest, List<Captain> pool, HashSet<string> reviewAuthors, CaptainEligibilityContext context, bool excludeReviewAuthors)
        {
            List<CaptainRoutingBucket> groups = new List<CaptainRoutingBucket>();
            HashSet<string> grouped = new HashSet<string>(StringComparer.Ordinal);
            void AddGroup(string reason, IEnumerable<Captain> captains)
            {
                List<Captain> members = captains.Where(c => grouped.Add(c.Id)).ToList();
                if (members.Count > 0) groups.Add(new CaptainRoutingBucket { ReasonCode = reason, Captains = members });
            }
            void AddGeneral(IEnumerable<Captain> captains)
            {
                foreach (CaptainRoutingBucket group in BuildGeneralRoutingBuckets(mission, persona, requiredTier, requestedCaptainId,
                    captains.Where(c => !grouped.Contains(c.Id)).ToList(), context)) AddGroup(group.ReasonCode, group.Captains);
            }

            if (!String.IsNullOrEmpty(requestedCaptainId))
            {
                AddGroup("RequestedCaptain", pool.Where(c => c.Id == requestedCaptainId));
                // Strict and recovery assignments have no fallback buckets, including when their captain is absent.
                if (strictRequest) return groups;
            }
            else if (context.Routing.BucketTarget != null)
            {
                // ML-5.6: the resolved Login or Runtime target is one bucket ahead of persona buckets, so usage ranking
                // compares every matching login together. Judge rules still apply on top: a non-author that meets the
                // Judge strength rule first, then a non-author that does not, then an author.
                CaptainTarget target = context.Routing.BucketTarget;
                List<Captain> targeted = pool.Where(c => CaptainTargetResolver.Matches(target, c)).ToList();
                Func<Captain, long> speed = StageSpeedOrder.TieBreak(context, targeted);
                List<Captain> matching = targeted.OrderBy(c => StageSpeedOrder.Primary(context, c))
                    .ThenBy(c => c.ActiveMissionCount).ThenBy(speed).ThenBy(c => c.LastUpdateUtc).ThenBy(c => c.Id, StringComparer.Ordinal).ToList();
                bool judgeRule = context.JudgePolicy != JudgeStrengthPolicyEnum.Off;
                AddGroup("RequestedTarget", matching.Where(c => !reviewAuthors.Contains(c.Id) && (!judgeRule || JudgeStrengthRule.Meets(c, context.JudgeRequiredTier))));
                AddGroup("RequestedTargetJudgeException", matching.Where(c => !reviewAuthors.Contains(c.Id)));
                AddGroup("RequestedTargetAuthor", matching);
                // A strict target has no fallback buckets, including when none of its captains is idle.
                if (target.Strict) return groups;
                if (context.DefaultCaptainId != null) AddGroup("PersonaDefaultCaptain", pool.Where(c => c.Id == context.DefaultCaptainId));
            }
            else if (context.DefaultCaptainId != null)
                AddGroup("PersonaDefaultCaptain", pool.Where(c => c.Id == context.DefaultCaptainId));

            if (context.JudgePolicy != JudgeStrengthPolicyEnum.Off)
            {
                // RS-8.7: a Judge that meets the rule and is of another model family than every author first, then one that
                // meets the rule (ProceedAndFlag also falls through to the rest, and the assignment is flagged).
                AddGeneral(pool.Where(c => !reviewAuthors.Contains(c.Id) && !context.SameFamilyAsAuthors.Contains(c.Id)
                    && JudgeStrengthRule.Meets(c, context.JudgeRequiredTier)));
                AddGeneral(pool.Where(c => !reviewAuthors.Contains(c.Id) && JudgeStrengthRule.Meets(c, context.JudgeRequiredTier)));
            }
            if (reviewAuthors.Count > 0 && !excludeReviewAuthors)
                AddGeneral(pool.Where(c => !reviewAuthors.Contains(c.Id)));
            AddGeneral(pool);
            return groups;
        }

        /// <summary>
        /// Resolve and persist the preferred captain and fallback tier for a mission from an explicit value already
        /// set or the voyage-level override for the mission's persona. A persona's default captain is not persisted:
        /// it is a preference consulted on each dispatch tick (see PersonaDefaultCaptainIdAsync), so it never becomes
        /// a pin or a tier floor that keeps the mission waiting while other captains are idle. A dangling captain
        /// reference is left as-is and degrades to normal routing at assignment time. Best-effort: never throws for a
        /// missing persona/voyage.
        /// </summary>
        internal async Task ResolvePreferredCaptainAsync(Mission mission, CancellationToken token, bool persist = true)
        {
            if (mission == null) return;
            if (!String.IsNullOrEmpty(mission.RequestedCaptainId)) return;
            // ML-5.5: a mission's own target wins over the voyage assignment, so the assignment is not applied to it.
            if (CaptainTargetResolver.MissionTarget(mission) != null) return;
            string routingPersona = RoutingPersona(mission);

            string? resolvedCaptainId = null;
            CaptainTierEnum? resolvedTier = null;

            List<CaptainAssignmentOverride> overrides = await ReadVoyageCaptainOverridesAsync(mission.VoyageId, token).ConfigureAwait(false);

            // An exact per-persona override wins; a wildcard override ("*" or empty persona) applies to every
            // step and is the fallback. The wildcard lets a dispatch pin one captain regardless of pipeline
            // (including "Inherit", where the resolved stages are not known at dispatch time).
            CaptainAssignmentOverride? chosen = CaptainTargetResolver.ChooseAssignment(overrides, routingPersona);
            if (chosen != null)
            {
                resolvedCaptainId = String.IsNullOrEmpty(chosen.CaptainId) ? null : chosen.CaptainId;
                resolvedTier = chosen.FallbackTier;
            }

            if (String.IsNullOrEmpty(resolvedCaptainId) && resolvedTier == null) return;

            bool changed = false;
            if (!String.IsNullOrEmpty(resolvedCaptainId))
            {
                mission.RequestedCaptainId = resolvedCaptainId;
                changed = true;
            }

            if (mission.Tier == null)
            {
                if (resolvedTier != null)
                {
                    mission.Tier = resolvedTier;
                    changed = true;
                }
                else if (!String.IsNullOrEmpty(mission.RequestedCaptainId))
                {
                    CaptainTierEnum? preferredTier = await CaptainEffectiveTierAsync(mission.RequestedCaptainId, token).ConfigureAwait(false);
                    if (preferredTier != null)
                    {
                        mission.Tier = preferredTier;
                        changed = true;
                    }
                }
            }

            if (changed && persist)
            {
                mission.LastUpdateUtc = DateTime.UtcNow;
                await _Database.Missions.UpdateAsync(mission, token).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// The vessel's execution and verification missions, which the broad-scope and branch safety checks look
        /// at. One indexed projection (vessel and status, no outputs or diffs), read once per vessel per dispatch pass
        /// (D17, RS-4.7).
        /// </summary>
        internal Task<List<Mission>> ActiveMissionsOnVesselAsync(string vesselId, CancellationToken token)
            => _Context.MissionDispatchPass.PassRunningOnVesselAsync(vesselId, token);

        internal async Task<MissionAssignmentBlocker?> EvaluateGlobalAdmissionAsync(CancellationToken token)
            => (await _Context.MissionDispatchPass.PassCapacityAsync(token).ConfigureAwait(false)).GlobalBlocker();

        internal async Task<MissionAssignmentBlocker?> EvaluateVesselAdmissionAsync(Mission mission, Vessel vessel, CancellationToken token)
        {
            List<MissionAdmissionSnapshot> missions = await _Context.MissionDispatchPass.PassAdmissionSnapshotsAsync(vessel.Id, token).ConfigureAwait(false);
            MissionAssignmentBlocker? vesselBlocker = VesselAdmission.EvaluateSnapshots(mission, vessel, missions);
            if (vesselBlocker != null) return vesselBlocker;

            // R17-5.11, R17-5.14: the first stage of a plan slice also waits for the plan's parallel limit and for any
            // unfinished sibling slice it is not disjoint from.
            if (String.IsNullOrEmpty(mission.ArchitectSourceMissionId) || !mission.ArchitectPlanIndex.HasValue || mission.StartedUtc.HasValue) return null;
            Voyage? voyage = String.IsNullOrEmpty(mission.VoyageId) ? null : await _Context.MissionDispatchPass.PassVoyageAsync(mission.VoyageId!, token).ConfigureAwait(false);
            int maxParallelSlices = voyage?.MaxParallelSlices ?? _Settings.MaxParallelSlices;
            return SliceAdmission.Evaluate(mission, missions, maxParallelSlices, SliceDisjointness.HostIgnoresCase(!String.IsNullOrEmpty(vessel.PreferredHarborId)));
        }

        internal Task<Persona?> ReadPersonaByNameAsync(string? tenantId, string personaName, CancellationToken token, string? userId = null)
        {
            return PersonaScopeLookup.ReadAsync(_Database, tenantId, personaName, userId, token);
        }

        internal async Task<List<CaptainAssignmentOverride>> ReadVoyageCaptainOverridesAsync(string? voyageId, CancellationToken token)
        {
            if (String.IsNullOrEmpty(voyageId)) return new List<CaptainAssignmentOverride>();
            // ML-0.10: the relational rows first; a voyage without rows (written before 1.6.0) falls back to the JSON column.
            // One database read (one connection) returns whichever applies.
            return await _Context.MissionDispatchPass.PassVoyageAssignmentsAsync(voyageId, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Deserialize a voyage's captain-override JSON into a list. Returns an empty list for null, empty, or
        /// malformed input rather than throwing.
        /// </summary>
        /// <param name="json">Serialized override array, or null.</param>
        /// <returns>The parsed overrides, or an empty list.</returns>
        internal static List<CaptainAssignmentOverride> DeserializeCaptainOverrides(string? json)
        {
            if (String.IsNullOrWhiteSpace(json)) return new List<CaptainAssignmentOverride>();
            try
            {
                List<CaptainAssignmentOverride>? parsed = JsonSerializer.Deserialize<List<CaptainAssignmentOverride>>(json);
                return parsed ?? new List<CaptainAssignmentOverride>();
            }
            catch (JsonException)
            {
                return new List<CaptainAssignmentOverride>();
            }
        }

        /// <summary>
        /// Serialize a list of captain overrides for voyage persistence. Returns null when the list is null or
        /// empty so the column stays null rather than storing "[]".
        /// </summary>
        /// <param name="overrides">The overrides to serialize, or null.</param>
        /// <returns>The serialized JSON array, or null.</returns>
        internal static string? SerializeCaptainOverrides(List<CaptainAssignmentOverride>? overrides)
        {
            if (overrides == null || overrides.Count == 0) return null;
            return JsonSerializer.Serialize(overrides);
        }

        internal static bool CaptainAllowsPersona(Captain captain, string persona)
        {
            if (captain == null) throw new ArgumentNullException(nameof(captain));
            if (String.IsNullOrEmpty(persona)) return true;
            if (String.IsNullOrEmpty(captain.AllowedPersonas)) return true;

            try
            {
                List<string>? allowedPersonas = JsonSerializer.Deserialize<List<string>>(captain.AllowedPersonas);
                if (allowedPersonas != null)
                {
                    foreach (string allowedPersona in allowedPersonas)
                    {
                        if (PersonaCatalog.Matches(allowedPersona, persona))
                            return true;
                    }

                    return false;
                }
            }
            catch (JsonException)
            {
            }

            // AllowedPersonas is a JSON array of persona names. A value that does not deserialize is not searched as
            // text: the captain is treated as allowing no restricted persona until the setting is corrected.
            return false;
        }

        internal async Task RecordRoutingNotesAsync(Mission mission, Captain captain, CaptainAdmissionSelection selection, CancellationToken token)
        {
            CaptainEligibilityContext context = selection.Eligibility;
            List<ArmadaEvent> events = new List<ArmadaEvent>();
            if (context.JudgePolicy == JudgeStrengthPolicyEnum.ProceedAndFlag && !JudgeStrengthRule.Meets(captain, context.JudgeRequiredTier))
            {
                string message = "Judge strength exception: " + captain.Name + " (tier " + CaptainTierSelector.EffectiveTier(captain)
                    + ") judges work of tier " + context.JudgeRequiredTier!.Value + " because no captain that meets the rule was available.";
                _Logging.Warn(_Header + "mission " + mission.Id + ": " + message);
                events.Add(RoutingEvent(mission, captain, JudgeStrengthRule.ExceptionEventType, message, null));
            }
            CaptainRoutingBucket? bucket = selection.RoutingBuckets.FirstOrDefault(b => b.Captains.Any(c => c.Id == captain.Id));
            if (bucket != null && bucket.Captains.Any(c => context.OutcomeScores.ContainsKey(c.Id)))
            {
                List<CaptainOutcomeRank> ranks = bucket.Captains.Take(CaptainOutcomeRank.MaxListed).Select(c => CaptainOutcomeRank.From(c,
                    context.OutcomeScores.TryGetValue(c.Id, out PersonaOutcomeScore? score) ? score : null)).ToList();
                string message = "Outcome ranking (" + context.RoutingPersona + ", " + bucket.ReasonCode + ") chose " + captain.Name + ": "
                    + String.Join("; ", ranks.Select(r => r.Describe()));
                _Logging.Info(_Header + "mission " + mission.Id + ": " + message);
                events.Add(RoutingEvent(mission, captain, CaptainOutcomeRank.EventType, message, JsonSerializer.Serialize(ranks)));
            }
            string? speedNote = bucket == null ? null : StageSpeedOrder.Explain(context, bucket, captain);
            if (speedNote != null)
            {
                // R17-5.19: say when observed speed decided between captains that were otherwise equal (or under Fastest).
                string message = "Speed (" + context.Routing.Strategy + ", " + bucket!.ReasonCode + "): " + captain.Name + " " + speedNote;
                _Logging.Info(_Header + "mission " + mission.Id + ": " + message);
                events.Add(RoutingEvent(mission, captain, SpeedRankedEventType, message, null));
            }
            foreach (ArmadaEvent evt in events)
            {
                try
                {
                    await _Database.Events.CreateAsync(evt, token).ConfigureAwait(false);
                }
                catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
                {
                    _Logging.Warn(_Header + "could not record " + evt.EventType + " for mission " + mission.Id + ": " + ex.Message);
                }
            }
        }

        internal static bool UsesSharedLocalAndWorkingDirectory(Vessel vessel)
        {
            if (vessel == null) return false;
            if (String.IsNullOrWhiteSpace(vessel.LocalPath) || String.IsNullOrWhiteSpace(vessel.WorkingDirectory))
                return false;

            try
            {
                string localPath = Path.GetFullPath(vessel.LocalPath)
                    .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                string workingDirectory = Path.GetFullPath(vessel.WorkingDirectory)
                    .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                return String.Equals(localPath, workingDirectory, StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return String.Equals(vessel.LocalPath.Trim(), vessel.WorkingDirectory.Trim(), StringComparison.OrdinalIgnoreCase);
            }
        }

        #endregion

        #region Private-Methods

        private static string LoginBlockSummary(string reason, RuntimeLoginRoutingFact login)
        {
            if (reason == UsageSelectionReasonCodes.LoginCooldown)
                return "login " + login.Label + " is cooling down until " + login.CooldownUntilUtc!.Value.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture) + " UTC";
            if (reason == UsageSelectionReasonCodes.LoginConcurrencyLimit)
                return "login " + login.Label + " already runs " + login.ActiveMissionCount + " of " + login.MaxConcurrentMissions + " concurrent missions";
            if (reason == UsageSelectionReasonCodes.LoginInactive)
                return "login " + login.Label + " is inactive (drained); reactivate it to run new missions";
            if (reason == UsageSelectionReasonCodes.HarborLacksRuntimeLogins)
                return "login " + login.Label + " is on Harbor " + (login.HarborId ?? "(unknown)") + ", which does not support runtime logins; update the Harbor";
            return "login " + login.Label + " is " + (login.Exists ? login.Status.ToString().ToLowerInvariant() : "missing") + "; sign in again or verify it";
        }

        internal async Task<StageRerouteOptions> EvaluateRerouteAsync(Mission mission, string slowCaptainId, CancellationToken token)
        {
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            if (String.IsNullOrEmpty(slowCaptainId)) throw new ArgumentNullException(nameof(slowCaptainId));
            StageRerouteOptions options = new StageRerouteOptions();
            options.Strict = await HasStrictCaptainOverrideAsync(mission, token).ConfigureAwait(false);
            if (options.Strict) return options;

            // The stage as it would be routed after a reroute: not pinned to the slow captain, which is excluded.
            Mission view = mission.AdmissionView();
            if (String.Equals(view.RequestedCaptainId, slowCaptainId, StringComparison.Ordinal)) view.RequestedCaptainId = null;
            CaptainEligibilityContext context = await BuildCaptainEligibilityContextAsync(view, token).ConfigureAwait(false);
            context.StageExclusions[slowCaptainId] = "slow";
            foreach (Captain candidate in await _Context.MissionDispatchPass.PassCaptainsAsync(token).ConfigureAwait(false))
            {
                if (String.Equals(candidate.Id, slowCaptainId, StringComparison.Ordinal)) continue;
                if (EvaluateCaptainIneligibility(candidate, view, context) != null) continue;
                options.AlternativeEligible = true;
                options.AlternativeCaptainName = candidate.Name;
                break;
            }
            return options;
        }

        private async Task AddStageExclusionsAsync(CaptainEligibilityContext context, Mission mission, CancellationToken token)
        {
            if (mission.StageReroutes <= 0 || String.IsNullOrEmpty(mission.Id)) return;
            foreach (MissionCaptainExclusion exclusion in await _Database.Missions.ReadCaptainExclusionsAsync(mission.Id, token).ConfigureAwait(false))
                context.StageExclusions[exclusion.CaptainId] = exclusion.Reason ?? "slow";
        }

        private async Task<HashSet<string>> ReviewAuthorCaptainIdsAsync(Mission mission, CancellationToken token)
        {
            HashSet<string> authors = new HashSet<string>(StringComparer.Ordinal);
            if (!PersonaCatalog.Matches(mission.Persona, PersonaCatalog.Judge)) return authors;
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal) { mission.Id };
            string? parentId = mission.DependsOnMissionId;
            if (String.IsNullOrEmpty(parentId)) return authors;

            // Parents of a voyage mission come from one summary read of the voyage instead of one read per hop (RS-10.3).
            Dictionary<string, MissionSummary>? voyage = null;
            if (!String.IsNullOrEmpty(mission.VoyageId))
            {
                voyage = new Dictionary<string, MissionSummary>(StringComparer.Ordinal);
                foreach (MissionSummary summary in await _Database.Missions.EnumerateSummariesByVoyageAsync(mission.VoyageId, token).ConfigureAwait(false))
                    voyage[summary.Id] = summary;
            }

            while (!String.IsNullOrEmpty(parentId) && seen.Add(parentId))
            {
                string? parentVoyageId;
                string? parentPersona;
                string? parentCaptainId;
                string? nextId;
                if (voyage != null)
                {
                    if (!voyage.TryGetValue(parentId, out MissionSummary? summary)) break;
                    parentVoyageId = summary.VoyageId;
                    parentPersona = summary.Persona;
                    parentCaptainId = summary.CaptainId;
                    nextId = summary.DependsOnMissionId;
                }
                else
                {
                    Mission? parent = await _Database.Missions.ReadAsync(parentId, token).ConfigureAwait(false);
                    if (parent == null) break;
                    parentVoyageId = parent.VoyageId;
                    parentPersona = parent.Persona;
                    parentCaptainId = parent.CaptainId;
                    nextId = parent.DependsOnMissionId;
                }
                if (parentVoyageId != mission.VoyageId || PersonaCatalog.Matches(parentPersona, PersonaCatalog.Judge)) break;
                if (!String.IsNullOrEmpty(parentCaptainId)) authors.Add(parentCaptainId);
                if (PersonaCatalog.Matches(parentPersona, PersonaCatalog.Worker)) break;
                parentId = nextId;
            }
            return authors;
        }

        private static List<CaptainRoutingBucket> BuildGeneralRoutingBuckets(Mission mission, string? persona, CaptainTierEnum? requiredTier,
            string? requestedCaptainId, List<Captain> candidates, CaptainEligibilityContext context)
        {
            List<CaptainRoutingBucket> groups = new List<CaptainRoutingBucket>();
            HashSet<string> grouped = new HashSet<string>(StringComparer.Ordinal);
            void Add(string reason, IEnumerable<Captain> source, bool priority)
            {
                List<Captain> available = source.Where(c => !grouped.Contains(c.Id)).ToList();
                // Priority definitions use active count then ID, whereas general routing also uses last update.
                foreach (bool preferred in new[] { true, false })
                {
                    List<Captain> pool = available.Where(c => (!String.IsNullOrEmpty(persona) && PersonaCatalog.Matches(c.PreferredPersona, persona)) == preferred).ToList();
                    // RS-8.6: with outcome ranking on, captains whose model has enough results for the persona come first, best
                    // score first; the rest keep the load and last-update order. With no scores this is the 1.4.0 order.
                    // R17-5.18: the Fastest strategy ranks by observed stage speed first; otherwise speed breaks a load tie
                    // when every captain in the pool has a speed for the persona.
                    Func<Captain, long> speed = StageSpeedOrder.TieBreak(context, pool);
                    List<Captain> ordered = priority
                        ? pool.OrderBy(c => StageSpeedOrder.Primary(context, c)).ThenBy(c => c.ActiveMissionCount).ThenBy(speed).ThenBy(c => c.Id, StringComparer.Ordinal).ToList()
                        : pool.OrderBy(c => StageSpeedOrder.Primary(context, c))
                            .ThenBy(c => context.OutcomeScores.ContainsKey(c.Id) ? 0 : 1)
                            .ThenByDescending(c => context.OutcomeScores.TryGetValue(c.Id, out PersonaOutcomeScore? score) ? score.Score : 0)
                            .ThenBy(c => c.ActiveMissionCount).ThenBy(speed).ThenBy(c => c.LastUpdateUtc).ThenBy(c => c.Id, StringComparer.Ordinal).ToList();
                    if (ordered.Count == 0) continue;
                    foreach (Captain captain in ordered) grouped.Add(captain.Id);
                    groups.Add(new CaptainRoutingBucket { ReasonCode = reason + (preferred ? "PreferredPersona" : ""), Captains = ordered });
                }
            }
            if (String.IsNullOrEmpty(requestedCaptainId) && !String.IsNullOrEmpty(persona) && context.Persona != null && context.Persona.CaptainPriorities.Count > 0)
            {
                Persona definition = context.Persona;
                if (PersonaCaptainPrioritySelector.Validate(definition) != null) return groups;
                IEnumerable<PersonaCaptainPriority> priorities = definition.PriorityAvailability == PersonaPriorityAvailabilityEnum.WaitForFirstPriority
                    ? definition.CaptainPriorities.Take(1) : definition.CaptainPriorities;
                int index = 0;
                foreach (PersonaCaptainPriority priority in priorities)
                {
                    Add("PersonaPriority" + (++index), candidates.Where(c => c.Active && PersonaCaptainPrioritySelector.Matches(priority, c)
                        && (!requiredTier.HasValue || CaptainTierSelector.CanHandle(c, requiredTier.Value))), true);
                }
                if (!PersonaCaptainPrioritySelector.AllowsGeneralFallback(definition)) return groups;
            }
            if (requiredTier.HasValue)
            {
                foreach (CaptainTierEnum tier in candidates.Where(c => CaptainTierSelector.CanHandle(c, requiredTier.Value))
                    .Select(CaptainTierSelector.EffectiveTier).Distinct().OrderBy(t => t))
                    Add("Tier" + tier, candidates.Where(c => CaptainTierSelector.EffectiveTier(c) == tier), false);
            }
            else Add("EligibleCaptain", candidates, false);
            return groups;
        }

        private static List<Mission> BranchHolders(Mission mission, IEnumerable<Mission> vesselMissions)
        {
            if (String.IsNullOrEmpty(mission.BranchName)) return new List<Mission>();
            return vesselMissions.Where(m => m.Id != mission.Id
                && (m.Status == MissionStatusEnum.Assigned || m.Status == MissionStatusEnum.InProgress)
                && String.Equals(m.BranchName, mission.BranchName, StringComparison.Ordinal)).ToList();
        }

        private async Task<string?> PersonaDefaultCaptainIdAsync(Mission mission, string? routingPersona, CancellationToken token)
        {
            if (String.IsNullOrEmpty(routingPersona)) return null;
            Persona? persona = await _Context.MissionDispatchPass.PassPersonaAsync(mission.TenantId, routingPersona, mission.UserId, token).ConfigureAwait(false);
            // A nonempty hierarchy supersedes the legacy default captain.
            if (persona == null || persona.CaptainPriorities.Count > 0 || String.IsNullOrEmpty(persona.DefaultCaptainId)) return null;
            return persona.DefaultCaptainId;
        }

        private async Task<CaptainTierEnum?> CaptainEffectiveTierAsync(string captainId, CancellationToken token)
        {
            if (String.IsNullOrEmpty(captainId)) return null;
            Captain? captain = await _Context.MissionDispatchPass.PassCaptainAsync(captainId, token).ConfigureAwait(false);
            if (captain == null) return null;
            return CaptainTierSelector.EffectiveTier(captain);
        }

        private PersonaOutcomeStatsService OutcomeStats => _OutcomeStats ??= new PersonaOutcomeStatsService(_Database);

        private async Task AddJudgeRulesAsync(CaptainEligibilityContext context, Mission mission, List<Captain> visible, CancellationToken token)
        {
            if (!PersonaCatalog.Matches(mission.Persona, PersonaCatalog.Judge)) return;
            Voyage? voyage = String.IsNullOrEmpty(mission.VoyageId) ? null : await _Context.MissionDispatchPass.PassVoyageAsync(mission.VoyageId, token).ConfigureAwait(false);
            context.JudgePolicy = JudgeStrengthRule.Effective(voyage);
            if (!_Settings.ExcludeReviewAuthorsFromJudge && context.JudgePolicy == JudgeStrengthPolicyEnum.Off) return;

            List<Captain> authors = new List<Captain>();
            foreach (string authorId in await ReviewAuthorCaptainIdsAsync(mission, token).ConfigureAwait(false))
            {
                Captain? author = visible.FirstOrDefault(c => c.Id == authorId) ?? await _Context.MissionDispatchPass.PassCaptainAsync(authorId, token).ConfigureAwait(false);
                if (author != null) authors.Add(author);
            }
            HashSet<string> identities = new HashSet<string>(StringComparer.Ordinal);
            HashSet<string> families = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (Captain author in authors)
            {
                ModelEndpoint? endpoint = await CaptainEndpointAsync(author, token).ConfigureAwait(false);
                identities.Add(JudgeStrengthRule.ModelIdentity(author, endpoint));
                families.Add(ModelFamily.Of(author, endpoint));
            }
            if (context.JudgePolicy != JudgeStrengthPolicyEnum.Off) context.JudgeRequiredTier = JudgeStrengthRule.RequiredTier(authors);
            foreach (Captain captain in visible)
            {
                ModelEndpoint? endpoint = await CaptainEndpointAsync(captain, token).ConfigureAwait(false);
                if (families.Contains(ModelFamily.Of(captain, endpoint))) context.SameFamilyAsAuthors.Add(captain.Id);
                // ExcludeReviewAuthorsFromJudge compares model identity (RS-8.7): an author's captain and any other captain on
                // the same model are excluded.
                if (_Settings.ExcludeReviewAuthorsFromJudge && (authors.Any(a => a.Id == captain.Id) || identities.Contains(JudgeStrengthRule.ModelIdentity(captain, endpoint))))
                    context.ExcludedAuthors.Add(captain.Id);
            }
            if (_Settings.ExcludeReviewAuthorsFromJudge)
                foreach (Captain author in authors) context.ExcludedAuthors.Add(author.Id);
        }

        private async Task AddContextFitAsync(CaptainEligibilityContext context, Mission mission, List<Captain> visible, CancellationToken token)
        {
            foreach (Captain captain in visible)
            {
                ModelEndpoint? endpoint = await CaptainEndpointAsync(captain, token).ConfigureAwait(false);
                ModelProfile? profile = await CaptainProfileAsync(captain, token).ConfigureAwait(false);
                string? reason = MissionPromptFit.IneligibilityReason(mission, MissionPromptFit.ServedContext(endpoint, profile));
                if (reason != null) context.ContextExclusions[captain.Id] = reason;
            }
        }

        private async Task AddStageSpeedsAsync(CaptainEligibilityContext context, Mission mission, CancellationToken token)
        {
            if (String.IsNullOrEmpty(context.RoutingPersona)) return;
            try
            {
                StageSpeedReport report = await _Context.StageSpeeds.ReadAsync(mission.TenantId, token).ConfigureAwait(false);
                context.StageSpeeds = StageSpeedService.RankedP50(report, context.RoutingPersona);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
            {
                // Speed is advisory: without it routing keeps its order.
                _Logging.Warn(_Header + "stage speed skipped for mission " + mission.Id + ": " + ex.Message);
            }
        }

        private async Task AddOutcomeScoresAsync(CaptainEligibilityContext context, Mission mission, List<Captain> visible, CancellationToken token)
        {
            RoutingDataSettings settings = _Settings.RoutingData;
            if (!settings.RankByOutcomes || String.IsNullOrEmpty(context.RoutingPersona)) return;
            Dictionary<string, PersonaOutcomeScore> scores;
            try
            {
                scores = await OutcomeStats.ReadAsync(mission.TenantId, settings.HalfLifeDays, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
            {
                _Logging.Warn(_Header + "outcome ranking skipped for mission " + mission.Id + ": " + ex.Message);
                return;
            }
            foreach (Captain captain in visible)
            {
                ModelProfile? profile = await CaptainProfileAsync(captain, token).ConfigureAwait(false);
                if (profile == null) continue;
                string key = PersonaOutcomeStats.Key(ModelProfileRules.IdentityKey(profile.TenantId, profile.Identity), context.RoutingPersona);
                if (scores.TryGetValue(key, out PersonaOutcomeScore? score) && score.Samples >= settings.MinimumSamples)
                    context.OutcomeScores[captain.Id] = score;
            }
        }

        private async Task<ModelEndpoint?> CaptainEndpointAsync(Captain captain, CancellationToken token)
        {
            if (String.IsNullOrEmpty(captain.ModelEndpointId)) return null;
            return await _Context.MissionDispatchPass.PassEndpointAsync(captain.ModelEndpointId, token).ConfigureAwait(false);
        }

        private async Task<ModelProfile?> CaptainProfileAsync(Captain captain, CancellationToken token)
        {
            if (String.IsNullOrEmpty(captain.ModelProfileId)) return null;
            ModelProfile? profile = await _Context.MissionDispatchPass.PassProfileAsync(captain.ModelProfileId, token).ConfigureAwait(false);
            return profile != null && String.Equals(profile.TenantId, captain.TenantId, StringComparison.Ordinal) ? profile : null;
        }

        private static ArmadaEvent RoutingEvent(Mission mission, Captain captain, string type, string message, string? payload)
        {
            ArmadaEvent evt = new ArmadaEvent(type, message);
            evt.TenantId = mission.TenantId;
            evt.UserId = mission.UserId;
            evt.EntityType = "mission";
            evt.EntityId = mission.Id;
            evt.CaptainId = captain.Id;
            evt.MissionId = mission.Id;
            evt.VesselId = mission.VesselId;
            evt.VoyageId = mission.VoyageId;
            evt.Payload = payload;
            return evt;
        }

        #endregion
    }
}
