namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Remote;
    using SyslogLogging;

    /// <summary>
    /// Accepts submit tool calls and applies the latest submission to a completed stage (archive/V1_5_0_RELIABILITY_SIMPLICITY_PLAN.md
    /// RS-6.2). A submission is checked synchronously; a valid one is stored on the mission attempt. At completion the latest
    /// submission of the attempt is appended to the stage output as a block, and every decision about the stage reads
    /// <see cref="StageSubmissionText.Effective"/>, so the submission wins over any marker the captain also wrote.
    /// </summary>
    public class StageSubmissionService
    {
        #region Private-Members

        private readonly string _Header = "[StageSubmissionService] ";
        private const int _LaunchLooks = 60;
        private const int _LaunchLookMs = 50;
        private readonly DatabaseDriver _Database;
        private readonly LoggingModule _Logging;
        private readonly int _MaxHierarchyDepth;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="logging">Logging module.</param>
        /// <param name="maxHierarchyDepth">Deepest allowed plan parent chain (Concurrency.MaxHierarchyDepth).</param>
        /// <exception cref="ArgumentNullException">Thrown when database or logging is null.</exception>
        public StageSubmissionService(DatabaseDriver database, LoggingModule logging, int maxHierarchyDepth = Constants.DefaultMaxHierarchyDepth)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _MaxHierarchyDepth = maxHierarchyDepth < 1 ? Constants.DefaultMaxHierarchyDepth : maxHierarchyDepth;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Check and store a submission for a running mission. The caller has already established that the caller is the
        /// mission's own captain.
        /// </summary>
        /// <param name="mission">The caller's mission.</param>
        /// <param name="kind">What the tool submits.</param>
        /// <param name="argumentsJson">Tool arguments as JSON.</param>
        /// <param name="source">How the submission arrived.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Accepted with the stored id, or the errors.</returns>
        /// <exception cref="ArgumentNullException">Thrown when mission is null.</exception>
        public async Task<StageSubmitResult> SubmitAsync(Mission mission, StageSubmissionKindEnum kind, string? argumentsJson, StageSubmissionSourceEnum source, CancellationToken token = default)
        {
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            StageSubmitResult result = new StageSubmitResult { Kind = kind };
            if (mission.Status != MissionStatusEnum.InProgress && mission.Status != MissionStatusEnum.Assigned)
            {
                result.Errors.Add("Mission " + mission.Id + " is " + mission.Status + "; only a running mission can submit.");
                result.Message = "Not stored.";
                return result;
            }

            StageSubmissionCheck check = StageSubmissionValidator.Check(kind, DutyResolver.OfOrBuild(mission), argumentsJson, _MaxHierarchyDepth, mission.EmployeeName);
            if (!check.Accepted)
            {
                result.Errors = check.Errors;
                result.Message = "Not stored. Fix every error and call " + StageSubmissionTools.ToolFor(kind) + " again with the complete submission.";
                return result;
            }

            // AG-6.13: an employee that declares a result schema gets the schema's errors here, while it can still fix them.
            Employee? employee = String.IsNullOrEmpty(mission.EmployeeId) ? null : await _Database.Employees.ReadAsync(mission.EmployeeId!, token).ConfigureAwait(false);
            List<string> schemaErrors = EmployeeResultContract.CheckResult(employee, argumentsJson);
            if (schemaErrors.Count > 0)
            {
                result.Errors = schemaErrors;
                result.Message = "Not stored. The result does not match your employee's result schema. Fix every error and call " + StageSubmissionTools.ToolFor(kind) + " again with the complete submission.";
                return result;
            }

            check.Errors.AddRange(await new FindingContract(_Database).CheckAsync(mission, FindingAnswers.Of(check.Submission!), check.Submission!.Verdict?.Verdict, token).ConfigureAwait(false));
            check.Errors.AddRange(await new FindingContract(_Database).CheckRepeatedAsync(mission, check.Submission!.Verdict?.Findings ?? check.Submission!.Result?.Findings ?? new List<StageFinding>(), token).ConfigureAwait(false));
            if (check.Errors.Count > 0)
            {
                result.Errors = check.Errors.Take(StageSubmissionCheck.MaxErrors).ToList();
                result.Message = "Not stored. Fix every error and call " + StageSubmissionTools.ToolFor(kind) + " again with the complete submission.";
                return result;
            }

            // What comes from outside is marked as outside text once it has passed the checks, whoever sent it in.
            if (employee?.RuntimeKind == EmployeeRuntimeKindEnum.Remote) RemoteSubmissionMarks.Apply(check.Submission!, employee.Handle ?? employee.Name);

            StageSubmission submission = new StageSubmission
            {
                TenantId = mission.TenantId,
                MissionId = mission.Id,
                AttemptId = HandoffArtifact.AttemptIdFor(mission.Id, await LaunchedAsync(mission, token).ConfigureAwait(false)),
                EmployeeName = String.IsNullOrWhiteSpace(mission.EmployeeName) ? LegacyPersonaDuties.Worker : LegacyPersonaDuties.NormalizeName(mission.EmployeeName),
                EmployeeId = mission.EmployeeId,
                Kind = kind,
                Source = source,
                Submission = check.Submission!
            };
            await _Database.StageSubmissions.CreateAsync(submission, token).ConfigureAwait(false);
            _Logging.Info(_Header + "mission " + mission.Id + " submitted a " + kind.ToString().ToLowerInvariant() + " (" + submission.Id + ", " + source + ")");

            result.Accepted = true;
            result.SubmissionId = submission.Id;
            result.Message = "Stored. This submission is your result; finish with a brief plain-text reply. Submitting again replaces it.";
            return result;
        }

        /// <summary>
        /// Apply the latest submission of the mission's current attempt to its output, at completion. A stored submission
        /// that is not yet in the output is appended as a block; a native submission found in the output (an API endpoint
        /// captain without MCP) is stored. A submission that disagrees with a marker the captain wrote wins, and the
        /// disagreement is logged. The caller persists the mission when this returns true.
        /// </summary>
        /// <param name="mission">The completing mission.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when the output changed.</returns>
        /// <exception cref="ArgumentNullException">Thrown when mission is null.</exception>
        public async Task<bool> ApplyToOutputAsync(Mission mission, CancellationToken token = default)
        {
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            if (StageSubmissionTools.KindFor(DutyResolver.OfOrBuild(mission)) == null) return false;
            string attemptId = HandoffArtifact.AttemptIdFor(mission.Id, mission.StartedUtc);
            StageSubmission? stored = await _Database.StageSubmissions.ReadLatestForAttemptAsync(mission.Id, attemptId, token).ConfigureAwait(false);

            if (stored == null)
            {
                StageSubmissionEnvelope? native = StageSubmissionText.Read(mission.AgentOutput, DutyResolver.OfOrBuild(mission), out string? nativeId);
                if (native == null) return false;
                StageSubmission record = new StageSubmission
                {
                    TenantId = mission.TenantId,
                    MissionId = mission.Id,
                    AttemptId = attemptId,
                    EmployeeName = LegacyPersonaDuties.NormalizeName(String.IsNullOrWhiteSpace(mission.EmployeeName) ? LegacyPersonaDuties.Worker : mission.EmployeeName),
                    EmployeeId = mission.EmployeeId,
                    Kind = native.Kind,
                    Source = StageSubmissionSourceEnum.Native,
                    Submission = native
                };
                await _Database.StageSubmissions.CreateAsync(record, token).ConfigureAwait(false);
                _Logging.Info(_Header + "mission " + mission.Id + " submitted a " + native.Kind.ToString().ToLowerInvariant() + " through its runtime's native tool (" + record.Id + ", block " + (nativeId ?? "unnamed") + ")");
                LogConflict(mission, native);
                return false;
            }

            if (StageSubmissionText.ContainsBlock(mission.AgentOutput, stored.Id)) return false;
            LogConflict(mission, stored.Submission);
            mission.AgentOutput = (mission.AgentOutput ?? String.Empty).TrimEnd() + StageSubmissionText.Block(stored);
            return true;
        }

        #endregion

        #region Private-Methods

        // The launcher records the launch after the captain's process has started, so a fast captain can submit first. Stored
        // under an attempt that never started, its submission would be lost, and the stage would run again for nothing.
        private async Task<DateTime?> LaunchedAsync(Mission mission, CancellationToken token)
        {
            if (mission.StartedUtc != null || mission.Status != MissionStatusEnum.Assigned) return mission.StartedUtc;
            for (int look = 0; look < _LaunchLooks; look++)
            {
                Mission? current = await _Database.Missions.ReadAsync(mission.Id, token).ConfigureAwait(false);
                if (current == null || current.StartedUtc != null || current.Status != MissionStatusEnum.Assigned) return current?.StartedUtc;
                await Task.Delay(_LaunchLookMs, token).ConfigureAwait(false);
            }

            return null;
        }

        private void LogConflict(Mission mission, StageSubmissionEnvelope submission)
        {
            string? own = StageSubmissionText.WithoutBlocks(mission.AgentOutput);
            if (String.IsNullOrWhiteSpace(own)) return;
            string? conflict = null;
            switch (submission.Kind)
            {
                case StageSubmissionKindEnum.Verdict:
                    JudgeVerdictEnum written = JudgeVerdictParser.Parse(own);
                    if (written != JudgeVerdictEnum.None && StageOutputContract.VerdictToken(written) != submission.Verdict?.Verdict)
                        conflict = "its output says " + StageOutputContract.VerdictToken(written) + " but it submitted " + submission.Verdict?.Verdict;
                    break;
                case StageSubmissionKindEnum.Result:
                    bool submittedBlocked = String.Equals(submission.Result?.Status, StageResultSubmission.StatusBlocked, StringComparison.Ordinal);
                    if (VerifierContract.IsBlocked(own) != submittedBlocked && (VerifierContract.IsBlocked(own) || CompletionLine.HasCompletionLine(own)))
                        conflict = "its output says " + (VerifierContract.IsBlocked(own) ? "BLOCKED" : "COMPLETE") + " but it submitted " + submission.Result?.Status;
                    break;
                case StageSubmissionKindEnum.Plan:
                    if (ArchitectPlanParser.Parse(own, _MaxHierarchyDepth).Status != ArchitectPlanParseStatusEnum.NoPlanFound)
                        conflict = "its output also holds a plan block";
                    break;
            }
            if (conflict != null)
                _Logging.Warn(_Header + "mission " + mission.Id + ": " + conflict + "; the submission is used");
        }

        #endregion
    }
}
