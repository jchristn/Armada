namespace Armada.Core.Services
{
    using System;
    using Armada.Core.Models;

    /// <summary>
    /// The stand-in vessel for a mission without one (workspace kind Scratch or None, AG-6.7). Admission, routing and
    /// instructions are written for a vessel; a mission that needs no repository hands them this, which names no
    /// repository, no directory and no landing, so each of them sees a vessel with nothing to clone and nothing to land.
    /// It is never stored.
    /// </summary>
    public static class WorkspaceVessel
    {
        /// <summary>
        /// Display name of the stand-in, used in prompts and logs.
        /// </summary>
        public const string Name = "scratch workspace (no repository)";

        private const string _IdPrefix = "workspace-";

        /// <summary>
        /// The stand-in's id for a mission: the id of the vessel it names when that vessel is gone, else unique per
        /// mission, so work without a repository never waits for another
        /// mission at the per-vessel admission gate.
        /// </summary>
        /// <param name="mission">Mission.</param>
        /// <returns>The id.</returns>
        /// <exception cref="ArgumentNullException">Thrown when mission is null.</exception>
        public static string IdFor(Mission mission)
        {
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            return String.IsNullOrEmpty(mission.VesselId) ? _IdPrefix + mission.Id : mission.VesselId;
        }

        /// <summary>
        /// Build the stand-in for a mission.
        /// </summary>
        /// <param name="mission">Mission.</param>
        /// <returns>The vessel.</returns>
        /// <exception cref="ArgumentNullException">Thrown when mission is null.</exception>
        public static Vessel For(Mission mission)
        {
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            Vessel vessel = new Vessel
            {
                Id = IdFor(mission),
                Name = Name,
                TenantId = mission.TenantId,
                UserId = mission.UserId
            };
            return vessel;
        }

        /// <summary>
        /// Build the stand-in for a scratch workspace that a person browses.
        /// </summary>
        /// <param name="workspace">Workspace.</param>
        /// <returns>The vessel.</returns>
        /// <exception cref="ArgumentNullException">Thrown when workspace is null.</exception>
        public static Vessel For(ScratchWorkspace workspace)
        {
            if (workspace == null) throw new ArgumentNullException(nameof(workspace));
            return new Vessel { Id = _IdPrefix + workspace.Id, Name = Name, TenantId = workspace.TenantId, UserId = workspace.UserId };
        }

        /// <summary>
        /// Whether a vessel is a stand-in rather than a stored one.
        /// </summary>
        /// <param name="vessel">Vessel.</param>
        /// <returns>True for a stand-in.</returns>
        public static bool IsStandIn(Vessel? vessel)
        {
            return vessel != null && String.Equals(vessel.Name, Name, StringComparison.Ordinal);
        }
    }
}
