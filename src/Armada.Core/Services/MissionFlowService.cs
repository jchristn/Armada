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
    /// Reads the journey of one logical mission (<see cref="MissionFlow"/>). Whichever stage it is asked for, it follows the
    /// work back to the plan it came from and forward through every rework and rescue. A caller sees the missions that
    /// GET /api/v1/missions/{id} would show them, and no others.
    /// </summary>
    public sealed class MissionFlowService
    {
        #region Private-Members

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
        public MissionFlowService(DatabaseDriver database, IUsageCostEstimator? pricing = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Pricing = pricing;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Read the journey that a mission is part of.
        /// </summary>
        /// <param name="caller">Caller; global admins see every tenant, tenant admins their tenant, everyone else their own missions.</param>
        /// <param name="missionId">Any stage of the journey (msn_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The journey, or null when the mission does not exist or the caller may not see it.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        public async Task<MissionFlow?> ReadAsync(AuthContext caller, string missionId, CancellationToken token = default)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            if (String.IsNullOrWhiteSpace(missionId)) return null;
            Mission? opened = await _Database.Missions.ReadAsync(missionId, token).ConfigureAwait(false);
            if (opened == null || !CanSee(caller, opened.TenantId, opened.UserId)) return null;

            Mission entry = await FindRescuedAsync(caller, opened, token).ConfigureAwait(false);
            List<MissionSummary> known = await ReadNeighborsAsync(caller, entry, token).ConfigureAwait(false);
            List<MissionTreeNode> tree = MissionTreeBuilder.Build(known);
            MissionTreeNode? journey = Flatten(tree).FirstOrDefault(n => n.Mission.Id == entry.Id || n.Stages.Any(s => s.Id == entry.Id));
            List<string> path = FindPath(known, journey, entry.Id);
            await AddRescuesAsync(caller, path, token).ConfigureAwait(false);
            // A rescue whose incident is gone is still the mission that was asked for.
            if (!path.Contains(opened.Id)) path.Add(opened.Id);

            MissionFlow flow = new MissionFlow { MissionId = opened.Id, VoyageId = opened.VoyageId, VesselId = opened.VesselId };
            flow.Truncated = path.Count > MissionFlowLimits.MaxStages;
            List<string> shown = path.Take(MissionFlowLimits.MaxStages).ToList();
            // The mission that was asked for is never one of those left out.
            if (!shown.Contains(opened.Id)) shown[shown.Count - 1] = opened.Id;

            Dictionary<string, Captain?> captains = new Dictionary<string, Captain?>(StringComparer.Ordinal);
            Dictionary<string, string> parents = new Dictionary<string, string>(StringComparer.Ordinal);
            Mission? first = null;
            foreach (string id in shown)
            {
                Mission? mission = await _Database.Missions.ReadAsync(id, token).ConfigureAwait(false);
                if (mission == null || !CanSee(caller, mission.TenantId, mission.UserId)) continue;
                first ??= mission;
                if (!String.IsNullOrEmpty(mission.ParentMissionId)) parents[mission.Id] = mission.ParentMissionId!;
                flow.Stages.Add(await ReadStageAsync(mission, captains, token).ConfigureAwait(false));
            }

            List<Artifact> artifacts = await _Database.Artifacts.EnumerateAttachedToMissionsAsync(flow.Stages.Select(s => s.MissionId).ToList(), token).ConfigureAwait(false);
            foreach (MissionFlowStage stage in flow.Stages) stage.ArtifactCount = artifacts.Count(a => a.MissionId == stage.MissionId);

            flow.Title = MissionTreeBuilder.BaseTitle(journey?.Mission.Title ?? entry.Title);
            if (!String.IsNullOrEmpty(opened.VoyageId))
                flow.VoyageTitle = (await _Database.Voyages.ReadAsync(opened.VoyageId!, token).ConfigureAwait(false))?.Title;
            flow.Request = await ReadRequestAsync(first ?? opened, token).ConfigureAwait(false);
            await AddLinksAsync(caller, flow, parents, Flatten(tree), known, token).ConfigureAwait(false);
            return flow;
        }

        #endregion

        #region Private-Methods

        private static bool CanSee(AuthContext caller, string? tenantId, string? userId)
        {
            if (caller.IsAdmin) return true;
            if (String.IsNullOrEmpty(caller.TenantId) || !String.Equals(caller.TenantId, tenantId, StringComparison.Ordinal)) return false;
            return caller.IsTenantAdmin || (!String.IsNullOrEmpty(caller.UserId) && String.Equals(caller.UserId, userId, StringComparison.Ordinal));
        }

        private async Task<Mission> FindRescuedAsync(AuthContext caller, Mission opened, CancellationToken token)
        {
            Mission current = opened;
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal) { opened.Id };
            while (!String.IsNullOrEmpty(current.RescueOfMissionId) && seen.Add(current.RescueOfMissionId!))
            {
                Mission? original = await _Database.Missions.ReadAsync(current.RescueOfMissionId!, token).ConfigureAwait(false);
                if (original == null || !CanSee(caller, original.TenantId, original.UserId)) break;
                current = original;
            }
            return current;
        }

        // The missions a journey can run through: those of the voyage, or a lone mission with what it depends on.
        private async Task<List<MissionSummary>> ReadNeighborsAsync(AuthContext caller, Mission entry, CancellationToken token)
        {
            if (!String.IsNullOrEmpty(entry.VoyageId))
            {
                List<MissionSummary> voyage = await _Database.Missions.EnumerateSummariesByVoyageAsync(entry.VoyageId!, token).ConfigureAwait(false);
                return voyage.Where(m => CanSee(caller, m.TenantId, m.UserId)).ToList();
            }

            List<MissionSummary> chain = new List<MissionSummary>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            string? next = entry.Id;
            while (!String.IsNullOrEmpty(next) && chain.Count < MissionFlowLimits.MaxStages && seen.Add(next!))
            {
                MissionSummary? mission = await _Database.Missions.ReadSummaryAsync(next!, token).ConfigureAwait(false);
                if (mission == null || !CanSee(caller, mission.TenantId, mission.UserId)) break;
                chain.Add(mission);
                next = mission.DependsOnMissionId;
            }
            return chain;
        }

        // The logical mission of the entry, after the stages it came from (the plan of a slice belongs to its journey).
        private static List<string> FindPath(List<MissionSummary> known, MissionTreeNode? node, string entryId)
        {
            Dictionary<string, MissionSummary> byId = known.ToDictionary(m => m.Id, StringComparer.Ordinal);
            if (node == null) return new List<string> { entryId };
            List<string> path = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal) { node.Mission.Id };
            foreach (MissionSummary stage in node.Stages) seen.Add(stage.Id);
            string? upstream = node.Mission.DependsOnMissionId;
            while (!String.IsNullOrEmpty(upstream) && byId.TryGetValue(upstream!, out MissionSummary? mission) && seen.Add(mission.Id))
            {
                path.Insert(0, mission.Id);
                upstream = mission.DependsOnMissionId;
            }
            path.Add(node.Mission.Id);
            path.AddRange(node.Stages.Select(s => s.Id));
            return path;
        }

        private static List<MissionTreeNode> Flatten(List<MissionTreeNode> roots)
        {
            List<MissionTreeNode> all = new List<MissionTreeNode>();
            Stack<MissionTreeNode> pending = new Stack<MissionTreeNode>(roots);
            while (pending.Count > 0)
            {
                MissionTreeNode node = pending.Pop();
                all.Add(node);
                foreach (MissionTreeNode child in node.Children) pending.Push(child);
            }
            return all;
        }

        private async Task AddRescuesAsync(AuthContext caller, List<string> path, CancellationToken token)
        {
            foreach (string id in path.Take(MissionFlowLimits.MaxStages).ToList())
            {
                EnumerationResult<Incident> incidents = await _Database.Incidents.EnumerateAsync(new IncidentQuery { MissionId = id, MaxResults = 25 }, token).ConfigureAwait(false);
                List<Mission> rescues = new List<Mission>();
                foreach (string rescueId in incidents.Objects.SelectMany(i => i.RescueMissionIds).Distinct(StringComparer.Ordinal).Take(MissionFlowLimits.MaxRuns))
                {
                    if (path.Contains(rescueId)) continue;
                    Mission? rescue = await _Database.Missions.ReadAsync(rescueId, token).ConfigureAwait(false);
                    if (rescue != null && rescue.RescueOfMissionId == id && CanSee(caller, rescue.TenantId, rescue.UserId)) rescues.Add(rescue);
                }
                path.AddRange(rescues.OrderBy(r => r.CreatedUtc).ThenBy(r => r.Id, StringComparer.Ordinal).Select(r => r.Id));
            }
        }

        private async Task<MissionFlowStage> ReadStageAsync(Mission mission, Dictionary<string, Captain?> captains, CancellationToken token)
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

        private async Task<MissionFlowRequest> ReadRequestAsync(Mission mission, CancellationToken token)
        {
            MissionFlowRequest request = new MissionFlowRequest
            {
                EmployeeId = mission.RequestedByEmployeeId,
                UserId = mission.UserId,
                LineageId = mission.LineageId,
                Brief = Cut(mission.Description, MissionFlowLimits.MaxBriefChars),
                BriefLength = mission.Description?.Length ?? 0,
                CreatedUtc = mission.CreatedUtc
            };
            if (!String.IsNullOrEmpty(mission.LineageId))
                request.RootKind = (await _Database.Lineages.ReadAsync(mission.LineageId!, token).ConfigureAwait(false))?.RootKind;
            if (!String.IsNullOrEmpty(mission.RequestedByEmployeeId))
                request.EmployeeName = (await _Database.Employees.ReadAsync(mission.RequestedByEmployeeId!, token).ConfigureAwait(false))?.Name;
            if (!String.IsNullOrEmpty(mission.UserId))
            {
                UserMaster? user = await _Database.Users.ReadByIdAsync(mission.UserId!, token).ConfigureAwait(false);
                request.UserName = Blank(((user?.FirstName ?? "") + " " + (user?.LastName ?? "")).Trim()) ?? user?.Email;
            }
            return request;
        }

        // Parents first, then children, then the other slices of a plan: a mission is linked once, by its closest relation.
        private async Task AddLinksAsync(AuthContext caller, MissionFlow flow, Dictionary<string, string> parents, List<MissionTreeNode> nodes, List<MissionSummary> known, CancellationToken token)
        {
            List<string> stages = flow.Stages.Select(s => s.MissionId).ToList();
            HashSet<string> taken = new HashSet<string>(stages, StringComparer.Ordinal);
            HashSet<string> logical = new HashSet<string>(nodes.Select(n => n.Mission.Id), StringComparer.Ordinal);
            foreach (string stage in stages.Where(parents.ContainsKey))
            {
                MissionSummary? parent = await _Database.Missions.ReadSummaryAsync(parents[stage], token).ConfigureAwait(false);
                if (parent != null && CanSee(caller, parent.TenantId, parent.UserId)) AddLink(flow, taken, parent, MissionFlowLinkKindEnum.Parent, stage);
            }

            foreach (string stage in stages)
            {
                EnumerationQuery query = new EnumerationQuery(CollectionLimits.MaxPageSize) { ParentMissionId = stage, Order = EnumerationOrderEnum.CreatedAscending };
                EnumerationResult<MissionSummary> children = await ReadSummariesAsync(caller, query, token).ConfigureAwait(false);
                // Later stages of a child carry its parent too; the child is linked by its first stage.
                foreach (MissionSummary child in children.Objects.Where(c => logical.Contains(c.Id) || String.IsNullOrEmpty(c.DependsOnMissionId)))
                    AddLink(flow, taken, child, MissionFlowLinkKindEnum.Child, stage);
            }

            foreach (string stage in stages)
                foreach (MissionSummary slice in known.Where(m => m.DependsOnMissionId == stage).OrderBy(m => m.CreatedUtc).ThenBy(m => m.Id, StringComparer.Ordinal))
                    AddLink(flow, taken, slice, MissionFlowLinkKindEnum.Slice, stage);
        }

        private static void AddLink(MissionFlow flow, HashSet<string> taken, MissionSummary mission, MissionFlowLinkKindEnum kind, string stageId)
        {
            if (!taken.Add(mission.Id)) return;
            flow.LinkCount++;
            if (flow.Links.Count >= MissionFlowLimits.MaxLinks) return;
            flow.Links.Add(new MissionFlowLink
            {
                MissionId = mission.Id, Kind = kind, StageMissionId = stageId, Title = mission.Title, Status = mission.Status, EmployeeName = mission.EmployeeName, Duty = mission.Duty
            });
        }

        private Task<EnumerationResult<MissionSummary>> ReadSummariesAsync(AuthContext caller, EnumerationQuery query, CancellationToken token)
        {
            if (caller.IsAdmin) return _Database.Missions.EnumerateSummariesAsync(query, token);
            if (caller.IsTenantAdmin) return _Database.Missions.EnumerateSummariesAsync(caller.TenantId!, query, token);
            return _Database.Missions.EnumerateSummariesAsync(caller.TenantId!, caller.UserId!, query, token);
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
