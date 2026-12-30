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

        private readonly DatabaseDriver _Database;
        private readonly MissionFlowReader _Reader;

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
            _Reader = new MissionFlowReader(database, pricing);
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
            if (opened == null || !MissionFlowReader.CanSee(caller, opened.TenantId, opened.UserId)) return null;

            Mission entry = await FindRescuedAsync(caller, opened, token).ConfigureAwait(false);
            List<MissionSummary> known = await ReadNeighborsAsync(caller, entry, token).ConfigureAwait(false);
            List<MissionTreeNode> tree = MissionTreeBuilder.Build(known);
            MissionTreeNode? journey = MissionTreeBuilder.Flatten(tree).FirstOrDefault(n => n.Mission.Id == entry.Id || n.Stages.Any(s => s.Id == entry.Id));
            List<string> path = FindPath(known, journey, entry.Id);
            await AddRescuesAsync(caller, entry.VoyageId, path, token).ConfigureAwait(false);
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
                if (mission == null || !MissionFlowReader.CanSee(caller, mission.TenantId, mission.UserId)) continue;
                first ??= mission;
                if (!String.IsNullOrEmpty(mission.ParentMissionId)) parents[mission.Id] = mission.ParentMissionId!;
                flow.Stages.Add(await _Reader.ReadStageAsync(mission, captains, token).ConfigureAwait(false));
            }

            await _Reader.CountArtifactsAsync(flow.Stages, token).ConfigureAwait(false);
            flow.Title = MissionTreeBuilder.BaseTitle(journey?.Mission.Title ?? entry.Title);
            if (!String.IsNullOrEmpty(opened.VoyageId))
                flow.VoyageTitle = (await _Database.Voyages.ReadAsync(opened.VoyageId!, token).ConfigureAwait(false))?.Title;
            Mission asked = first ?? opened;
            flow.Request = await _Reader.ReadRequestAsync(asked.RequestedByEmployeeId, asked.UserId, asked.LineageId, asked.Description, asked.CreatedUtc, token).ConfigureAwait(false);
            await AddLinksAsync(caller, flow, parents, MissionTreeBuilder.Flatten(tree), known, token).ConfigureAwait(false);
            return flow;
        }

        #endregion

        #region Private-Methods

        private async Task<Mission> FindRescuedAsync(AuthContext caller, Mission opened, CancellationToken token)
        {
            Mission current = opened;
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal) { opened.Id };
            while (!String.IsNullOrEmpty(current.RescueOfMissionId) && seen.Add(current.RescueOfMissionId!))
            {
                Mission? original = await _Database.Missions.ReadAsync(current.RescueOfMissionId!, token).ConfigureAwait(false);
                if (original == null || !MissionFlowReader.CanSee(caller, original.TenantId, original.UserId)) break;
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
                return voyage.Where(m => MissionFlowReader.CanSee(caller, m.TenantId, m.UserId)).ToList();
            }

            List<MissionSummary> chain = new List<MissionSummary>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            string? next = entry.Id;
            while (!String.IsNullOrEmpty(next) && chain.Count < MissionFlowLimits.MaxStages && seen.Add(next!))
            {
                MissionSummary? mission = await _Database.Missions.ReadSummaryAsync(next!, token).ConfigureAwait(false);
                if (mission == null || !MissionFlowReader.CanSee(caller, mission.TenantId, mission.UserId)) break;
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

        private async Task AddRescuesAsync(AuthContext caller, string? voyageId, List<string> path, CancellationToken token)
        {
            // A rescue stays in the voyage of what it rescues, and its link outlives the incident.
            Dictionary<string, string> recorded = String.IsNullOrEmpty(voyageId)
                ? new Dictionary<string, string>(StringComparer.Ordinal)
                : await _Database.Missions.EnumerateRescuesByVoyageAsync(voyageId!, CollectionLimits.MaxLinkedIds, token).ConfigureAwait(false);
            // The path grows while it is read, so a rescue of a rescue is found too.
            for (int i = 0; i < path.Count && i < MissionFlowLimits.MaxStages; i++)
            {
                List<Mission> rescues = await _Reader.FindRescuesAsync(caller, path[i], recorded, path, token).ConfigureAwait(false);
                path.AddRange(rescues.Select(r => r.Id));
            }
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
                if (parent != null && MissionFlowReader.CanSee(caller, parent.TenantId, parent.UserId)) AddLink(flow, taken, parent, MissionFlowLinkKindEnum.Parent, stage);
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

        #endregion
    }
}
