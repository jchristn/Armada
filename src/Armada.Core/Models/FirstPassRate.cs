namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// First-pass rate of an employee on one captain, at one tier and size band (AG-6.5): missions whose work passed
    /// verification with no rework, over missions verified. The measured envelope of an employee reads it (AG-6.1).
    /// </summary>
    public sealed class FirstPassRate
    {
        /// <summary>
        /// Employee id.
        /// </summary>
        public string EmployeeId { get; set; } = "";

        /// <summary>
        /// Duty of the work.
        /// </summary>
        public DutyEnum Duty { get; set; } = DutyEnum.Build;

        /// <summary>
        /// Captain id, or null when the attempt named none.
        /// </summary>
        public string? CaptainId { get; set; } = null;

        /// <summary>
        /// Effective tier of the captain when the work ran, or null when it was not recorded.
        /// </summary>
        public CaptainTierEnum? Tier { get; set; } = null;

        /// <summary>
        /// Size band of the work, or null when its size is not known.
        /// </summary>
        public SizeBandEnum? SizeBand { get; set; } = null;

        /// <summary>
        /// Missions verified: a stage check passed or a verifier gave a verdict.
        /// </summary>
        public int Verified { get; set; } = 0;

        /// <summary>
        /// Missions that passed on their first attempt, with no rework and no tier-up.
        /// </summary>
        public int FirstPass { get; set; } = 0;

        /// <summary>
        /// FirstPass over Verified, or null when nothing was verified.
        /// </summary>
        public double? Rate { get; set; } = null;

        /// <summary>
        /// Of the last ten missions verified, how many there were (at most ten).
        /// </summary>
        public int RecentVerified { get; set; } = 0;

        /// <summary>
        /// Of the last ten missions verified, how many passed first time.
        /// </summary>
        public int RecentFirstPass { get; set; } = 0;
    }
}
