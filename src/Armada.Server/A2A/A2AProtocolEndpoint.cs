namespace Armada.Server.A2A
{
    /// <summary>
    /// One endpoint of the A2A binding, for the protocol section of the surface file.
    /// </summary>
    public sealed class A2AProtocolEndpoint
    {
        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="method">HTTP method.</param>
        /// <param name="route">Route template.</param>
        /// <param name="binding">JSONRPC, HTTP+JSON or Armada (what the host serves itself).</param>
        /// <param name="operation">The A2A method, or what the host serves.</param>
        /// <param name="auth">Who may call it.</param>
        public A2AProtocolEndpoint(string method, string route, string binding, string operation, string auth)
        {
            Method = method;
            Route = route;
            Binding = binding;
            Operation = operation;
            Auth = auth;
        }

        /// <summary>
        /// HTTP method.
        /// </summary>
        public string Method { get; }

        /// <summary>
        /// Route template.
        /// </summary>
        public string Route { get; }

        /// <summary>
        /// The binding.
        /// </summary>
        public string Binding { get; }

        /// <summary>
        /// The A2A method, or what the host serves.
        /// </summary>
        public string Operation { get; }

        /// <summary>
        /// Who may call it.
        /// </summary>
        public string Auth { get; }
    }
}
