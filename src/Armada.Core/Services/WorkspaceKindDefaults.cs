namespace Armada.Core.Services
{
    using System;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Where a mission works when nobody said (AG-6.7, AG-6.11): a duty that needs no repository, such as Research or Triage,
    /// gets the first workspace of its <see cref="DutyCatalog"/> row in place of a dock it cannot have.
    /// </summary>
    public static class WorkspaceKindDefaults
    {
        /// <summary>
        /// Settle the workspace kind of a mission whose duty is known. A Dock stays a Dock when the mission has a vessel and its
        /// duty may work in one, and for duties whose first choice is a dock.
        /// </summary>
        /// <param name="mission">Mission, changed in place.</param>
        /// <exception cref="ArgumentNullException">Thrown when mission is null.</exception>
        public static void Settle(Mission mission)
        {
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            if (mission.WorkspaceKind != WorkspaceKindEnum.Dock || mission.Workspace != null) return;
            DutyDefinition duty = DutyCatalog.For(DutyResolver.OfOrBuild(mission));
            if (duty.RunsAs == DutyRunKindEnum.Turn || duty.WorkspaceKinds.Count == 0 || duty.WorkspaceKinds[0] == WorkspaceKindEnum.Dock) return;
            if (!String.IsNullOrEmpty(mission.VesselId) && duty.WorkspaceKinds.Contains(WorkspaceKindEnum.Dock)) return;
            mission.WorkspaceKind = duty.WorkspaceKinds[0];
        }
    }
}
