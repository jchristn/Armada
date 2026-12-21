namespace Armada.Core.Models
{
    /// <summary>
    /// How much of a journey a <see cref="MissionFlow"/> carries.
    /// </summary>
    public static class MissionFlowLimits
    {
        #region Public-Members

        /// <summary>Most stages.</summary>
        public const int MaxStages = 100;

        /// <summary>Most runs of one stage; the newest are kept.</summary>
        public const int MaxRuns = 50;

        /// <summary>Most linked missions.</summary>
        public const int MaxLinks = 50;

        /// <summary>Most characters of the brief.</summary>
        public const int MaxBriefChars = 600;

        /// <summary>Most characters of a failure reason or a submission summary.</summary>
        public const int MaxTextChars = 500;

        #endregion
    }
}
