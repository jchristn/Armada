namespace Armada.Server.A2A
{
    using System.Collections.Generic;

    /// <summary>
    /// The endpoints of the A2A binding (AG-4.22): the surface file's protocol section. They are served in PreRouting, not
    /// through the REST route table, and have no WebSocket command, because A2A has bindings of its own.
    /// </summary>
    public static class A2AProtocolSurface
    {
        private const string _Agent = "/a2a/{tenant}/{handle}";
        private const string _Caller = "A credential of the tenant, or a peer's";

        /// <summary>
        /// The endpoints, by route.
        /// </summary>
        public static IReadOnlyList<A2AProtocolEndpoint> Endpoints { get; } = new List<A2AProtocolEndpoint>
        {
            new A2AProtocolEndpoint("GET", "/a2a/{tenant}", "Armada", "Directory: the cards the caller may see, paged (maxResults, continuationToken)", _Caller),
            new A2AProtocolEndpoint("GET", "/a2a/{tenant}/.well-known/jwks.json", "Armada", "The public keys that sign the tenant's cards", "None"),
            new A2AProtocolEndpoint("GET", _Agent + "/.well-known/agent-card.json", "HTTP+JSON", "Agent Card", "None when the exposure is Public, otherwise " + _Caller),
            new A2AProtocolEndpoint("POST", _Agent, "JSONRPC", "Every A2A method", _Caller),
            new A2AProtocolEndpoint("POST", _Agent + "/message:send", "HTTP+JSON", "SendMessage", _Caller),
            new A2AProtocolEndpoint("POST", _Agent + "/message:stream", "HTTP+JSON", "SendStreamingMessage", _Caller),
            new A2AProtocolEndpoint("GET", _Agent + "/tasks", "HTTP+JSON", "ListTasks", _Caller),
            new A2AProtocolEndpoint("GET", _Agent + "/tasks/{id}", "HTTP+JSON", "GetTask", _Caller),
            new A2AProtocolEndpoint("POST", _Agent + "/tasks/{id}:cancel", "HTTP+JSON", "CancelTask", _Caller),
            new A2AProtocolEndpoint("POST", _Agent + "/tasks/{id}:subscribe", "HTTP+JSON", "SubscribeToTask", _Caller),
            new A2AProtocolEndpoint("POST", _Agent + "/tasks/{id}/pushNotificationConfigs", "HTTP+JSON", "CreateTaskPushNotificationConfig", _Caller),
            new A2AProtocolEndpoint("GET", _Agent + "/tasks/{id}/pushNotificationConfigs", "HTTP+JSON", "ListTaskPushNotificationConfig", _Caller),
            new A2AProtocolEndpoint("GET", _Agent + "/tasks/{id}/pushNotificationConfigs/{configId}", "HTTP+JSON", "GetTaskPushNotificationConfig", _Caller),
            new A2AProtocolEndpoint("DELETE", _Agent + "/tasks/{id}/pushNotificationConfigs/{configId}", "HTTP+JSON", "DeleteTaskPushNotificationConfig", _Caller),
            new A2AProtocolEndpoint("GET", _Agent + "/extendedAgentCard", "HTTP+JSON", "GetExtendedAgentCard", _Caller)
        }.AsReadOnly();
    }
}
