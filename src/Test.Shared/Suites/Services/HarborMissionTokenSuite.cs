namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Services;
    using Armada.Runtimes;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// O-04: a Harbor binds the captain's Armada MCP connection to the mission-scoped token the Admiral ships in the
    /// launch request, against the MCP URL the Admiral advertised in the handshake. A shim stands in for the Claude Code
    /// CLI and records its arguments, the MCP configuration it was given, and the token environment variable.
    /// </summary>
    public sealed class HarborMissionTokenSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.HarborMissionToken";
        private const string RecordVariable = "ARMADA_TEST_SHIM_RECORD";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("harbor_launch_binds_mission_token", "A Harbor launch with a mission token binds the CLI's Armada MCP connection to it", TestTags.Positive, async () =>
            {
                string record = await RunShimLaunchAsync("tok-harbor-mission", "http://127.0.0.1:7891/mcp").ConfigureAwait(false);
                AssertContains("TOKEN=tok-harbor-mission", record, "the token reaches the captain process");
                AssertContains("URL=http://127.0.0.1:7891/mcp", record, "the advertised MCP URL reaches the captain process");
                AssertContains("ARG=--strict-mcp-config", record, "only the bound Armada MCP server is used");
                AssertContains("\"X-Token\": \"tok-harbor-mission\"", record, "the MCP configuration carries the token as X-Token");
                AssertContains("http://127.0.0.1:7891/mcp", record, "the MCP configuration points at the advertised URL");
            }));

            cases.Add(CaseAsync("harbor_launch_without_token_has_no_armada", "A Harbor launch without a token is isolated and gets no Armada server", TestTags.Negative, async () =>
            {
                string record = await RunShimLaunchAsync(null, "http://127.0.0.1:7891/mcp").ConfigureAwait(false);
                AssertContains("TOKEN=\n", record.Replace("\r\n", "\n"), "no token in the environment");
                AssertContains("URL=\n", record.Replace("\r\n", "\n"), "no inherited MCP URL");
                AssertContains("ARG=--strict-mcp-config", record, "the person's own entry is kept out");
                AssertFalse(record.Contains("7891", StringComparison.Ordinal), "no Armada server");
            }));

            cases.Add(CaseAsync("harbor_launch_binds_https_url", "An advertised https URL is bound as it is", TestTags.Positive, async () =>
            {
                string record = await RunShimLaunchAsync("tok-https", "https://admiral.example/mcp").ConfigureAwait(false);
                AssertContains("TOKEN=tok-https", record, "the token reaches the captain process");
                AssertContains("https://admiral.example/mcp", record, "the advertised URL");
                AssertContains("ARG=--strict-mcp-config", record, "isolated");
            }));

            cases.Add(CaseAsync("harbor_approve_in_armada_sends_claude_prompts_to_armada", "Approve in Armada on a Harbor points Claude Code's --permission-prompt-tool at Armada's prompt tool on the bound server", TestTags.Positive, async () =>
            {
                string record = await RunShimLaunchAsync("tok-prompt", "http://127.0.0.1:7891/mcp", AgentRuntimeEnum.ClaudeCode, CliPermissionPolicyEnum.ApproveInArmada).ConfigureAwait(false);
                AssertContains("ARG=--permission-prompt-tool\nARG=mcp__armada__cli_permission_prompt", record.Replace("\r\n", "\n"), "prompt tool flag");
                AssertContains("ARG=acceptEdits", record, "edits still accepted, nothing bypassed");
                AssertFalse(record.Contains("ARG=--dangerously-skip-permissions", StringComparison.Ordinal), "no bypass");
            }));

            cases.Add(CaseAsync("harbor_approve_in_armada_without_token_refuses", "Approve in Armada on a Harbor without a scoped token adds no prompt tool (Refuse)", TestTags.Negative, async () =>
            {
                string record = await RunShimLaunchAsync(null, "http://127.0.0.1:7891/mcp", AgentRuntimeEnum.ClaudeCode, CliPermissionPolicyEnum.ApproveInArmada).ConfigureAwait(false);
                AssertFalse(record.Contains("ARG=--permission-prompt-tool", StringComparison.Ordinal), "no prompt tool without the binding");
                AssertContains("ARG=acceptEdits", record, "Refuse launch");
            }));

            cases.Add(CaseAsync("harbor_approve_in_armada_sends_mux_prompts_to_armada", "Approve in Armada on a Harbor with Mux 1.5.0 runs mux print with Armada's prompt tool; an older Mux runs deny", TestTags.Positive, async () =>
            {
                try
                {
                    MuxCapabilities.VersionProbe = () => "mux v1.5.0";
                    string record = (await RunShimLaunchAsync("tok-mux", "http://127.0.0.1:7891/mcp", AgentRuntimeEnum.Mux, CliPermissionPolicyEnum.ApproveInArmada).ConfigureAwait(false)).Replace("\r\n", "\n");
                    AssertContains("ARG=--approval-policy\nARG=ask", record, "ask policy");
                    AssertContains("ARG=--permission-prompt-tool\nARG=armada.cli_permission_prompt", record, "prompt tool flag");
                    AssertContains("ARG=--permission-prompt-timeout\nARG=420", record, "timeout above Armada's");
                    AssertContains("ARG=--sandbox\nARG=workspace-write", record, "edits confined to the dock");
                    AssertContains("\"X-Token\"", record, "the scoped server carries the token");

                    MuxCapabilities.VersionProbe = () => "mux v1.4.1";
                    string old = (await RunShimLaunchAsync("tok-mux-old", "http://127.0.0.1:7891/mcp", AgentRuntimeEnum.Mux, CliPermissionPolicyEnum.ApproveInArmada).ConfigureAwait(false)).Replace("\r\n", "\n");
                    AssertFalse(old.Contains("ARG=--permission-prompt-tool", StringComparison.Ordinal), "no prompt tool for an old Mux");
                    AssertContains("ARG=--approval-policy\nARG=deny", old, "an old Mux refuses");
                }
                finally
                {
                    MuxCapabilities.VersionProbe = null;
                }
            }));

            return new TestSuiteDescriptor(
                suiteId: SuiteId,
                displayName: "Harbor Mission Tokens (O-04)",
                cases: cases);
        }

        #endregion

        #region Private-Methods

        private static Task<string> RunShimLaunchAsync(string? token, string mcpUrl)
        {
            return RunShimLaunchAsync(token, mcpUrl, AgentRuntimeEnum.ClaudeCode, null);
        }

        private static async Task<string> RunShimLaunchAsync(string? token, string mcpUrl, AgentRuntimeEnum runtime, CliPermissionPolicyEnum? policy)
        {
            string root = TestTemp.NewDirectory("harbor_mission_token");
            string recordFile = Path.Combine(root, "record.txt");
            string workDir = Path.Combine(root, "work");
            Directory.CreateDirectory(workDir);
            string shim = WriteShim(root);
            Environment.SetEnvironmentVariable(RecordVariable, recordFile);
            try
            {
                LoggingModule logging = new LoggingModule();
                logging.Settings.EnableConsole = false;
                AgentRuntimeFactory factory = new AgentRuntimeFactory(logging);
                factory.Override(AgentRuntimeEnum.ClaudeCode, () => new ClaudeCodeRuntime(logging) { ExecutablePath = shim });
                factory.Override(AgentRuntimeEnum.Mux, () => new MuxRuntime(logging) { ExecutablePath = shim });
                LocalHarborJobRunner runner = new LocalHarborJobRunner(logging, factory);

                TaskCompletionSource<int> exited = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
                HarborLaunchRequest request = new HarborLaunchRequest
                {
                    JobId = Guid.NewGuid().ToString("N"),
                    Runtime = runtime.ToString(),
                    WorkingDirectory = workDir,
                    Prompt = "Respond with OK.",
                    McpSessionToken = token,
                    Environment = new Dictionary<string, string>
                    {
                        { "ARMADA_MCP_TOKEN", "tok-unrelated-parent" },
                        { "ARMADA_MCP_URL", "http://unrelated.invalid/mcp" }
                    },
                    AutoApprove = policy.HasValue ? false : null,
                    CliPermissionPolicy = policy,
                    PermissionPromptTimeoutSeconds = policy.HasValue ? 300 : null
                };

                await runner.StartAsync(request, mcpUrl, _ => { }, (_, _) => { }, code => exited.TrySetResult(code), CancellationToken.None).ConfigureAwait(false);
                Task finished = await Task.WhenAny(exited.Task, Task.Delay(TimeSpan.FromSeconds(30))).ConfigureAwait(false);
                AssertTrue(finished == exited.Task, "the shim exits");

                MonotonicDeadline deadline = MonotonicDeadline.After(TimeSpan.FromSeconds(10));
                while (!deadline.Passed)
                {
                    if (File.Exists(recordFile))
                    {
                        string contents = await File.ReadAllTextAsync(recordFile).ConfigureAwait(false);
                        if (contents.Contains("DONE", StringComparison.Ordinal)) return contents;
                    }

                    await Task.Delay(50).ConfigureAwait(false);
                }

                throw new TimeoutException("the shim did not record its launch");
            }
            finally
            {
                Environment.SetEnvironmentVariable(RecordVariable, null);
                TestTemp.TryDelete(root);
            }
        }

        private static string WriteShim(string directory)
        {
            if (OperatingSystem.IsWindows())
            {
                string path = Path.Combine(directory, "claude.cmd");
                File.WriteAllText(path,
                    "@echo off\r\n" +
                    "setlocal EnableExtensions EnableDelayedExpansion\r\n" +
                    "set \"F=%" + RecordVariable + "%\"\r\n" +
                    ">> \"!F!\" echo TOKEN=!ARMADA_MCP_TOKEN!\r\n" +
                    ">> \"!F!\" echo URL=!ARMADA_MCP_URL!\r\n" +
                    "set \"PREV=\"\r\n" +
                    ":loop\r\n" +
                    "if \"%~1\"==\"\" goto done\r\n" +
                    ">> \"!F!\" echo ARG=%~1\r\n" +
                    "if \"!PREV!\"==\"--mcp-config\" type \"%~1\" >> \"!F!\"\r\n" +
                    "set \"PREV=%~1\"\r\n" +
                    "shift\r\n" +
                    "goto loop\r\n" +
                    ":done\r\n" +
                    ">> \"!F!\" echo DONE\r\n" +
                    "exit /b 0\r\n");
                return path;
            }

            string shimPath = Path.Combine(directory, "claude");
            File.WriteAllText(shimPath,
                "#!/usr/bin/env sh\n" +
                "f=\"$" + RecordVariable + "\"\n" +
                "printf 'TOKEN=%s\\n' \"$ARMADA_MCP_TOKEN\" >> \"$f\"\n" +
                "printf 'URL=%s\\n' \"$ARMADA_MCP_URL\" >> \"$f\"\n" +
                "prev=\"\"\n" +
                "for a in \"$@\"; do\n" +
                "  printf 'ARG=%s\\n' \"$a\" >> \"$f\"\n" +
                "  if [ \"$prev\" = \"--mcp-config\" ]; then cat \"$a\" >> \"$f\"; printf '\\n' >> \"$f\"; fi\n" +
                "  prev=\"$a\"\n" +
                "done\n" +
                "printf 'DONE\\n' >> \"$f\"\n" +
                "exit 0\n");
            File.SetUnixFileMode(shimPath,
                UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute |
                UnixFileMode.GroupRead | UnixFileMode.GroupExecute |
                UnixFileMode.OtherRead | UnixFileMode.OtherExecute);
            return shimPath;
        }

        private static TestCaseDescriptor CaseAsync(string caseId, string displayName, string tag, Func<Task> body)
        {
            return new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: caseId,
                displayName: displayName,
                executeAsync: (CancellationToken ct) => body(),
                tags: new List<string> { tag });
        }

        #endregion
    }
}
