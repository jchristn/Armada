namespace Armada.Helm.Commands
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// One unfinished mission as <c>armada status --work</c> lists it.
    /// </summary>
    public class StatusWorkRow
    {
        /// <summary>
        /// Mission ID.
        /// </summary>
        public string MissionId { get; set; } = "";

        /// <summary>
        /// Mission title.
        /// </summary>
        public string Title { get; set; } = "";

        /// <summary>
        /// Status of the mission.
        /// </summary>
        public MissionStatusEnum State { get; set; } = MissionStatusEnum.Pending;

        /// <summary>
        /// Vessel ID, or null when the mission has none.
        /// </summary>
        public string? VesselId { get; set; } = null;

        /// <summary>
        /// Vessel name, or null when it could not be read.
        /// </summary>
        public string? VesselName { get; set; } = null;

        /// <summary>
        /// Harbor the mission was routed to, or null when the Admiral names none.
        /// </summary>
        public string? HarborId { get; set; } = null;

        /// <summary>
        /// Harbor name, or null when it could not be read.
        /// </summary>
        public string? HarborName { get; set; } = null;

        /// <summary>
        /// Dock ID, or null when the mission has none.
        /// </summary>
        public string? DockId { get; set; } = null;

        /// <summary>
        /// When the mission entered its state. For a state whose start the Admiral does not record, the last change of the mission.
        /// </summary>
        public DateTime SinceUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// The reason the Admiral recorded, or null when it recorded none.
        /// </summary>
        public string? Reason { get; set; } = null;

        /// <summary>
        /// What happens next, or what a person can do.
        /// </summary>
        public string Next { get; set; } = "";

        /// <summary>
        /// The command for the next step, or null when no command is needed.
        /// </summary>
        public string? NextCommand { get; set; } = null;
    }
}
