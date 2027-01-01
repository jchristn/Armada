namespace Armada.Core.Services
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.BlackBox;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Routing;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// The one path that creates a voyage and its missions (archive/V1_5_0_RELIABILITY_SIMPLICITY_PLAN.md RS-4.1). REST, MCP, WebSocket,
    /// conversations, fleet actions, and battery runs all call <see cref="CreateAsync"/>. It owns validation, caller
    /// scope, pipeline resolution (a standard voyage is a pipeline with one stage), playbooks, the mission hierarchy,
    /// owned paths, the dispatch advisor, and objective linking.
    /// </summary>
    public sealed class VoyageCreationService
    {
        #region Public-Members

        /// <summary>
        /// Consulted just before each dispatched mission is created (overlap warnings, brief lint), or null. It never
        /// blocks a dispatch.
        /// </summary>
        public IMissionDispatchAdvisor? DispatchAdvisor { get; set; } = null;

        /// <summary>
        /// When true, an admitted mission's dock and agent launch run in the background.
        /// </summary>
        public bool LaunchInBackground { get; set; } = false;

        /// <summary>
        /// Wakes the Admiral dispatcher when a new voyage leaves missions Pending (RS-4.5). Must return at once.
        /// </summary>
        public Action? DispatchRequested { get; set; } = null;

        /// <summary>
        /// Objective service used to link a voyage to its objective, or null for a private instance.
        /// </summary>
        public ObjectiveService? Objectives { get; set; } = null;

        /// <summary>
        /// Places every new voyage and mission in a lineage.
        /// </summary>
        public LineageContext Lineages { get; }

        /// <summary>
        /// Settles which captains new work may use and whether it may land.
        /// </summary>
        public DispatchTermsService Terms { get; }

        /// <summary>
        /// The fit check a dispatch with slices passes (AG-6.15).
        /// </summary>
        public PlanFitService PlanFit { get; }

        /// <summary>
        /// Finds missions meant for another employee than the one that would do them.
        /// </summary>
        public DispatchRouter Router { get; }

        #endregion

        #region Private-Members

        private const string _DraftHint = " To create the voyage empty and add its missions later, send draft: true.";

        private readonly string _Header = "[VoyageCreationService] ";
        private readonly LoggingModule _Logging;
        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;
        private readonly IMissionService _Missions;
        private readonly IPlaybookService _Playbooks;
        private readonly ConcurrentDictionary<string, byte> _Creating = new ConcurrentDictionary<string, byte>(StringComparer.Ordinal);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="logging">Logging module.</param>
        /// <param name="database">Database driver.</param>
        /// <param name="settings">Settings.</param>
        /// <param name="missions">Mission service (assignment).</param>
        /// <param name="playbooks">Playbook service.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public VoyageCreationService(LoggingModule logging, DatabaseDriver database, ArmadaSettings settings, IMissionService missions, IPlaybookService playbooks)
        {
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Missions = missions ?? throw new ArgumentNullException(nameof(missions));
            _Playbooks = playbooks ?? throw new ArgumentNullException(nameof(playbooks));
            Lineages = (missions as MissionService)?.Lineages ?? new LineageContext(database, settings, logging);
            Terms = new DispatchTermsService(database, settings);
            PlanFit = new PlanFitService(database, settings.Concurrency.MaxHierarchyDepth);
            Router = new DispatchRouter(database, settings, logging);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Create a voyage and its missions, then try to assign each first stage.
        /// </summary>
        /// <param name="caller">Caller, or null when Armada itself dispatches (fleet actions, battery runs, planning). A
        /// caller must be able to see the vessel and objective; the voyage belongs to the caller.</param>
        /// <param name="request">Request.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The created voyage, with any overlap and brief lint warnings.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the request or its title is missing.</exception>
        /// <exception cref="ArgumentException">Thrown when the request is invalid (no vessel or no missions without a bare
        /// voyage, a bad mission tree, a limit exceeded, approval options the caller may not set).</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the vessel, objective, or a named pipeline is not found or
        /// not visible to the caller (<see cref="PipelineNotFoundException"/> for a pipeline).</exception>
        public async Task<Voyage> CreateAsync(AuthContext? caller, VoyageCreationRequest request, CancellationToken token = default)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (String.IsNullOrEmpty(request.Title)) throw new ArgumentNullException(nameof(request.Title));
            List<MissionDescription> missions = request.Missions ?? new List<MissionDescription>();
            List<SelectedPlaybook> playbooks = request.SelectedPlaybooks ?? new List<SelectedPlaybook>();
            CollectionLimits.RequireRequestItems(missions, "Missions");
            CollectionLimits.RequireConfigItems(playbooks, "SelectedPlaybooks");
            CollectionLimits.RequireConfigItems(request.CaptainOverrides, "CaptainOverrides");
            if (caller != null) request.ApprovalOptions?.ValidateFor(caller);

            // Before the other checks: their answers would tell a caller that another tenant's objective exists.
            if (caller != null && !String.IsNullOrWhiteSpace(request.ObjectiveId)
                && await ObjectiveService().ReadAsync(caller, request.ObjectiveId!, token).ConfigureAwait(false) == null)
                throw new KeyNotFoundException("Objective not found: " + request.ObjectiveId);

            DispatchValidationResult validation = await ValidateAsync(request.ObjectiveId, request.PipelineId, request.PipelineName,
                request.VesselId, missions.Count, request.AllowBareVoyage, token).ConfigureAwait(false);
            if (!validation.IsValid)
            {
                string message = validation.Message ?? "Invalid dispatch request";
                if (validation.Error == DispatchValidationErrorEnum.PipelineNotFound)
                    throw new PipelineNotFoundException(request.PipelineId ?? request.PipelineName ?? String.Empty);
                if (validation.Error == DispatchValidationErrorEnum.ObjectiveNotFound) throw new KeyNotFoundException(message);
                throw new ArgumentException(message, nameof(request));
            }

            Vessel? vessel = null;
            if (!String.IsNullOrWhiteSpace(request.VesselId))
            {
                vessel = await ReadVesselAsync(caller, request.VesselId!, token).ConfigureAwait(false);
                if (vessel == null) throw new KeyNotFoundException("Vessel not found: " + request.VesselId);
            }

            Voyage voyage = validation.IsBareVoyage
                ? await CreateBareAsync(caller, request, vessel, playbooks, token).ConfigureAwait(false)
                : await CreateWithMissionsAsync(caller, request, vessel!, missions, playbooks, validation.ResolvedPipelineId, token).ConfigureAwait(false);

            if (!String.IsNullOrWhiteSpace(request.ObjectiveId))
            {
                AuthContext linker = caller ?? AuthContext.Authenticated(voyage.TenantId ?? Constants.DefaultTenantId, voyage.UserId ?? Constants.DefaultUserId, true, true, "System");
                await ObjectiveService().LinkVoyageAsync(linker, request.ObjectiveId!, voyage.Id, token).ConfigureAwait(false);
            }

            return voyage;
        }

        /// <summary>
        /// Whether this instance is still creating a voyage. A <see cref="VoyageStatusEnum.Building"/> voyage that no
        /// instance is creating was interrupted (an error, or a restart part-way through) and is failed by the health check.
        /// </summary>
        /// <param name="voyageId">Voyage id.</param>
        /// <returns>True while the creation is running.</returns>
        public bool IsCreating(string voyageId)
        {
            return !String.IsNullOrEmpty(voyageId) && _Creating.ContainsKey(voyageId);
        }

        /// <summary>
        /// Check a dispatch request without creating anything: objective existence, pipeline by id or name, and whether
        /// it is a bare voyage.
        /// </summary>
        /// <param name="objectiveId">Objective to link, or null.</param>
        /// <param name="pipelineId">Pipeline id (a name is accepted too), or null.</param>
        /// <param name="pipelineName">Pipeline name, or null.</param>
        /// <param name="vesselId">Vessel id, or null.</param>
        /// <param name="missionCount">Number of missions.</param>
        /// <param name="allowBareVoyage">Whether the request asks for a bare voyage, which needs no vessel and takes no missions.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The result, with the resolved pipeline id.</returns>
        public async Task<DispatchValidationResult> ValidateAsync(
            string? objectiveId,
            string? pipelineId,
            string? pipelineName,
            string? vesselId,
            int missionCount,
            bool allowBareVoyage,
            CancellationToken token = default)
        {
            CollectionLimits.RequireCount(missionCount, "Missions", CollectionLimits.MaxRequestItems);

            if (!String.IsNullOrWhiteSpace(objectiveId))
            {
                Objective? objective = await _Database.Objectives.ReadAsync(objectiveId!, token).ConfigureAwait(false);
                if (objective == null)
                    return DispatchValidationResult.Invalid(DispatchValidationErrorEnum.ObjectiveNotFound, "Objective not found: " + objectiveId);
            }

            // A named pipeline that does not exist is an error; the vessel and fleet defaults apply only when none was named.
            string? resolvedPipelineId = String.IsNullOrWhiteSpace(pipelineId) ? null : pipelineId!.Trim();
            if (resolvedPipelineId != null)
            {
                Pipeline? explicitPipeline = await _Database.Pipelines.ReadAsync(resolvedPipelineId, token).ConfigureAwait(false)
                    ?? await _Database.Pipelines.ReadByNameAsync(resolvedPipelineId, token).ConfigureAwait(false);
                if (explicitPipeline == null)
                    return DispatchValidationResult.Invalid(DispatchValidationErrorEnum.PipelineNotFound, "Pipeline not found: " + resolvedPipelineId);
                resolvedPipelineId = explicitPipeline.Id;
            }
            else if (!String.IsNullOrWhiteSpace(pipelineName))
            {
                Pipeline? namedPipeline = await _Database.Pipelines.ReadByNameAsync(pipelineName!, token).ConfigureAwait(false);
                if (namedPipeline == null)
                    return DispatchValidationResult.Invalid(DispatchValidationErrorEnum.PipelineNotFound, "Pipeline not found: " + pipelineName);
                resolvedPipelineId = namedPipeline.Id;
            }

            if (!allowBareVoyage)
            {
                if (String.IsNullOrWhiteSpace(vesselId))
                    return DispatchValidationResult.Invalid(DispatchValidationErrorEnum.MissingVessel, "A voyage needs vesselId, the vessel its missions run on." + _DraftHint);
                if (missionCount == 0) return DispatchValidationResult.Invalid(DispatchValidationErrorEnum.NoMissions, "A voyage needs at least one mission in missions." + _DraftHint);
            }

            if (allowBareVoyage && missionCount > 0)
                return DispatchValidationResult.Invalid(DispatchValidationErrorEnum.DraftWithMissions, "A draft voyage takes no missions. Leave draft out to dispatch them now, or add them later with the voyage's id.");

            return DispatchValidationResult.Valid(resolvedPipelineId, allowBareVoyage);
        }

        #endregion

        #region Internal-Methods

        internal Task<MissionDispatchAdvice?> AdviseAsync(Mission mission, Vessel vessel, CancellationToken token)
        {
            return AdviseAsync(mission, vessel, Array.Empty<Mission>(), new MissionDispatchBatch(), token);
        }

        internal async Task<MissionDispatchAdvice?> AdviseAsync(Mission mission, Vessel vessel, IReadOnlyList<Mission> planned, MissionDispatchBatch batch, CancellationToken token)
        {
            IMissionDispatchAdvisor? advisor = DispatchAdvisor;
            if (advisor == null) return null;
            try
            {
                return await advisor.AdviseAsync(mission, vessel, planned, batch, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
            {
                _Logging.Warn(_Header + "dispatch advisor failed for mission \"" + mission.Title + "\" on vessel " + vessel.Id + " (dispatch continues): " + ex.Message);
                return null;
            }
        }

        /// <summary>
        /// Where a mission created on its own goes. A rerouted one gets its employee and duty here.
        /// </summary>
        internal async Task<DispatchRoute> RouteMissionAsync(AuthContext? caller, Mission mission, CancellationToken token)
        {
            if (mission.IsEvaluation || mission.SkipRoutingCheck) return new DispatchRoute();
            string? dispatcherId = caller != null && Armada.Core.Authorization.CallerKinds.IsRun(caller) ? caller.EmployeeId : null;
            DispatchRoute route = await Router.DecideAsync(new DispatchRoutingRequest
            {
                TenantId = mission.TenantId,
                UserId = mission.UserId,
                DispatchingEmployeeId = dispatcherId,
                Title = mission.Title,
                Description = mission.Description,
                Mode = mission.Mode,
                OwnedPaths = String.IsNullOrEmpty(mission.OwnedPathsJson) ? null : System.Text.Json.JsonSerializer.Deserialize<List<string>>(mission.OwnedPathsJson),
                WorkspaceKind = mission.WorkspaceKind,
                Employee = mission.EmployeeId ?? mission.EmployeeName,
                Duty = mission.Duty,
                CanBeReviewed = String.IsNullOrEmpty(mission.ParentMissionId)
            }, token).ConfigureAwait(false);
            if (route.Advice != null) route.Advice.MissionId = mission.Id;
            if (route.Duty.HasValue)
            {
                StageEmployeeResolution resolution = await new StageEmployeeResolver(_Database).ResolveAsync(new StageEmployeeRequest
                {
                    TenantId = mission.TenantId, UserId = mission.UserId, Duty = route.Duty, DispatchingEmployeeId = dispatcherId
                }, token).ConfigureAwait(false);
                resolution.ApplyTo(mission);
            }

            return route;
        }

        /// <summary>
        /// Create the review of a rerouted mission, in the mission's voyage, before the mission can start.
        /// </summary>
        internal async Task AddReviewAsync(Mission mission, PipelineStage stage, CancellationToken token)
        {
            StageEmployeeResolution reviewer = await new StageEmployeeResolver(_Database).ResolveAsync(new StageEmployeeRequest
            {
                TenantId = mission.TenantId, UserId = mission.UserId, Stage = stage
            }, token).ConfigureAwait(false);
            string title = mission.Title.Length > 60 ? mission.Title.Substring(0, 60).TrimEnd() + "..." : mission.Title;
            Mission review = new Mission("[" + reviewer.EmployeeName + "] " + title, mission.Description)
            {
                TenantId = mission.TenantId, UserId = mission.UserId, VoyageId = mission.VoyageId, VesselId = mission.VesselId, DependsOnMissionId = mission.Id,
                Mode = mission.Mode, WorkspaceKind = mission.WorkspaceKind, OwnedPathsJson = mission.OwnedPathsJson, ReviewDenyAction = stage.ReviewDenyAction
            };
            reviewer.ApplyTo(review);
            LineageContext.Inherit(mission, new List<Mission> { review });
            await _Database.Missions.CreateAsync(review, token).ConfigureAwait(false);
            _Logging.Info(_Header + "created mission " + review.Id + " to review rerouted mission " + mission.Id);
        }

        internal static void ApplyAdvice(Mission mission, MissionDispatchAdvice? advice, List<MissionOverlapWarning>? voyageWarnings, List<BriefLintFinding>? voyageLint)
        {
            if (advice == null) return;
            foreach (MissionOverlapWarning w in advice.OverlapWarnings) w.MissionId = mission.Id;
            mission.OverlapWarnings = advice.OverlapWarnings.Count > 0 ? advice.OverlapWarnings.Take(BlackBoxInsightLimits.MaxOverlapWarnings).ToList() : null;
            mission.BriefLintWarnings = advice.BriefLintWarnings.Count > 0 ? advice.BriefLintWarnings.Take(BlackBoxInsightLimits.MaxLintFindings).ToList() : null;
            if (voyageWarnings != null) voyageWarnings.AddRange(advice.OverlapWarnings);
            if (voyageLint != null) voyageLint.AddRange(advice.BriefLintWarnings);
        }

        internal async Task PersistMissionPlaybooksAsync(Mission mission, List<SelectedPlaybook>? selections, CancellationToken token)
        {
            mission.SelectedPlaybooks = ClonePlaybooks(selections);
            if (mission.SelectedPlaybooks.Count == 0 || String.IsNullOrEmpty(mission.TenantId))
            {
                mission.PlaybookSnapshots = new List<MissionPlaybookSnapshot>();
                return;
            }

            List<MissionPlaybookSnapshot> snapshots = await _Playbooks.CreateSnapshotsAsync(mission.TenantId, mission.SelectedPlaybooks, token).ConfigureAwait(false);
            mission.PlaybookSnapshots = snapshots;
            await _Database.Playbooks.SetMissionSnapshotsAsync(mission.Id, snapshots, token).ConfigureAwait(false);
        }

        #endregion

        #region Private-Methods

        private static string EmployeeKey(MissionDescription mission, PipelineStage? stage, bool staged)
        {
            return (stage?.Id ?? "") + (staged ? "" : "\n" + mission.Employee + "\n" + mission.Duty);
        }

        private ObjectiveService ObjectiveService()
        {
            ObjectiveService? objectives = Objectives;
            if (objectives == null)
            {
                objectives = new ObjectiveService(_Database, _Logging);
                Objectives = objectives;
            }

            return objectives;
        }

        private async Task<Vessel?> ReadVesselAsync(AuthContext? caller, string id, CancellationToken token)
        {
            if (caller == null || caller.IsAdmin) return await _Database.Vessels.ReadAsync(id, token).ConfigureAwait(false);
            if (caller.IsTenantAdmin) return await _Database.Vessels.ReadAsync(caller.TenantId!, id, token).ConfigureAwait(false);
            return await _Database.Vessels.ReadAsync(caller.TenantId!, caller.UserId!, id, token).ConfigureAwait(false);
        }

        private async Task<Voyage> CreateBareAsync(AuthContext? caller, VoyageCreationRequest request, Vessel? vessel, List<SelectedPlaybook> playbooks, CancellationToken token)
        {
            string tenantId = vessel?.TenantId ?? caller?.TenantId ?? Constants.DefaultTenantId;
            if (playbooks.Count > 0) await _Playbooks.ResolveSelectionsAsync(tenantId, playbooks, token).ConfigureAwait(false);

            Voyage voyage = NewVoyage(caller, request, tenantId, vessel?.UserId);
            LineageContext.Apply(await AttachAsync(caller, voyage, request, 0, token).ConfigureAwait(false), voyage);
            (await Terms.SettleAsync(caller, voyage, vessel, token).ConfigureAwait(false)).ApplyTo(voyage);
            voyage = await _Database.Voyages.CreateAsync(voyage, token).ConfigureAwait(false);
            await PersistVoyagePlaybooksAsync(voyage, playbooks, token).ConfigureAwait(false);
            _Logging.Info(_Header + "created bare voyage " + voyage.Id + ": " + voyage.Title);
            return voyage;
        }

        private async Task<Voyage> CreateWithMissionsAsync(
            AuthContext? caller,
            VoyageCreationRequest request,
            Vessel vessel,
            List<MissionDescription> missions,
            List<SelectedPlaybook> playbooks,
            string? pipelineId,
            CancellationToken token)
        {
            // A captain target is validated before anything is written; a Captain target names its captain like RequestedCaptainId.
            foreach (MissionDescription described in missions.Where(m => m.CaptainTarget != null))
            {
                try { described.CaptainTarget!.Validate(); }
                catch (ArgumentException ex) { throw new ArgumentException("Mission \"" + described.Title + "\": " + ex.Message, nameof(missions), ex); }
            }

            // ML-5: a Captain or Login target and a captain assignment must name a captain or login of the vessel's tenant.
            CaptainReferenceValidator references = new CaptainReferenceValidator(_Database);
            string? referenceTenant = String.IsNullOrEmpty(vessel.TenantId) ? null : vessel.TenantId;
            foreach (MissionDescription described in missions.Where(m => m.CaptainTarget != null))
            {
                string? targetError = await references.CheckTargetAsync(referenceTenant, described.CaptainTarget, "CaptainTarget", token).ConfigureAwait(false);
                if (targetError != null) throw new ArgumentException("Mission \"" + described.Title + "\": " + targetError, nameof(missions));
            }
            string? assignmentError = await references.CheckAssignmentsAsync(referenceTenant, request.CaptainOverrides, token).ConfigureAwait(false);
            if (assignmentError != null) throw new ArgumentException(assignmentError, nameof(request));
            foreach (string captainId in missions.Select(m => m.CaptainTarget?.Kind == CaptainTargetKindEnum.Captain ? m.CaptainTarget.CaptainId : m.RequestedCaptainId)
                .Concat(request.CaptainOverrides.Select(o => o.CaptainId))
                .Where(id => !String.IsNullOrEmpty(id)).Select(id => id!).Distinct())
            {
                Captain? requested = await _Database.Captains.ReadAsync(captainId, token).ConfigureAwait(false);
                if (requested != null) CaptainEligibility.RequireActive(requested);
            }

            // Resolve Key/ParentKey links before anything is written, so a bad tree creates nothing.
            // RS-4.4: the same validator as Architect plans; an ownership overlap between parallel missions only warns (R11).
            PlanValidationResult hierarchy = MissionPlanValidator.Validate(missions.Select(md => new PlanNode
            {
                Title = md.Title,
                Key = md.Key,
                ParentKey = md.ParentKey,
                BranchStrategy = md.BranchStrategy == MissionBranchStrategyEnum.ContinueParent ? "continue"
                    : md.BranchStrategy == MissionBranchStrategyEnum.ForkFromParent ? "fork" : null,
                OwnedPaths = (md.OwnedPaths ?? new List<string>()).Select(OwnedPathMatcher.Normalize).Where(p => p.Length > 0).ToList()
            }).ToList(), _Settings.Concurrency.MaxHierarchyDepth, false);
            if (!hierarchy.IsValid) throw new ArgumentException("Mission hierarchy rejected: " + hierarchy.Describe() + ".", nameof(missions));
            foreach (PlanFinding warning in hierarchy.Warnings) _Logging.Warn(_Header + "dispatch of voyage \"" + request.Title + "\": " + warning.Message);
            UnlandedStart unlanded = new UnlandedStart(_Database, _Settings);
            Dictionary<int, string> startBranches = new Dictionary<int, string>();
            for (int index = 0; index < missions.Count; index++)
            {
                string? start = await unlanded.ResolveBranchAsync(caller, vessel, missions[index], token).ConfigureAwait(false);
                if (start != null) startBranches[index] = start;
            }

            if (playbooks.Count > 0 && !String.IsNullOrEmpty(vessel.TenantId))
                await _Playbooks.ResolveSelectionsAsync(vessel.TenantId, playbooks, token).ConfigureAwait(false);

            // Pipeline: explicit, else vessel default, else fleet default, else one Worker stage. When no pipeline is named
            // and every mission names its own employee (a Mission fleet action), each runs as one stage with that employee.
            StageEmployeeResolver employees = new StageEmployeeResolver(_Database);
            string? dispatcherId = caller != null && Armada.Core.Authorization.CallerKinds.IsRun(caller) ? caller.EmployeeId : null;
            foreach (MissionDescription described in missions)
                await employees.RequireTakesMissionsAsync(vessel.TenantId, caller?.UserId ?? vessel.UserId, described.Employee, token).ConfigureAwait(false);
            // Work that names nobody and clearly belongs to another duty is given that duty here, so everything below treats it
            // as if the caller had named it.
            List<DispatchRoute> routes = await RouteAsync(caller, request, vessel, missions, pipelineId, dispatcherId, token).ConfigureAwait(false);
            missions = missions.Select((md, index) => routes[index].Duty.HasValue ? md.WithDuty(routes[index].Duty!.Value) : md).ToList();
            if (request.PipelineIsDefault && routes.Count > 0 && routes.All(r => r.Duty.HasValue)) pipelineId = null;
            Pipeline? reviewedBy = request.KeepDefaultReview && String.IsNullOrWhiteSpace(pipelineId) ? await ResolvePipelineAsync(null, vessel, token).ConfigureAwait(false) : null;
            if (reviewedBy != null) missions = await KeepDefaultReviewAsync(caller, vessel, reviewedBy, missions, routes, employees, dispatcherId, token).ConfigureAwait(false);
            bool employeeDispatch = String.IsNullOrWhiteSpace(pipelineId) && missions.All(md => !String.IsNullOrWhiteSpace(md.Employee) || md.Duty.HasValue);
            Pipeline? pipeline = employeeDispatch ? null : await ResolvePipelineAsync(pipelineId, vessel, token).ConfigureAwait(false);
            if (Armada.Core.Services.Releases.ReleasePipeline.Is(pipeline)) throw new ArgumentException(Armada.Core.Services.Releases.ReleasePipeline.DispatchRefusal, nameof(request));
            List<PipelineStage?> stages = pipeline == null ? new List<PipelineStage?>() : pipeline.Stages.OrderBy(s => s.Order).Select(s => (PipelineStage?)s).ToList();

            // A standard voyage is a pipeline with one Worker stage (or none): one mission per description, titled as
            // given, whose employee a description may override. Otherwise every description becomes a chain of stages.
            bool staged = stages.Count > 1 || (stages.Count == 1 && DutyResolver.Of(stages[0]!) != DutyEnum.Build);
            if (!staged && stages.Count == 0) stages.Add(null);
            // A rerouted mission leaves the pipeline of the others and runs as one stage, or as the work and its review.
            List<PipelineStage?> single = new List<PipelineStage?> { null };
            List<List<PipelineStage?>> stagesOf = routes.Select(r => !r.Duty.HasValue ? stages : r.Stages.Count == 0 ? single : r.Stages.Select(s => (PipelineStage?)s).ToList()).ToList();
            List<bool> stagedOf = routes.Select(r => r.Duty.HasValue ? r.Stages.Count > 0 : staged).ToList();

            // Who does each stage is decided before anything is written, so an employee that cannot take the work creates
            // nothing. The stages of a multi-stage pipeline decide their own employees.
            if (pipeline != null && pipeline.IsComposed)
                await Armada.Core.Services.Routing.PipelineComposer.RequireRunnableAsync(employees, pipeline, vessel.TenantId, caller?.UserId ?? vessel.UserId, caller?.EmployeeId, token).ConfigureAwait(false);
            Dictionary<string, StageEmployeeResolution> resolved = new Dictionary<string, StageEmployeeResolution>(StringComparer.Ordinal);
            for (int index = 0; index < missions.Count; index++)
            {
                MissionDescription described = missions[index];
                foreach (PipelineStage? stage in stagesOf[index])
                {
                    string key = EmployeeKey(described, stage, stagedOf[index]);
                    if (resolved.ContainsKey(key)) continue;
                    resolved[key] = await employees.ResolveAsync(new StageEmployeeRequest
                    {
                        TenantId = vessel.TenantId,
                        UserId = caller?.UserId ?? vessel.UserId,
                        Employee = stagedOf[index] ? null : described.Employee,
                        Duty = stagedOf[index] ? null : described.Duty,
                        Stage = stage,
                        DispatchingEmployeeId = dispatcherId
                    }, token).ConfigureAwait(false);
                }
            }

            // A workspace request that cannot be met creates nothing either.
            ScratchWorkspaceService scratch = new ScratchWorkspaceService(_Database, _Settings, _Logging);
            for (int index = 0; index < missions.Count; index++)
            {
                MissionDescription described = missions[index];
                if (described.Workspace == null) continue;
                await scratch.ValidateRequestAsync(new Mission(described.Title, described.Description)
                {
                    TenantId = vessel.TenantId, WorkspaceKind = described.WorkspaceKind, Workspace = described.Workspace, EmployeeId = resolved[EmployeeKey(described, stagesOf[index][0], stagedOf[index])].Employee?.Id
                }, token).ConfigureAwait(false);
            }

            // AG-6.15: missions with estimates or verifiers are plan slices, whoever wrote the plan. They pass the Plan
            // stage's validator and fit check before anything is written.
            Dictionary<int, List<Employee>> stageEmployees = new Dictionary<int, List<Employee>>();
            for (int index = 0; index < missions.Count; index++)
            {
                DutyEnum sliceDuty = missions[index].Duty ?? DutyEnum.Build;
                StageEmployeeResolution? own = stagesOf[index].Select(stage => resolved[EmployeeKey(missions[index], stage, stagedOf[index])]).FirstOrDefault(r => !stagedOf[index] || r.Duty == sliceDuty);
                if (own?.Employee == null) continue;
                // Others may stand for the work only when the duty found the employee, not when someone named it.
                bool byDuty = own.Source == StageEmployeeSourceEnum.Subtree || own.Source == StageEmployeeSourceEnum.Shared;
                stageEmployees[index + 1] = !byDuty ? new List<Employee> { own.Employee }
                    : await employees.EnumerateConsideredAsync(vessel.TenantId, caller?.UserId ?? vessel.UserId, dispatcherId, sliceDuty, own.Employee, token).ConfigureAwait(false);
            }
            PlanFitReport? fit = await PlanFit.CheckDispatchAsync(caller, vessel, missions, stageEmployees, staged, token).ConfigureAwait(false);
            if (fit != null && !fit.Fits) throw new PlanDoesNotFitException(fit);
            SliceAssigner assigner = new SliceAssigner(_Database);
            Dictionary<int, Mission> sliceMissions = new Dictionary<int, Mission>();

            // RS-4.3: the voyage is written as Building, every mission of every stage is planned in memory and written in
            // one transaction, playbook snapshots follow, and only then does the voyage open and get one assignment pass.
            // Nothing is admitted while the voyage is Building, so no captain starts before the whole voyage exists. A
            // creation that fails or is cut short leaves the voyage Building; the Admiral's health check fails it.
            Voyage voyage = NewVoyage(caller, request, vessel.TenantId, vessel.UserId);
            voyage.Status = VoyageStatusEnum.Building;
            // RS-8.7: the pipeline's Judge strength rule is fixed for the voyage when it is created.
            voyage.JudgeStrength = (pipeline ?? reviewedBy)?.JudgeStrength;
            voyage.MaxArchitectSlices = pipeline?.MaxArchitectSlices;
            voyage.MaxParallelSlices = pipeline?.MaxParallelSlices;
            voyage.PipelineId = pipeline?.Id;
            LineagePosition position = await AttachAsync(caller, voyage, request, stagesOf.Sum(s => s.Count), token).ConfigureAwait(false);
            LineageContext.Apply(position, voyage);
            DispatchTerms terms = await Terms.SettleAsync(caller, voyage, vessel, token).ConfigureAwait(false);
            terms.ApplyTo(voyage);
            if (pipeline != null) await Armada.Core.Services.Routing.PipelineComposer.ClaimAsync(_Database, pipeline, voyage.Id, token).ConfigureAwait(false);
            _Creating.TryAdd(voyage.Id, 0);
            try
            {
                voyage = await _Database.Voyages.CreateAsync(voyage, token).ConfigureAwait(false);
                CrashPoints.Hit(CrashPointNames.VoyageCreated);
                await PersistVoyagePlaybooksAsync(voyage, playbooks, token).ConfigureAwait(false);
                _Logging.Info(_Header + "creating voyage " + voyage.Id + ": " + voyage.Title + (pipeline != null ? " (pipeline: " + pipeline.Name + ")" : ""));

                Dictionary<int, Mission> roots = new Dictionary<int, Mission>();
                List<Mission> chain = new List<Mission>();
                List<Mission> firstStages = new List<Mission>();
                List<Mission> overlapChained = new List<Mission>();
                MissionDispatchBatch adviceBatch = new MissionDispatchBatch();
                List<MissionOverlapWarning> voyageWarnings = new List<MissionOverlapWarning>();
                List<BriefLintFinding> voyageLint = new List<BriefLintFinding>();
                List<DispatchAssignment> assigned = new List<DispatchAssignment>();
                List<Mission> advised = new List<Mission>();
                for (int index = 0; index < missions.Count; index++)
                {
                    MissionDescription md = missions[index];
                    string baseTitle = md.Title.Length > 60 ? md.Title.Substring(0, 60).TrimEnd() + "..." : md.Title;
                    string? previousMissionId = null;
                    staged = stagedOf[index];
                    foreach (PipelineStage? stage in stagesOf[index])
                    {
                        bool first = previousMissionId == null;
                        StageEmployeeResolution resolution = resolved[EmployeeKey(md, stage, staged)];
                        Mission mission;
                        if (staged)
                        {
                            mission = new Mission("[" + resolution.EmployeeName + "] " + baseTitle, md.Description);
                            mission.DependsOnMissionId = previousMissionId;
                        }
                        else
                        {
                            mission = new Mission(md.Title, md.Description);
                        }
                        resolution.ApplyTo(mission);

                        SliceFit? slice = fit?.Slices.FirstOrDefault(f => f.Slice == index + 1);
                        mission.TenantId = voyage.TenantId;
                        mission.UserId = voyage.UserId;
                        if (slice != null && (staged && slice.EmployeeNamed || slice.EmployeeFromEnvelope) && DutyResolver.Of(mission) == slice.Duty)
                        {
                            await assigner.ApplyAsync(mission, slice, token).ConfigureAwait(false);
                            if (staged) mission.Title = "[" + mission.EmployeeName + "] " + baseTitle;
                        }
                        if (slice != null && DutyResolver.Of(mission) == slice.Duty) sliceMissions.TryAdd(index, mission);
                        if (slice != null && !first && await assigner.ApplyVerifierAsync(mission, slice, token).ConfigureAwait(false))
                            mission.Title = "[" + mission.EmployeeName + "] " + baseTitle;

                        // Every stage carries its logical mission's parent so the tree shows it; only the root waits on it.
                        ApplyHierarchy(mission, md, hierarchy, roots, index);
                        mission.VoyageId = voyage.Id;
                        mission.VesselId = vessel.Id;
                        mission.IsEvaluation = voyage.IsEvaluation;
                        LineageContext.Apply(position, mission);
                        terms.ApplyTo(mission);
                        mission.Mode = md.Mode;
                        mission.WorkspaceKind = md.WorkspaceKind;
                        if (first) mission.Workspace = md.Workspace;
                        if (first && startBranches.TryGetValue(index, out string? startBranch)) mission.BaseBranchName = startBranch;
                        WorkspaceKindDefaults.Settle(mission);
                        // AG-6.4: a slice that names no tier and no captain goes to the lowest tier whose envelope fits it.
                        mission.Tier = md.Tier ?? (slice != null && slice.TierFromEnvelope && DutyResolver.Of(mission) == slice.Duty ? slice.Tier : null);
                        if (stage != null)
                        {
                            mission.RequiresReview = stage.RequiresReview;
                            mission.ReviewDenyAction = stage.ReviewDenyAction;
                            mission.StageFirstResponseTimeoutMs = stage.FirstResponseTimeoutMs;
                            mission.StageBudgetMinutes = stage.StageBudgetMinutes;
                            mission.StageOverrunAction = stage.OverrunAction;
                        }

                        // A requested captain or captain target applies to the first stage only; later stages are routed by
                        // their stage target and employee. A stage target is copied so a later pipeline edit does not change it.
                        if (first) mission.RequestedCaptainId = md.RequestedCaptainId;
                        if (first && md.CaptainTarget != null)
                        {
                            mission.CaptainTarget = md.CaptainTarget.Copy();
                            mission.CaptainTargetSource = CaptainTargetSourceEnum.Mission;
                        }
                        else if (stage?.CaptainTarget != null)
                        {
                            mission.CaptainTarget = stage.CaptainTarget.Copy();
                            mission.CaptainTargetSource = CaptainTargetSourceEnum.Stage;
                        }
                        string? targetNote = CaptainTargetResolver.Normalize(mission);
                        if (targetNote != null) _Logging.Info(_Header + "dispatch of voyage \"" + request.Title + "\": " + targetNote);

                        // The advisor sees the voyage's earlier first stages as active work, as it did when each was stored
                        // before the next was advised; it may chain this mission after one of them.
                        if (first)
                        {
                            MissionDispatchAdvice? advice = await AdviseAsync(mission, vessel, firstStages, adviceBatch, token).ConfigureAwait(false);
                            ApplyAdvice(mission, advice, voyageWarnings, voyageLint);
                            if (advice?.SerializedAfterMissionId != null) overlapChained.Add(mission);
                            roots[index] = mission;
                            firstStages.Add(mission);
                            mission.RoutingAdvice = routes[index].Advice;
                            if (mission.RoutingAdvice != null)
                            {
                                mission.RoutingAdvice.MissionId = mission.Id;
                                advised.Add(mission);
                            }
                        }

                        chain.Add(mission);
                        previousMissionId = mission.Id;
                        if (assigned.Count < DispatchAssignment.MaxAssignments)
                            assigned.Add(Assigned(mission, stageEmployees.GetValueOrDefault(index + 1)));
                    }
                }

                await _Database.Missions.CreateChainAsync(chain, Array.Empty<MissionDependencyUpdate>(), token).ConfigureAwait(false);
                CrashPoints.Hit(CrashPointNames.VoyageMissionCreated);
                foreach (Mission mission in advised) await Router.RecordAsync(mission, mission.RoutingAdvice, token).ConfigureAwait(false);
                foreach (Mission mission in overlapChained) await EndedDependencyRelease.RecordChainAsync(_Database, mission, token).ConfigureAwait(false);
                foreach (Mission mission in chain)
                {
                    if (mission.Workspace != null) await scratch.RecordRequestAsync(mission, token).ConfigureAwait(false);
                    await PersistMissionPlaybooksAsync(mission, voyage.SelectedPlaybooks, token).ConfigureAwait(false);
                    _Logging.Info(_Header + "created mission " + mission.Id + ": " + mission.Title
                        + (mission.EmployeeName != null ? " (employee " + mission.EmployeeName + (String.IsNullOrEmpty(mission.DependsOnMissionId) ? "" : ", depends on " + mission.DependsOnMissionId) + ")" : ""));
                }

                if (fit != null) await PlanFit.RecordDispatchAsync(caller, voyage, fit, sliceMissions, token).ConfigureAwait(false);
                voyage.Status = VoyageStatusEnum.Open;
                voyage.LastUpdateUtc = DateTime.UtcNow;
                voyage = await _Database.Voyages.UpdateAsync(voyage, token).ConfigureAwait(false);
                CrashPoints.Hit(CrashPointNames.VoyageOpened);
                _Logging.Info(_Header + "opened voyage " + voyage.Id + " with " + chain.Count + " mission(s)");

                // One assignment pass over the first stages. Later stages wait for their dependency, and a first stage
                // chained after an overlapping mission waits too.
                foreach (Mission mission in firstStages)
                {
                    await _Missions.TryAssignAsync(mission, vessel, LaunchInBackground, token).ConfigureAwait(false);
                    CrashPoints.Hit(CrashPointNames.VoyageMissionAssigned);
                }

                // InProgress only once a mission was admitted.
                List<Mission> created = await _Database.Missions.EnumerateByVoyageAsync(voyage.Id, token).ConfigureAwait(false);
                if (created.Any(m => m.Status == MissionStatusEnum.Assigned || m.Status == MissionStatusEnum.InProgress))
                {
                    voyage.Status = VoyageStatusEnum.InProgress;
                    voyage.LastUpdateUtc = DateTime.UtcNow;
                    voyage = await _Database.Voyages.UpdateAsync(voyage, token).ConfigureAwait(false);
                }

                if (created.Any(m => m.Status == MissionStatusEnum.Pending)) DispatchRequested?.Invoke();

                voyage.OverlapWarnings = voyageWarnings.Count > 0 ? voyageWarnings.Take(BlackBoxInsightLimits.MaxOverlapWarnings).ToList() : null;
                voyage.BriefLintWarnings = voyageLint.Count > 0 ? voyageLint.Take(BlackBoxInsightLimits.MaxLintFindings).ToList() : null;
                voyage.RoutingAdvice = advised.Count > 0 ? advised.Select(m => m.RoutingAdvice!).Take(RoutingAdvice.MaxAdvice).ToList() : null;
                voyage.Assigned = assigned;
                return voyage;
            }
            finally
            {
                _Creating.TryRemove(voyage.Id, out _);
            }
        }

        // A duty alone would skip the default pipeline, and with it the review. Build work runs the default pipeline as it is; other work that
        // changes code or documents is one stage, with the pipeline's review stages after it.
        private async Task<List<MissionDescription>> KeepDefaultReviewAsync(AuthContext? caller, Vessel vessel, Pipeline pipeline, List<MissionDescription> missions, List<DispatchRoute> routes, StageEmployeeResolver employees, string? dispatcherId, CancellationToken token)
        {
            if (Armada.Core.Services.Releases.ReleasePipeline.Is(pipeline)) return missions;
            List<PipelineStage> stages = pipeline.Stages.OrderBy(s => s.Order).ToList();
            PipelineStage? build = stages.FirstOrDefault(s => DutyResolver.Of(s) == DutyEnum.Build);
            // A review before the work reviews the plan, which this work does not have.
            List<PipelineStage> reviews = stages.Skip(build == null ? 0 : stages.IndexOf(build)).Where(s => DutyCatalog.For(DutyResolver.Of(s)).Verifies).ToList();
            bool gated = build != null && build.RequiresReview;
            List<MissionDescription> kept = new List<MissionDescription>();
            for (int index = 0; index < missions.Count; index++)
            {
                MissionDescription described = missions[index];
                kept.Add(described);
                if (routes[index].Duty.HasValue || !described.Duty.HasValue || !String.IsNullOrWhiteSpace(described.Employee) || MissionModeContract.IsReadOnly(described.Mode)) continue;
                DutyEnum duty = described.Duty.Value;
                if (!Enum.IsDefined(duty) || !DutyCatalog.For(duty).KeepsDefaultReview) continue;
                if (duty == DutyEnum.Build)
                {
                    kept[index] = described.WithDuty(null);
                    continue;
                }

                if (reviews.Count == 0 && !gated) continue;
                StageEmployeeResolution worker = await employees.ResolveAsync(new StageEmployeeRequest
                {
                    TenantId = vessel.TenantId, UserId = caller?.UserId ?? vessel.UserId, Duty = duty, DispatchingEmployeeId = dispatcherId
                }, token).ConfigureAwait(false);
                if (worker.Employee == null) continue;
                routes[index].Duty = duty;
                routes[index].Stages.Add(new PipelineStage(1, worker.Employee.Name) { EmployeeId = worker.Employee.Id, Duty = duty, RequiresReview = gated, ReviewDenyAction = build?.ReviewDenyAction ?? ReviewDenyActionEnum.RetryStage });
                routes[index].Stages.AddRange(reviews);
            }

            return kept;
        }

        // Evaluations, Armada's own work and the slices of a plan that carry a duty are placed by whoever made them.
        private async Task<List<DispatchRoute>> RouteAsync(AuthContext? caller, VoyageCreationRequest request, Vessel vessel, List<MissionDescription> missions, string? pipelineId, string? dispatcherId, CancellationToken token)
        {
            List<DispatchRoute> routes = new List<DispatchRoute>();
            if (request.IsEvaluation || request.SkipRoutingCheck || _Settings.DispatchRouting == DispatchRoutingModeEnum.Off)
            {
                routes.AddRange(missions.Select(m => new DispatchRoute()));
                return routes;
            }

            Pipeline? pipeline = await ResolvePipelineAsync(pipelineId, vessel, token).ConfigureAwait(false);
            // The default pipeline is skipped when every mission says who does it.
            if (String.IsNullOrWhiteSpace(pipelineId) && missions.All(md => !String.IsNullOrWhiteSpace(md.Employee) || md.Duty.HasValue)) pipeline = null;
            foreach (MissionDescription described in missions)
            {
                bool slice = described.Duty.HasValue && (described.Estimate != null || !String.IsNullOrWhiteSpace(described.Verifier));
                routes.Add(slice ? new DispatchRoute() : await Router.DecideAsync(new DispatchRoutingRequest
                {
                    TenantId = vessel.TenantId,
                    UserId = caller?.UserId ?? vessel.UserId,
                    DispatchingEmployeeId = dispatcherId,
                    Title = described.Title,
                    Description = described.Description,
                    Mode = described.Mode,
                    OwnedPaths = described.OwnedPaths,
                    WorkspaceKind = described.WorkspaceKind,
                    Employee = described.Employee,
                    Duty = described.Duty,
                    Verifier = described.Verifier,
                    Pipeline = pipeline,
                    PipelineNamed = !String.IsNullOrWhiteSpace(pipelineId) && !request.PipelineIsDefault
                }, token).ConfigureAwait(false));
            }

            return routes;
        }

        private Task<LineagePosition> AttachAsync(AuthContext? caller, Voyage voyage, VoyageCreationRequest request, int missions, CancellationToken token)
        {
            return Lineages.AttachAsync(new LineageAttachment
            {
                Caller = caller, TenantId = voyage.TenantId, UserId = voyage.UserId, Missions = missions, Voyage = request.Lineage,
                ObjectiveId = String.IsNullOrWhiteSpace(request.ObjectiveId) ? null : request.ObjectiveId!.Trim()
            }, token);
        }

        // The others who stood for the work are known only when the duty chose, not when someone was named.
        private static DispatchAssignment Assigned(Mission mission, List<Employee>? considered)
        {
            List<string> others = considered == null || !considered.Any(e => e.Id == mission.EmployeeId) ? new List<string>()
                : considered.Where(e => e.Id != mission.EmployeeId).Select(e => e.Name).Take(DispatchAssignment.MaxOthers).ToList();
            return new DispatchAssignment
            {
                MissionId = mission.Id, Title = mission.Title, Employee = mission.EmployeeName, Duty = DutyResolver.Of(mission), ChosenOver = others.Count > 0 ? others : null
            };
        }

        private static Voyage NewVoyage(AuthContext? caller, VoyageCreationRequest request, string? tenantId, string? vesselOwnerId)
        {
            // The voyage belongs to the caller; Armada's own dispatches belong to the vessel's owner.
            Voyage voyage = new Voyage(request.Title, request.Description);
            voyage.TenantId = tenantId;
            voyage.UserId = caller?.UserId ?? vesselOwnerId;
            voyage.Status = VoyageStatusEnum.Open;
            // ML-0.10: assignments are written as voyage_captain_assignments rows only; the JSON column is read for older voyages.
            List<CaptainAssignmentOverride> assignments = (request.CaptainOverrides ?? new List<CaptainAssignmentOverride>()).Where(o => o != null).ToList();
            foreach (CaptainAssignmentOverride assignment in assignments)
            {
                string? error = assignment.Validate();
                if (error != null) throw new ArgumentException(error + ".", nameof(request));
            }
            voyage.CaptainAssignments = assignments;
            voyage.ApprovalOptions = request.ApprovalOptions?.Snapshot();
            voyage.LandingMode = request.LandingMode;
            voyage.IsEvaluation = request.IsEvaluation;
            voyage.SourceConversationId = request.SourceConversationId;
            voyage.SourceMessageId = request.SourceMessageId;
            return voyage;
        }

        private async Task PersistVoyagePlaybooksAsync(Voyage voyage, List<SelectedPlaybook> playbooks, CancellationToken token)
        {
            voyage.SelectedPlaybooks = ClonePlaybooks(playbooks);
            if (voyage.SelectedPlaybooks.Count > 0)
                await _Database.Playbooks.SetVoyageSelectionsAsync(voyage.Id, voyage.SelectedPlaybooks, token).ConfigureAwait(false);
        }

        private static List<SelectedPlaybook> ClonePlaybooks(List<SelectedPlaybook>? selections)
        {
            if (selections == null || selections.Count == 0) return new List<SelectedPlaybook>();
            return selections.Select(s => new SelectedPlaybook { PlaybookId = s.PlaybookId, DeliveryMode = s.DeliveryMode }).ToList();
        }

        private static void ApplyHierarchy(Mission mission, MissionDescription md, PlanValidationResult hierarchy, Dictionary<int, Mission> roots, int index)
        {
            List<string> owned = (md.OwnedPaths ?? new List<string>()).Select(OwnedPathMatcher.Normalize).Where(p => p.Length > 0).Distinct(StringComparer.Ordinal).ToList();
            if (owned.Count > 0) mission.OwnedPathsJson = System.Text.Json.JsonSerializer.Serialize(owned);
            if (!(hierarchy.ParentOf(index + 1) is int parent)) return;
            mission.ParentMissionId = roots[parent - 1].Id;
            mission.Depth = hierarchy.DepthOf(index + 1);
            if (md.BranchStrategy.HasValue && md.BranchStrategy.Value != MissionBranchStrategyEnum.New) mission.BranchStrategy = md.BranchStrategy.Value;
        }

        private async Task<Pipeline?> ResolvePipelineAsync(string? pipelineId, Vessel vessel, CancellationToken token)
        {
            if (!String.IsNullOrWhiteSpace(pipelineId))
            {
                string reference = pipelineId!.Trim();
                Pipeline? named = await _Database.Pipelines.ReadAsync(reference, token).ConfigureAwait(false)
                    ?? await _Database.Pipelines.ReadByNameAsync(reference, token).ConfigureAwait(false);
                return named ?? throw new PipelineNotFoundException(reference);
            }

            if (!String.IsNullOrEmpty(vessel.DefaultPipelineId))
            {
                Pipeline? vesselPipeline = await _Database.Pipelines.ReadAsync(vessel.DefaultPipelineId, token).ConfigureAwait(false);
                if (vesselPipeline != null) return vesselPipeline;
                _Logging.Warn(_Header + "vessel " + vessel.Id + " references missing pipeline " + vessel.DefaultPipelineId + ", clearing");
                vessel.DefaultPipelineId = null;
                await _Database.Vessels.UpdateAsync(vessel, token).ConfigureAwait(false);
            }

            if (!String.IsNullOrEmpty(vessel.FleetId))
            {
                Fleet? fleet = await _Database.Fleets.ReadAsync(vessel.FleetId, token).ConfigureAwait(false);
                if (fleet != null && !String.IsNullOrEmpty(fleet.DefaultPipelineId))
                {
                    Pipeline? fleetPipeline = await _Database.Pipelines.ReadAsync(fleet.DefaultPipelineId, token).ConfigureAwait(false);
                    if (fleetPipeline != null) return fleetPipeline;
                    _Logging.Warn(_Header + "fleet " + fleet.Id + " references missing pipeline " + fleet.DefaultPipelineId + ", clearing");
                    fleet.DefaultPipelineId = null;
                    await _Database.Fleets.UpdateAsync(fleet, token).ConfigureAwait(false);
                }
            }

            return null;
        }

        #endregion
    }
}
