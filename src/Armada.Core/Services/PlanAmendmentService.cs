namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Localization;
    using SyslogLogging;

    /// <summary>
    /// Changes a plan whose work has begun (AG-7.3). A blocking finding about a slice gives the planner one more run, which
    /// changes slices that have not started or rejects the finding. Meanwhile the slices that depend on the one in question
    /// wait (<see cref="MissionAssignmentBlockerReasonEnum.AwaitingAmendment"/>).
    /// </summary>
    public sealed class PlanAmendmentService : IPlanAmendments
    {
        #region Public-Members

        /// <summary>
        /// The tool an amendment run changes the plan with.
        /// </summary>
        public const string ToolName = "armada_amend_plan";

        /// <summary>
        /// Amendment runs one plan gets before the matter escalates.
        /// </summary>
        public const int MaxAmendments = 2;

        #endregion

        #region Private-Members

        private const string _Header = "[PlanAmendmentService] ";
        private readonly MissionServiceContext _Context;

        private DatabaseDriver _Database => _Context.Database;

        private LoggingModule _Logging => _Context.Logging;

        #endregion

        #region Constructors-and-Factories

        internal PlanAmendmentService(MissionServiceContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The first build of the plan slice a mission belongs to.
        /// </summary>
        /// <param name="mission">Mission, or null.</param>
        /// <param name="voyageMissions">Every mission of its voyage.</param>
        /// <returns>The slice, or null when the mission is not part of one.</returns>
        /// <exception cref="ArgumentNullException">voyageMissions is null.</exception>
        public static Mission? SliceOf(Mission? mission, IReadOnlyList<Mission> voyageMissions)
        {
            ArgumentNullException.ThrowIfNull(voyageMissions);
            if (mission == null) return null;
            Mission? root = IntegrationBarrier.SliceRoot(mission, voyageMissions);
            return root != null && root.ArchitectSourceMissionId != null && root.ArchitectPlanIndex != null ? root : null;
        }

        /// <inheritdoc />
        public async Task<Finding> StartAsync(Finding finding, bool beyondLimit = false, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(finding);
            Mission? planner = String.IsNullOrEmpty(finding.SubjectMissionId) ? null : await _Database.Missions.ReadAsync(finding.SubjectMissionId, token).ConfigureAwait(false);
            if (planner == null || String.IsNullOrEmpty(planner.VoyageId)) return finding;
            List<Mission> missions = await _Database.Missions.EnumerateByVoyageAsync(planner.VoyageId, token).ConfigureAwait(false);
            List<Finding> others = await _Database.Findings.EnumerateByVoyageAsync(planner.VoyageId, false, FindingContract.MaxFindings, token).ConfigureAwait(false);
            Mission? waiting = missions.FirstOrDefault(m => m.Status == MissionStatusEnum.Pending && others.Any(f => f.SubjectMissionId == planner.Id && f.AmendmentMissionId == m.Id));
            FindingService findings = _Context.Findings;
            if (waiting != null)
            {
                await findings.NoteAmendmentAsync(finding, waiting.Id, "The planner answers it in run " + waiting.Id + ", together with earlier findings.", token).ConfigureAwait(false);
                return finding;
            }

            if (!beyondLimit && await _Database.Findings.CountAmendmentsAsync(planner.Id, token).ConfigureAwait(false) >= MaxAmendments)
            {
                await findings.NoteAmendmentAsync(finding, null, "The plan was amended " + MaxAmendments + " times already. Somebody has to decide.", token).ConfigureAwait(false);
                return finding;
            }

            Mission run = new Mission("[" + planner.EmployeeName + "] Amend plan: " + finding.Id,
                "The plan you made in mission " + planner.Id + " is in progress, and one of the employees working from it found a problem. Read the findings below and the plan, then change the slices that have not started, or reject the finding.\n\n"
                + "The plan, as it stands:\n" + Describe(planner, missions, finding.AuthorMissionId))
            {
                TenantId = planner.TenantId,
                UserId = planner.UserId,
                VoyageId = planner.VoyageId,
                VesselId = planner.VesselId,
                IsEvaluation = planner.IsEvaluation,
                // It changes no file: the plan changes through the tool.
                Mode = MissionModeEnum.Research,
                Tier = planner.Tier,
                RequestedCaptainId = planner.RequestedCaptainId,
                CaptainTarget = planner.CaptainTarget?.Copy(),
                CaptainTargetSource = planner.CaptainTarget == null ? null : planner.CaptainTargetSource
            };
            run.CopyEmployeeFrom(planner);
            LineageContext.Inherit(planner, new[] { run });
            await _Database.Missions.CreateAsync(run, token).ConfigureAwait(false);
            await findings.NoteAmendmentAsync(finding, run.Id, "The planner was given run " + run.Id + " to change the plan.", token).ConfigureAwait(false);
            await _Context.Lineages.CountAsync(LineageContext.Of(planner), 1, 0, token).ConfigureAwait(false);
            _Logging.Info(_Header + "finding " + finding.Id + " about plan " + planner.Id + " started amendment run " + run.Id);
            _Context.MissionWaitCoordinator.RequestDispatch();
            return finding;
        }

        /// <summary>
        /// Change slices that have not started and answer the finding as fixed (the tool armada_amend_plan).
        /// </summary>
        /// <param name="caller">The amendment run.</param>
        /// <param name="request">The changes.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What changed.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        /// <exception cref="UnauthorizedAccessException">The caller is not the run that was started for the finding.</exception>
        /// <exception cref="ArgumentException">A change names no slice, changes nothing, or names a slice that started.</exception>
        /// <exception cref="InvalidOperationException">The finding is answered, or a slice started meanwhile.</exception>
        public async Task<PlanAmendmentResult> AmendAsync(AuthContext caller, PlanAmendmentRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            CollectionBounds.Validate(request);
            Finding? finding = String.IsNullOrWhiteSpace(request.FindingId) ? null : await _Database.Findings.ReadAsync(request.FindingId.Trim(), token).ConfigureAwait(false);
            if (finding == null || String.IsNullOrEmpty(caller.MissionId) || finding.TenantId != caller.TenantId || finding.AmendmentMissionId != caller.MissionId)
                throw new UnauthorizedAccessException(ToolName + " is for the planner's run that was started for the finding. Raise a finding about the plan with file_finding instead.");
            if (!FindingStates.AwaitsAnswer(finding.State)) throw new InvalidOperationException("Finding " + finding.Id + " is " + finding.State + " and does not wait for an answer.");
            if (String.IsNullOrWhiteSpace(request.Reason)) throw new ArgumentException("reason is required: what was wrong with the plan and what the change does about it.");
            if (request.Changes.Count == 0) throw new ArgumentException("changes is required. To leave the plan as it is, reject the finding with dispose_finding.");
            List<Mission> missions = await _Database.Missions.EnumerateByVoyageAsync(finding.VoyageId!, token).ConfigureAwait(false);
            ArchitectFanOutWork work = new ArchitectFanOutWork(missions);
            List<string> changed = new List<string>();
            Mission? planner = missions.FirstOrDefault(m => m.Id == finding.SubjectMissionId);
            List<ParsedArchitectMission> plan = planner == null ? new List<ParsedArchitectMission>() : _Context.ArchitectFanOutService.ParseArchitectOutput(planner);
            foreach (PlanSliceChange change in request.Changes)
            {
                Mission? slice = missions.Where(m => m.ArchitectSourceMissionId == finding.SubjectMissionId && m.ArchitectPlanIndex == change.Slice - 1 && m.Status != MissionStatusEnum.Cancelled)
                    .OrderByDescending(m => m.CreatedUtc).FirstOrDefault();
                if (slice == null) throw new ArgumentException("The plan has no slice " + change.Slice + ".");
                if (!MayChange(slice)) throw new ArgumentException("Slice " + change.Slice + " is " + slice.Status + ". Only slices that have not started can change.");
                if (String.IsNullOrWhiteSpace(change.Title) && String.IsNullOrWhiteSpace(change.Description) && change.OwnedPaths == null && change.ReadsPaths == null)
                    throw new ArgumentException("The change of slice " + change.Slice + " is empty.");
                // Only the build of a slice carries the outline of the whole plan.
                if (change.Slice <= plan.Count && !String.IsNullOrWhiteSpace(change.Title)) plan[change.Slice - 1].Title = change.Title.Trim();
                string context = planner == null || String.IsNullOrWhiteSpace(change.Description) ? String.Empty
                    : await _Context.ArchitectFanOutService.BuildArchitectSliceContextAsync(planner, plan, change.Slice - 1, token).ConfigureAwait(false);
                HashSet<string> chain = new HashSet<string>(StringComparer.Ordinal);
                for (Mission? stage = slice; stage != null && chain.Add(stage.Id); stage = missions.Where(m => m.DependsOnMissionId == stage.Id).OrderBy(m => m.CreatedUtc).FirstOrDefault())
                {
                    if (!String.IsNullOrWhiteSpace(change.Title)) stage.Title = change.Title.Trim() + " [" + stage.EmployeeName + "]";
                    if (!String.IsNullOrWhiteSpace(change.Description)) stage.Description = change.Description.Trim() + (stage.Id == slice.Id ? context : String.Empty);
                    if (change.OwnedPaths != null) stage.OwnedPathsJson = Paths(change.OwnedPaths);
                    if (change.ReadsPaths != null) stage.ReadsPathsJson = Paths(change.ReadsPaths);
                    work.Changed(stage);
                    if (!changed.Contains(stage.Id)) changed.Add(stage.Id);
                }
            }

            if (!await _Database.Missions.WriteBatchAsync(work.ToBatch(), token).ConfigureAwait(false))
                throw new InvalidOperationException("A slice started meanwhile, so nothing was changed. Read the plan again and change the slices that have not started.");
            finding = await _Context.Findings.AnswerAsync(finding, new FindingDisposeRequest { Disposition = FindingDispositionEnum.Fixed, Reason = request.Reason }, FindingActor.Of(caller), token).ConfigureAwait(false);
            _Logging.Info(_Header + "amendment run " + caller.MissionId + " changed " + changed.Count + " missions for finding " + finding.Id);
            return new PlanAmendmentResult { Finding = finding, ChangedMissionIds = changed };
        }

        #endregion

        #region Internal-Methods

        /// <summary>
        /// The numbers of a slice and of the slices it builds on.
        /// </summary>
        internal static HashSet<int> BuildsOn(Mission slice, List<Mission> missions)
        {
            HashSet<int> numbers = new HashSet<int>();
            for (Mission? cursor = slice; cursor?.ArchitectPlanIndex != null && numbers.Add(cursor.ArchitectPlanIndex.Value + 1);)
            {
                string? parentId = cursor.ParentMissionId;
                cursor = parentId == null ? null : missions.FirstOrDefault(m => m.Id == parentId);
            }

            return numbers;
        }

        /// <summary>
        /// What holds a slice that has not started: a blocking finding about the plan, about a slice it builds on, or about
        /// itself, that its planner has not answered.
        /// </summary>
        internal async Task<MissionAssignmentBlocker?> FindHoldAsync(Mission mission, CancellationToken token)
        {
            if (mission.ArchitectSourceMissionId == null || mission.ArchitectPlanIndex == null || String.IsNullOrEmpty(mission.VoyageId)) return null;
            List<Finding> about = (await _Database.Findings.EnumerateByVoyageAsync(mission.VoyageId, true, FindingContract.MaxFindings, token).ConfigureAwait(false))
                .Where(f => f.SubjectKind == FindingSubjectKindEnum.Plan && f.Severity == HandoffFindingSeverityEnum.Blocking && f.State != FindingStateEnum.Answered && f.SubjectMissionId == mission.ArchitectSourceMissionId).ToList();
            if (about.Count == 0) return null;
            List<Mission> missions = await _Database.Missions.EnumerateByVoyageAsync(mission.VoyageId, token).ConfigureAwait(false);
            HashSet<int> buildsOn = BuildsOn(mission, missions);
            Finding? hold = about.FirstOrDefault(f => f.SubjectSlice == null || mission.WaitForVoyageWorkers || buildsOn.Contains(f.SubjectSlice.Value));
            if (hold == null) return null;
            Mission? run = hold.AmendmentMissionId == null ? null : missions.FirstOrDefault(m => m.Id == hold.AmendmentMissionId);
            bool working = run != null && !MissionStateMachine.IsTerminal(run.Status) && FindingStates.AwaitsAnswer(hold.State);
            ServerMessage words = working
                ? new ServerMessage(ServerMessages.PlanAnswered, "finding", hold.Id, "holder", String.IsNullOrEmpty(run!.EmployeeName) ? run.Title : run.EmployeeName, "mission", run.Id)
                : new ServerMessage(ServerMessages.PlanUnanswered, "finding", hold.Id);
            MissionAssignmentBlocker blocker = new MissionAssignmentBlocker { Reason = MissionAssignmentBlockerReasonEnum.AwaitingAmendment }.Say(words);
            if (run != null) blocker.SetBlockingMissions(new[] { run.Id });
            return blocker;
        }

        #endregion

        #region Private-Methods

        // Only the build that raised the finding waits like this, and its work is kept on its branch.
        private static bool MayChange(Mission slice)
        {
            return slice.Status == MissionStatusEnum.Pending || slice.Status == MissionStatusEnum.AwaitingAmendment;
        }

        private static string Describe(Mission planner, List<Mission> missions, string? authorMissionId)
        {
            return String.Join("\n", missions.Where(m => m.ArchitectSourceMissionId == planner.Id && m.ArchitectPlanIndex != null && m.Status != MissionStatusEnum.Cancelled)
                .OrderBy(m => m.ArchitectPlanIndex).Select(m => "Slice " + (m.ArchitectPlanIndex + 1) + " (" + (m.Status == MissionStatusEnum.Pending ? "not started" : m.Status == MissionStatusEnum.AwaitingAmendment || m.Id == authorMissionId ? "its builder waits for this change, and it can be changed" : m.Status.ToString()) + ", mission " + m.Id + "): " + m.Title));
        }

        private static string? Paths(List<string> paths)
        {
            List<string> kept = paths.Select(OwnedPathMatcher.Normalize).Where(p => p.Length > 0).Distinct(StringComparer.Ordinal).ToList();
            return kept.Count == 0 ? null : JsonSerializer.Serialize(kept);
        }

        #endregion
    }
}
