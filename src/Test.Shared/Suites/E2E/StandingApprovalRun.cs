namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Linq;
    using System.Net.Http;
    using System.Net.Http.Headers;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;

    /// <summary>
    /// The run of a turn in a conversation, which calls MCP tools as its employee, for E2E.StandingApprovals.
    /// </summary>
    public sealed class StandingApprovalRun
    {
        #region Public-Members

        /// <summary>
        /// The conversation.
        /// </summary>
        public Conversation Thread { get; }

        #endregion

        #region Private-Members

        private readonly InProcessArmadaServer _Server;
        private readonly string _Token;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="server">Server.</param>
        /// <param name="thread">Conversation.</param>
        /// <param name="token">Run token of its turn.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public StandingApprovalRun(InProcessArmadaServer server, Conversation thread, string token)
        {
            _Server = server ?? throw new ArgumentNullException(nameof(server));
            Thread = thread ?? throw new ArgumentNullException(nameof(thread));
            _Token = token ?? throw new ArgumentNullException(nameof(token));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Call a tool as the run.
        /// </summary>
        /// <param name="tool">Tool.</param>
        /// <param name="arguments">Arguments.</param>
        /// <returns>The answer's text.</returns>
        public async Task<string> CallAsync(string tool, object arguments)
        {
            using HttpClient mcp = new HttpClient { BaseAddress = new Uri("http://127.0.0.1:" + _Server.Settings.McpPort), Timeout = TimeSpan.FromSeconds(60) };
            mcp.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _Token);
            return await McpTestCalls.CallToolAsync(mcp, tool, arguments).ConfigureAwait(false);
        }

        /// <summary>
        /// The newest proposal of the conversation for a tool.
        /// </summary>
        /// <param name="tool">Tool.</param>
        /// <returns>The proposal.</returns>
        /// <exception cref="InvalidOperationException">Thrown when there is none.</exception>
        public async Task<Proposal> LastProposalAsync(string tool)
        {
            Proposal? last = (await _Server.Server!.Components.Database.Proposals.EnumerateByConversationAsync(Constants.DefaultTenantId, Thread.Id, null).ConfigureAwait(false))
                .Where(p => p.ToolName == tool).OrderBy(p => p.CreatedUtc).ThenBy(p => p.Id, StringComparer.Ordinal).LastOrDefault();
            return last ?? throw new InvalidOperationException("No proposal for " + tool + " in " + Thread.Id + ".");
        }

        #endregion
    }
}
