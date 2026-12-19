namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Runtimes.Mcp;

    /// <summary>
    /// One launch of a scripted captain: who it runs as, what it was told, and what it can do. A step of a
    /// <see cref="ScriptedCaptainScript"/> receives it to call the Admiral's MCP tools as the launch's own principal,
    /// speak, write files and read the answers so far.
    /// </summary>
    public sealed class ScriptedCaptainRun
    {
        #region Public-Members

        /// <summary>
        /// Name of the captain the Admiral launched.
        /// </summary>
        public string CaptainName { get; }

        /// <summary>
        /// Whether the launch is a mission. False for a conversation turn.
        /// </summary>
        public bool IsMission { get; }

        /// <summary>
        /// Prompt the Admiral built.
        /// </summary>
        public string Prompt { get; }

        /// <summary>
        /// Working directory (the dock, for a mission).
        /// </summary>
        public string WorkingDirectory { get; }

        /// <summary>
        /// One-based count of this captain's launches.
        /// </summary>
        public int LaunchNumber { get; }

        /// <summary>
        /// The variables the launch was given.
        /// </summary>
        public Dictionary<string, string> Environment { get; set; } = new Dictionary<string, string>();

        /// <summary>
        /// Canceled when the Admiral stops the launch.
        /// </summary>
        public CancellationToken Token { get; }

        /// <summary>
        /// The tool servers that its harness was told to start, as a real one is.
        /// </summary>
        public List<Armada.Core.Models.ToolServerLaunchEntry> ToolServers { get; set; } = new List<Armada.Core.Models.ToolServerLaunchEntry>();

        /// <summary>
        /// Token the launch was handed, or null.
        /// </summary>
        public string? SessionToken => _SessionToken;

        /// <summary>
        /// Tool calls made so far, in order.
        /// </summary>
        public List<ScriptedCaptainCall> Calls { get; } = new List<ScriptedCaptainCall>();

        /// <summary>
        /// Lines said so far, in order. They are the launch's standard output, and together its final message.
        /// </summary>
        public List<string> Lines { get; } = new List<string>();

        /// <summary>
        /// Exit code the launch reports. Default 0.
        /// </summary>
        public int ExitCode { get; set; } = 0;

        /// <summary>
        /// Whether the runtime was started in the harness's read-only mode.
        /// </summary>
        public bool ReadOnly { get; set; } = false;

        /// <summary>
        /// Whether the launched captain skips every permission prompt.
        /// </summary>
        public bool AutoApprove { get; set; } = false;

        /// <summary>
        /// The latest tool call.
        /// </summary>
        /// <exception cref="InvalidOperationException">Thrown when no tool was called yet.</exception>
        public ScriptedCaptainCall LastCall
        {
            get
            {
                if (Calls.Count == 0) throw new InvalidOperationException("the script has not called a tool yet");
                return Calls[Calls.Count - 1];
            }
        }

        #endregion

        #region Private-Members

        private const int CallTimeoutSeconds = 100;
        private readonly string _McpUrl;
        private readonly string? _SessionToken;
        private readonly Action<string> _Say;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="captainName">Captain name.</param>
        /// <param name="isMission">Whether the launch is a mission.</param>
        /// <param name="prompt">Prompt.</param>
        /// <param name="workingDirectory">Working directory.</param>
        /// <param name="launchNumber">One-based count of the captain's launches.</param>
        /// <param name="mcpUrl">MCP endpoint of the Admiral.</param>
        /// <param name="sessionToken">Token the launch was handed, or null.</param>
        /// <param name="say">Receives each line as it is said.</param>
        /// <param name="token">Canceled when the launch is stopped.</param>
        /// <exception cref="ArgumentNullException">Thrown when a required argument is null.</exception>
        public ScriptedCaptainRun(
            string captainName,
            bool isMission,
            string prompt,
            string workingDirectory,
            int launchNumber,
            string mcpUrl,
            string? sessionToken,
            Action<string> say,
            CancellationToken token)
        {
            CaptainName = captainName ?? throw new ArgumentNullException(nameof(captainName));
            IsMission = isMission;
            Prompt = prompt ?? "";
            WorkingDirectory = workingDirectory ?? throw new ArgumentNullException(nameof(workingDirectory));
            LaunchNumber = launchNumber;
            _McpUrl = mcpUrl ?? throw new ArgumentNullException(nameof(mcpUrl));
            _SessionToken = sessionToken;
            _Say = say ?? throw new ArgumentNullException(nameof(say));
            Token = token;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Call an MCP tool as this launch. A refusal is an answer, not an exception, so a script can react to it.
        /// </summary>
        /// <param name="tool">Tool name.</param>
        /// <param name="arguments">Arguments: an object to serialize, or null for none.</param>
        /// <returns>The call with its answer.</returns>
        public async Task<ScriptedCaptainCall> CallAsync(string tool, object? arguments = null)
        {
            string json = arguments == null ? "{}" : JsonSerializer.Serialize(arguments);
            ScriptedCaptainCall call;
            try
            {
                using (McpToolClient client = new McpToolClient(_McpUrl, _SessionToken, null, null, CallTimeoutSeconds))
                {
                    await client.InitializeAsync(Token).ConfigureAwait(false);
                    Armada.Runtimes.Mcp.McpToolCallResult result = await client.CallToolResultAsync(tool, json, Token).ConfigureAwait(false);
                    call = new ScriptedCaptainCall(tool, json, McpToolClient.RenderResultText(result), result.IsError);
                }
            }
            catch (McpClientException ex)
            {
                call = new ScriptedCaptainCall(tool, json, ex.Message, true);
            }

            Calls.Add(call);
            return call;
        }

        /// <summary>
        /// Call a tool of a stdio tool server that this launch was given: start it, call the tool, and stop it, as a harness does.
        /// </summary>
        /// <param name="server">Name of the server.</param>
        /// <param name="tool">Tool name.</param>
        /// <returns>The call with its answer.</returns>
        /// <exception cref="InvalidOperationException">Thrown when the launch was not given the server, or it gave no answer.</exception>
        public async Task<ScriptedCaptainCall> CallToolServerAsync(string server, string tool)
        {
            Armada.Core.Models.ToolServerLaunchEntry entry = ToolServers.Find(s => s.Name == server) ?? throw new InvalidOperationException("the launch was not given the tool server " + server);
            System.Diagnostics.ProcessStartInfo start = new System.Diagnostics.ProcessStartInfo(entry.Command!) { RedirectStandardInput = true, RedirectStandardOutput = true, UseShellExecute = false };
            foreach (string argument in entry.Arguments) start.ArgumentList.Add(argument);
            using System.Diagnostics.Process process = System.Diagnostics.Process.Start(start)!;
            await process.StandardInput.WriteLineAsync("{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"initialize\",\"params\":{\"protocolVersion\":\"2025-03-26\",\"capabilities\":{},\"clientInfo\":{\"name\":\"scripted\",\"version\":\"1\"}}}").ConfigureAwait(false);
            await process.StandardInput.WriteLineAsync("{\"jsonrpc\":\"2.0\",\"method\":\"notifications/initialized\"}").ConfigureAwait(false);
            await process.StandardInput.WriteLineAsync("{\"jsonrpc\":\"2.0\",\"id\":2,\"method\":\"tools/call\",\"params\":{\"name\":\"" + tool + "\",\"arguments\":{}}}").ConfigureAwait(false);
            process.StandardInput.Close();
            string output = await process.StandardOutput.ReadToEndAsync(Token).ConfigureAwait(false);
            await process.WaitForExitAsync(Token).ConfigureAwait(false);
            Armada.Runtimes.Mcp.JsonRpcResponse<Armada.Runtimes.Mcp.McpToolCallResult>? answer = null;
            foreach (string line in output.Split('\n')) answer ??= line.Length == 0 ? null : Armada.Runtimes.Mcp.McpResponseReader.ReadResponse<Armada.Runtimes.Mcp.McpToolCallResult>(line, "2");
            if (answer?.Result == null) throw new InvalidOperationException("the tool server " + server + " gave no answer: " + output);
            ScriptedCaptainCall call = new ScriptedCaptainCall(tool, "{}", McpToolClient.RenderResultText(answer.Result), answer.Result.IsError);
            Calls.Add(call);
            return call;
        }

        /// <summary>
        /// Read every page of the tool list the Admiral offers this launch.
        /// </summary>
        /// <returns>The tools, in the order they were listed.</returns>
        public async Task<List<McpRemoteTool>> ListToolsAsync()
        {
            using McpToolClient client = new McpToolClient(_McpUrl, _SessionToken, null, null, CallTimeoutSeconds);
            await client.InitializeAsync(Token).ConfigureAwait(false);
            return await client.ListToolsAsync(Token).ConfigureAwait(false);
        }

        /// <summary>
        /// Whether it asks for its commands over its own connection, as a captain on a Harbor does.
        /// </summary>
        public bool AskedOverMcp { get; set; } = false;

        /// <summary>
        /// Whether its harness was started to ask for every command.
        /// </summary>
        public bool AsksEveryTool { get; set; } = false;

        /// <summary>
        /// Say a line: it goes to standard output and becomes part of the final message.
        /// </summary>
        /// <param name="line">Line.</param>
        public void Say(string line)
        {
            Lines.Add(line ?? "");
            _Say(line ?? "");
        }

        /// <summary>
        /// Write a file under the working directory.
        /// </summary>
        /// <param name="relativePath">Path below the working directory, with forward slashes.</param>
        /// <param name="content">Content.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="relativePath"/> is null or empty.</exception>
        public void WriteFile(string relativePath, string content)
        {
            if (String.IsNullOrEmpty(relativePath)) throw new ArgumentNullException(nameof(relativePath));
            string path = Path.Combine(WorkingDirectory, relativePath.Replace('/', Path.DirectorySeparatorChar));
            string? directory = Path.GetDirectoryName(path);
            if (!String.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            File.WriteAllText(path, content ?? "");
        }

        /// <summary>
        /// Commit everything in the working directory.
        /// </summary>
        /// <param name="message">Commit message.</param>
        /// <exception cref="InvalidOperationException">Thrown when git refuses.</exception>
        public void Commit(string message)
        {
            RunGit("add", "-A");
            RunGit("-c", "user.name=" + CaptainName, "-c", "user.email=scripted@armada.test", "-c", "commit.gpgsign=false", "commit", "-m", message);
        }

        #endregion

        #region Private-Methods

        private void RunGit(params string[] args)
        {
            int exit = LiveServerSetup.Git(WorkingDirectory, out string output, args);
            if (exit != 0) throw new InvalidOperationException("git " + String.Join(" ", args) + " exited " + exit + ": " + output.Trim());
        }

        #endregion
    }
}
