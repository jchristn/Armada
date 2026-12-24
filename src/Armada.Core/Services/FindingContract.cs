namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Untrusted;

    /// <summary>
    /// What a stage owes to findings (AG-7.2): the rework of a piece of work answers every open finding about it, the planner's
    /// amendment run answers the findings it was started for, and the next review by the employee that raised a finding says
    /// whether the answer holds. Reads only.
    /// </summary>
    public sealed class FindingContract
    {
        #region Public-Members

        /// <summary>
        /// Most findings read for one voyage.
        /// </summary>
        public const int MaxFindings = 1000;

        #endregion

        #region Private-Members

        private const int _MaxScenario = 600;
        private readonly DatabaseDriver _Database;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <exception cref="ArgumentNullException">database is null.</exception>
        public FindingContract(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The findings a mission must answer before its result counts.
        /// </summary>
        /// <param name="mission">Mission.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The findings, oldest first.</returns>
        /// <exception cref="ArgumentNullException">mission is null.</exception>
        public async Task<List<Finding>> OwedAsync(Mission mission, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(mission);
            if (String.IsNullOrEmpty(mission.VoyageId)) return new List<Finding>();
            if (DutyResolver.Of(mission) == DutyEnum.Plan)
                return (await _Database.Findings.EnumerateByAmendmentAsync(mission.Id, token).ConfigureAwait(false)).Where(f => FindingStates.AwaitsAnswer(f.State)).ToList();
            if (!IntegrationBarrier.IsRework(mission)) return new List<Finding>();
            List<Finding> unsettled = await UpstreamAsync(mission, token).ConfigureAwait(false);
            return unsettled.Where(f => f.SubjectKind == FindingSubjectKindEnum.Change && FindingStates.AwaitsAnswer(f.State)).ToList();
        }

        /// <summary>
        /// The answered findings that a mission's employee raised in an earlier round of the same work, which it checks now.
        /// </summary>
        /// <param name="mission">Mission.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The findings, oldest first.</returns>
        /// <exception cref="ArgumentNullException">mission is null.</exception>
        public async Task<List<Finding>> ToVerifyAsync(Mission mission, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(mission);
            if (String.IsNullOrEmpty(mission.VoyageId) || !Reviews(DutyResolver.Of(mission))) return new List<Finding>();
            List<Finding> unsettled = await UpstreamAsync(mission, token).ConfigureAwait(false);
            return unsettled.Where(f => f.State == FindingStateEnum.Answered && IsAuthor(f, mission)).ToList();
        }

        /// <summary>
        /// The unsettled findings about the change that a review judged: its own and those of the rounds before it.
        /// </summary>
        /// <param name="review">The review.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The findings, oldest first.</returns>
        /// <exception cref="ArgumentNullException">review is null.</exception>
        public async Task<List<Finding>> RaisedAboutSameWorkAsync(Mission review, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(review);
            if (String.IsNullOrEmpty(review.VoyageId)) return new List<Finding>();
            HashSet<string> chain = UpstreamIds(review, await _Database.Missions.EnumerateByVoyageAsync(review.VoyageId, token).ConfigureAwait(false));
            chain.Add(review.Id);
            return (await _Database.Findings.EnumerateByVoyageAsync(review.VoyageId, true, MaxFindings, token).ConfigureAwait(false))
                .Where(f => f.SubjectKind == FindingSubjectKindEnum.Change && f.AuthorMissionId != null && chain.Contains(f.AuthorMissionId)).ToList();
        }

        /// <summary>
        /// Whether a duty reviews the work of another and so raises findings about it.
        /// </summary>
        /// <param name="duty">Duty.</param>
        /// <returns>True for Judge, Test, Lint and ReviewUsability.</returns>
        public static bool Reviews(DutyEnum? duty)
        {
            return duty.HasValue && (DutyCatalog.For(duty.Value).Verifies || DutyCatalog.For(duty.Value).CanReportBlocked);
        }

        /// <summary>
        /// What is missing or wrong in the answers of a mission. Every finding it owes an answer needs one, and every answer it
        /// must check needs a verification.
        /// </summary>
        /// <param name="mission">Mission.</param>
        /// <param name="answers">Its answers.</param>
        /// <param name="verdict">Verdict token of a Judge, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The problems, empty when there are none.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public async Task<List<string>> CheckAsync(Mission mission, FindingAnswers answers, string? verdict = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(mission);
            ArgumentNullException.ThrowIfNull(answers);
            List<string> problems = new List<string>();
            List<Finding> owed = await OwedAsync(mission, token).ConfigureAwait(false);
            foreach (StageDisposition answer in answers.Dispositions)
            {
                Finding? finding = owed.FirstOrDefault(f => f.Id == answer.FindingId?.Trim());
                if (finding == null)
                {
                    Finding? other = String.IsNullOrWhiteSpace(answer.FindingId) ? null : await _Database.Findings.ReadAsync(answer.FindingId.Trim(), token).ConfigureAwait(false);
                    if (other == null || other.DisposedMissionId != mission.Id) problems.Add("Finding " + answer.FindingId + " is not one this mission has to answer.");
                    continue;
                }

                FindingDisposeRequest? request = ToRequest(answer, out string? error);
                error ??= await ProblemWithAsync(finding, request!, token).ConfigureAwait(false);
                if (error != null) problems.Add(error);
            }

            foreach (Finding finding in owed.Where(f => !answers.Dispositions.Any(a => a.FindingId?.Trim() == f.Id)))
                problems.Add("Finding " + finding.Id + " has no answer: " + Short(finding.Scenario, 160));

            List<Finding> check = await ToVerifyAsync(mission, token).ConfigureAwait(false);
            foreach (StageVerification verification in answers.Verifications)
            {
                Finding? finding = check.FirstOrDefault(f => f.Id == verification.FindingId?.Trim());
                if (finding == null)
                {
                    problems.Add("Finding " + verification.FindingId + " is not one this mission has to check.");
                    continue;
                }

                bool reopened = String.Equals(verification.Result, nameof(FindingVerificationEnum.Reopened), StringComparison.Ordinal);
                if (!reopened && !String.Equals(verification.Result, nameof(FindingVerificationEnum.Verified), StringComparison.Ordinal))
                    problems.Add("The result of finding " + finding.Id + " must be Verified or Reopened; got \"" + verification.Result + "\".");
                if (String.IsNullOrWhiteSpace(verification.Evidence)) problems.Add("Finding " + finding.Id + " needs evidence: say what you checked.");
                if (reopened && finding.Severity == HandoffFindingSeverityEnum.Blocking && verdict == "PASS")
                    problems.Add("A PASS verdict cannot reopen blocking finding " + finding.Id + "; verify it, or use NEEDS_REVISION or FAIL.");
            }

            foreach (Finding finding in check.Where(f => !answers.Verifications.Any(v => v.FindingId?.Trim() == f.Id)))
                problems.Add("Finding " + finding.Id + " was answered " + finding.Disposition + " and has no verification: say Verified or Reopened, with what you checked.");
            return problems;
        }

        /// <summary>
        /// The decision a manager or a person made about the same finding in this lineage, or null.
        /// </summary>
        /// <param name="finding">The finding somebody wants to raise.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The decided dispute, or null.</returns>
        /// <exception cref="ArgumentNullException">finding is null.</exception>
        public async Task<Dispute?> FindDecisionAsync(Finding finding, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(finding);
            if (String.IsNullOrEmpty(finding.LineageId)) return null;
            return await _Database.Disputes.FindDecidedAsync(finding.TenantId, finding.LineageId, FindingIdentity.KeyOf(finding), token).ConfigureAwait(false);
        }

        /// <summary>
        /// The findings of a submission that repeat one a manager already decided (DisputeDecided).
        /// </summary>
        /// <param name="mission">The review.</param>
        /// <param name="findings">What it wants to raise.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One problem for each, empty when there are none.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public async Task<List<string>> CheckRepeatedAsync(Mission mission, IReadOnlyList<StageFinding> findings, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(mission);
            ArgumentNullException.ThrowIfNull(findings);
            List<string> problems = new List<string>();
            if (String.IsNullOrEmpty(mission.LineageId)) return problems;
            foreach (StageFinding finding in findings)
            {
                Dispute? decided = await _Database.Disputes.FindDecidedAsync(mission.TenantId, mission.LineageId, FindingIdentity.KeyOf(FindingSubjectKindEnum.Change, finding.File, finding.Scenario), token).ConfigureAwait(false);
                if (decided != null)
                    problems.Add(DisputeDecidedException.ErrorCode + ": finding " + decided.Id + " says the same and was decided (" + decided.Decision + "): " + Short(decided.DecisionReason ?? "", 300) + " Leave it out and follow the decision.");
            }

            return problems;
        }

        /// <summary>
        /// What is wrong with an answer to a finding, or null.
        /// </summary>
        /// <param name="finding">Finding.</param>
        /// <param name="request">The answer.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The problem, or null.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public async Task<string?> ProblemWithAsync(Finding finding, FindingDisposeRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(finding);
            ArgumentNullException.ThrowIfNull(request);
            if (request.Disposition == null) return "disposition is required: " + String.Join(", ", Enum.GetNames<FindingDispositionEnum>()) + ".";
            if (request.Disposition != FindingDispositionEnum.Fixed && String.IsNullOrWhiteSpace(request.Reason)) return "Finding " + finding.Id + " needs a reason to be answered " + request.Disposition + ".";
            if (finding.DisputeUpheld == true && request.Disposition != FindingDispositionEnum.Fixed) return "A manager upheld finding " + finding.Id + ", so it must be fixed.";
            if (request.Disposition == FindingDispositionEnum.Deferred && !String.IsNullOrWhiteSpace(request.ObjectiveId))
            {
                Objective? objective = await _Database.Objectives.ReadAsync(request.ObjectiveId.Trim(), token).ConfigureAwait(false);
                if (objective == null || (objective.TenantId != null && objective.TenantId != finding.TenantId)) return "Objective " + request.ObjectiveId + " does not exist. Leave objectiveId out to have one created.";
            }

            if (request.Disposition != FindingDispositionEnum.Duplicate) return null;
            string? otherId = request.DuplicateOfFindingId?.Trim();
            if (String.IsNullOrEmpty(otherId)) return "Finding " + finding.Id + " needs the id of the finding it duplicates.";
            if (otherId == finding.Id) return "Finding " + finding.Id + " cannot be a duplicate of itself.";
            Finding? other = await _Database.Findings.ReadAsync(otherId, token).ConfigureAwait(false);
            if (other == null || other.TenantId != finding.TenantId || (other.LineageId != finding.LineageId && other.VoyageId != finding.VoyageId)) return "Finding " + otherId + " does not exist in this work.";
            return other.Disposition == FindingDispositionEnum.Duplicate ? "Finding " + otherId + " is itself a duplicate of " + other.DuplicateOfFindingId + "; name that one." : null;
        }

        /// <summary>
        /// A submitted answer as a request.
        /// </summary>
        /// <param name="answer">Submitted answer.</param>
        /// <param name="error">What is wrong with it, or null.</param>
        /// <returns>The request, or null.</returns>
        /// <exception cref="ArgumentNullException">answer is null.</exception>
        public static FindingDisposeRequest? ToRequest(StageDisposition answer, out string? error)
        {
            ArgumentNullException.ThrowIfNull(answer);
            error = null;
            if (!EnumNames.TryParse(answer.Disposition ?? String.Empty, false, out FindingDispositionEnum disposition))
            {
                error = "The disposition of finding " + answer.FindingId + " must be one of " + String.Join(", ", Enum.GetNames<FindingDispositionEnum>()) + "; got \"" + answer.Disposition + "\".";
                return null;
            }

            return new FindingDisposeRequest { Disposition = disposition, Reason = answer.Reason, CommitHash = answer.Commit, ObjectiveId = answer.ObjectiveId, DuplicateOfFindingId = answer.DuplicateOf };
        }

        /// <summary>
        /// The section of a stage's instructions that lists the findings it must answer or check, or null when it has none.
        /// </summary>
        /// <param name="mission">Mission.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Markdown, or null.</returns>
        /// <exception cref="ArgumentNullException">mission is null.</exception>
        public async Task<string?> PromptSectionAsync(Mission mission, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(mission);
            List<Finding> owed = await OwedAsync(mission, token).ConfigureAwait(false);
            List<Finding> check = await ToVerifyAsync(mission, token).ConfigureAwait(false);
            List<Finding> decided = await DecidedAsync(mission, token).ConfigureAwait(false);
            if (owed.Count == 0 && check.Count == 0 && decided.Count == 0) return null;
            StringBuilder text = new StringBuilder();
            if (owed.Count > 0)
            {
                bool plan = DutyResolver.Of(mission) == DutyEnum.Plan;
                text.Append("## Findings you must answer\n\n");
                foreach (Finding finding in owed) Append(text, finding);
                text.Append('\n');
                if (plan)
                {
                    text.Append("This run changes a plan that is already in progress. Do not submit a new plan. For each finding, either call ")
                        .Append(PlanAmendmentService.ToolName).Append(" with the slices to change, or call dispose_finding with Rejected and the reason.\n\n");
                }
                else
                {
                    text.Append("Answer every one. Your result does not count while one is unanswered.\n")
                        .Append("- Fixed: it was right and you fixed and committed it.\n")
                        .Append("- Rejected: you do not agree. Give the reason and the evidence.\n")
                        .Append("- Deferred: it is right and belongs to later work. Give the reason. A blocking finding stays deferred only if its author agrees.\n")
                        .Append("- Duplicate: another finding says the same. Name it.\n")
                        .Append("Put one entry for each in dispositions of ").Append(StageSubmissionTools.SubmitResult).Append(". Without that tool, write one line for each, before your completion line:\n")
                        .Append(FindingAnswers.Marker).Append(' ').Append(owed[0].Id).Append(" FIXED\n")
                        .Append(FindingAnswers.Marker).Append(' ').Append(owed[0].Id).Append(" REJECTED the reason\n\n");
                }
            }

            if (check.Count > 0)
            {
                string tool = DutyResolver.Of(mission) == DutyEnum.Judge ? StageSubmissionTools.SubmitVerdict : StageSubmissionTools.SubmitResult;
                text.Append("## Findings you raised earlier\n\nTheir addressee answered them. Check each answer against the work.\n\n");
                foreach (Finding finding in check)
                {
                    Append(text, finding);
                    text.Append("  Answer: ").Append(finding.Disposition);
                    if (finding.CommitHash != null) text.Append(" in ").Append(finding.CommitHash);
                    if (!String.IsNullOrWhiteSpace(finding.DispositionReason)) text.Append(". ").Append(Short(finding.DispositionReason, _MaxScenario));
                    text.Append('\n');
                }

                text.Append("\nSay Verified or Reopened for each, with what you checked, in verifications of ").Append(tool).Append(". Without that tool, write one line for each:\n")
                    .Append(FindingAnswers.Marker).Append(' ').Append(check[0].Id).Append(" VERIFIED what you checked\n")
                    .Append(FindingAnswers.Marker).Append(' ').Append(check[0].Id).Append(" REOPENED what is still wrong\n")
                    .Append("A finding you reopen needs no second entry among your findings.\n\n");
            }

            if (decided.Count > 0)
            {
                text.Append("## Findings a manager decided\n\nThe decision binds you and the builder. Do not raise one of them again, and do not block the work over one that was overruled.\n\n");
                foreach (Finding finding in decided)
                {
                    Append(text, finding);
                    text.Append("  Decision: ").Append(finding.DisputeUpheld == true ? "upheld, so it must be fixed" : finding.DisputeUpheld == false ? "overruled" : "the fault lies elsewhere; see " + finding.DuplicateOfFindingId).Append(".\n");
                }

                text.Append('\n');
            }

            return text.ToString();
        }

        /// <summary>
        /// The missions a piece of work went through before this one, back to the first build of it.
        /// </summary>
        /// <param name="mission">Mission.</param>
        /// <param name="voyageMissions">Every mission of its voyage.</param>
        /// <returns>Their ids, without its own.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public static HashSet<string> UpstreamIds(Mission mission, IReadOnlyList<Mission> voyageMissions)
        {
            ArgumentNullException.ThrowIfNull(mission);
            ArgumentNullException.ThrowIfNull(voyageMissions);
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            Mission? cursor = mission;
            while (cursor != null && !String.IsNullOrEmpty(cursor.DependsOnMissionId))
            {
                string id = cursor.DependsOnMissionId;
                cursor = voyageMissions.FirstOrDefault(m => m.Id == id);
                // The first build is the boundary of this work: what it depends on may belong to another slice.
                if (cursor == null || !ids.Add(cursor.Id) || (DutyResolver.Of(cursor) == DutyEnum.Build && !IntegrationBarrier.IsRework(cursor))) break;
            }

            ids.Remove(mission.Id);
            return ids;
        }

        /// <summary>
        /// The review that stopped over a finding: it waits for the decision of a dispute (one of <paramref name="waitingOnDispute"/>),
        /// or, as reviews did before they waited, it failed with a rejection; and it or an earlier attempt of it raised the finding.
        /// </summary>
        /// <param name="finding">The finding.</param>
        /// <param name="voyageMissions">The missions of its voyage.</param>
        /// <param name="waitingOnDispute">The ids of the missions that wait for the decision of a dispute, or null for none.</param>
        /// <returns>The newest such review, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when finding or voyageMissions is null.</exception>
        public static Mission? StoppedReview(Finding finding, IReadOnlyList<Mission> voyageMissions, ISet<string>? waitingOnDispute = null)
        {
            ArgumentNullException.ThrowIfNull(finding);
            ArgumentNullException.ThrowIfNull(voyageMissions);
            if (String.IsNullOrEmpty(finding.AuthorMissionId)) return null;
            return voyageMissions.Where(m => (m.Status == MissionStatusEnum.Failed && m.FailureKind == MissionFailureKindEnum.JudgeRejected
                    || m.Status == MissionStatusEnum.AwaitingAnswer && waitingOnDispute != null && waitingOnDispute.Contains(m.Id))
                && Reviews(DutyResolver.Of(m))
                && (m.Id == finding.AuthorMissionId || UpstreamIds(m, voyageMissions).Contains(finding.AuthorMissionId))).OrderByDescending(m => m.CreatedUtc).FirstOrDefault();
        }

        #endregion

        #region Private-Methods

        // For a reviewer: the findings about this work, its own earlier attempts included, whose dispute is decided.
        private async Task<List<Finding>> DecidedAsync(Mission mission, CancellationToken token)
        {
            if (String.IsNullOrEmpty(mission.VoyageId) || !Reviews(DutyResolver.Of(mission))) return new List<Finding>();
            List<Finding> decided = await _Database.Findings.EnumerateDecidedByVoyageAsync(mission.VoyageId, MaxFindings, token).ConfigureAwait(false);
            if (decided.Count == 0) return decided;
            HashSet<string> chain = UpstreamIds(mission, await _Database.Missions.EnumerateByVoyageAsync(mission.VoyageId, token).ConfigureAwait(false));
            chain.Add(mission.Id);
            return decided.Where(f => f.AuthorMissionId != null && chain.Contains(f.AuthorMissionId)).ToList();
        }

        private async Task<List<Finding>> UpstreamAsync(Mission mission, CancellationToken token)
        {
            List<Finding> unsettled = await _Database.Findings.EnumerateByVoyageAsync(mission.VoyageId!, true, MaxFindings, token).ConfigureAwait(false);
            if (unsettled.Count == 0) return unsettled;
            HashSet<string> upstream = UpstreamIds(mission, await _Database.Missions.EnumerateByVoyageAsync(mission.VoyageId!, token).ConfigureAwait(false));
            return unsettled.Where(f => f.AuthorMissionId != null && upstream.Contains(f.AuthorMissionId)).ToList();
        }

        private static bool IsAuthor(Finding finding, Mission mission)
        {
            if (!String.IsNullOrEmpty(finding.AuthorEmployeeId) && !String.IsNullOrEmpty(mission.EmployeeId)) return finding.AuthorEmployeeId == mission.EmployeeId;
            return LegacyPersonaDuties.Matches(finding.AuthorEmployeeName, mission.EmployeeName);
        }

        private static void Append(StringBuilder text, Finding finding)
        {
            text.Append("- ").Append(finding.Id).Append(" (").Append(finding.Severity == HandoffFindingSeverityEnum.Blocking ? "blocking" : "non-blocking").Append(finding.State == FindingStateEnum.Reopened ? ", reopened" : "").Append(") ");
            if (finding.SubjectSlice != null) text.Append("slice ").Append(finding.SubjectSlice).Append(": ");
            if (finding.File != null) text.Append(finding.File).Append(finding.Line == null ? "" : ":" + finding.Line).Append(": ");
            text.Append(Short(finding.Scenario, _MaxScenario));
            if (!String.IsNullOrWhiteSpace(finding.RequiredFix)) text.Append(" Required fix: ").Append(Short(finding.RequiredFix, _MaxScenario));
            if (finding.State == FindingStateEnum.Reopened && !String.IsNullOrWhiteSpace(finding.VerificationEvidence)) text.Append(" Reopened because: ").Append(Short(finding.VerificationEvidence, _MaxScenario));
            if (finding.State == FindingStateEnum.Reopened && finding.DisputeUpheld == true) text.Append(" A manager upheld it, so it must be fixed.");
            text.Append('\n');
        }

        private static string Short(string text, int length)
        {
            string line = text.Replace("\r", "").Replace('\n', ' ').Trim();
            return line.Length > length ? UntrustedContent.KeepBoundaries(line.Substring(0, length) + "...") : line;
        }

        #endregion
    }
}
