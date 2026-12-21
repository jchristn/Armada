namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// The journey of one logical mission (GET /api/v1/missions/{id}/flow): who asked, every stage and every run of it, reworks and
    /// rescues included, and the missions around it. Summaries only: briefs, logs, diffs and submissions have their own routes.
    /// </summary>
    public class MissionFlow
    {
        #region Public-Members

        /// <summary>The mission that was asked for (msn_ prefix).</summary>
        public string MissionId { get; set; } = "";

        /// <summary>Title of the logical mission, without the employee ending.</summary>
        public string Title { get; set; } = "";

        /// <summary>Voyage, or null for a mission of its own.</summary>
        public string? VoyageId { get; set; } = null;

        /// <summary>Title of the voyage, or null.</summary>
        public string? VoyageTitle { get; set; } = null;

        /// <summary>Vessel, or null for work without a repository.</summary>
        public string? VesselId { get; set; } = null;

        /// <summary>Who or what asked for the work.</summary>
        public MissionFlowRequest Request { get; set; } = new MissionFlowRequest();

        /// <summary>Every stage the work passed through or will pass through, in the order they follow each other.</summary>
        [CollectionBound(MissionFlowLimits.MaxStages)]
        public List<MissionFlowStage> Stages { get; set; } = new List<MissionFlowStage>();

        /// <summary>Whether stages were left out because there are more than the limit.</summary>
        public bool Truncated { get; set; } = false;

        /// <summary>Parent missions, child missions and the other slices of the same plan.</summary>
        [CollectionBound(MissionFlowLimits.MaxLinks)]
        public List<MissionFlowLink> Links { get; set; } = new List<MissionFlowLink>();

        /// <summary>How many linked missions there are, listed or not.</summary>
        public int LinkCount { get; set; } = 0;

        /// <summary>When the server read all this (UTC). Times of running work are measured against it.</summary>
        public DateTime GeneratedUtc { get; set; } = DateTime.UtcNow;

        #endregion
    }
}
