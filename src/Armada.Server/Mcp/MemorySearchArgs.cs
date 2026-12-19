namespace Armada.Server.Mcp
{
    /// <summary>
    /// MCP tool arguments for searching memories. Used by the Recorder to find existing memories to
    /// consolidate against before writing.
    /// </summary>
    public class MemorySearchArgs : PagingArgs
    {
        /// <summary>
        /// Optional case-insensitive substring matched across content, summary-adjacent content, topic, and tags.
        /// </summary>
        public string? Search { get; set; }

        /// <summary>
        /// Optional type filter: Episodic, Semantic, or Procedural.
        /// </summary>
        public string? Type { get; set; }

        /// <summary>
        /// Optional exact topic filter.
        /// </summary>
        public string? Topic { get; set; }

        /// <summary>
        /// Optional vessel filter (matches either the association or the provenance vessel).
        /// </summary>
        public string? VesselId { get; set; }

        /// <summary>
        /// Only memories of this scope: Tenant, Employee, Team or Organization.
        /// </summary>
        public string? MemoryScope { get; set; }

        /// <summary>
        /// For a person: the employee (id or name) whose notes, and what it reads, to search. A run always searches its own.
        /// </summary>
        public string? Employee { get; set; }

        /// <summary>
        /// Only pinned (true) or unpinned (false) notes.
        /// </summary>
        public bool? Pinned { get; set; }
    }
}
