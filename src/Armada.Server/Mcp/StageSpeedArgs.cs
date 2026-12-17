namespace Armada.Server.Mcp
{
    using Armada.Core.Enums;

    /// <summary>
    /// MCP arguments of the stage speed tools.
    /// </summary>
    public class StageSpeedArgs
    {
        /// <summary>
        /// Captain (cpt_ prefix), for the speed of one captain.
        /// </summary>
        public string CaptainId { get; set; } = "";

        /// <summary>
        /// Employee id or name, or null for every employee.
        /// </summary>
        public string? Employee { get; set; } = null;

        /// <summary>
        /// Duty, or null for every duty.
        /// </summary>
        public DutyEnum? Duty { get; set; } = null;
    }
}
