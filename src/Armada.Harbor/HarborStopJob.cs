namespace Armada.Harbor
{
    using System;
    using Armada.Core.Harbor;

    /// <summary>
    /// A job that was running when a headless Harbor was told to stop, as kept in <see cref="HarborStopRecord"/>. Holds no
    /// output or prompt text.
    /// </summary>
    public class HarborStopJob
    {
        #region Public-Members

        /// <summary>
        /// Job identifier the Admiral assigned.
        /// </summary>
        public string JobId { get; set; } = String.Empty;

        /// <summary>
        /// What the job was for.
        /// </summary>
        public HarborJobKindEnum Kind { get; set; } = HarborJobKindEnum.Unknown;

        /// <summary>
        /// Mission identifier, for a mission.
        /// </summary>
        public string? MissionId { get; set; } = null;

        /// <summary>
        /// Runtime name, for example ClaudeCode.
        /// </summary>
        public string Runtime { get; set; } = String.Empty;

        /// <summary>
        /// When the job started, UTC.
        /// </summary>
        public DateTime StartedUtc { get; set; } = DateTime.UtcNow;

        #endregion
    }
}
