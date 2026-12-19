namespace Armada.Core.Services.Interfaces
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Asks a tool server which tools it offers (AG-6.10). The Admiral's implementation is the MCP probe behind
    /// <see cref="CaptainToolServerSummary"/>; an HTTP server is reached through the outbound address policy.
    /// </summary>
    public interface IToolServerProbe
    {
        /// <summary>
        /// List a server's tools.
        /// </summary>
        /// <param name="request">The server and its resolved secrets.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The tool names.</returns>
        /// <exception cref="System.Exception">Thrown when the server cannot be reached or answers with an error.</exception>
        Task<System.Collections.Generic.List<string>> ListToolsAsync(ToolServerProbeRequest request, CancellationToken token = default);
    }
}
