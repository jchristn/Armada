namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Pricing;

    /// <summary>
    /// Reads the parts that the flow of a mission (<see cref="MissionFlowService"/>) and the flow of a voyage
    /// (<see cref="VoyageFlowService"/>) share: a stage with its runs, usage and submission, who asked, and the rescues.
    /// </summary>
    internal sealed class MissionFlowReader
    {
        #region Private-Members

        // The artifact store answers for at most this many missions at once.
        private const int _ArtifactBatch = 200;

        private static readonly HashSet<MissionStatusEnum> _Open = new HashSet<MissionStatusEnum>
        {
            MissionStatusEnum.Pending, MissionStatusEnum.Assigned, MissionStatusEnum.InProgress, MissionStatusEnum.WaitingForApproval,
            MissionStatusEnum.AwaitingAnswer, MissionStatusEnum.AwaitingAmendment, MissionStatusEnum.Blocked
        };

        private static readonly HashSet<StageDispositionEnum> _RunsAgain = new HashSet<StageDispositionEnum>
        {
            StageDispositionEnum.Relaunched, StageDispositionEnum.OutputRepair, StageDispositionEnum.TieredUp, StageDispositionEnum.Interrupted
        };

        private readonly DatabaseDriver _Database;
        private readonly IUsageCostEstimator? _Pricing;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="pricing">Prices token usage, or null to show only costs that a runtime reported.</param>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        internal MissionFlowReader(DatabaseDriver database, IUsageCostEstimator? pricing)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Pricing = pricing;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Whether the caller may read a record: a global admin every one, a tenant admin those of the tenant, a user their own.
        /// </summary>
        internal static bool CanSee(AuthContext caller, string? tenantId, string? userId)
        {
            if (caller.IsAdmin) return true;
            if (String.IsNullOrEmpty(caller.TenantId) || !String.Equals(caller.TenantId, tenantId, StringComparison.Ordinal)) return false;
            return caller.IsTenantAdmin || (!String.IsNullOrEmpty(caller.UserId) && String.Equals(caller.UserId, userId, StringComparison.Ordinal));
        }

        /// <summary>
        /// Read a stage with its runs, usage and submission. Captains that were read are kept in <paramref name="captains"/>.
        /// </summary>
        internal async Task<MissionFlowStage> ReadStageAsync(Mission mission, Dictionary<string, Captain?> captains, CancellationToken token)
        {
            MissionFlowStage stage = new MissionFlowStage
            {
                MissionId = mission.Id,
                Title = mission.Title,
                Status = mission.Status,
                EmployeeId = mission.EmployeeId,
                EmployeeName = mission.EmployeeName,
                Duty = mission.Duty == null && String.IsNullOrWhiteSpace(mission.EmployeeName) ? null : DutyResolver.Of(mission),
                DependsOnMissionId = mission.DependsOnMissionId,
                RescueOfMissionId = mission.RescueOfMissionId,
                ReworkRound = mission.ReworkRound,
                ReworkTieredUp = mission.ReworkTieredUp,
                TierUpCount = mission.TierUpCount,
                CreatedUtc = mission.CreatedUtc,
                StartedUtc = mission.StartedUtc,
                CompletedUtc = mission.CompletedUtc,
                BranchName = mission.BranchName,
                CommitHash = mission.CommitHash,
                PrUrl = mission.PrUrl,
                LandingHeld = mission.LandingHeld,
                FailureReason = Cut(mission.FailureReason, MissionFlowLimits.MaxTextChars),
                FailureKind = mission.FailureKind,
                BlackBoxEntryId = mission.LastBlackBoxEntryId
            };

            if (!String.IsNullOrWhiteSpace(mission.DiffSnapshot))
            {
                List<DiffStatEntry> files = DiffStatReader.Read(mission.DiffSnapshot);
                stage.Diff = new MissionFlowDiff { Files = files.Count, Added = files.Sum(f => f.Added), Removed = files.Sum(f => f.Removed) };
            }

            List<StageSubmission> submissions = await _Database.StageSubmissions.EnumerateByMissionAsync(mission.Id, token).ConfigureAwait(false);
            ApplySubmission(stage, submissions.OrderByDescending(s => s.CreatedUtc).FirstOrDefault()?.Submission);

            await AddRunsAsync(stage, mission, captains, token).ConfigureAwait(false);
            stage.Verdict ??= stage.Runs.LastOrDefault(r => r.Disposition != null)?.Verdict;
            await AddUsageAsync(stage, token).ConfigureAwait(false);
            return stage;
        }

        /// <summary>
        /// Set how many artifacts each stage made.
        /// </summary>
        internal async Task CountArtifactsAsync(List<MissionFlowStage> stages, CancellationToken token)
        {
            Dictionary<string, Artifact> artifacts = new Dictionary<string, Artifact>(StringComparer.Ordinal);
            foreach (string[] ids in stages.Select(s => s.MissionId).Chunk(_ArtifactBatch))
                foreach (Artifact artifact in await _Database.Artifacts.EnumerateAttachedToMissionsAsync(ids, token).ConfigureAwait(false))
                    artifacts[artifact.Id] = artifact;
            foreach (MissionFlowStage stage in stages) stage.ArtifactCount = artifacts.Values.Count(a => a.MissionId == stage.MissionId);
        }

        /// <summary>
        /// The rescues of a mission that the caller may read and that are not in <paramref name="known"/>, oldest first: those
        /// that its incidents name, and those in <paramref name="recorded"/> (the mission rescued, by rescue).
        /// </summary>
        internal async Task<List<Mission>> FindRescuesAsync(AuthContext caller, string missionId, IReadOnlyDictionary<string, string> recorded, IReadOnlyCollection<string> known, CancellationToken token)
        {
            EnumerationResult<Incident> incidents = await _Database.Incidents.EnumerateAsync(new IncidentQuery { MissionId = missionId, MaxResults = 25 }, token).ConfigureAwait(false);
            List<Mission> rescues = new List<Mission>();
            foreach (string rescueId in recorded.Where(r => r.Value == missionId).Select(r => r.Key).Concat(incidents.Objects.SelectMany(i => i.RescueMissionIds)).Distinct(StringComparer.Ordinal).Take(MissionFlowLimits.MaxRuns))
            {
                if (known.Contains(rescueId)) continue;
                Mission? rescue = await _Database.Missions.ReadAsync(rescueId, token).ConfigureAwait(false);
                if (rescue != null && rescue.RescueOfMissionId == missionId && CanSee(caller, rescue.TenantId, rescue.UserId)) rescues.Add(rescue);
            }
            return rescues.OrderBy(r => r.CreatedUtc).ThenBy(r => r.Id, StringComparer.Ordinal).ToList();
        }

        /// <summary>
        /// Who or what asked for work, with the start of its brief.
        /// </summary>
        internal async Task<MissionFlowRequest> ReadRequestAsync(string? employeeId, string? userId, string? lineageId, string? brief, DateTime createdUtc, CancellationToken token)
        {
            MissionFlowRequest request = new MissionFlowRequest
            {
                EmployeeId = employeeId,
                UserId = userId,
                LineageId = lineageId,
                Brief = Cut(brief, MissionFlowLimits.MaxBriefChars),
                BriefLength = brief?.Length ?? 0,
                CreatedUtc = createdUtc
            };
            if (!String.IsNullOrEmpty(lineageId))
                request.RootKind = (await _Database.Lineages.ReadAsync(lineageId!, token).ConfigureAwait(false))?.RootKind;
            if (!String.IsNullOrEmpty(employeeId))
                request.EmployeeName = (await _Database.Employees.ReadAsync(employeeId!, token).ConfigureAwait(false))?.Name;
            if (!String.IsNullOrEmpty(userId))
            {
                UserMaster? user = await _Database.Users.ReadByIdAsync(userId!, token).ConfigureAwait(false);
                request.UserName = Blank(((user?.FirstName ?? "") + " " + (user?.LastName ?? "")).Trim()) ?? user?.Email;
            }
            return request;
        }

        #endregion

        #region Private-Methods

        private static void ApplySubmission(MissionFlowStage stage, StageSubmissionEnvelope? submission)
        {
            if (submission == null) return;
            stage.SubmissionKind = submission.Kind;
            stage.Verdict = Blank(submission.Verdict?.Verdict);
            stage.FindingCount = submission.Verdict?.Findings.Count ?? submission.Result?.Findings.Count;
            stage.PlanMissionCount = submission.Plan?.Missions.Count;
            stage.SubmissionSummary = Cut(submission.Verdict?.Summary ?? submission.Result?.Summary ?? submission.Report?.Summary
                ?? submission.Triage?.Summary ?? submission.Release?.Summary, MissionFlowLimits.MaxTextChars);
        }

        private async Task AddRunsAsync(MissionFlowStage stage, Mission mission, Dictionary<string, Captain?> captains, CancellationToken token)
        {
            List<StageOutcome> outcomes = new List<StageOutcome>();
            StageOutcomeQuery query = new StageOutcomeQuery { MissionId = mission.Id, MaxResults = CollectionLimits.MaxPageSize };
            EnumerationResult<StageOutcome> page = await _Database.StageOutcomes.EnumerateAsync(query, token).ConfigureAwait(false);
            outcomes.AddRange(page.Objects.OrderBy(o => o.StartedUtc ?? o.EndedUtc).ThenBy(o => o.CreatedUtc).ThenBy(o => o.Id, StringComparer.Ordinal));

            foreach (StageOutcome outcome in outcomes)
            {
                stage.Runs.Add(new MissionFlowRun
                {
                    Attempt = stage.Runs.Count + 1,
                    CaptainId = outcome.CaptainId,
                    CaptainName = outcome.CaptainName,
                    Runtime = outcome.Runtime,
                    Model = Blank(outcome.Model),
                    Disposition = outcome.Disposition,
                    Verdict = Blank(outcome.JudgeVerdict),
                    FailureReason = Cut(outcome.FailureReason, MissionFlowLimits.MaxTextChars),
                    FailureKind = outcome.FailureKind,
                    StartedUtc = outcome.StartedUtc,
                    EndedUtc = outcome.EndedUtc
                });
            }

            if (HasUnrecordedRun(mission, outcomes)) stage.Runs.Add(await CurrentRunAsync(mission, outcomes, captains, token).ConfigureAwait(false));
            stage.RunCount = stage.Runs.Count;
            if (stage.Runs.Count > MissionFlowLimits.MaxRuns) stage.Runs.RemoveRange(0, stage.Runs.Count - MissionFlowLimits.MaxRuns);
        }

        // An outcome is written when a run ends, so a run that waits or works has none.
        private static bool HasUnrecordedRun(Mission mission, List<StageOutcome> outcomes)
        {
            if (outcomes.Count == 0) return true;
            if (mission.StartedUtc.HasValue && !outcomes.Any(o => o.EndedUtc >= mission.StartedUtc.Value)) return true;
            return _Open.Contains(mission.Status) && _RunsAgain.Contains(outcomes[outcomes.Count - 1].Disposition);
        }

        private async Task<MissionFlowRun> CurrentRunAsync(Mission mission, List<StageOutcome> outcomes, Dictionary<string, Captain?> captains, CancellationToken token)
        {
            MissionFlowRun run = new MissionFlowRun { Attempt = outcomes.Count + 1, CaptainId = mission.CaptainId, FailureKind = mission.FailureKind };
            run.FailureReason = Cut(mission.FailureReason, MissionFlowLimits.MaxTextChars);
            // A relaunch in the same dock keeps the start of the mission; the process knows when this run started.
            DateTime? lastEnd = outcomes.Count == 0 ? null : outcomes.Max(o => o.EndedUtc);
            run.StartedUtc = new[] { mission.StartedUtc, mission.ProcessStartedUtc }.FirstOrDefault(s => s.HasValue && (lastEnd == null || s.Value >= lastEnd.Value));
            if (!_Open.Contains(mission.Status) && run.StartedUtc.HasValue) run.EndedUtc = mission.CompletedUtc;
            if (String.IsNullOrEmpty(mission.CaptainId)) return run;
            if (!captains.TryGetValue(mission.CaptainId!, out Captain? captain))
            {
                captain = await _Database.Captains.ReadAsync(mission.CaptainId!, token).ConfigureAwait(false);
                captains[mission.CaptainId!] = captain;
            }
            run.CaptainName = captain?.Name;
            run.Runtime = captain?.Runtime;
            run.Model = Blank(captain?.Model);
            return run;
        }

        private async Task AddUsageAsync(MissionFlowStage stage, CancellationToken token)
        {
            List<TokenUsageRecord> records = await _Database.TokenUsage.EnumerateForSummaryAsync(new TokenUsageQuery { SourceId = stage.MissionId, FromUtc = stage.CreatedUtc }, token).ConfigureAwait(false);
            if (records.Count == 0) return;
            if (_Pricing != null && _Pricing.Enabled) await _Pricing.PrepareAsync(records, token).ConfigureAwait(false);
            stage.Usage = Sum(records);

            if (stage.Runs.Count == 1 && stage.RunCount == 1)
            {
                stage.Runs[0].Usage = stage.Usage;
                return;
            }

            // Usage is written when a run ends, so a record belongs to the last run that had started by then.
            for (int i = 0; i < stage.Runs.Count; i++)
            {
                DateTime? from = stage.Runs[i].StartedUtc;
                if (from == null) continue;
                DateTime? until = stage.Runs.Skip(i + 1).Select(r => r.StartedUtc).FirstOrDefault(s => s.HasValue);
                List<TokenUsageRecord> own = records.Where(r => r.CreatedUtc >= from.Value && (until == null || r.CreatedUtc < until.Value)).ToList();
                if (own.Count > 0) stage.Runs[i].Usage = Sum(own);
            }
        }

        private MissionFlowUsage Sum(List<TokenUsageRecord> records)
        {
            UsageCostAccumulator cost = new UsageCostAccumulator();
            foreach (TokenUsageRecord record in records)
                cost.Add(record, _Pricing != null ? _Pricing.Estimate(record) : new RecordCostEstimate());
            UsageCost total = cost.ToCost();
            return new MissionFlowUsage
            {
                InputTokens = records.Sum(r => r.InputTokens),
                OutputTokens = records.Sum(r => r.OutputTokens),
                CachedTokens = records.Sum(r => r.CachedTokens),
                Estimated = records.Any(r => r.Estimated),
                Cost = total.Amount.HasValue ? total : null
            };
        }

        private static string? Blank(string? value)
        {
            return String.IsNullOrWhiteSpace(value) ? null : value;
        }

        private static string? Cut(string? value, int limit)
        {
            if (String.IsNullOrWhiteSpace(value)) return null;
            string text = value!.Trim();
            return text.Length <= limit ? text : text.Substring(0, limit).TrimEnd() + "...";
        }

        #endregion
    }
}
