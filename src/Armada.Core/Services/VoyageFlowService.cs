namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Models;
    using Armada.Core.Services.Pricing;

    /// <summary>
    /// Reads the journey of a whole voyage (<see cref="VoyageFlow"/>): every logical mission with its stages, runs, reworks and
    /// rescues. A caller sees the voyages that GET /api/v1/voyages/{id} would show them, and in them the missions that
    /// GET /api/v1/missions/{id} would.
    /// </summary>
    public sealed class VoyageFlowService
    {
        #region Private-Members

        private readonly DatabaseDriver _Database;
        private readonly MissionFlowReader _Reader;
        private readonly int _MaxStages;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="pricing">Prices token usage, or null to show only costs that a runtime reported.</param>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public VoyageFlowService(DatabaseDriver database, IUsageCostEstimator? pricing = null)
            : this(database, pricing, VoyageFlowLimits.MaxStages)
        {
        }

        /// <summary>
        /// Instantiate with a limit of its own.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="pricing">Prices token usage, or null.</param>
        /// <param name="maxStages">Most stages of an answer.</param>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when maxStages is less than 1.</exception>
        internal VoyageFlowService(DatabaseDriver database, IUsageCostEstimator? pricing, int maxStages)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            if (maxStages < 1) throw new ArgumentOutOfRangeException(nameof(maxStages));
            _Reader = new MissionFlowReader(database, pricing);
            _MaxStages = maxStages;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Read the journey of a voyage.
        /// </summary>
        /// <param name="caller">Caller; global admins see every tenant, tenant admins their tenant, everyone else their own voyages.</param>
        /// <param name="voyageId">Voyage (vyg_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The journey, or null when the voyage does not exist or the caller may not see it.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        public async Task<VoyageFlow?> ReadAsync(AuthContext caller, string voyageId, CancellationToken token = default)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            if (String.IsNullOrWhiteSpace(voyageId)) return null;
            Voyage? voyage = await ReadVoyageAsync(caller, voyageId, token).ConfigureAwait(false);
            if (voyage == null) return null;

            List<MissionSummary> missions = await _Database.Missions.EnumerateSummariesByVoyageAsync(voyage.Id, token).ConfigureAwait(false);
            missions = missions.Where(m => MissionFlowReader.CanSee(caller, m.TenantId, m.UserId)).ToList();
            List<VoyageFlowLane> lanes = MissionTreeBuilder.Flatten(MissionTreeBuilder.Build(missions)).Select(n => new VoyageFlowLane(n))
                .OrderBy(l => l.Root.CreatedUtc).ThenBy(l => l.Root.Id, StringComparer.Ordinal).ToList();
            lanes = await PlaceRescuesAsync(caller, voyage.Id, lanes, token).ConfigureAwait(false);

            VoyageFlow flow = new VoyageFlow
            {
                VoyageId = voyage.Id,
                Title = voyage.Title,
                Status = voyage.Status,
                VesselId = lanes.FirstOrDefault()?.Root.VesselId,
                CreatedUtc = voyage.CreatedUtc,
                CompletedUtc = voyage.CompletedUtc,
                MissionCount = lanes.Count
            };
            Mission? first = await AddMissionsAsync(caller, flow, lanes, token).ConfigureAwait(false);
            await _Reader.CountArtifactsAsync(flow.Missions.SelectMany(m => m.Stages).ToList(), token).ConfigureAwait(false);

            // A voyage of one mission is often dispatched without a description of its own.
            string? brief = String.IsNullOrWhiteSpace(voyage.Description) ? null : voyage.Description;
            if (brief == null && lanes.Count == 1) brief = first?.Description;
            flow.Request = await _Reader.ReadRequestAsync(voyage.RequestedByEmployeeId, voyage.UserId, voyage.LineageId ?? first?.LineageId, brief, voyage.CreatedUtc, token).ConfigureAwait(false);
            return flow;
        }

        #endregion

        #region Private-Methods

        // The same reads as GET /api/v1/voyages/{id}.
        private Task<Voyage?> ReadVoyageAsync(AuthContext caller, string voyageId, CancellationToken token)
        {
            if (caller.IsAdmin) return _Database.Voyages.ReadAsync(voyageId, token);
            if (caller.IsTenantAdmin) return _Database.Voyages.ReadAsync(caller.TenantId!, voyageId, token);
            return _Database.Voyages.ReadAsync(caller.TenantId!, caller.UserId!, voyageId, token);
        }

        // Whole missions, oldest first, until the limit. Returns the first stage of the first mission.
        private async Task<Mission?> AddMissionsAsync(AuthContext caller, VoyageFlow flow, List<VoyageFlowLane> lanes, CancellationToken token)
        {
            Dictionary<string, Captain?> captains = new Dictionary<string, Captain?>(StringComparer.Ordinal);
            Mission? first = null;
            int left = _MaxStages;
            foreach (VoyageFlowLane lane in lanes)
            {
                if (lane.StageIds.Count > left)
                {
                    flow.Truncated = true;
                    if (left < _MaxStages) break;
                }

                VoyageFlowMission mission = new VoyageFlowMission
                {
                    MissionId = lane.Root.Id,
                    Title = MissionTreeBuilder.BaseTitle(lane.Root.Title),
                    VesselId = lane.Root.VesselId,
                    ParentMissionId = lane.Root.ParentMissionId,
                    BranchStrategy = lane.Root.BranchStrategy,
                    WaitForVoyageWorkers = lane.Root.WaitForVoyageWorkers
                };
                foreach (string id in lane.StageIds.Take(left))
                {
                    Mission? stage = await _Database.Missions.ReadAsync(id, token).ConfigureAwait(false);
                    if (stage == null || !MissionFlowReader.CanSee(caller, stage.TenantId, stage.UserId)) continue;
                    first ??= stage;
                    mission.Stages.Add(await _Reader.ReadStageAsync(stage, captains, token).ConfigureAwait(false));
                }
                if (mission.Stages.Count > 0) flow.Missions.Add(mission);
                left -= Math.Min(left, lane.StageIds.Count);
            }
            return first;
        }

        // A rescue belongs to the mission it rescues. Most carry the voyage and would stand as missions of their own.
        private async Task<List<VoyageFlowLane>> PlaceRescuesAsync(AuthContext caller, string voyageId, List<VoyageFlowLane> lanes, CancellationToken token)
        {
            Dictionary<string, VoyageFlowLane> laneOf = new Dictionary<string, VoyageFlowLane>(StringComparer.Ordinal);
            foreach (VoyageFlowLane lane in lanes)
                foreach (string id in lane.StageIds) laneOf[id] = lane;

            // The recorded link finds the rescues in the voyage, whatever became of their titles and incidents. Only the
            // incidents lead to those outside it.
            Dictionary<string, string> recorded = await _Database.Missions.EnumerateRescuesByVoyageAsync(voyageId, CollectionLimits.MaxLinkedIds, token).ConfigureAwait(false);
            List<string> candidates = recorded.Keys.ToList();
            candidates.AddRange(await ReadRescueIdsAsync(voyageId, token).ConfigureAwait(false));

            Dictionary<string, Mission> rescues = new Dictionary<string, Mission>(StringComparer.Ordinal);
            Queue<Mission> outside = new Queue<Mission>();
            foreach (string id in candidates.Distinct(StringComparer.Ordinal).Take(CollectionLimits.MaxLinkedIds))
            {
                Mission? rescue = await _Database.Missions.ReadAsync(id, token).ConfigureAwait(false);
                if (rescue == null || String.IsNullOrEmpty(rescue.RescueOfMissionId) || !MissionFlowReader.CanSee(caller, rescue.TenantId, rescue.UserId)) continue;
                rescues[id] = rescue;
                if (!laneOf.ContainsKey(id)) outside.Enqueue(rescue);
            }

            // The incidents of a rescue outside the voyage do not name the voyage.
            while (outside.Count > 0 && rescues.Count < CollectionLimits.MaxLinkedIds)
            {
                foreach (Mission next in await _Reader.FindRescuesAsync(caller, outside.Dequeue().Id, recorded, rescues.Keys, token).ConfigureAwait(false))
                {
                    rescues[next.Id] = next;
                    if (!laneOf.ContainsKey(next.Id)) outside.Enqueue(next);
                }
            }

            HashSet<VoyageFlowLane> moved = new HashSet<VoyageFlowLane>();
            foreach (Mission rescue in rescues.Values.OrderBy(r => r.CreatedUtc).ThenBy(r => r.Id, StringComparer.Ordinal))
            {
                VoyageFlowLane? own = laneOf.GetValueOrDefault(rescue.Id);
                // A rescue that is a later stage of a mission already stands where it belongs.
                if (own != null && own.Root.Id != rescue.Id) continue;
                VoyageFlowLane? target = FindRescued(rescue, rescues, laneOf);
                if (target == null || target == own) continue;
                List<string> stages = own?.StageIds.ToList() ?? new List<string> { rescue.Id };
                target.StageIds.AddRange(stages);
                foreach (string id in stages) laneOf[id] = target;
                if (own != null) moved.Add(own);
            }
            return lanes.Where(l => !moved.Contains(l)).ToList();
        }

        // The mission a rescue works for, through rescues outside the voyage. Null when it is not in the voyage.
        private static VoyageFlowLane? FindRescued(Mission rescue, Dictionary<string, Mission> rescues, Dictionary<string, VoyageFlowLane> laneOf)
        {
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal) { rescue.Id };
            string? id = rescue.RescueOfMissionId;
            while (!String.IsNullOrEmpty(id) && seen.Add(id!))
            {
                if (laneOf.TryGetValue(id!, out VoyageFlowLane? lane)) return lane;
                id = rescues.GetValueOrDefault(id!)?.RescueOfMissionId;
            }
            return null;
        }

        // Recovery writes the voyage of the failed mission on its incident, so one query finds the rescues of all missions.
        private async Task<List<string>> ReadRescueIdsAsync(string voyageId, CancellationToken token)
        {
            List<string> ids = new List<string>();
            IncidentQuery query = new IncidentQuery { VoyageId = voyageId, MaxResults = 200 };
            while (ids.Count < CollectionLimits.MaxLinkedIds)
            {
                EnumerationResult<Incident> page = await _Database.Incidents.EnumerateAsync(query, token).ConfigureAwait(false);
                ids.AddRange(page.Objects.SelectMany(i => i.RescueMissionIds));
                if (!query.MoveNext(page)) break;
            }
            return ids;
        }

        #endregion
    }
}
