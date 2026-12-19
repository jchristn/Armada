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
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Held landings of missions that build on each other. The work of a child holds the commits of its parent, so it lands
    /// after the parent, and it stops when the landing of the parent is denied. Thread safe (stateless).
    /// </summary>
    public sealed class HeldLandingTree
    {
        #region Private-Members

        private readonly DatabaseDriver _Database;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public HeldLandingTree(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The last stage of the mission this one was built on, when its landing needed an answer and it has not landed.
        /// </summary>
        /// <param name="mission">Any stage of the child.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The stage, or null when nothing has to land first.</returns>
        /// <exception cref="ArgumentNullException">Thrown when mission is null.</exception>
        public async Task<Mission?> FindUnlandedParentAsync(Mission mission, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(mission);
            if (String.IsNullOrEmpty(mission.VoyageId)) return null;
            List<Mission> voyage = await _Database.Missions.EnumerateByVoyageAsync(mission.VoyageId, token).ConfigureAwait(false);
            Mission root = RootOf(voyage, mission);
            Mission? parent = String.IsNullOrEmpty(root.ParentMissionId) ? null : voyage.FirstOrDefault(m => m.Id == root.ParentMissionId);
            if (parent == null) return null;
            Mission last = ArchitectFanOutService.FindTerminalPipelineStage(voyage, parent);
            if (!last.LandingHeld || last.Status == MissionStatusEnum.Complete || String.IsNullOrEmpty(last.BranchName)) return null;
            bool builtOnIt = String.Equals(root.BaseBranchName, last.BranchName, StringComparison.Ordinal) || String.Equals(root.BranchName, last.BranchName, StringComparison.Ordinal);
            return builtOnIt ? last : null;
        }

        /// <summary>
        /// Why a mission may not land yet, in words for the person who allows it.
        /// </summary>
        /// <param name="mission">Mission whose landing is asked for.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The reason, or null when it may land.</returns>
        /// <exception cref="ArgumentNullException">Thrown when mission is null.</exception>
        public async Task<string?> FindRefusalAsync(Mission mission, CancellationToken token = default)
        {
            Mission? parent = await FindUnlandedParentAsync(mission, token).ConfigureAwait(false);
            if (parent == null) return null;
            string title = "\"" + parent.Title + "\"";
            if (parent.Status == MissionStatusEnum.Cancelled || parent.Status == MissionStatusEnum.Failed)
                return "This builds on " + title + ", which ended " + parent.Status + " and never landed. Landing this would land that too, so nothing was landed. Deny this, or merge its branch by hand.";
            return "This builds on " + title + ", which has not landed yet. Land " + title + " first. This waits until then.";
        }

        /// <summary>
        /// Stop everything that builds on a mission whose landing was denied.
        /// </summary>
        /// <param name="admiral">Cancels a mission and stops its agent.</param>
        /// <param name="denied">Last stage of the denied mission.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The missions that were cancelled.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<List<Mission>> StopChildrenAsync(IAdmiralService admiral, Mission denied, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(admiral);
            ArgumentNullException.ThrowIfNull(denied);
            List<Mission> stopped = new List<Mission>();
            if (String.IsNullOrEmpty(denied.VoyageId)) return stopped;
            List<Mission> voyage = await _Database.Missions.EnumerateByVoyageAsync(denied.VoyageId, token).ConfigureAwait(false);
            HashSet<string> below = new HashSet<string>(StringComparer.Ordinal) { RootOf(voyage, denied).Id };
            List<Mission> chain = new List<Mission>();
            for (bool found = true; found;)
            {
                List<Mission> next = voyage.Where(m => !below.Contains(m.Id) && !chain.Contains(m) && IsBelow(voyage, m, below)).ToList();
                foreach (Mission member in next.Where(m => String.IsNullOrEmpty(m.DependsOnMissionId))) below.Add(member.Id);
                chain.AddRange(next);
                found = next.Count > 0;
            }

            // The last stage first, so that no stage is handed on to while the ones before it are stopped.
            foreach (Mission member in chain.OrderByDescending(m => m.CreatedUtc))
            {
                Mission? current = await _Database.Missions.ReadAsync(member.Id, token).ConfigureAwait(false);
                if (current == null || MissionStateMachine.IsTerminal(current.Status)) continue;
                Mission after = await admiral.CancelMissionAsync(current, new MissionCancelOptions
                {
                    FailureKind = MissionFailureKindEnum.ParentFailed,
                    FailureReason = "Cancelled because the landing of \"" + denied.Title + "\", which it builds on, was denied."
                }, token).ConfigureAwait(false);
                if (after.Status == MissionStatusEnum.Cancelled) stopped.Add(after);
            }

            return stopped;
        }

        #endregion

        #region Private-Methods

        private static Mission RootOf(List<Mission> voyage, Mission stage)
        {
            Mission root = stage;
            for (int hops = 0; !String.IsNullOrEmpty(root.DependsOnMissionId) && hops < voyage.Count; hops++)
            {
                Mission? before = voyage.FirstOrDefault(m => m.Id == root.DependsOnMissionId);
                if (before == null) break;
                root = before;
            }

            return root;
        }

        private static bool IsBelow(List<Mission> voyage, Mission mission, HashSet<string> roots)
        {
            string? parentId = RootOf(voyage, mission).ParentMissionId;
            return parentId != null && roots.Contains(parentId);
        }

        #endregion
    }
}
