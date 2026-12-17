namespace Armada.Server.Mcp
{
    /// <summary>
    /// Arguments of the black box tools that page one entry's children (list_blackbox_objects, list_blackbox_notes).
    /// </summary>
    public class BlackBoxPageArgs : BlackBoxTargetArgs
    {
        /// <summary>
        /// CreatedDescending (default) or CreatedAscending.
        /// </summary>
        public string? Order { get; set; } = null;
    }
}
