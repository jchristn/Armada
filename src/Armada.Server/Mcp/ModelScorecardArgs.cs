namespace Armada.Server.Mcp
{
    using Armada.Core.Enums;

    /// <summary>
    /// Arguments of get_model_scorecard.
    /// </summary>
    public class ModelScorecardArgs
    {
        /// <summary>
        /// Model profile ID (mdl_ prefix).
        /// </summary>
        public string? Id { get; set; } = null;

        /// <summary>
        /// Employee, for example Worker or Judge.
        /// </summary>
        public string? Employee { get; set; } = null;

        /// <summary>
        /// Duty of the work, or null for every duty.
        /// </summary>
        public DutyEnum? Duty { get; set; } = null;

        /// <summary>
        /// Only stages on this vessel, or null.
        /// </summary>
        public string? VesselId { get; set; } = null;

        /// <summary>
        /// Only stages that worked in this kind of workspace, or null.
        /// </summary>
        public Armada.Core.Enums.WorkspaceKindEnum? WorkspaceKind { get; set; } = null;

        /// <summary>
        /// Window length in days (1-365), or null for 30.
        /// </summary>
        public int? WindowDays { get; set; } = null;

        /// <summary>
        /// Window length in missions (1-500), or null for 50.
        /// </summary>
        public int? WindowMissions { get; set; } = null;
    }
}
