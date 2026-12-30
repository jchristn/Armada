namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// The journey of a whole voyage (GET /api/v1/voyages/{id}/flow): who asked, and every logical mission with every stage and
    /// run, reworks and rescues included. Summaries only: briefs, logs, diffs and submissions have their own routes.
    /// </summary>
    public class VoyageFlow
    {
        #region Public-Members

        /// <summary>Voyage (vyg_ prefix).</summary>
        public string VoyageId { get; set; } = "";

        /// <summary>Title of the voyage.</summary>
        public string Title { get; set; } = "";

        /// <summary>Status of the voyage.</summary>
        public VoyageStatusEnum Status { get; set; } = VoyageStatusEnum.Open;

        /// <summary>Vessel of the earliest mission, or null for work without a repository.</summary>
        public string? VesselId { get; set; } = null;

        /// <summary>When the voyage was created (UTC).</summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>When the voyage ended (UTC), or null.</summary>
        public DateTime? CompletedUtc { get; set; } = null;

        /// <summary>Who or what asked for the work.</summary>
        public MissionFlowRequest Request { get; set; } = new MissionFlowRequest();

        /// <summary>The logical missions, oldest first, together at most 300 stages.</summary>
        [CollectionBound(VoyageFlowLimits.MaxStages)]
        public List<VoyageFlowMission> Missions { get; set; } = new List<VoyageFlowMission>();

        /// <summary>How many logical missions there are, listed or not.</summary>
        public int MissionCount { get; set; } = 0;

        /// <summary>Whether stages were left out because there are more than the limit.</summary>
        public bool Truncated { get; set; } = false;

        /// <summary>When the server read all this (UTC). Times of running work are measured against it.</summary>
        public DateTime GeneratedUtc { get; set; } = DateTime.UtcNow;

        #endregion
    }
}
