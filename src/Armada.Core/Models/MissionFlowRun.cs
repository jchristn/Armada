namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// One run of a stage in a <see cref="MissionFlow"/>. A retried, repaired or tiered-up stage has several.
    /// </summary>
    public class MissionFlowRun
    {
        #region Public-Members

        /// <summary>Number of the run, counted from 1.</summary>
        public int Attempt { get; set; } = 1;

        /// <summary>Captain, or null when none has taken it.</summary>
        public string? CaptainId { get; set; } = null;

        /// <summary>Name of the captain, or null.</summary>
        public string? CaptainName { get; set; } = null;

        /// <summary>Runtime, or null.</summary>
        public AgentRuntimeEnum? Runtime { get; set; } = null;

        /// <summary>Model, or null.</summary>
        public string? Model { get; set; } = null;

        /// <summary>What Armada did when the run ended, or null while it waits or works.</summary>
        public StageDispositionEnum? Disposition { get; set; } = null;

        /// <summary>Verdict given in this run, or null.</summary>
        public string? Verdict { get; set; } = null;

        /// <summary>Why it failed, at most 500 characters, or null.</summary>
        public string? FailureReason { get; set; } = null;

        /// <summary>Kind of failure, or null.</summary>
        public MissionFailureKindEnum? FailureKind { get; set; } = null;

        /// <summary>When it started (UTC), or null.</summary>
        public DateTime? StartedUtc { get; set; } = null;

        /// <summary>When it ended (UTC), or null while it waits or works.</summary>
        public DateTime? EndedUtc { get; set; } = null;

        /// <summary>Tokens of this run, or null when none were recorded.</summary>
        public MissionFlowUsage? Usage { get; set; } = null;

        #endregion
    }
}
