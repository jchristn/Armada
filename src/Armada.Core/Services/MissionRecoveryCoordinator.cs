namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using SyslogLogging;
    using Armada.Core.BlackBox;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Untrusted;
    using Armada.Core.Settings;

    /// <summary>
    /// Reconciles autonomous mission recovery from Armada's own evidence. Each maintenance pass:
    /// classifies recently failed missions and opens an incident for the recoverable ones; dispatches a
    /// bounded rescue mission per incident and re-dispatches when a rescue itself fails (up to a cap); and
    /// advances incidents Open -&gt; Mitigated -&gt; Closed as their rescue missions land, closing only after a later pass
    /// confirms the landed rescue is still Complete. Nothing here requires a
    /// human -- the state transitions are driven entirely by mission outcomes.
    /// </summary>
    public class MissionRecoveryCoordinator
    {
        #region Public-Members

        /// <summary>
        /// Black box capture for an original mission whose rescue budget is used up, or null.
        /// </summary>
        public IBlackBoxCapture? BlackBox { get; set; } = null;


        /// <summary>
        /// The event written once per incident when it uses up its rescue budget (AG-5.17).
        /// </summary>
        public const string RecoveryExhaustedEvent = "mission.recovery_exhausted";

        /// <summary>
        /// Called once per incident when it uses up its rescue budget, with the original mission and the incident (push
        /// notifications), or null. Exceptions are logged and ignored.
        /// </summary>
        public Action<Mission, Incident>? OnRecoveryExhausted { get; set; } = null;

        #endregion

        /// <summary>
        /// Mission status transitions (RS-3.5); the server replaces this with the instance shared across services.
        /// </summary>
        public MissionTransitions Transitions { get; set; }

        #region Private-Members

        private readonly string _Header = "[MissionRecoveryCoordinator] ";
        private readonly LoggingModule _Logging;
        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;
        private readonly IncidentService _Incidents;
        private readonly SemaphoreSlim _MaintenanceGate = new SemaphoreSlim(1, 1);

        private static readonly TimeSpan _FailureLookback = TimeSpan.FromHours(24);
        private const int MaxDiffExcerptChars = 4000;
        private const int MaxRescueTaskChars = 3000;
        private static readonly BlackBoxRedactor _Redactor = new BlackBoxRedactor();
        private const string ExhaustedNote = "Autonomous rescue exhausted the attempt budget; needs a human.";

        private static readonly MissionStatusEnum[] _ActiveStatuses = new[]
        {
            MissionStatusEnum.Pending,
            MissionStatusEnum.Assigned,
            MissionStatusEnum.InProgress,
            MissionStatusEnum.Testing,
            MissionStatusEnum.Verifying,
            MissionStatusEnum.WaitingForApproval,
            MissionStatusEnum.AwaitingAnswer,
            MissionStatusEnum.AwaitingAmendment,
            MissionStatusEnum.Review,
            MissionStatusEnum.WorkProduced,
            MissionStatusEnum.PullRequestOpen
        };

        /// <summary>
        /// Counts a rescue in the lineage of the mission it rescues.
        /// </summary>
        public LineageContext Lineages { get; set; }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="logging">Logging module.</param>
        /// <param name="database">Database driver.</param>
        /// <param name="settings">Armada settings.</param>
        public MissionRecoveryCoordinator(LoggingModule logging, DatabaseDriver database, ArmadaSettings settings)
        {
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            Transitions = new MissionTransitions(database, logging);
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Incidents = new IncidentService(_Database);
            Lineages = new LineageContext(database, settings, logging);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Run one reconciliation pass. Safe to call repeatedly; every action is idempotent because incidents
        /// link the missions they cover, so a mission is never processed twice.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        public async Task MaintainAsync(CancellationToken token = default)
        {
            await _MaintenanceGate.WaitAsync(token).ConfigureAwait(false);
            try { await MaintainCoreAsync(token).ConfigureAwait(false); }
            finally { _MaintenanceGate.Release(); }
        }

        private async Task MaintainCoreAsync(CancellationToken token)
        {
            int maxAttempts = _Settings.MaxMissionRecoveryAttempts;
            if (maxAttempts <= 0) return; // Autonomous recovery disabled.

            // A system, admin-scoped context with no tenant/user so incident snapshots carry no owner FK.
            AuthContext auth = new AuthContext { IsAuthenticated = true, IsAdmin = true, AuthMethod = "system" };

            List<Incident> recoveryIncidents = await ReadRecoveryIncidentsAsync(auth, token).ConfigureAwait(false);
            HashSet<string> linkedMissionIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (Incident incident in recoveryIncidents)
            {
                if (!String.IsNullOrEmpty(incident.MissionId)) linkedMissionIds.Add(incident.MissionId!);
                foreach (string rescueId in incident.RescueMissionIds) linkedMissionIds.Add(rescueId);
            }

            // A) Advance existing recovery incidents.
            foreach (Incident incident in recoveryIncidents)
            {
                if (incident.Status == IncidentStatusEnum.Closed || incident.Status == IncidentStatusEnum.RolledBack)
                    continue;

                await ReconcileIncidentAsync(auth, incident, maxAttempts, token).ConfigureAwait(false);
            }

            // B) Open incidents (and dispatch a first rescue) for newly failed, recoverable missions.
            await OpenIncidentsForNewFailuresAsync(auth, linkedMissionIds, maxAttempts, token).ConfigureAwait(false);
        }

        #endregion

        #region Private-Methods

        private async Task ReconcileIncidentAsync(AuthContext auth, Incident incident, int maxAttempts, CancellationToken token)
        {
            // Second step of the lifecycle: a mitigated incident closes only after a verification pass shows the fix held
            // (RS-5.9). Otherwise it reopens, and the next pass rescues again while the budget allows.
            if (incident.Status == IncidentStatusEnum.Mitigated)
            {
                string? broken = await FindBrokenMitigationAsync(incident, token).ConfigureAwait(false);
                if (broken == null)
                    await TransitionAsync(auth, incident, IncidentStatusEnum.Closed, "Fix landed and held; incident closed.", token).ConfigureAwait(false);
                else
                    await TransitionAsync(auth, incident, IncidentStatusEnum.Open, "Verification failed: " + broken + " Recovery continues.", token).ConfigureAwait(false);
                return;
            }

            // Cancellation and deletion express operator intent to stop this recovery chain.
            // Do not interpret a cancelled or removed rescue as another retryable failure.
            Mission? original = String.IsNullOrEmpty(incident.MissionId)
                ? null
                : await _Database.Missions.ReadAsync(incident.MissionId!, token).ConfigureAwait(false);
            if (original == null || original.Status == MissionStatusEnum.Cancelled)
            {
                await TransitionAsync(auth, incident, IncidentStatusEnum.Closed,
                    "Recovery stopped: the original mission was cancelled or deleted.", token).ConfigureAwait(false);
                return;
            }
            if (String.IsNullOrEmpty(original.VesselId))
            {
                await TransitionAsync(auth, incident, IncidentStatusEnum.Closed,
                    "Recovery stopped: the mission has no repository, so a rescue has nothing to land in.", token).ConfigureAwait(false);
                return;
            }
            if (incident.RescueMissionIds.Count > 0)
            {
                Mission? latestRescue = await _Database.Missions.ReadAsync(incident.RescueMissionIds[incident.RescueMissionIds.Count - 1], token).ConfigureAwait(false);
                if (latestRescue == null || latestRescue.Status == MissionStatusEnum.Cancelled)
                {
                    await TransitionAsync(auth, incident, IncidentStatusEnum.Closed,
                        "Recovery stopped: the latest rescue mission was cancelled or deleted.", token).ConfigureAwait(false);
                    return;
                }
            }

            List<Mission> rescues = new List<Mission>();
            foreach (string rescueId in incident.RescueMissionIds)
            {
                Mission? rescue = await _Database.Missions.ReadAsync(rescueId, token).ConfigureAwait(false);
                if (rescue != null) rescues.Add(rescue);
            }

            bool anyComplete = rescues.Any(m => m.Status == MissionStatusEnum.Complete);
            if (anyComplete)
            {
                Mission landed = rescues.First(m => m.Status == MissionStatusEnum.Complete);
                Mission? unresolved = await _Database.Missions.ReadAsync(original.Id, token).ConfigureAwait(false);
                if (unresolved != null && (unresolved.Status == MissionStatusEnum.Failed || unresolved.Status == MissionStatusEnum.LandingFailed))
                {
                    unresolved.FailureReason = "Resolved by landed rescue " + landed.Id + ". Prior failure: " + unresolved.FailureReason;
                    unresolved.CompletedUtc = DateTime.UtcNow;
                    await Transitions.TryTransitionAsync(unresolved, new[] { MissionStatusEnum.Failed, MissionStatusEnum.LandingFailed }, MissionStatusEnum.Complete, null, token).ConfigureAwait(false);
                }
                await TransitionAsync(auth, incident, IncidentStatusEnum.Mitigated, "A rescue mission landed successfully.", token).ConfigureAwait(false);
                return;
            }

            // The mission was restarted: it is its own recovery now. A mission that Complete was written to because a rescue
            // landed (the incident was mitigated once) is not that: its rescue did not hold.
            if (!incident.MitigatedUtc.HasValue)
            {
                if (_ActiveStatuses.Contains(original.Status)) return;
                if (original.Status == MissionStatusEnum.Complete && !rescues.Any(m => _ActiveStatuses.Contains(m.Status)))
                {
                    await TransitionAsync(auth, incident, IncidentStatusEnum.Closed, "Recovery stopped: the original mission completed.", token).ConfigureAwait(false);
                    return;
                }
            }

            // No rescue succeeded: wait for one in flight, dispatch another while the budget allows, or give up (RS-5.10).
            // The budget (MaxMissionRecoveryAttempts, at most 5) bounds RescueMissionIds; the link-list limit is checked too
            // so an incident edited by hand to hold many ids is never pushed past it.
            RecoveryDecision decision = DecideRescue(incident, maxAttempts, rescues.Any(m => _ActiveStatuses.Contains(m.Status)));
            if (decision.First.Action == RecoveryActionEnum.Wait) return;
            if (decision.First.Action == RecoveryActionEnum.Rescue)
            {
                if (String.IsNullOrEmpty(incident.MissionId)) return;
                Mission? rescueMission = await DispatchRescueAsync(original, incident, rescues, token).ConfigureAwait(false);
                if (rescueMission == null) return;
                incident.RescueMissionIds.Add(rescueMission.Id);
                incident.RecoveryAttempts += 1;
                incident.RecoveryNotes = "Dispatched rescue mission " + rescueMission.Id + " (attempt " + incident.RecoveryAttempts + "/" + maxAttempts + ").";
                await UpdateIncidentAsync(auth, incident, token).ConfigureAwait(false);
                _Logging.Info(_Header + "dispatched rescue " + rescueMission.Id + " for incident " + incident.Id +
                    " (attempt " + incident.RecoveryAttempts + "/" + maxAttempts + ")");
            }
            else if (String.IsNullOrEmpty(incident.RecoveryNotes) || !incident.RecoveryNotes!.Contains(ExhaustedNote, StringComparison.Ordinal))
            {
                incident.RecoveryNotes = ExhaustedNote;
                await UpdateIncidentAsync(auth, incident, token).ConfigureAwait(false);
                _Logging.Warn(_Header + "incident " + incident.Id + " exhausted its rescue budget; left open for a human");
                Mission? lastRescue = rescues.LastOrDefault();
                await BlackBox.RecordMissionFailureAsync(original, original.Status, BlackBoxStepEnum.RescueFailed, context =>
                {
                    context.IncidentId = incident.Id;
                    context.Note = "Incident " + incident.Id + " used " + incident.RecoveryAttempts + " of " + maxAttempts + " rescue attempt(s); rescues: "
                        + String.Join(", ", rescues.Select(r => r.Id + " (" + r.Status + ")"))
                        + (lastRescue?.LastBlackBoxEntryId != null ? "; last rescue entry " + lastRescue.LastBlackBoxEntryId : "") + ".";
                }, token).ConfigureAwait(false);

                // The one event that the rescue budget is used up (RS-5.9); an Event trigger on it replaces the RecoveryExhausted
                // escalation rule (AG-5.17). The note above gates it, so it fires once per incident rather than on every failure.
                await _Database.Events.CreateAsync(new ArmadaEvent(RecoveryExhaustedEvent,
                    "Mission " + original.Id + " used " + incident.RecoveryAttempts + " of " + maxAttempts
                    + " rescue attempt(s) without landing; incident " + incident.Id + " needs a human.")
                {
                    TenantId = original.TenantId, UserId = original.UserId, EntityType = "mission", EntityId = original.Id,
                    MissionId = original.Id, VesselId = original.VesselId, VoyageId = original.VoyageId, LineageId = original.LineageId
                }, token).ConfigureAwait(false);

                try
                {
                    OnRecoveryExhausted?.Invoke(original, incident);
                }
                catch (Exception ex)
                {
                    _Logging.Warn(_Header + "recovery-exhausted notification for incident " + incident.Id + " failed: " + ex.Message);
                }
            }
        }

        private async Task OpenIncidentsForNewFailuresAsync(AuthContext auth, HashSet<string> linkedMissionIds, int maxAttempts, CancellationToken token)
        {
            DateTime cutoff = DateTime.UtcNow - _FailureLookback;

            List<Mission> failed = new List<Mission>();
            failed.AddRange(await _Database.Missions.EnumerateByStatusAsync(MissionStatusEnum.Failed, cutoff, token).ConfigureAwait(false));
            failed.AddRange(await _Database.Missions.EnumerateByStatusAsync(MissionStatusEnum.LandingFailed, cutoff, token).ConfigureAwait(false));

            foreach (Mission mission in failed)
            {
                if (linkedMissionIds.Contains(mission.Id)) continue;
                if (mission.LastUpdateUtc < cutoff) continue;

                MissionFailureKindEnum kind = FailureKindMapper.FromMission(mission);
                if (!FailureKindMapper.IsRecoverable(kind)) continue;
                if (!await IsRescueEligibleAsync(mission, token).ConfigureAwait(false)) continue;

                Incident incident = await _Incidents.CreateAsync(auth, new IncidentUpsertRequest
                {
                    Title = "Mission recovery: " + mission.Title,
                    Summary = "Autonomous recovery opened for a " + kind + " failure.",
                    Status = IncidentStatusEnum.Open,
                    Severity = IncidentSeverityEnum.Medium,
                    VesselId = mission.VesselId,
                    MissionId = mission.Id,
                    VoyageId = mission.VoyageId,
                    Impact = "Mission " + mission.Id + " failed: " + Trim(mission.FailureReason, 500),
                    RootCause = "Classified failure kind: " + kind,
                    // Written with the incident, so a restart can never find a recovery incident without its kind (RS-2.6).
                    FailureKind = kind.ToString()
                }, token).ConfigureAwait(false);

                CrashPoints.Hit(CrashPointNames.RecoveryIncidentCreated);
                linkedMissionIds.Add(mission.Id);
                _Logging.Info(_Header + "opened incident " + incident.Id + " for failed mission " + mission.Id + " (" + kind + ")");

                // Dispatch the first rescue immediately when the budget allows.
                if (DecideRescue(incident, maxAttempts, false).First.Action == RecoveryActionEnum.Rescue)
                {
                    Mission? rescueMission = await DispatchRescueAsync(mission, incident, new List<Mission>(), token).ConfigureAwait(false);
                    if (rescueMission == null) continue;
                    incident.RescueMissionIds.Add(rescueMission.Id);
                    incident.RecoveryAttempts += 1;
                    incident.RecoveryNotes = "Dispatched rescue mission " + rescueMission.Id + " (attempt 1/" + maxAttempts + ").";
                    await UpdateIncidentAsync(auth, incident, token).ConfigureAwait(false);
                    linkedMissionIds.Add(rescueMission.Id);
                    _Logging.Info(_Header + "dispatched first rescue " + rescueMission.Id + " for incident " + incident.Id);
                }
            }
        }

        private static RecoveryDecision DecideRescue(Incident incident, int maxAttempts, bool rescueInFlight)
        {
            return RecoveryPolicyEngine.Decide(new RecoveryFacts(RecoverySiteEnum.Incident)
            {
                Rescues = incident.RecoveryAttempts,
                RescueBudget = maxAttempts,
                RescueInFlight = rescueInFlight,
                RescueLinksFull = incident.RescueMissionIds.Count >= CollectionLimits.MaxLinkedIds
            });
        }

        private async Task<bool> IsRescueEligibleAsync(Mission mission, CancellationToken token)
        {
            // A rescue is a standalone Worker that lands on its own. That suits standalone implementation work only: a
            // review, planning or recording stage has no code for a Worker to fix, and a pipeline stage has its own rework
            // and repair inside its voyage, which a rescue landed beside it would bypass (including its Judge).
            if (DutyResolver.OfOrBuild(mission) != DutyEnum.Build) return false;
            if (String.IsNullOrEmpty(mission.VesselId)) return false; // No repository, so a rescue has nothing to land in.

            // A rescue's failure belongs to the incident that dispatched it, which retries within its budget. If that
            // incident is gone (purging the original mission removes it and clears RescueOfMissionId), rescuing the rescue
            // would restart the chain without a cap.
            if (mission.IsRescue || !String.IsNullOrEmpty(mission.RescueOfMissionId)) return false;
            if (!String.IsNullOrEmpty(mission.DependsOnMissionId)) return false;
            if (String.IsNullOrEmpty(mission.VoyageId)) return true;

            List<Mission> voyageMissions = await _Database.Missions.EnumerateByVoyageAsync(mission.VoyageId!, token).ConfigureAwait(false);
            return !voyageMissions.Any(m => String.Equals(m.DependsOnMissionId, mission.Id, StringComparison.Ordinal));
        }

        private async Task<Mission?> DispatchRescueAsync(Mission original, Incident incident, List<Mission> previousRescues, CancellationToken token)
        {
            // The rescue is a fresh Worker mission linked back through RescueOfMissionId and the incident. It keeps the
            // original's voyage (so it shares that voyage's slot and assignments instead of taking a slot of its own) and
            // its captain target, strict included (UT-03). A voyage that has already settled is never re-opened: the
            // rescue runs inside it without holding a slot (MissionVoyageRunnability). The normal pending-dispatch sweep
            // assigns it on the next health cycle.
            List<Mission> peers = await _Database.Missions.EnumerateByVesselAsync(original.VesselId!, token).ConfigureAwait(false);

            // A rescue of this mission that the incident does not reference yet (an Admiral that stopped between creating
            // the rescue and recording it) is adopted, in any status, instead of dispatching another one (RS-2.6).
            // Only Armada's own rescues are adopted; an operator's re-apply of the same work suppresses a rescue instead.
            Mission? orphan = peers.FirstOrDefault(m => m.IsRescue && m.RescueOfMissionId == original.Id && m.TenantId == original.TenantId
                && !incident.RescueMissionIds.Contains(m.Id));
            if (orphan != null)
            {
                _Logging.Info(_Header + "adopting rescue " + orphan.Id + " (" + orphan.Status + ") of " + original.Id + " into incident " + incident.Id);
                return orphan;
            }

            Mission? existing = peers.FirstOrDefault(m => m.Id != original.Id && m.TenantId == original.TenantId
                && _ActiveStatuses.Contains(m.Status)
                && (m.RescueOfMissionId == original.Id || String.Equals(m.Title, original.Title, StringComparison.OrdinalIgnoreCase)
                    || String.Equals(m.Title, "[Rescue] " + original.Title, StringComparison.OrdinalIgnoreCase)
                    || ReferencesOriginal(m, original)));
            if (existing != null)
            {
                _Logging.Info(_Header + "not dispatching a rescue for " + original.Id + ": mission " + existing.Id + " (" + existing.Status
                    + ") already recovers the same work");
                ArmadaEvent evt = new ArmadaEvent("mission.rescue_deduplicated", "Rescue for " + original.Id + " suppressed because " + existing.Id + " is open")
                {
                    TenantId = original.TenantId, UserId = original.UserId, EntityType = "mission", EntityId = original.Id,
                    MissionId = original.Id, VesselId = original.VesselId, VoyageId = original.VoyageId
                };
                await _Database.Events.CreateAsync(evt, token).ConfigureAwait(false);
                return null;
            }
            Mission rescue = new Mission();
            rescue.TenantId = original.TenantId;
            rescue.UserId = original.UserId;
            rescue.VesselId = original.VesselId;
            rescue.VoyageId = original.VoyageId;
            if (original.CaptainTarget != null)
            {
                rescue.CaptainTarget = original.CaptainTarget.Copy();
                rescue.CaptainTargetSource = original.CaptainTargetSource;
                CaptainTargetResolver.Normalize(rescue);
            }
            rescue.IsEvaluation = original.IsEvaluation;
            rescue.WorkerEnvelope = original.WorkerEnvelope;
            rescue.RescueOfMissionId = original.Id;
            rescue.IsRescue = true;
            await new StageEmployeeResolver(_Database).AssignBuildAsync(rescue, original, token).ConfigureAwait(false);
            rescue.Mode = MissionModeEnum.Implementation;
            rescue.Tier = original.Tier;
            rescue.Priority = Math.Max(0, original.Priority - 50);
            rescue.Title = "[Rescue] " + original.Title;
            // Before the tier-up below, which may only choose among the captains the work is allowed to use.
            LineageContext.Inherit(original, new[] { rescue });

            // RS-5.8: the first rescue retries at the original's tier. From the second on, the captain whose rescue just
            // failed is excluded: the rescue is pinned to the tier-up selector's choice (the Worker ladder, or a
            // strictly higher tier). With no such captain it stays unpinned, bounded by the rescue budget.
            Mission lastAttempt = previousRescues.LastOrDefault(r => r.Status == MissionStatusEnum.Failed || r.Status == MissionStatusEnum.LandingFailed) ?? original;
            if (previousRescues.Count > 0)
            {
                string? failedCaptainId = lastAttempt.CaptainId ?? original.CaptainId;
                TierUpChoice? choice = await CaptainTierUpSelector.ChooseAsync(_Database, rescue, failedCaptainId, new List<Mission>(), token).ConfigureAwait(false);
                // A strict target is a promise about who runs the work: a tier-up outside it is not taken.
                if (choice != null && rescue.CaptainTarget != null && rescue.CaptainTarget.Strict && !CaptainTargetResolver.Matches(rescue.CaptainTarget, choice.Captain))
                {
                    _Logging.Info(_Header + "rescue of " + original.Id + " keeps its strict target (" + rescue.CaptainTarget.Describe() + "); not tiering up to " + choice.Captain.Name);
                    choice = null;
                }
                if (choice != null)
                {
                    rescue.RequestedCaptainId = choice.Captain.Id;
                    rescue.TieredUpFromCaptainId = failedCaptainId;
                    if (!String.IsNullOrEmpty(failedCaptainId))
                        rescue.TieredUpFromLoginId = (await _Database.Captains.ReadAsync(failedCaptainId, token).ConfigureAwait(false))?.LoginId;
                    rescue.TierUpCount = 1;
                    _Logging.Info(_Header + "rescue of " + original.Id + " goes to " + choice.Captain.Name + " (" + choice.Describe() + "), not " + (failedCaptainId ?? "the failed captain"));
                }
                else
                {
                    _Logging.Warn(_Header + "no stronger captain for rescue of " + original.Id + "; dispatching it unpinned");
                }
            }

            string lastAttemptSection = await RenderLastAttemptAsync(lastAttempt, token).ConfigureAwait(false);
            rescue.Description = HasRecordedWork(original) ? BuildIntegrationRescueBrief(original, incident, lastAttemptSection) : BuildRescueBrief(original, incident, lastAttemptSection);
            rescue = await _Database.Missions.CreateAsync(rescue, token).ConfigureAwait(false);
            await Lineages.CountAsync(LineageContext.Of(original), 1, 0, token).ConfigureAwait(false);
            CrashPoints.Hit(CrashPointNames.RecoveryRescueCreated);
            return rescue;
        }

        /// <summary>
        /// Whether a mission names the original (by id, or by its produced commit) in its brief, as an operator-dispatched
        /// recovery of the same work does.
        /// </summary>
        private static bool ReferencesOriginal(Mission candidate, Mission original)
        {
            string text = (candidate.Title ?? "") + "\n" + (candidate.Description ?? "");
            if (text.Contains(original.Id, StringComparison.Ordinal)) return true;
            string? commit = original.CommitHash;
            if (String.IsNullOrEmpty(commit) || commit.Length < 7) return false;
            return text.Contains(commit.Substring(0, Math.Min(commit.Length, 9)), StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Whether the failed mission left a commit on a named branch: its work exists and needs integrating, not redoing.
        /// </summary>
        private static bool HasRecordedWork(Mission original)
        {
            return !String.IsNullOrWhiteSpace(original.CommitHash) && !String.IsNullOrWhiteSpace(original.BranchName);
        }

        internal static string BuildIntegrationRescueBrief(Mission original, Incident incident, string lastAttemptSection)
        {
            string commit = original.CommitHash!.Trim();
            string branch = original.BranchName!.Trim();
            string brief =
                "This is an autonomous RESCUE mission. A prior attempt at the work below already produced commit " + commit +
                " on branch " + branch + ", but landing it failed. Do NOT re-implement the change: integrate that existing commit onto the current target.\n\n" +
                "## Steps\n" +
                "1. Start from the prior attempt's work: `git merge --no-edit " + commit + "` (if the commit is not in this checkout, first `git fetch origin " + branch + "`, then merge `FETCH_HEAD`). Stop and report BLOCKED if the commit cannot be found.\n" +
                "2. Integrate the latest target head (fetch it, then merge it), resolving every conflict so both the target's changes and the prior commit's intent survive.\n" +
                "3. Fix only what the failure below requires, stay strictly in scope, and rerun the relevant build and tests.\n\n" +
                "## Original Mission\n" +
                original.Title + "\n\n" +
                (String.IsNullOrWhiteSpace(MissionNotes.EffectiveDescription(original)) ? "" : BoundRescueDescription(MissionNotes.EffectiveDescription(original)) + "\n\n") +
                "## Failure To Fix\n" +
                "Classified kind: " + (incident.FailureKind ?? "Unknown") + "\n" +
                "Reason: " + FailureReasonText.ForPrompt(Trim(original.FailureReason, 1500)) + "\n\n" + lastAttemptSection;

            if (!String.IsNullOrWhiteSpace(original.DiffSnapshot))
            {
                brief += "## Prior Attempt Diff (already in commit " + commit + ")\n```diff\n" + Trim(original.DiffSnapshot, MaxDiffExcerptChars) + "\n```\n\n";
            }

            brief += "Close with a brief summary of how the commit was integrated, followed by the completion line in the Output Contract section at the end of these instructions.";
            return brief;
        }

        internal static string BuildRescueBrief(Mission original, Incident incident, string lastAttemptSection)
        {
            string brief =
                "This is an autonomous RESCUE mission. A prior attempt at the work below failed and needs a " +
                "fix-forward. Fetch the current target branch head before starting. Start from that head and re-apply only the required change; do not reuse the failed dock's stale base. Before handoff, integrate the latest target head, check for conflicts, and rerun the relevant checks.\n\n" +
                "Re-implement the change correctly, addressing the failure, and stay strictly in scope.\n\n" +
                "## Original Mission\n" +
                original.Title + "\n\n" +
                (String.IsNullOrWhiteSpace(MissionNotes.EffectiveDescription(original)) ? "" : BoundRescueDescription(MissionNotes.EffectiveDescription(original)) + "\n\n") +
                "## Failure To Fix\n" +
                "Classified kind: " + (incident.FailureKind ?? "Unknown") + "\n" +
                "Reason: " + FailureReasonText.ForPrompt(Trim(original.FailureReason, 1500)) + "\n\n" + lastAttemptSection;

            if (!String.IsNullOrWhiteSpace(original.DiffSnapshot))
            {
                brief += "## Prior Attempt Diff (for reference)\n```diff\n" + Trim(original.DiffSnapshot, MaxDiffExcerptChars) + "\n```\n\n";
            }

            brief += "Close with a brief summary of the fix, followed by the completion line in the Output Contract section at the end of these instructions.";
            return brief;
        }

        // The failed attempt's output tail and black box hint (RS-5.8, reusing the RS-5.7 tier-up memory), as a brief
        // section ending in a blank line, or an empty string when nothing is known.
        private async Task<string> RenderLastAttemptAsync(Mission attempt, CancellationToken token)
        {
            TierUpMemory memory = new TierUpMemory(attempt.FailureReason ?? String.Empty, BlackBoxSweeper.InferStep(attempt), attempt.FailureKind ?? FailureKindMapper.FromMission(attempt));
            if (!String.IsNullOrEmpty(attempt.CaptainId))
            {
                Captain? captain = await _Database.Captains.ReadAsync(attempt.CaptainId!, token).ConfigureAwait(false);
                memory.FromCaptainName = captain?.Name;
                memory.FromModel = String.IsNullOrWhiteSpace(captain?.Model) ? null : captain!.Model;
            }
            if (!String.IsNullOrWhiteSpace(attempt.AgentOutput))
                memory.OutputTail = _Redactor.Redact(BlackBoxLimits.Tail(attempt.AgentOutput!.TrimEnd(), TierUpMemoryRenderer.MaxOutputTailChars));
            TierUpMemoryRenderer.ApplyHint(memory);
            string facts = TierUpMemoryRenderer.RenderFacts(memory);
            if (facts.Length == 0) return String.Empty;
            string who = memory.FromCaptainName == null ? "" : " by " + memory.FromCaptainName + (memory.FromModel == null ? "" : " (" + memory.FromModel + ")");
            string header = "## Last Failed Attempt\n" + (attempt.IsRescue ? "Rescue " + attempt.Id + who + " failed: " + FailureReasonText.ForPrompt(Trim(attempt.FailureReason, 1500)) + "\n" : "Mission " + attempt.Id + who + ".\n");
            return header + facts + "\n\n";
        }

        private async Task<List<Incident>> ReadRecoveryIncidentsAsync(AuthContext auth, CancellationToken token)
        {
            List<Incident> results = new List<Incident>();
            // Only recovery incidents (those with a FailureKind), filtered and paged in the database.
            IncidentQuery query = new IncidentQuery { MaxResults = 200, HasFailureKind = true };

            while (true)
            {
                EnumerationResult<Incident> page = await _Incidents.EnumerateAsync(auth, query, token).ConfigureAwait(false);
                foreach (Incident incident in page.Objects)
                {
                    if (!String.IsNullOrEmpty(incident.FailureKind)) results.Add(incident);
                }
                if (!query.MoveNext(page)) break;
            }

            return results;
        }

        private async Task<string?> FindBrokenMitigationAsync(Incident incident, CancellationToken token)
        {
            // A landed rescue can still move from Complete to Failed when a later handoff fails, so the fix holds only while
            // some rescue is still Complete.
            List<string> states = new List<string>();
            foreach (string rescueId in incident.RescueMissionIds)
            {
                Mission? rescue = await _Database.Missions.ReadAsync(rescueId, token).ConfigureAwait(false);
                if (rescue == null) continue;
                if (rescue.Status == MissionStatusEnum.Complete) return null;
                states.Add(rescue.Id + " is " + rescue.Status);
            }
            return "no rescue is still Complete (" + (states.Count > 0 ? String.Join(", ", states) : "none found") + ").";
        }

        private async Task TransitionAsync(AuthContext auth, Incident incident, IncidentStatusEnum status, string note, CancellationToken token)
        {
            incident.Status = status;
            incident.RecoveryNotes = note;
            await UpdateIncidentAsync(auth, incident, token).ConfigureAwait(false);
            _Logging.Info(_Header + "incident " + incident.Id + " -> " + status + " (" + note + ")");
        }

        private async Task UpdateIncidentAsync(AuthContext auth, Incident incident, CancellationToken token)
        {
            await _Incidents.UpdateAsync(auth, incident.Id, new IncidentUpsertRequest
            {
                Title = incident.Title,
                Summary = incident.Summary,
                Status = incident.Status,
                Severity = incident.Severity,
                VesselId = incident.VesselId,
                MissionId = incident.MissionId,
                VoyageId = incident.VoyageId,
                Impact = incident.Impact,
                RootCause = incident.RootCause,
                RecoveryNotes = incident.RecoveryNotes,
                FailureKind = incident.FailureKind,
                RecoveryAttempts = incident.RecoveryAttempts,
                RescueMissionIds = incident.RescueMissionIds
            }, token).ConfigureAwait(false);
        }

        private static string BoundRescueDescription(string? description)
        {
            // The handoff block is appended after the task. Bound the task and keep the block.
            if (String.IsNullOrEmpty(description)) return String.Empty;
            string text = description!;

            // Match the marker plus its Mission line so task text that only imitates the heading is still trimmed.
            int handoffAt = text.IndexOf(PipelineHandoffContext.SectionMarker + "\nMission: ", StringComparison.Ordinal);
            if (handoffAt < 0) return UntrustedContent.KeepBoundaries(Trim(text, MaxRescueTaskChars));

            string task = text.Substring(0, handoffAt);
            string handoff = text.Substring(handoffAt);
            if (task.Length > MaxRescueTaskChars) task = UntrustedContent.KeepBoundaries(task.Substring(0, MaxRescueTaskChars));
            return task + handoff;
        }

        private static string Trim(string? value, int maxChars)
        {
            if (String.IsNullOrEmpty(value)) return String.Empty;
            if (value!.Length <= maxChars) return value;
            return value.Substring(0, maxChars) + "...(truncated)";
        }

        #endregion
    }
}
