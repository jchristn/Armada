namespace Armada.Server
{
    using System.Collections.Generic;
    using Armada.Core.Models;

    /// <summary>
    /// Applies a dispatch-wide default captain target (REST voyage create and MCP dispatch) to the missions that name
    /// neither their own target nor a requested captain. With no default every mission is left as sent, so a 1.5.0
    /// request routes exactly as before.
    /// </summary>
    public static class CaptainTargetDefaults
    {
        /// <summary>
        /// Give each mission without a target or requested captain a copy of the default target.
        /// </summary>
        /// <param name="missions">Missions, modified in place.</param>
        /// <param name="defaultTarget">Default target, or null for none.</param>
        /// <returns>The same list, for chaining.</returns>
        public static List<MissionDescription> Apply(List<MissionDescription> missions, CaptainTarget? defaultTarget)
        {
            if (missions == null || defaultTarget == null) return missions ?? new List<MissionDescription>();
            defaultTarget.Validate();
            foreach (MissionDescription mission in missions)
            {
                if (mission == null || mission.CaptainTarget != null || !string.IsNullOrWhiteSpace(mission.RequestedCaptainId)) continue;
                mission.CaptainTarget = defaultTarget.Copy();
            }
            return missions;
        }
    }
}
