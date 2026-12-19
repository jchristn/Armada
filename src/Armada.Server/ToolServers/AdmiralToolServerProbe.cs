namespace Armada.Server.ToolServers
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Runtimes.Mcp;
    using Armada.Server.RuntimeTools;

    /// <summary>
    /// The Admiral's tool server probe (AG-6.10): the MCP probe the captain tool catalog uses. An HTTP server is reached
    /// through a handler of the tenant's outbound address policy, so a probe goes nowhere a registration could not name.
    /// </summary>
    public sealed class AdmiralToolServerProbe : IToolServerProbe
    {
        private readonly IOutboundAddressPolicy? _Outbound;
        private readonly Func<HttpMessageHandler>? _HandlerFactory;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="outbound">Outbound address policy, or null to send without one.</param>
        /// <param name="handlerFactory">Handler for tests (an in-process server), or null for the policy's handler.</param>
        public AdmiralToolServerProbe(IOutboundAddressPolicy? outbound, Func<HttpMessageHandler>? handlerFactory = null)
        {
            _Outbound = outbound;
            _HandlerFactory = handlerFactory;
        }

        /// <inheritdoc />
        public async Task<List<string>> ListToolsAsync(ToolServerProbeRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            ToolServer server = request.Server;
            RuntimeMcpServerDefinition definition = new RuntimeMcpServerDefinition
            {
                Name = server.Name,
                TransportType = server.Transport == ToolServerTransportEnum.Http ? "http" : "stdio",
                Url = server.Url,
                Command = server.Command,
                Arguments = server.Arguments.ToList(),
                Environment = request.Environment.Count == 0 ? null : new Dictionary<string, string>(request.Environment, StringComparer.Ordinal),
                Headers = new Dictionary<string, string>(request.Headers, StringComparer.OrdinalIgnoreCase),
                StartupTimeout = TimeSpan.FromSeconds(15),
                ToolTimeout = TimeSpan.FromSeconds(15),
                Target = server.Endpoint
            };

            HttpMessageHandler handler = _HandlerFactory != null
                ? _HandlerFactory()
                : _Outbound != null && server.Transport == ToolServerTransportEnum.Http
                    ? await _Outbound.CreateHandlerAsync(request.TenantId, token).ConfigureAwait(false)
                    : new HttpClientHandler();
            using (HttpClient client = new HttpClient(handler, true))
            {
                McpServerToolProbe probe = new McpServerToolProbe(client);
                List<McpRemoteTool> tools = await probe.ListToolsAsync(definition, token).ConfigureAwait(false);
                return tools.Select(t => t.Name).Where(n => !String.IsNullOrWhiteSpace(n)).ToList();
            }
        }
    }
}
