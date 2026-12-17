namespace Armada.Server.Mcp
{
    /// <summary>
    /// Arguments containing one objective identifier.
    /// </summary>
    public class ObjectiveIdArgs : PagingArgs
    {
        /// <summary>
        /// Objective identifier.
        /// </summary>
        public string ObjectiveId { get; set; } = string.Empty;
    }
}
