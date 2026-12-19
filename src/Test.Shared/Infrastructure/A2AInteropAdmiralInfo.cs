namespace Test.Shared.Infrastructure
{
    /// <summary>
    /// How a client outside this solution reaches the Admiral of <see cref="A2AInteropAdmiral"/>. Every credential opens
    /// only that throwaway server.
    /// </summary>
    public sealed class A2AInteropAdmiralInfo
    {
        /// <summary>
        /// REST base URL.
        /// </summary>
        public string BaseUrl { get; set; } = "";

        /// <summary>
        /// Address of the tenant's agents: its directory and its key set.
        /// </summary>
        public string TenantUrl { get; set; } = "";

        /// <summary>
        /// Address of the MCP server.
        /// </summary>
        public string McpUrl { get; set; } = "";

        /// <summary>
        /// Address of the exposed executive.
        /// </summary>
        public string AgentUrl { get; set; } = "";

        /// <summary>
        /// ID of the exposed executive.
        /// </summary>
        public string EmployeeId { get; set; } = "";

        /// <summary>
        /// Personal token of the administrator, who may approve what the executive proposes.
        /// </summary>
        public string AdminToken { get; set; } = "";

        /// <summary>
        /// Dashboard session of the administrator, sent as X-Token, for what only a person may do.
        /// </summary>
        public string AdminSession { get; set; } = "";

        /// <summary>
        /// Elevation of <see cref="AdminSession"/>, sent in the header <see cref="ElevationHeader"/>.
        /// </summary>
        public string AdminElevation { get; set; } = "";

        /// <summary>
        /// Header that carries <see cref="AdminElevation"/>.
        /// </summary>
        public string ElevationHeader { get; set; } = "";

        /// <summary>
        /// Personal token of a person of the tenant who approves nothing.
        /// </summary>
        public string OutsiderToken { get; set; } = "";

        /// <summary>
        /// Credential of a registered peer whose scope is the executive.
        /// </summary>
        public string PeerToken { get; set; } = "";

        /// <summary>
        /// A vessel of the tenant, backed by a local repository.
        /// </summary>
        public string VesselId { get; set; } = "";
    }
}
