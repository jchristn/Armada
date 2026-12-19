namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Runtimes.Mcp;

    /// <summary>
    /// Every tool a caller may call, for tests that walk them all: those of its list, and those the list leaves out, which
    /// find_tools gives.
    /// </summary>
    public static class McpWholeCatalog
    {
        /// <summary>
        /// Read the list and everything it leaves out.
        /// </summary>
        /// <param name="client">An initialized client.</param>
        /// <returns>The tools, without the search tool and the two that call what it finds.</returns>
        /// <exception cref="ArgumentNullException">Thrown when client is null.</exception>
        public static async Task<List<McpRemoteTool>> ListEveryToolAsync(this McpToolClient client)
        {
            ArgumentNullException.ThrowIfNull(client);
            List<McpRemoteTool> tools = await client.ListToolsAsync().ConfigureAwait(false);
            if (tools.RemoveAll(t => ToolOffers.IsReach(t.Name)) == 0) return tools;
            HashSet<string> listed = tools.Select(t => t.Name).ToHashSet(StringComparer.Ordinal);
            foreach (string name in (await SearchAsync(client, "*").ConfigureAwait(false)).Names!.Where(n => !listed.Contains(n)))
            {
                ToolSearchMatch match = (await SearchAsync(client, name).ConfigureAwait(false)).Tools.Single();
                tools.Add(new McpRemoteTool { Name = match.Name, Description = match.Description ?? String.Empty, InputSchemaJson = JsonSerializer.Serialize(match.InputSchema) });
            }

            return tools;
        }

        private static async Task<ToolSearchResult> SearchAsync(McpToolClient client, string query)
        {
            Armada.Runtimes.Mcp.McpToolCallResult answer = await client.CallToolResultAsync(ToolOffers.FindTool, JsonSerializer.Serialize(new { query })).ConfigureAwait(false);
            return JsonSerializer.Deserialize<ToolSearchResult>(answer.Text)!;
        }
    }
}
