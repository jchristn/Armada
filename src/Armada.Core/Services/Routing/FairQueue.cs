namespace Armada.Core.Services.Routing
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Fairness between organizations (AG-6.12). Waiting missions are served by priority, and within a priority in turn by
    /// lineage root: the first mission of each root, then the second of each, and so on, each root keeping its own order. One
    /// executive's forty slices therefore do not starve another's two. Work outside a lineage takes its voyage, or itself, as its
    /// root. Turns are admitted before any mission in each dispatch pass, so an executive still answers while its voyage runs.
    /// </summary>
    public static class FairQueue
    {
        /// <summary>
        /// The order in which to try waiting missions, reading the root of each lineage.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="waiting">Waiting missions, in the order they were read (priority, then age).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A new list in fair order.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static async Task<List<Mission>> OrderAsync(DatabaseDriver database, IReadOnlyList<Mission> waiting, CancellationToken token = default)
        {
            if (database == null) throw new ArgumentNullException(nameof(database));
            if (waiting == null) throw new ArgumentNullException(nameof(waiting));
            List<string> lineages = waiting.Where(m => m != null && !String.IsNullOrEmpty(m.LineageId)).Select(m => m.LineageId!).Distinct(StringComparer.Ordinal).ToList();
            Dictionary<string, string> roots = new Dictionary<string, string>(StringComparer.Ordinal);
            if (lineages.Count > 1)
            {
                foreach (string id in lineages)
                {
                    Lineage? lineage = await database.Lineages.ReadAsync(id, token).ConfigureAwait(false);
                    if (lineage != null && !String.IsNullOrEmpty(lineage.RootLineageId)) roots[id] = lineage.RootLineageId;
                }
            }

            return Order(waiting, roots);
        }

        /// <summary>
        /// The order in which to try waiting missions.
        /// </summary>
        /// <param name="waiting">Waiting missions, in the order they were read (priority, then age).</param>
        /// <param name="rootByLineage">Root lineage of each lineage; a lineage not in it is its own root.</param>
        /// <returns>A new list in fair order.</returns>
        /// <exception cref="ArgumentNullException">Thrown when waiting is null.</exception>
        public static List<Mission> Order(IReadOnlyList<Mission> waiting, IReadOnlyDictionary<string, string>? rootByLineage = null)
        {
            if (waiting == null) throw new ArgumentNullException(nameof(waiting));
            List<Mission> ordered = new List<Mission>(waiting.Count);
            foreach (IGrouping<int, Mission> priority in waiting.Where(m => m != null).GroupBy(m => m.Priority).OrderBy(g => g.Key))
            {
                List<Queue<Mission>> roots = new List<Queue<Mission>>();
                Dictionary<string, Queue<Mission>> byRoot = new Dictionary<string, Queue<Mission>>(StringComparer.Ordinal);
                foreach (Mission mission in priority)
                {
                    string root = RootOf(mission, rootByLineage);
                    if (!byRoot.TryGetValue(root, out Queue<Mission>? queue))
                    {
                        queue = new Queue<Mission>();
                        byRoot[root] = queue;
                        roots.Add(queue);
                    }

                    queue.Enqueue(mission);
                }

                bool any = true;
                while (any)
                {
                    any = false;
                    foreach (Queue<Mission> queue in roots)
                    {
                        if (queue.Count == 0) continue;
                        ordered.Add(queue.Dequeue());
                        any = true;
                    }
                }
            }

            return ordered;
        }

        /// <summary>
        /// Say how many missions of the same tenant are tried before this one, when it waits for a free captain or a free place.
        /// Other reasons are left as they are: what is ahead does not hold them.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="mission">The waiting mission.</param>
        /// <param name="blocker">Why it waits; the count and one sentence are added to it.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static async Task SayWhatIsAheadAsync(DatabaseDriver database, Mission mission, MissionAssignmentBlocker blocker, CancellationToken token = default)
        {
            if (database == null) throw new ArgumentNullException(nameof(database));
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            if (blocker == null) throw new ArgumentNullException(nameof(blocker));
            if (!WaitsForAPlace(blocker.Reason)) return;

            // A mission whose dependency is still running is not in the way, so it is not counted.
            List<Mission> waiting = new List<Mission>();
            Dictionary<string, bool> finished = new Dictionary<string, bool>(StringComparer.Ordinal);
            foreach (Mission other in await database.Missions.EnumerateByStatusAsync(MissionStatusEnum.Pending, token).ConfigureAwait(false))
            {
                if (other.Id != mission.Id && other.TenantId != mission.TenantId) continue;
                if (other.Id != mission.Id && !String.IsNullOrEmpty(other.DependsOnMissionId))
                {
                    if (!finished.TryGetValue(other.DependsOnMissionId, out bool done))
                    {
                        MissionSummary? dependency = await database.Missions.ReadSummaryAsync(other.DependsOnMissionId, token).ConfigureAwait(false);
                        done = dependency == null || MissionStateMachine.IsTerminal(dependency.Status);
                        finished[other.DependsOnMissionId] = done;
                    }

                    if (!done) continue;
                }

                waiting.Add(other);
            }

            List<Mission> ordered = await OrderAsync(database, waiting, token).ConfigureAwait(false);
            int ahead = ordered.FindIndex(m => m.Id == mission.Id);
            if (ahead < 0) return;
            blocker.WaitingAheadCount = ahead;
            if (ahead > 0)
                blocker.Summary = blocker.Summary.TrimEnd() + " " + ahead + (ahead == 1 ? " mission is" : " missions are") + " tried before it.";
        }

        private static bool WaitsForAPlace(MissionAssignmentBlockerReasonEnum reason)
        {
            return reason == MissionAssignmentBlockerReasonEnum.NoIdleCaptain
                || reason == MissionAssignmentBlockerReasonEnum.CaptainConcurrencyLimit
                || reason == MissionAssignmentBlockerReasonEnum.GlobalMissionLimit
                || reason == MissionAssignmentBlockerReasonEnum.RuntimeMissionLimit
                || reason == MissionAssignmentBlockerReasonEnum.EndpointMissionLimit
                || reason == MissionAssignmentBlockerReasonEnum.LoginConcurrencyLimit
                || reason == MissionAssignmentBlockerReasonEnum.TenantConcurrencyLimit;
        }

        /// <summary>
        /// The key a mission waits under: the root of its lineage, else its voyage, else itself.
        /// </summary>
        /// <param name="mission">Mission.</param>
        /// <param name="rootByLineage">Root lineage of each lineage, or null.</param>
        /// <returns>The key.</returns>
        /// <exception cref="ArgumentNullException">Thrown when mission is null.</exception>
        public static string RootOf(Mission mission, IReadOnlyDictionary<string, string>? rootByLineage = null)
        {
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            if (!String.IsNullOrEmpty(mission.LineageId))
                return "lin:" + (rootByLineage != null && rootByLineage.TryGetValue(mission.LineageId, out string? root) ? root : mission.LineageId);
            if (!String.IsNullOrEmpty(mission.VoyageId)) return "vyg:" + mission.VoyageId;
            return "msn:" + mission.Id;
        }
    }
}
