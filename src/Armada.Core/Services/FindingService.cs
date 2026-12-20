namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Untrusted;
    using SyslogLogging;

    /// <summary>
    /// The one owner of findings (AG-7.1 to AG-7.3): reads them out of reviews, takes the ones employees raise, and moves them
    /// between author and addressee by the rules of <see cref="FindingStates"/>. Thread safe: a change is written only when the
    /// finding is still in the state it was read in.
    /// </summary>
    public sealed class FindingService
    {
        #region Public-Members

        /// <summary>
        /// Most steps of a history in one answer.
        /// </summary>
        public const int MaxEvents = 200;

        /// <summary>
        /// Longest scenario, fix, evidence or reason kept, in characters.
        /// </summary>
        public const int MaxText = 8000;

        /// <summary>
        /// What each stage owes to findings.
        /// </summary>
        public FindingContract Contract { get; }

        /// <summary>
        /// Gives planners their amendment runs, or null on a server that dispatches nothing.
        /// </summary>
        public IPlanAmendments? Amendments { get; set; } = null;

        /// <summary>
        /// Lets a builder wait for the change to its slice that it asked for, or null.
        /// </summary>
        public AmendmentWaits? AuthorWaits { get; set; } = null;

        /// <summary>
        /// Takes over what author and addressee cannot settle, or null.
        /// </summary>
        public IFindingEscalations? Escalations { get; set; } = null;

        /// <summary>
        /// Counts the exchanges over a finding and the states it was in, or null.
        /// </summary>
        public LoopGuard? Guard { get; set; } = null;

        /// <summary>
        /// Wakes the managers that findings are addressed to, or null.
        /// </summary>
        public IManagementTurns? Turns { get; set; } = null;

        /// <summary>
        /// Called after a finding was raised or changed, or null.
        /// </summary>
        public Action<FindingChange>? OnChanged { get; set; } = null;

        /// <summary>
        /// Called after a Judge passed the work of a voyage in which nobody raised a finding, or null.
        /// </summary>
        public Action<ReviewPassedChange>? OnReviewPassed { get; set; } = null;

        #endregion

        #region Private-Members

        private const string _Header = "[FindingService] ";
        private static readonly JsonSerializerOptions _Json = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };
        private readonly DatabaseDriver _Database;
        private readonly LoggingModule _Logging;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="logging">Logging module.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public FindingService(DatabaseDriver database, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            Contract = new FindingContract(database);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// One page of the findings a caller may see.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="query">Paging.</param>
        /// <param name="criteria">Filters, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArgumentNullException">caller or query is null.</exception>
        public Task<EnumerationResult<Finding>> EnumerateAsync(AuthContext caller, EnumerationQuery query, FindingCriteria? criteria = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(query);
            return _Database.Findings.EnumeratePageAsync(query, ScopedEnumerationFilter.ForScopedEntity(caller), criteria, token);
        }

        /// <summary>
        /// Read a finding with its history.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Finding id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The finding and its history.</returns>
        /// <exception cref="ArgumentNullException">caller is null.</exception>
        /// <exception cref="KeyNotFoundException">No such finding, or the caller may not see it.</exception>
        public async Task<FindingDetail> ReadAsync(AuthContext caller, string? id, CancellationToken token = default)
        {
            Finding finding = await RequireAsync(caller, id, token).ConfigureAwait(false);
            return new FindingDetail { Finding = finding, Events = await _Database.Findings.EnumerateEventsAsync(finding.Id, MaxEvents, token).ConfigureAwait(false) };
        }

        // Whether a caller may see a finding of a tenant, for what is attached to it.
        internal async Task<bool> MayReadAsync(AuthContext caller, string tenantId, string id, CancellationToken token = default)
        {
            Finding? finding = await _Database.Findings.ReadAsync(id, token).ConfigureAwait(false);
            return finding != null && String.Equals(finding.TenantId, tenantId, StringComparison.Ordinal) && await CanSeeAsync(caller, finding, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Raise a finding from an employee's run (the tool file_finding).
        /// </summary>
        /// <param name="caller">The run.</param>
        /// <param name="request">The finding.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The finding.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        /// <exception cref="ArgumentException">The request is incomplete, or names work outside the caller's lineage.</exception>
        /// <exception cref="UnauthorizedAccessException">The caller is not an employee's run in a lineage.</exception>
        /// <exception cref="DisputeDecidedException">A manager decided the same finding in this lineage before.</exception>
        public async Task<Finding> FileAsync(AuthContext caller, FindingFileRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            if (String.IsNullOrEmpty(caller.EmployeeId) || String.IsNullOrEmpty(caller.LineageId))
                throw new UnauthorizedAccessException("file_finding is for an employee's run. A person reviews the work, or talks to an executive.");
            if (request.SubjectKind == null) throw new ArgumentException("subjectKind is required: " + String.Join(", ", Enum.GetNames<FindingSubjectKindEnum>()) + ".");
            if (String.IsNullOrWhiteSpace(request.Scenario)) throw new ArgumentException("scenario is required: the situation, the requirement it breaks, and the expected and actual behavior.");
            if (request.Line < 1) throw new ArgumentException("line starts at 1.");
            Employee author = await _Database.Employees.ReadAsync(caller.EmployeeId, token).ConfigureAwait(false) ?? throw new UnauthorizedAccessException("The employee of this run no longer exists.");
            Mission? mission = String.IsNullOrEmpty(caller.MissionId) ? null : await _Database.Missions.ReadAsync(caller.MissionId, token).ConfigureAwait(false);
            Finding finding = NewFinding(mission, request.SubjectKind.Value, request.Severity);
            finding.TenantId = caller.TenantId;
            finding.LineageId = caller.LineageId;
            finding.AuthorEmployeeId = author.Id;
            finding.AuthorEmployeeName = author.Name;
            finding.AuthorUserId = caller.UserId;
            finding.RevisionId = mission?.RevisionId ?? author.CurrentRevisionId;
            finding.TriggerKind ??= WorkTriggerKindEnum.Employee;
            finding.ExecutiveId = (await new OrganizationTreeService(_Database).ReadRootAsync(author.TenantId ?? Constants.DefaultTenantId, author.Id, token).ConfigureAwait(false))?.Id;
            finding.Scenario = Clip(request.Scenario)!;
            finding.RequiredFix = Clip(request.RequiredFix);
            finding.Evidence = Clip(request.Evidence);
            finding.File = Blank(request.File);
            finding.Line = request.Line;
            finding.SubjectArtifactId = Blank(request.ArtifactId);
            await ResolveSubjectAsync(finding, mission, request, token).ConfigureAwait(false);
            Dispute? decided = await Contract.FindDecisionAsync(finding, token).ConfigureAwait(false);
            if (decided != null) throw new DisputeDecidedException(decided);
            await StoreAsync(finding, FindingActor.Of(caller), token).ConfigureAwait(false);
            return await AfterFiledAsync(finding, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Answer a finding. Only its addressee may, or a person who may act on the lineage.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Finding id.</param>
        /// <param name="request">The answer.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The finding.</returns>
        /// <exception cref="ArgumentNullException">caller or request is null.</exception>
        /// <exception cref="KeyNotFoundException">No such finding, or the caller may not see it.</exception>
        /// <exception cref="UnauthorizedAccessException">The finding is not addressed to the caller.</exception>
        /// <exception cref="ArgumentException">The answer is incomplete.</exception>
        /// <exception cref="InvalidOperationException">The finding does not wait for an answer.</exception>
        public async Task<Finding> DisposeAsync(AuthContext caller, string? id, FindingDisposeRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            Finding finding = await RequireAsync(caller, id, token).ConfigureAwait(false);
            if (caller.EmployeeId != null && caller.EmployeeId != finding.AddresseeEmployeeId)
                throw new UnauthorizedAccessException("Finding " + finding.Id + " is addressed to " + (finding.AddresseeEmployeeName ?? "a person") + ", who must answer it.");
            if (caller.EmployeeId != null && finding.SubjectKind == FindingSubjectKindEnum.Plan && request.Disposition == FindingDispositionEnum.Fixed)
                throw new ArgumentException("A plan is fixed with " + PlanAmendmentService.ToolName + ", which answers the finding. Call it with the slices to change.");
            if (request.Disposition == FindingDispositionEnum.Fixed && finding.SubjectKind == FindingSubjectKindEnum.Change && String.IsNullOrWhiteSpace(request.CommitHash))
                throw new ArgumentException("commitHash is required: the commit that fixes it.");
            await CountExchangeAsync(finding, caller.EmployeeId, finding.AuthorEmployeeId, token).ConfigureAwait(false);
            return await AnswerAsync(finding, request, FindingActor.Of(caller), token).ConfigureAwait(false);
        }

        /// <summary>
        /// Agree with the answer to a finding, which closes it. Only its author may, or a person who may act on the lineage.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Finding id.</param>
        /// <param name="request">What was checked.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The finding.</returns>
        /// <exception cref="ArgumentNullException">caller or request is null.</exception>
        /// <exception cref="KeyNotFoundException">No such finding, or the caller may not see it.</exception>
        /// <exception cref="UnauthorizedAccessException">The caller did not raise the finding.</exception>
        /// <exception cref="InvalidOperationException">The finding has no answer to check.</exception>
        public async Task<Finding> VerifyAsync(AuthContext caller, string? id, FindingVerifyRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            Finding finding = await RequireAuthorAsync(caller, id, token).ConfigureAwait(false);
            return await CheckAsync(finding, true, request.Evidence, FindingActor.Of(caller), token).ConfigureAwait(false);
        }

        /// <summary>
        /// Object to the answer to a finding. A fix goes back to the addressee. A rejection or a deferral becomes a dispute.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Finding id.</param>
        /// <param name="request">What is still wrong.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The finding.</returns>
        /// <exception cref="ArgumentNullException">caller or request is null.</exception>
        /// <exception cref="ArgumentException">There is no evidence.</exception>
        /// <exception cref="KeyNotFoundException">No such finding, or the caller may not see it.</exception>
        /// <exception cref="UnauthorizedAccessException">The caller did not raise the finding.</exception>
        /// <exception cref="InvalidOperationException">The finding has no answer to check.</exception>
        public async Task<Finding> ReopenAsync(AuthContext caller, string? id, FindingVerifyRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            if (String.IsNullOrWhiteSpace(request.Evidence)) throw new ArgumentException("evidence is required: say what is still wrong.");
            Finding finding = await RequireAuthorAsync(caller, id, token).ConfigureAwait(false);
            await CountExchangeAsync(finding, caller.EmployeeId, finding.AddresseeEmployeeId, token).ConfigureAwait(false);
            return await CheckAsync(finding, false, request.Evidence, FindingActor.Of(caller), token).ConfigureAwait(false);
        }

        /// <summary>
        /// Settle a dispute. Decided for the author, the finding goes back to its addressee, who must fix it. Decided against,
        /// it closes. The caller has checked who may decide.
        /// </summary>
        /// <param name="findingId">Finding id.</param>
        /// <param name="upheld">True for the author.</param>
        /// <param name="reason">Why.</param>
        /// <param name="actor">Who decided.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The finding.</returns>
        /// <exception cref="ArgumentNullException">findingId or actor is null.</exception>
        /// <exception cref="KeyNotFoundException">No such finding.</exception>
        /// <exception cref="InvalidOperationException">The finding is not in dispute.</exception>
        public async Task<Finding> DecideAsync(string findingId, bool upheld, string? reason, FindingActor actor, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(findingId)) throw new ArgumentNullException(nameof(findingId));
            ArgumentNullException.ThrowIfNull(actor);
            Finding finding = await _Database.Findings.ReadAsync(findingId, token).ConfigureAwait(false) ?? throw new KeyNotFoundException("Finding not found: " + findingId + ".");
            FindingStateEnum before = finding.State;
            finding.State = upheld ? FindingStateEnum.Reopened : FindingStateEnum.Closed;
            finding.DisputeUpheld = upheld;
            finding.Upheld = upheld;
            await MoveAsync(finding, before, FindingActEnum.Decided, (upheld ? "Upheld. " : "Not upheld. ") + reason, actor, token).ConfigureAwait(false);
            return upheld && finding.SubjectKind == FindingSubjectKindEnum.Plan ? await AfterFiledAsync(finding, token).ConfigureAwait(false) : finding;
        }

        /// <summary>
        /// Settle a dispute by saying that the plan or the specification is at fault. A blocking finding about that takes the
        /// place of the disputed one, which closes as its duplicate and counts for neither side. The caller has checked who may
        /// decide.
        /// </summary>
        /// <param name="findingId">The disputed finding.</param>
        /// <param name="kind">Plan or Specification.</param>
        /// <param name="reason">Why.</param>
        /// <param name="actor">Who decided.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The finding that takes its place.</returns>
        /// <exception cref="ArgumentNullException">findingId or actor is null.</exception>
        /// <exception cref="ArgumentException">The work has no such plan or specification.</exception>
        /// <exception cref="KeyNotFoundException">No such finding.</exception>
        /// <exception cref="InvalidOperationException">The finding is not in dispute.</exception>
        public async Task<Finding> RedirectAsync(string findingId, FindingSubjectKindEnum kind, string? reason, FindingActor actor, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(findingId)) throw new ArgumentNullException(nameof(findingId));
            ArgumentNullException.ThrowIfNull(actor);
            Finding finding = await _Database.Findings.ReadAsync(findingId, token).ConfigureAwait(false) ?? throw new KeyNotFoundException("Finding not found: " + findingId + ".");
            if (finding.State != FindingStateEnum.Disputed) throw new InvalidOperationException("Finding " + finding.Id + " is " + finding.State + " and not in dispute.");
            if (finding.SubjectKind == kind) return await DecideAsync(findingId, true, reason, actor, token).ConfigureAwait(false);
            Finding raised = await RedirectedAsync(finding, kind, token).ConfigureAwait(false);
            raised.Scenario = Clip(finding.Scenario + "\n\nA manager decided the dispute over " + finding.Id + ": the " + kind.ToString().ToLowerInvariant() + " is at fault. " + reason)!;
            string id = await StoreAsync(raised, actor, token).ConfigureAwait(false);
            raised = await _Database.Findings.ReadAsync(id, token).ConfigureAwait(false) ?? raised;
            finding.State = FindingStateEnum.Closed;
            finding.Disposition = FindingDispositionEnum.Duplicate;
            finding.DuplicateOfFindingId = raised.Id;
            finding.Upheld = null;
            await MoveAsync(finding, FindingStateEnum.Disputed, FindingActEnum.Decided, "The " + kind.ToString().ToLowerInvariant() + " is at fault: " + raised.Id + " takes its place. " + reason, actor, token).ConfigureAwait(false);
            return await AfterFiledAsync(raised, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Why a disputed finding cannot be turned into one about the plan or the specification, or null.
        /// </summary>
        /// <param name="findingId">The disputed finding.</param>
        /// <param name="kind">Plan or Specification.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The problem, or null.</returns>
        public async Task<string?> ProblemWithRedirectAsync(string findingId, FindingSubjectKindEnum kind, CancellationToken token = default)
        {
            Finding? finding = await _Database.Findings.ReadAsync(findingId, token).ConfigureAwait(false);
            if (finding == null || finding.SubjectKind == kind) return null;
            try
            {
                await RedirectedAsync(finding, kind, token).ConfigureAwait(false);
                return null;
            }
            catch (ArgumentException)
            {
                return "The work under finding " + finding.Id + " has no " + kind.ToString().ToLowerInvariant() + " to amend. Uphold the finding or overrule it.";
            }
        }

        /// <summary>
        /// Put the blocking findings about a piece of work into dispute, because it had every review round it gets.
        /// </summary>
        /// <param name="workMissionId">The build that was reviewed last.</param>
        /// <param name="detail">Why the rounds stopped.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many disputes there are; none when no manager or person takes disputes, or the review named no finding.</returns>
        public async Task<int> DisputeReviewAsync(string? workMissionId, string detail, CancellationToken token = default)
        {
            Mission? work = String.IsNullOrEmpty(workMissionId) ? null : await _Database.Missions.ReadAsync(workMissionId, token).ConfigureAwait(false);
            if (work == null || String.IsNullOrEmpty(work.VoyageId) || Escalations == null) return 0;
            HashSet<string> chain = FindingContract.UpstreamIds(work, await _Database.Missions.EnumerateByVoyageAsync(work.VoyageId, token).ConfigureAwait(false));
            chain.Add(work.Id);
            int disputed = 0;
            foreach (Finding finding in await _Database.Findings.EnumerateByVoyageAsync(work.VoyageId, true, FindingContract.MaxFindings, token).ConfigureAwait(false))
            {
                if (finding.SubjectKind != FindingSubjectKindEnum.Change || finding.Severity != HandoffFindingSeverityEnum.Blocking || finding.SubjectMissionId == null || !chain.Contains(finding.SubjectMissionId)) continue;
                if (finding.State == FindingStateEnum.Disputed) disputed++;
                if (!FindingStates.AwaitsAnswer(finding.State)) continue;
                FindingStateEnum before = finding.State;
                finding.State = FindingStateEnum.Disputed;
                await MoveAsync(finding, before, FindingActEnum.Escalated, detail, new FindingActor(), token).ConfigureAwait(false);
                await Escalations.DisputedAsync(finding, token).ConfigureAwait(false);
                disputed++;
            }

            return disputed;
        }

        /// <summary>
        /// Note on a finding that its amendment run started, or that none is given.
        /// </summary>
        /// <param name="finding">Finding that waits for an answer.</param>
        /// <param name="amendmentMissionId">The run (msn_), or null when none is given.</param>
        /// <param name="text">What happened.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">finding is null.</exception>
        /// <exception cref="InvalidOperationException">The finding does not wait for an answer.</exception>
        public async Task NoteAmendmentAsync(Finding finding, string? amendmentMissionId, string text, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(finding);
            if (amendmentMissionId != null) finding.AmendmentMissionId = amendmentMissionId;
            await MoveAsync(finding, finding.State, amendmentMissionId != null ? FindingActEnum.AmendmentStarted : FindingActEnum.AmendmentRefused, text, new FindingActor(), token).ConfigureAwait(false);
            if (amendmentMissionId == null && Escalations != null) await Escalations.AmendmentRefusedAsync(finding, text, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Answer a finding for an actor whose right to do so is already known.
        /// </summary>
        /// <param name="finding">Finding.</param>
        /// <param name="request">The answer.</param>
        /// <param name="actor">Who answers.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The finding.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        /// <exception cref="ArgumentException">The answer is incomplete.</exception>
        /// <exception cref="InvalidOperationException">The finding does not wait for an answer.</exception>
        public async Task<Finding> AnswerAsync(Finding finding, FindingDisposeRequest request, FindingActor actor, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(finding);
            ArgumentNullException.ThrowIfNull(request);
            ArgumentNullException.ThrowIfNull(actor);
            if (!FindingStates.AwaitsAnswer(finding.State)) throw new InvalidOperationException("Finding " + finding.Id + " is " + finding.State + " and does not wait for an answer.");
            string? problem = await Contract.ProblemWithAsync(finding, request, token).ConfigureAwait(false);
            if (problem != null) throw new ArgumentException(problem);
            FindingDispositionEnum disposition = request.Disposition!.Value;
            FindingStateEnum before = finding.State;
            bool first = finding.DisposedUtc == null;
            finding.Disposition = disposition;
            finding.DispositionReason = Clip(request.Reason);
            finding.CommitHash = disposition == FindingDispositionEnum.Fixed ? Blank(request.CommitHash) : null;
            finding.DuplicateOfFindingId = disposition == FindingDispositionEnum.Duplicate ? Blank(request.DuplicateOfFindingId) : null;
            finding.DeferredObjectiveId = disposition == FindingDispositionEnum.Deferred ? Blank(request.ObjectiveId) ?? await DeferAsync(finding, token).ConfigureAwait(false) : null;
            finding.DisposedMissionId = actor.MissionId;
            finding.DisposedUtc = DateTime.UtcNow;
            finding.Verification = null;
            finding.VerificationEvidence = null;
            finding.VerifiedUtc = null;
            finding.Upheld = finding.DisputeUpheld == true ? true : FindingStates.UpheldBy(disposition);
            finding.State = FindingStates.AfterAnswer(finding.Severity, disposition);
            await MoveAsync(finding, before, FindingActEnum.Disposed, finding.DispositionReason ?? finding.CommitHash, actor, token).ConfigureAwait(false);
            FindingTelemetry.Answered(finding, first);
            return finding;
        }

        /// <summary>
        /// At the end of a stage: store its answers to the findings it owes, and say what is missing. Nothing is stored while
        /// something is missing or wrong, so the stage can answer again.
        /// </summary>
        /// <param name="mission">The stage, with its output and commit.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What is missing, or null when every finding is answered.</returns>
        /// <exception cref="ArgumentNullException">mission is null.</exception>
        public async Task<string?> SettleOwedAsync(Mission mission, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(mission);
            List<Finding> owed = await Contract.OwedAsync(mission, token).ConfigureAwait(false);
            if (owed.Count == 0) return null;
            FindingAnswers answers = FindingAnswers.Read(mission.AgentOutput, DutyResolver.OfOrBuild(mission));
            answers.Verifications.Clear();
            List<string> problems = await Contract.CheckAsync(mission, answers, null, token).ConfigureAwait(false);
            // A plan is changed only through its tool, which has answered the finding by now.
            if (DutyResolver.Of(mission) == DutyEnum.Plan)
                problems.AddRange(answers.Dispositions.Where(a => a.Disposition == nameof(FindingDispositionEnum.Fixed)).Select(a => "Finding " + a.FindingId + " was answered Fixed without " + PlanAmendmentService.ToolName + "."));
            if (problems.Count > 0) return String.Join(" ", problems.Take(20));
            foreach (StageDisposition answer in answers.Dispositions)
            {
                Finding? finding = owed.FirstOrDefault(f => f.Id == answer.FindingId.Trim());
                if (finding == null) continue;
                FindingDisposeRequest request = FindingContract.ToRequest(answer, out _)!;
                if (request.Disposition == FindingDispositionEnum.Fixed && String.IsNullOrWhiteSpace(request.CommitHash)) request.CommitHash = mission.CommitHash;
                await AnswerAsync(finding, request, FindingActor.Of(mission), token).ConfigureAwait(false);
            }

            return null;
        }

        /// <summary>
        /// Whether a stage answered every finding it owes, and none of them as fixed, so that it had nothing to commit.
        /// </summary>
        /// <param name="mission">The stage, with its output.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when an unchanged branch is a complete answer.</returns>
        /// <exception cref="ArgumentNullException">mission is null.</exception>
        public async Task<bool> AnsweredWithoutFixAsync(Mission mission, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(mission);
            List<Finding> owed = await Contract.OwedAsync(mission, token).ConfigureAwait(false);
            if (owed.Count == 0) return false;
            FindingAnswers answers = FindingAnswers.Read(mission.AgentOutput, DutyResolver.OfOrBuild(mission));
            return answers.Dispositions.All(a => a.Disposition != nameof(FindingDispositionEnum.Fixed))
                && (await Contract.CheckAsync(mission, answers, null, token).ConfigureAwait(false)).Count == 0;
        }

        /// <summary>
        /// Read a finished review into findings: first what it says about earlier answers, then what it found. Sets the id of
        /// each finding on the entry of the artifact. Reading the same attempt again changes nothing. Never throws for a
        /// storage problem.
        /// </summary>
        /// <param name="stage">The review.</param>
        /// <param name="artifact">Its handoff artifact, not stored yet.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public async Task RecordReviewAsync(Mission stage, HandoffArtifact artifact, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(stage);
            ArgumentNullException.ThrowIfNull(artifact);
            DutyEnum duty = DutyResolver.OfOrBuild(stage);
            // A stage that was sent to run again has not finished its review.
            if (!FindingContract.Reviews(duty) || stage.Status == MissionStatusEnum.Pending || stage.Status == MissionStatusEnum.Assigned) return;
            try
            {
                StageSubmissionEnvelope? submission = StageSubmissionText.Read(stage.AgentOutput, duty, out string? submissionId);
                HashSet<string> reopenedFiles = await ApplyVerificationsAsync(stage, token).ConfigureAwait(false);

                // Headings in the free text of a verifier that passed are its report, not findings.
                if (duty != DutyEnum.Judge && submission == null && !VerifierContract.IsBlocked(StageSubmissionText.EffectiveOutput(stage))) return;
                Mission? work = await FindReviewedWorkAsync(stage, token).ConfigureAwait(false);
                List<string> ids = new List<string>();
                string source = artifact.AttemptId ?? HandoffArtifact.AttemptIdFor(stage.Id, stage.StartedUtc);
                foreach (HandoffFinding entry in artifact.Findings)
                {
                    if (entry.FindingId != null || String.IsNullOrWhiteSpace(entry.Summary)) continue;
                    // A review that blocks has to show its case. When it blocks for a finding it reopened, the case is that finding.
                    if (entry.FromAffectedCase && entry.File != null && reopenedFiles.Contains(entry.File)) continue;
                    Finding finding = OfReview(stage, entry, submission, source + ":" + entry.Number);
                    finding.SubjectMissionId = work?.Id ?? stage.DependsOnMissionId;
                    finding.SubjectSlice = work?.ArchitectPlanIndex + 1;
                    await AddressToMissionAsync(finding, work ?? stage, work != null, token).ConfigureAwait(false);
                    if (await Contract.FindDecisionAsync(finding, token).ConfigureAwait(false) is Dispute decided)
                    {
                        _Logging.Info(_Header + "review " + stage.Id + " repeats finding " + decided.Id + ", which a manager decided (" + decided.Decision + "). It is not raised again.");
                        continue;
                    }

                    entry.FindingId = await StoreAsync(finding, FindingActor.Of(stage), token).ConfigureAwait(false);
                    ids.Add(entry.FindingId);
                }

                string? conflict = duty == DutyEnum.Judge && JudgeVerdictParser.Parse(StageSubmissionText.EffectiveOutput(stage)) == JudgeVerdictEnum.SpecConflict
                    ? JudgeContract.ExtractSpecConflict(StageSubmissionText.EffectiveOutput(stage)) : null;
                if (conflict != null)
                {
                    Finding finding = OfReview(stage, new HandoffFinding { Severity = HandoffFindingSeverityEnum.Blocking, Summary = conflict }, submission, source + ":spec");
                    finding.SubjectKind = FindingSubjectKindEnum.Specification;
                    await AddressSpecificationAsync(finding, stage, token).ConfigureAwait(false);
                    ids.Add(await StoreAsync(finding, FindingActor.Of(stage), token).ConfigureAwait(false));
                }

                if (submissionId != null && ids.Count > 0) await _Database.StageSubmissions.SetFindingIdsAsync(submissionId, ids, token).ConfigureAwait(false);
                if (duty == DutyEnum.Judge && Passed(stage))
                {
                    FindingTelemetry.Passed((work?.ReworkRound ?? 0) + 1);
                    // Where a finding was raised, its closing says that the work passed.
                    if (ids.Count == 0 && OnReviewPassed != null && !String.IsNullOrEmpty(stage.VoyageId) && (await _Database.Findings.EnumerateByVoyageAsync(stage.VoyageId, false, 1, token).ConfigureAwait(false)).Count == 0)
                        OnReviewPassed(new ReviewPassedChange { Id = stage.Id, TenantId = stage.TenantId, WorkMissionId = work?.Id });
                }
            }
            catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
            {
                _Logging.Warn(_Header + "could not record the findings of mission " + stage.Id + ": " + ex.Message);
            }
        }

        #endregion

        #region Private-Methods

        private static bool Passed(Mission stage)
        {
            return stage.Status != MissionStatusEnum.Failed && JudgeVerdictParser.Parse(StageSubmissionText.EffectiveOutput(stage)) == JudgeVerdictEnum.Pass;
        }

        // Returns the files of the findings it reopened.
        private async Task<HashSet<string>> ApplyVerificationsAsync(Mission stage, CancellationToken token)
        {
            HashSet<string> reopenedFiles = new HashSet<string>(StringComparer.Ordinal);
            List<Finding> check = await Contract.ToVerifyAsync(stage, token).ConfigureAwait(false);
            if (check.Count == 0) return reopenedFiles;
            FindingAnswers answers = FindingAnswers.Read(stage.AgentOutput, DutyResolver.OfOrBuild(stage));
            bool passed = DutyResolver.Of(stage) == DutyEnum.Judge && Passed(stage);
            foreach (Finding finding in check)
            {
                StageVerification? said = answers.Verifications.FirstOrDefault(v => v.FindingId?.Trim() == finding.Id);
                bool reopened = said != null && String.Equals(said.Result, nameof(FindingVerificationEnum.Reopened), StringComparison.Ordinal);
                // A review that passes the work agrees with every answer about it. One that does not pass and is silent on an
                // answer leaves it for its next round.
                if (said == null && !passed) continue;
                string? evidence = said != null && !String.IsNullOrWhiteSpace(said.Evidence) ? said.Evidence : passed ? "The review passed the work." : reopened ? "No evidence was given." : null;
                await CheckAsync(finding, !reopened || (passed && finding.Severity == HandoffFindingSeverityEnum.Blocking), evidence, FindingActor.Of(stage), token).ConfigureAwait(false);
                if (reopened && finding.File != null) reopenedFiles.Add(finding.File);
            }

            return reopenedFiles;
        }

        private async Task<Finding> CheckAsync(Finding finding, bool agree, string? evidence, FindingActor actor, CancellationToken token)
        {
            if (finding.State != FindingStateEnum.Answered) throw new InvalidOperationException("Finding " + finding.Id + " is " + finding.State + " and has no answer to check.");
            FindingStateEnum before = finding.State;
            finding.Verification = agree ? FindingVerificationEnum.Verified : FindingVerificationEnum.Reopened;
            finding.VerificationEvidence = Clip(evidence);
            finding.VerifiedUtc = DateTime.UtcNow;
            finding.State = agree ? FindingStateEnum.Closed : FindingStates.AfterObjection(finding.Disposition);
            if (agree && finding.Disposition == FindingDispositionEnum.Rejected) finding.Upheld = false;
            await MoveAsync(finding, before, agree ? FindingActEnum.Verified : FindingActEnum.Reopened, finding.VerificationEvidence, actor, token).ConfigureAwait(false);
            FindingTelemetry.Checked(finding);
            if (finding.State == FindingStateEnum.Disputed)
            {
                _Logging.Info(_Header + finding.Id + " is in dispute between " + (finding.AuthorEmployeeName ?? "its author") + " and " + (finding.AddresseeEmployeeName ?? "its addressee"));
                if (Escalations != null) await Escalations.DisputedAsync(finding, token).ConfigureAwait(false);
            }
            else if (finding.State == FindingStateEnum.Reopened && finding.SubjectKind == FindingSubjectKindEnum.Plan)
            {
                return await AfterFiledAsync(finding, token).ConfigureAwait(false);
            }

            return finding;
        }

        private async Task MoveAsync(Finding finding, FindingStateEnum before, FindingActEnum act, string? text, FindingActor actor, CancellationToken token)
        {
            if (!FindingStates.IsValid(before, act, finding.State)) throw new InvalidOperationException("Finding " + finding.Id + " is " + before + " and cannot be " + act.ToString().ToLowerInvariant() + ".");
            FindingEvent entry = new FindingEvent { Act = act, Disposition = act == FindingActEnum.Disposed ? finding.Disposition : null, Text = Clip(text), ActorEmployeeId = actor.EmployeeId, ActorUserId = actor.UserId, MissionId = actor.MissionId };
            if (!await _Database.Findings.TransitionAsync(finding, before, entry, token).ConfigureAwait(false))
                throw new InvalidOperationException("Finding " + finding.Id + " changed meanwhile. Read it again.");
            if (Guard != null) await Guard.RecordStateAsync(finding.TenantId, finding.Id, finding.State.ToString(), token).ConfigureAwait(false);
            await ChangedAsync(finding, act, token).ConfigureAwait(false);
        }

        // Both sides are employees in their runs. A person answers as often as need be, and stages are bound by their rounds.
        private async Task CountExchangeAsync(Finding finding, string? from, string? to, CancellationToken token)
        {
            if (Guard == null || String.IsNullOrEmpty(from) || String.IsNullOrEmpty(to) || from == to) return;
            await Guard.CountExchangeAsync(new GuardExchange { TenantId = finding.TenantId, FromEmployeeId = from, ToEmployeeId = to, Subject = finding.Id, LineageId = finding.LineageId }, token).ConfigureAwait(false);
        }

        // The finding about the plan or the specification that takes the place of a disputed one, not stored yet.
        private async Task<Finding> RedirectedAsync(Finding finding, FindingSubjectKindEnum kind, CancellationToken token)
        {
            Finding raised = new Finding
            {
                TenantId = finding.TenantId, LineageId = finding.LineageId, VoyageId = finding.VoyageId, VesselId = finding.VesselId, SubjectKind = kind, Severity = HandoffFindingSeverityEnum.Blocking,
                Scenario = finding.Scenario, RequiredFix = finding.RequiredFix, Evidence = finding.Evidence, File = finding.File, Line = finding.Line,
                AuthorEmployeeId = finding.AuthorEmployeeId, AuthorEmployeeName = finding.AuthorEmployeeName, AuthorMissionId = finding.AuthorMissionId, AuthorUserId = finding.AuthorUserId,
                ExecutiveId = finding.ExecutiveId, RevisionId = finding.RevisionId, Duty = finding.Duty, TriggerKind = finding.TriggerKind, SourceKey = "dispute:" + finding.Id
            };
            Mission? author = String.IsNullOrEmpty(finding.AuthorMissionId) ? null : await _Database.Missions.ReadAsync(finding.AuthorMissionId, token).ConfigureAwait(false);
            await ResolveSubjectAsync(raised, author, new FindingFileRequest { SubjectKind = kind, MissionId = finding.SubjectMissionId }, token).ConfigureAwait(false);
            return raised;
        }

        private async Task<string> StoreAsync(Finding finding, FindingActor actor, CancellationToken token)
        {
            FindingEvent entry = new FindingEvent { Act = FindingActEnum.Filed, Text = finding.Scenario, ActorEmployeeId = actor.EmployeeId, ActorUserId = actor.UserId, MissionId = actor.MissionId };
            finding.LastUpdateUtc = finding.CreatedUtc;
            if (!await _Database.Findings.CreateAsync(finding, entry, token).ConfigureAwait(false))
                return (await _Database.Findings.ReadBySourceKeyAsync(finding.SourceKey!, token).ConfigureAwait(false))?.Id ?? finding.Id;
            FindingTelemetry.Raised(finding);
            await ChangedAsync(finding, FindingActEnum.Filed, token).ConfigureAwait(false);
            return finding.Id;
        }

        private async Task<Finding> AfterFiledAsync(Finding finding, CancellationToken token)
        {
            if (finding.SubjectKind == FindingSubjectKindEnum.Plan && finding.Severity == HandoffFindingSeverityEnum.Blocking && Amendments != null)
            {
                Finding started = await Amendments.StartAsync(finding, token: token).ConfigureAwait(false);
                AuthorWaits?.Start(started);
                return started;
            }

            if (finding.SubjectKind == FindingSubjectKindEnum.Instructions && finding.AddresseeEmployeeId != null) await TellManagerAsync(finding, token).ConfigureAwait(false);
            return finding;
        }

        private async Task TellManagerAsync(Finding finding, CancellationToken token)
        {
            Employee? manager = Turns == null ? null : await _Database.Employees.ReadAsync(finding.AddresseeEmployeeId!, token).ConfigureAwait(false);
            if (manager == null || manager.Status != EmployeeStatusEnum.Active || !manager.Duties.Contains(DutyEnum.Manage)) return;
            await Turns!.FileAsync(manager, new EmployeeInboxItem
            {
                TenantId = manager.TenantId ?? Constants.DefaultTenantId,
                EmployeeId = manager.Id,
                SenderEmployeeId = finding.AuthorEmployeeId,
                SenderUserId = finding.AuthorUserId,
                LineageId = finding.LineageId,
                DedupeKey = "finding:" + finding.Id,
                Body = finding.AuthorEmployeeName + " raised finding " + finding.Id + " about the instructions you gave it: " + finding.Scenario
                    + (finding.RequiredFix == null ? "" : " It asks for: " + finding.RequiredFix)
                    + " If it is right, retune the employee and name " + finding.Id + " as evidence, then answer it with dispose_finding."
            }, token).ConfigureAwait(false);
        }

        private async Task ChangedAsync(Finding finding, FindingActEnum act, CancellationToken token)
        {
            FindingChange change = new FindingChange
            {
                Id = finding.Id, TenantId = finding.TenantId, State = finding.State, SubjectKind = finding.SubjectKind, Severity = finding.Severity, Disposition = finding.Disposition,
                AuthorEmployeeId = finding.AuthorEmployeeId, AddresseeEmployeeId = finding.AddresseeEmployeeId, LineageId = finding.LineageId, VoyageId = finding.VoyageId, MissionId = finding.SubjectMissionId
            };
            try
            {
                await _Database.Events.CreateAsync(new ArmadaEvent(FindingChange.EventType, "Finding " + finding.Id + ": " + act + ", now " + finding.State)
                {
                    TenantId = finding.TenantId, EntityType = "finding", EntityId = finding.Id, EmployeeId = finding.AuthorEmployeeId, LineageId = finding.LineageId,
                    MissionId = finding.SubjectMissionId, VoyageId = finding.VoyageId, VesselId = finding.VesselId, Payload = JsonSerializer.Serialize(change, _Json)
                }, token).ConfigureAwait(false);
                OnChanged?.Invoke(change);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
            {
                _Logging.Warn(_Header + "could not announce the change of " + finding.Id + ": " + ex.Message);
            }
        }

        private static Finding NewFinding(Mission? author, FindingSubjectKindEnum kind, HandoffFindingSeverityEnum severity)
        {
            WorkAttribution? context = WorkContext.Current;
            return new Finding
            {
                TenantId = author?.TenantId, SubjectKind = kind, Severity = severity == HandoffFindingSeverityEnum.Blocking ? severity : HandoffFindingSeverityEnum.NonBlocking,
                AuthorEmployeeId = author?.EmployeeId, AuthorEmployeeName = author?.EmployeeName, AuthorMissionId = author?.Id, AuthorUserId = author?.UserId,
                VoyageId = author?.VoyageId, VesselId = author?.VesselId, RevisionId = author?.RevisionId, LineageId = author?.LineageId,
                Duty = author == null ? null : DutyResolver.Of(author), TriggerKind = context?.TriggerKind ?? WorkTriggerKindEnum.Employee, LoginId = context?.LoginId
            };
        }

        private static Finding OfReview(Mission stage, HandoffFinding entry, StageSubmissionEnvelope? submission, string sourceKey)
        {
            Finding finding = NewFinding(stage, FindingSubjectKindEnum.Change, entry.Severity);
            finding.Scenario = Clip(entry.Summary)!;
            finding.RequiredFix = Clip(entry.RequiredFix);
            finding.File = entry.File;
            finding.Line = entry.Line;
            finding.SourceKey = sourceKey;
            StageEvidence? evidence = submission?.Verdict?.Evidence ?? submission?.Result?.Evidence;
            if (evidence != null && evidence.ChecksRun.Count > 0) finding.Evidence = Clip(String.Join("\n", evidence.ChecksRun));
            return finding;
        }

        private async Task<Mission?> FindReviewedWorkAsync(Mission stage, CancellationToken token)
        {
            if (String.IsNullOrEmpty(stage.VoyageId)) return null;
            List<Mission> missions = await _Database.Missions.EnumerateByVoyageAsync(stage.VoyageId, token).ConfigureAwait(false);
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            for (Mission? cursor = missions.FirstOrDefault(m => m.Id == stage.DependsOnMissionId); cursor != null && seen.Add(cursor.Id); cursor = missions.FirstOrDefault(m => m.Id == cursor.DependsOnMissionId))
                if (DutyResolver.Of(cursor) == DutyEnum.Build) return cursor;
            return null;
        }

        private async Task ResolveSubjectAsync(Finding finding, Mission? author, FindingFileRequest request, CancellationToken token)
        {
            if (finding.SubjectKind == FindingSubjectKindEnum.Instructions)
            {
                await AddressInstructionsAsync(finding, token).ConfigureAwait(false);
                return;
            }

            if (finding.SubjectKind == FindingSubjectKindEnum.Release)
            {
                if (finding.SubjectArtifactId == null) throw new ArgumentException("artifactId is required for a release: its id.");
                Release? release = await _Database.Releases.ReadAsync(finding.SubjectArtifactId, new ReleaseQuery { TenantId = finding.TenantId }, token).ConfigureAwait(false);
                if (release == null) throw new ArgumentException("Release not found: " + finding.SubjectArtifactId + ".");
                finding.AddresseeUserId = release.UserId;
                finding.VesselId ??= release.VesselId;
                return;
            }

            Mission? subject = null;
            if (!String.IsNullOrWhiteSpace(request.MissionId))
            {
                subject = await _Database.Missions.ReadAsync(request.MissionId.Trim(), token).ConfigureAwait(false);
                if (subject == null || subject.TenantId != finding.TenantId || subject.LineageId != finding.LineageId) throw new ArgumentException("Mission not found in this lineage: " + request.MissionId + ".");
            }

            switch (finding.SubjectKind)
            {
                case FindingSubjectKindEnum.Plan:
                    List<Mission> missions = (subject?.VoyageId ?? author?.VoyageId) == null ? new List<Mission>() : await _Database.Missions.EnumerateByVoyageAsync((subject?.VoyageId ?? author?.VoyageId)!, token).ConfigureAwait(false);
                    if (subject == null || DutyResolver.Of(subject) != DutyEnum.Plan)
                    {
                        Mission? slice = PlanAmendmentService.SliceOf(subject ?? author, missions);
                        subject = slice == null ? missions.FirstOrDefault(m => DutyResolver.Of(m) == DutyEnum.Plan && m.FanOutCompletedUtc != null) : missions.FirstOrDefault(m => m.Id == slice.ArchitectSourceMissionId);
                        if (subject == null) throw new ArgumentException("This work has no plan. Name the mission that made the plan in missionId.");
                        finding.SubjectSlice = slice?.ArchitectPlanIndex + 1;
                    }

                    if (request.Slice != null)
                    {
                        if (!missions.Any(m => m.ArchitectSourceMissionId == subject.Id && m.ArchitectPlanIndex == request.Slice - 1)) throw new ArgumentException("The plan has no slice " + request.Slice + ".");
                        finding.SubjectSlice = request.Slice;
                    }

                    break;
                case FindingSubjectKindEnum.Specification:
                    if (subject == null)
                    {
                        if (author == null) throw new ArgumentException("missionId is required: a mission that works from the specification.");
                        await AddressSpecificationAsync(finding, author, token).ConfigureAwait(false);
                        return;
                    }

                    if (DutyResolver.Of(subject) != DutyEnum.Specify)
                    {
                        await AddressSpecificationAsync(finding, subject, token).ConfigureAwait(false);
                        return;
                    }

                    break;
                default:
                    if (subject == null && author?.DependsOnMissionId != null) subject = await _Database.Missions.ReadAsync(author.DependsOnMissionId, token).ConfigureAwait(false);
                    if (subject == null) throw new ArgumentException("missionId is required: the mission that made what the finding is about.");
                    break;
            }

            finding.SubjectMissionId = subject.Id;
            finding.VoyageId = subject.VoyageId ?? finding.VoyageId;
            finding.VesselId = subject.VesselId ?? finding.VesselId;
            await AddressToMissionAsync(finding, subject, true, token).ConfigureAwait(false);
        }

        // The specification is the work of the Specify stage, and without one of the person who asked for the work.
        private async Task AddressSpecificationAsync(Finding finding, Mission reader, CancellationToken token)
        {
            List<Mission> missions = String.IsNullOrEmpty(reader.VoyageId) ? new List<Mission>() : await _Database.Missions.EnumerateByVoyageAsync(reader.VoyageId, token).ConfigureAwait(false);
            Mission? specifier = missions.Where(m => DutyResolver.Of(m) == DutyEnum.Specify && m.Status != MissionStatusEnum.Cancelled).OrderByDescending(m => m.CreatedUtc).FirstOrDefault();
            finding.SubjectMissionId = (specifier ?? reader).Id;
            finding.VoyageId = reader.VoyageId ?? finding.VoyageId;
            finding.VesselId = reader.VesselId ?? finding.VesselId;
            await AddressToMissionAsync(finding, specifier ?? reader, specifier != null, token).ConfigureAwait(false);
        }

        // Instructions are the work of whoever last revised the employee.
        private async Task AddressInstructionsAsync(Finding finding, CancellationToken token)
        {
            Employee? employee = await _Database.Employees.ReadAsync(finding.AuthorEmployeeId!, token).ConfigureAwait(false);
            EmployeeRevision? revision = String.IsNullOrEmpty(finding.RevisionId) ? null
                : await _Database.EmployeeRevisions.ReadAsync(employee?.TenantId ?? finding.TenantId ?? Constants.DefaultTenantId, finding.RevisionId, token).ConfigureAwait(false);
            finding.SubjectArtifactId = finding.RevisionId;
            finding.SubjectMissionId = finding.AuthorMissionId;
            string? managerId = revision?.AuthorEmployeeId ?? (revision?.AuthorUserId == null ? employee?.ParentEmployeeId : null);
            Employee? manager = managerId == null ? null : await _Database.Employees.ReadAsync(managerId, token).ConfigureAwait(false);
            finding.AddresseeEmployeeId = manager?.Id;
            finding.AddresseeEmployeeName = manager?.Name;
            if (manager == null) finding.AddresseeUserId = revision?.AuthorUserId ?? revision?.DirectedByUserId ?? finding.AuthorUserId;
        }

        private async Task AddressToMissionAsync(Finding finding, Mission mission, bool itsEmployee, CancellationToken token)
        {
            if (itsEmployee && !String.IsNullOrEmpty(mission.EmployeeId))
            {
                finding.AddresseeEmployeeId = mission.EmployeeId;
                finding.AddresseeEmployeeName = mission.EmployeeName ?? (await _Database.Employees.ReadAsync(mission.EmployeeId, token).ConfigureAwait(false))?.Name;
                return;
            }

            finding.AddresseeEmployeeName = itsEmployee ? mission.EmployeeName : null;
            finding.AddresseeUserId = mission.UserId;
        }

        private async Task<string> DeferAsync(Finding finding, CancellationToken token)
        {
            Mission? subject = String.IsNullOrEmpty(finding.SubjectMissionId) ? null : await _Database.Missions.ReadAsync(finding.SubjectMissionId, token).ConfigureAwait(false);
            AuthContext owner = AuthContext.Authenticated(finding.TenantId ?? Constants.DefaultTenantId, subject?.UserId ?? finding.AuthorUserId ?? Constants.DefaultUserId, false, true, "Finding");
            owner.LineageId = finding.LineageId;
            string title = finding.Scenario.Replace('\r', ' ').Replace('\n', ' ').Trim();
            Objective objective = await new ObjectiveService(_Database, _Logging).CreateAsync(owner, new ObjectiveUpsertRequest
            {
                Title = title.Length > 120 ? title.Substring(0, 117) + "..." : title,
                Description = finding.Scenario + (finding.RequiredFix == null ? "" : "\n\nRequired fix: " + finding.RequiredFix) + "\n\nDeferred: " + finding.DispositionReason + "\nFinding: " + finding.Id,
                VesselIds = finding.VesselId == null ? null : new List<string> { finding.VesselId },
                MissionIds = finding.SubjectMissionId == null ? null : new List<string> { finding.SubjectMissionId },
                Tags = new List<string> { "finding" }
            }, token).ConfigureAwait(false);
            return objective.Id;
        }

        private async Task<Finding> RequireAuthorAsync(AuthContext caller, string? id, CancellationToken token)
        {
            Finding finding = await RequireAsync(caller, id, token).ConfigureAwait(false);
            if (caller.EmployeeId != null && caller.EmployeeId != finding.AuthorEmployeeId)
                throw new UnauthorizedAccessException("Finding " + finding.Id + " was raised by " + (finding.AuthorEmployeeName ?? "somebody else") + ", who checks its answer.");
            return finding;
        }

        private async Task<Finding> RequireAsync(AuthContext caller, string? id, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(caller);
            Finding? finding = String.IsNullOrWhiteSpace(id) ? null : await _Database.Findings.ReadAsync(id.Trim(), token).ConfigureAwait(false);
            if (finding == null || !await CanSeeAsync(caller, finding, token).ConfigureAwait(false)) throw new KeyNotFoundException("Finding not found: " + id + ". List the findings to see their ids.");
            return finding;
        }

        private async Task<bool> CanSeeAsync(AuthContext caller, Finding finding, CancellationToken token)
        {
            if (caller.IsAdmin) return true;
            if (!String.Equals(caller.TenantId, finding.TenantId, StringComparison.Ordinal)) return false;
            if (caller.IsTenantAdmin) return true;
            if (!String.IsNullOrEmpty(caller.EmployeeId) && (caller.EmployeeId == finding.AuthorEmployeeId || caller.EmployeeId == finding.AddresseeEmployeeId || caller.LineageId == finding.LineageId)) return true;
            if (String.IsNullOrEmpty(caller.UserId)) return false;
            if (caller.UserId == finding.AuthorUserId || caller.UserId == finding.AddresseeUserId) return true;
            if (String.IsNullOrEmpty(finding.LineageId)) return false;
            Lineage? lineage = await _Database.Lineages.ReadAsync(finding.LineageId, token).ConfigureAwait(false);
            return lineage != null && lineage.People.Any(p => p.UserId == caller.UserId);
        }

        private static string? Blank(string? text)
        {
            return String.IsNullOrWhiteSpace(text) ? null : text.Trim();
        }

        private static string? Clip(string? text)
        {
            string? trimmed = Blank(text);
            return trimmed != null && trimmed.Length > MaxText ? UntrustedContent.KeepBoundaries(trimmed.Substring(0, MaxText)) : trimmed;
        }

        #endregion
    }
}
