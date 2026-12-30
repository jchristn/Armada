namespace Armada.Server.Mcp.Tools
{
    /// <summary>
    /// Arguments of the standing order tools that name an order: its id, and for an update the fields to change.
    /// </summary>
    internal sealed class StandingOrderToolArgs
    {
        public string? StandingOrderId { get; set; } = null;

        public string? Reason { get; set; } = null;

        /// <summary>
        /// Wake id.
        /// </summary>
        public string? WakeId { get; set; } = null;

        /// <summary>
        /// Whether a person asked for the check that a one-time wake is for.
        /// </summary>
        public bool? ForPerson { get; set; } = null;
    }
}
