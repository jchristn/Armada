namespace Armada.Server.Mcp
{
    /// <summary>
    /// Arguments of list_battery_runs.
    /// </summary>
    public class BatteryRunListArgs : PagingArgs
    {
        /// <summary>
        /// Tenant filter (global admins only).
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Captain filter (cpt_ prefix).
        /// </summary>
        public string? CaptainId { get; set; } = null;

        /// <summary>
        /// Status filter (Queued, Running, Completed, Failed or Cancelled).
        /// </summary>
        public string? Status { get; set; } = null;
    }
}
