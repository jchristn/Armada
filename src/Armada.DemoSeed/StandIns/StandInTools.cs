namespace Armada.DemoSeed.StandIns
{
    using System;
    using System.IO;
    using System.Net.Http;
    using System.Text.Json;
    using System.Text.Json.Nodes;
    using System.Text.RegularExpressions;
    using System.Threading.Tasks;
    using Armada.Runtimes.Mcp;

    /// <summary>
    /// Armada's tools, as the launch was connected to them.
    /// </summary>
    public sealed class StandInTools : IDisposable
    {
        private static readonly Regex _Url = new Regex("url\\s*[=:]\\s*\"(http[^\"]+)\"", RegexOptions.Compiled);

        private const int _Attempts = 60;
        private static readonly TimeSpan _Wait = TimeSpan.FromSeconds(2);

        private readonly McpToolClient? _Client;
        private readonly StandInVoice _Voice;
        private bool _Ready = false;

        /// <summary>
        /// Whether the launch has tools at all. Antigravity has none.
        /// </summary>
        public bool Connected => _Client != null;

        private StandInTools(McpToolClient? client, StandInVoice voice)
        {
            _Client = client;
            _Voice = voice;
        }

        /// <summary>
        /// Find the connection in the arguments and variables of the launch, where the CLI would find it.
        /// </summary>
        /// <param name="args">Arguments.</param>
        /// <param name="voice">Shows the calls.</param>
        /// <returns>The tools.</returns>
        public static StandInTools From(string[] args, StandInVoice voice)
        {
            ArgumentNullException.ThrowIfNull(args);
            string? url = Environment.GetEnvironmentVariable("ARMADA_MCP_URL");
            string? token = Environment.GetEnvironmentVariable("ARMADA_MCP_TOKEN");
            for (int i = 0; i + 1 < args.Length; i++)
            {
                if (args[i] == "--mcp-config" && File.Exists(args[i + 1]))
                {
                    JsonNode? document = JsonNode.Parse(File.ReadAllText(args[i + 1]));
                    JsonNode? claude = document?["mcpServers"]?["armada"];
                    url = (string?)claude?["url"] ?? url;
                    token = (string?)claude?["headers"]?["X-Token"] ?? token;
                    if (document?["servers"] is JsonArray servers && servers.Count > 0) url = (string?)servers[0]?["url"] + (string?)servers[0]?["mcpPath"];
                }

                if (args[i] == "-c" && args[i + 1].StartsWith("mcp_servers.", StringComparison.Ordinal) && _Url.Match(args[i + 1]) is Match found && found.Success) url = found.Groups[1].Value;
            }

            return new StandInTools(String.IsNullOrEmpty(url) || String.IsNullOrEmpty(token) ? null : new McpToolClient(url, token), voice);
        }

        /// <summary>
        /// Call a tool. A refusal is an answer.
        /// </summary>
        /// <param name="tool">Tool.</param>
        /// <param name="arguments">Arguments.</param>
        /// <returns>The answer, and whether it was refused.</returns>
        /// <exception cref="InvalidOperationException">Thrown when the launch has no tools.</exception>
        public async Task<McpToolCallResult> CallAsync(string tool, object arguments)
        {
            if (_Client == null) throw new InvalidOperationException("This launch has no Armada tools, so it cannot call " + tool + ".");
            string json = JsonSerializer.Serialize(arguments);
            McpToolCallResult result = await ThroughRestartAsync(_Client, tool, json).ConfigureAwait(false);
            _Voice.Called(tool, json, McpToolClient.RenderResultText(result), !result.IsError);
            return result;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            _Client?.Dispose();
        }

        // On a Harbor the agent runs on while the Admiral restarts, and the real CLIs reconnect to their tools.
        private async Task<McpToolCallResult> ThroughRestartAsync(McpToolClient client, string tool, string json)
        {
            for (int attempt = 1; ; attempt++)
            {
                try
                {
                    if (!_Ready) await client.InitializeAsync().ConfigureAwait(false);
                    _Ready = true;
                    return await client.CallToolResultAsync(tool, json).ConfigureAwait(false);
                }
                catch (HttpRequestException) when (attempt < _Attempts)
                {
                    await Task.Delay(_Wait).ConfigureAwait(false);
                }
                catch (McpClientException ex)
                {
                    throw new InvalidOperationException(tool + ": " + ex.Message, ex);
                }
            }
        }
    }
}
