namespace Armada.Helm.Infrastructure
{
    using System;
    using System.Net;
    using System.Net.Http;
    using System.Net.Http.Headers;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Services;
    using Armada.Core.Settings;

    /// <summary>
    /// Where an Admiral's MCP endpoint is, and whether it accepts a harness token.
    /// </summary>
    internal static class McpEndpoints
    {
        private static readonly TimeSpan _CheckTimeout = TimeSpan.FromSeconds(10);
        private const string _Initialize = "{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"initialize\",\"params\":{\"protocolVersion\":\"2025-03-26\",\"capabilities\":{},\"clientInfo\":{\"name\":\"armada-mcp-install\",\"version\":\"1\"}}}";

        /// <summary>
        /// The MCP URL of a target: the given one (with /mcp appended when it has no path), this machine's own from
        /// settings.json, or the target's scheme and host on the Admiral's MCP port at /mcp.
        /// </summary>
        /// <param name="target">Target.</param>
        /// <param name="explicitUrl">--mcp-url value, or null.</param>
        /// <param name="local">Settings of this machine.</param>
        /// <param name="advertisedMcpPort">MCP port from the Admiral's health endpoint, or null for the default 7891.</param>
        /// <returns>MCP URL.</returns>
        /// <exception cref="AdmiralTargetException">The given URL is not an http or https URL.</exception>
        internal static string Resolve(AdmiralTarget target, string? explicitUrl, ArmadaSettings local, int? advertisedMcpPort = null)
        {
            if (!String.IsNullOrWhiteSpace(explicitUrl))
            {
                string normalized = AdmiralTargetResolver.NormalizeServerUrl(explicitUrl, "--mcp-url");
                return new Uri(normalized).AbsolutePath == "/" ? normalized + "/mcp" : normalized;
            }

            if (target.IsLocal) return ArmadaMcpConfigBuilder.GetMcpUrl(local.McpPort, ArmadaMcpConfigBuilder.ClientHostFor(local.Rest.Hostname));
            Uri baseUri = new Uri(target.BaseUrl);
            return new UriBuilder(baseUri.Scheme, baseUri.Host, advertisedMcpPort ?? new ArmadaSettings().McpPort, "/mcp").Uri.AbsoluteUri;
        }

        /// <summary>
        /// Whether a token would cross a network unencrypted.
        /// </summary>
        /// <param name="mcpUrl">MCP URL.</param>
        /// <returns>True for plain HTTP to another machine.</returns>
        internal static bool IsUnprotected(string mcpUrl)
        {
            return mcpUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase) && !AdmiralTarget.IsLoopbackHost(new Uri(mcpUrl).Host);
        }

        /// <summary>
        /// Ask the MCP endpoint whether it accepts a token.
        /// </summary>
        /// <param name="mcpUrl">MCP URL.</param>
        /// <param name="harnessToken">Harness token.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when accepted, false when refused, null when the endpoint gave no such answer.</returns>
        internal static async Task<bool?> AcceptsAsync(string mcpUrl, string harnessToken, CancellationToken token = default)
        {
            try
            {
                using HttpClient client = new HttpClient(new SocketsHttpHandler { AllowAutoRedirect = false }) { Timeout = _CheckTimeout };
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", harnessToken);
                client.DefaultRequestHeaders.Accept.ParseAdd("application/json, text/event-stream");
                using StringContent body = new StringContent(_Initialize, Encoding.UTF8, "application/json");
                using HttpResponseMessage response = await client.PostAsync(mcpUrl, body, token).ConfigureAwait(false);
                if (response.StatusCode == HttpStatusCode.Unauthorized || response.StatusCode == HttpStatusCode.Forbidden) return false;
                if (!response.IsSuccessStatusCode) return null;
                if (response.Headers.TryGetValues("Mcp-Session-Id", out System.Collections.Generic.IEnumerable<string>? sessions))
                {
                    using HttpRequestMessage close = new HttpRequestMessage(HttpMethod.Delete, mcpUrl);
                    close.Headers.TryAddWithoutValidation("Mcp-Session-Id", sessions);
                    using HttpResponseMessage closed = await client.SendAsync(close, token).ConfigureAwait(false);
                }

                return true;
            }
            catch (Exception ex) when (ex is HttpRequestException || (ex is OperationCanceledException && !token.IsCancellationRequested))
            {
                return null;
            }
        }
    }
}
