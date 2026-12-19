namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// A mission that goes on after its voyage was cancelled.
    /// </summary>
    public class ContinuingMission
    {
        /// <summary>
        /// Mission id.
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// Title.
        /// </summary>
        public string Title { get; set; } = "";

        /// <summary>
        /// Its status when the voyage was cancelled.
        /// </summary>
        public MissionStatusEnum Status { get; set; } = MissionStatusEnum.InProgress;
    }
}
