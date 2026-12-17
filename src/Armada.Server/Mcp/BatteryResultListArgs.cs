namespace Armada.Server.Mcp
{
    /// <summary>
    /// Arguments of list_battery_results.
    /// </summary>
    public class BatteryResultListArgs : PagingArgs
    {
        /// <summary>
        /// Battery run identifier (bat_ prefix).
        /// </summary>
        public string? RunId { get; set; } = null;

        /// <summary>
        /// Outcome filter: Passed, Failed, CouldNotRun or PendingEvaluation.
        /// </summary>
        public string? Status { get; set; } = null;

        /// <summary>
        /// CreatedDescending (default) or CreatedAscending.
        /// </summary>
        public string? Order { get; set; } = null;
    }
}
