namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// A captain a stage was rerouted away from (R17-4.5): routing does not hand this stage to it again.
    /// </summary>
    public sealed class MissionCaptainExclusion
    {
        #region Public-Members

        /// <summary>The stage (mission) identifier.</summary>
        public string MissionId { get; set; } = "";

        /// <summary>The excluded captain.</summary>
        public string CaptainId { get; set; } = "";

        /// <summary>Why the captain was excluded, for example "no first response in 300 s, 2 times".</summary>
        public string? Reason { get; set; } = null;

        /// <summary>When the exclusion was recorded.</summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        #endregion
    }
}
