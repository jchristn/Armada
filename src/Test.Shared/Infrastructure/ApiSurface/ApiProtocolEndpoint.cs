namespace Test.Shared.Infrastructure.ApiSurface
{
    /// <summary>
    /// One endpoint of the A2A binding in the API surface (served under /a2a, outside the REST route table).
    /// </summary>
    public sealed class ApiProtocolEndpoint
    {
        /// <summary>
        /// HTTP method.
        /// </summary>
        public string Method { get; set; } = "";

        /// <summary>
        /// Route template.
        /// </summary>
        public string Route { get; set; } = "";

        /// <summary>
        /// JSONRPC, HTTP+JSON or Armada.
        /// </summary>
        public string Binding { get; set; } = "";

        /// <summary>
        /// The A2A method, or what the host serves.
        /// </summary>
        public string Operation { get; set; } = "";

        /// <summary>
        /// Who may call it.
        /// </summary>
        public string Auth { get; set; } = "";
    }
}
