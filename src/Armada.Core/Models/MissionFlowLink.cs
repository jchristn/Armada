namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// A mission beside the journey of a <see cref="MissionFlow"/>.
    /// </summary>
    public class MissionFlowLink
    {
        #region Public-Members

        /// <summary>Mission (msn_ prefix).</summary>
        public string MissionId { get; set; } = "";

        /// <summary>How it relates to the journey.</summary>
        public MissionFlowLinkKindEnum Kind { get; set; } = MissionFlowLinkKindEnum.Child;

        /// <summary>Stage of the journey it is tied to.</summary>
        public string StageMissionId { get; set; } = "";

        /// <summary>Title.</summary>
        public string Title { get; set; } = "";

        /// <summary>Status now.</summary>
        public MissionStatusEnum Status { get; set; } = MissionStatusEnum.Pending;

        /// <summary>Name of its employee, or null.</summary>
        public string? EmployeeName { get; set; } = null;

        /// <summary>What it does, or null.</summary>
        public DutyEnum? Duty { get; set; } = null;

        #endregion
    }
}
