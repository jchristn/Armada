namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Helm.Infrastructure;
    using Armada.Runtimes;
    using Armada.Runtimes.Logins;
    using Armada.Runtimes.Mcp;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-2.9: what a harness entry may do, how <c>armada mcp install</c> makes one, what <c>armada mcp stdio</c> sends, and that no
    /// captain ever runs with the entry of the person whose machine it is on. No harness of this machine is read, written or run.
    /// </summary>
    public sealed class HarnessTokensSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.HarnessTokens";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Harness tokens (AG-2.9)", new List<TestCaseDescriptor>
            {
                Case("accepted_on_mcp_alone", "A harness token acts with its person's permissions on MCP and is refused everywhere else, until it is revoked", TestTags.Positive, AcceptedOnMcpAloneAsync),
                Case("person_only_acts", "A person-only act is refused, except a kind of approval its owner lent", TestTags.Negative, PersonOnlyActsAsync),
                Case("install_makes_one_token", "mcp install makes one harness token with the person's password, writes it, uses it again, and mcp remove revokes it", TestTags.Positive, InstallAsync, true),
                Case("install_refuses_before_writing", "mcp install without a harness token or a sign-in changes nothing", TestTags.Negative, InstallRefusesAsync, true),
                Case("bridge_is_the_admiral", "mcp stdio passes every message to the running Admiral, calls side by side, and says when the token is revoked", TestTags.Positive, BridgeAsync),
                Case("bridge_prefers_the_run_token", "mcp stdio in a run uses the run token, and nothing when the run has none", TestTags.Negative, BridgeRunTokenAsync),
                Case("bridge_without_an_admiral", "mcp stdio answers with an error when the Admiral cannot be reached, and starts its session again after a restart", TestTags.Negative, BridgeFailuresAsync),
                Case("captains_never_see_the_entry", "Every CLI launch keeps the host's entry out, with a run token and without one", TestTags.Negative, LaunchesAsync, true),
                Case("chat_has_no_armada_tools", "Captain chat is isolated and is handed no Armada token", TestTags.Negative, ChatAsync, true),
                Case("antigravity_entry_stops_the_captain", "A captain whose Antigravity profile holds an Armada entry is refused, and doctor names it", TestTags.Negative, AntigravityAsync, true)
            });
        }

        private static async Task AcceptedOnMcpAloneAsync(E2EServerFixture fx)
        {
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(fx.AuthClient, "harness");
            E2ETenantUser stranger = await E2ETenantUser.CreateAsync(fx.AuthClient, "stranger");
            using HttpClient person = owner.CreateSessionClient(fx);
            using HttpClient other = stranger.CreateClient(fx.BaseUrl);
            string name = "harness-" + Guid.NewGuid().ToString("N").Substring(0, 8);
            AssertTrue((await person.PostAsync("/api/v1/fleets", JsonHelper.ToJsonContent(new { Name = name }))).IsSuccessStatusCode);
            AssertTrue((await other.PostAsync("/api/v1/fleets", JsonHelper.ToJsonContent(new { Name = name + "-other" }))).IsSuccessStatusCode);

            HttpResponseMessage made = await person.PostAsync("/api/v1/credentials/harness", JsonHelper.ToJsonContent(new { Name = "laptop" }));
            AssertTrue(made.IsSuccessStatusCode, await made.Content.ReadAsStringAsync());
            Credential credential = await JsonHelper.DeserializeAsync<Credential>(made);
            AssertTrue(CredentialTokens.IsHarness(credential.BearerToken), "its kind is in its prefix");
            owner.BearerToken = credential.BearerToken!;

            using (McpToolClient mcp = owner.CreateMcpClient(fx))
            {
                await mcp.InitializeAsync();
                string fleets = await mcp.CallToolAsync("enumerate", "{\"entityType\":\"fleets\",\"maxResults\":25}");
                AssertContains(name, fleets);
                AssertFalse(fleets.Contains(name + "-other", StringComparison.Ordinal), "another tenant's fleet: " + fleets);
            }

            using HttpClient rest = owner.CreateClient(fx.BaseUrl);
            HttpResponseMessage refused = await rest.GetAsync("/api/v1/fleets");
            AssertTrue(refused.StatusCode == HttpStatusCode.Unauthorized || refused.StatusCode == HttpStatusCode.Forbidden, "REST: " + refused.StatusCode);

            AssertContains(credential.Id, await person.GetStringAsync("/api/v1/credentials"), "listed for its owner");
            AssertTrue((await person.DeleteAsync("/api/v1/credentials/" + credential.Id)).IsSuccessStatusCode, "revoked");
            using McpToolClient after = owner.CreateMcpClient(fx);
            await AssertThrowsAsync<McpClientException>(() => after.InitializeAsync(), "a revoked token");
        }

        private static async Task PersonOnlyActsAsync(E2EServerFixture fx)
        {
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(fx.AuthClient, "harnessact");
            using HttpClient person = owner.CreateSessionClient(fx);
            string credentialId = await owner.UseHarnessTokenAsync(fx);
            using McpToolClient mcp = owner.CreateMcpClient(fx);
            await mcp.InitializeAsync();
            const string approval = "{\"deploymentId\":\"dpl_missing\"}";
            AssertContains("PersonOnly", (await mcp.CallToolResultAsync("approve_deployment", approval)).Text);
            AssertTrue((await person.PutAsync("/api/v1/credentials/" + credentialId + "/approvals", JsonHelper.ToJsonContent(new { Approvals = new[] { new { Kind = "Deployment" } } }))).IsSuccessStatusCode);
            AssertFalse((await mcp.CallToolResultAsync("approve_deployment", approval)).Text.Contains("PersonOnly", StringComparison.Ordinal), "lent");
            AssertContains("PersonOnly", (await mcp.CallToolResultAsync("create_cli_permission_rule", "{\"pattern\":\"Bash(make:*)\",\"action\":\"Allow\"}")).Text, "not lent, and never can be");
        }

        private static async Task InstallAsync(E2EServerFixture fx)
        {
            string root = TestTemp.NewDirectory("mcp-install");
            string home = Directory.CreateDirectory(Path.Combine(root, "home")).FullName;
            string project = Directory.CreateDirectory(Path.Combine(root, "project")).FullName;
            string bin = Directory.CreateDirectory(Path.Combine(root, "bin")).FullName;
            WriteStub(bin, "codex", "printf '%s\\n' \"$*\" >> '" + root + "/codex.txt'");
            foreach (string tool in new[] { "agy", "mux", "opencode" }) WriteStub(bin, tool, "exit 0");
            WriteStub(bin, "pi", "echo 'pi - AI coding assistant with read, bash, edit, write tools'");
            string mcpUrl = McpUrl(fx);
            string profile = await SignInAsync(fx);
            HarnessTokenStore store = HarnessTokenStore.CreateDefault();
            try
            {
                HarnessTokenCommand.Person.Password = TestAdmin.Password;
                string token = await MakeTokenAsync(profile, mcpUrl);
                AssertEqual(1, HarnessTokenCommand.Person.Asked, "the password is asked once");
                HarnessTokenRecord record = (await store.ReadAsync(fx.BaseUrl))!;
                AssertEqual(token, record.Token);

                HelmCliRun run = await HelmChild.RunAtHomeAsync(home, project, bin, "mcp", "install", "--yes", "--profile", profile, "--mcp-url", mcpUrl);
                AssertEqual(0, run.ExitCode, run.StandardOutput + run.StandardError);
                AssertFalse((run.StandardOutput + run.StandardError).Contains(token, StringComparison.Ordinal), "the token is not printed");
                foreach (string file in new[] { ".claude.json", ".gemini/settings.json", ".mux/mcp-servers.json", ".config/opencode/opencode.json", ".pi/agent/mcp.json" })
                {
                    string path = Path.Combine(home, file);
                    AssertContains("Bearer " + token, File.ReadAllText(path), file);
                    AssertContains(mcpUrl.Replace("/mcp", "", StringComparison.Ordinal), File.ReadAllText(path), file);
                    if (!OperatingSystem.IsWindows()) AssertEqual(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(path), file);
                }

                string bridge = "mcp stdio --server " + fx.BaseUrl + " --mcp-url " + mcpUrl;
                AssertContains(bridge, File.ReadAllText(Path.Combine(root, "codex.txt")), "Codex starts the bridge");
                foreach (string path in new[] { Path.Combine(project, ".cursor", "mcp.json"), Path.Combine(home, ".gemini", "config", "mcp_config.json") })
                {
                    KeyedMcpServerEntry entry = JsonHelper.Deserialize<KeyedMcpServersDocument>(File.ReadAllText(path)).McpServers!["armada"];
                    AssertTrue(String.Join(" ", entry.Args!).EndsWith(bridge, StringComparison.Ordinal), path);
                }

                AssertFalse(Directory.EnumerateFiles(project, "*", SearchOption.AllDirectories).Any(f => File.ReadAllText(f).Contains(token, StringComparison.Ordinal)), "no token in the project");
                AssertEqual(token, await MakeTokenAsync(profile, mcpUrl), "a second install uses the same token");
                AssertEqual(1, HarnessTokenCommand.Person.Asked, "and asks nothing");

                HelmCliRun removed = await HelmChild.RunAtHomeAsync(home, project, bin, "mcp", "remove", "--yes", "--profile", profile);
                AssertEqual(0, removed.ExitCode, removed.StandardOutput + removed.StandardError);
                AssertContains("revoked", removed.StandardOutput);
                AssertFalse(File.ReadAllText(Path.Combine(home, ".claude.json")).Contains("armada", StringComparison.Ordinal), "the entry is gone");
                AssertNull(await store.ReadAsync(fx.BaseUrl), "forgotten");
                AssertEqual(false, await McpEndpoints.AcceptsAsync(mcpUrl, token), "the token no longer works");
            }
            finally
            {
                HarnessTokenCommand.Person.Password = null;
                await store.ForgetAsync(fx.BaseUrl);
                await HelmCliHarness.RunHandledAsync("profile", "remove", profile, "--yes");
            }
        }

        private static async Task InstallRefusesAsync(E2EServerFixture fx)
        {
            string root = TestTemp.NewDirectory("mcp-install-refused");
            string home = Directory.CreateDirectory(Path.Combine(root, "home")).FullName;
            string project = Directory.CreateDirectory(Path.Combine(root, "project")).FullName;
            string bin = Directory.CreateDirectory(Path.Combine(root, "bin")).FullName;
            foreach (string[] credential in new[] { new[] { "--token", fx.AdminToken }, new[] { "--token", CredentialTokens.Create(CredentialKindEnum.Harness) }, new string[0] })
            {
                List<string> args = new List<string> { "mcp", "install", "--yes", "--server", fx.BaseUrl, "--mcp-url", McpUrl(fx) };
                args.AddRange(credential);
                HelmCliRun run = await HelmChild.RunAtHomeAsync(home, project, bin, args.ToArray());
                string output = run.StandardOutput + run.StandardError;
                AssertTrue(run.ExitCode != 0, output);
                AssertContains("harness token", output);
                AssertFalse(Directory.EnumerateFiles(project).Any() || File.Exists(Path.Combine(home, ".claude.json")), "nothing was written: " + output);
            }

            HelmCliRun dry = await HelmChild.RunAtHomeAsync(home, project, bin, "mcp", "install", "--dry-run", "--server", fx.BaseUrl, "--mcp-url", McpUrl(fx));
            AssertEqual(0, dry.ExitCode, dry.StandardOutput + dry.StandardError);
            AssertContains("Bearer <token>", dry.StandardOutput.Replace("\n", " ", StringComparison.Ordinal));
            AssertFalse(Directory.EnumerateFiles(project).Any(), "a dry run writes nothing");
        }

        private static async Task BridgeAsync(E2EServerFixture fx)
        {
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(fx.AuthClient, "bridge");
            string credentialId = await owner.UseHarnessTokenAsync(fx);
            HarnessTokenStore store = HarnessTokenStore.CreateDefault();
            await store.SaveAsync(fx.BaseUrl, new HarnessTokenRecord { Token = owner.BearerToken });
            try
            {
                using McpStdioProcess bridge = McpStdioProcess.Start(fx.BaseUrl, McpUrl(fx), null);
                AssertContains("\"protocolVersion\"", await bridge.InitializeAsync());
                List<string> overHttp = await ToolNamesAsync(owner.CreateMcpClient(fx));
                AssertEqual(String.Join(",", overHttp), String.Join(",", await ToolNamesAsync(bridge)), "the same tools as over HTTP");

                await bridge.SendAsync("not json");
                await bridge.SendAsync("{\"jsonrpc\":\"2.0\",\"id\":3,\"method\":\"tools/call\",\"params\":{\"name\":\"status\",\"arguments\":{}}}");
                string fourth = await bridge.CallAsync(4, "tools/call", "{\"name\":\"enumerate\",\"arguments\":{\"entityType\":\"fleets\",\"maxResults\":10}}");
                AssertFalse(fourth.Contains("\"isError\":true", StringComparison.Ordinal), fourth);

                using HttpClient person = owner.CreateSessionClient(fx);
                AssertTrue((await person.DeleteAsync("/api/v1/credentials/" + credentialId)).IsSuccessStatusCode, "revoke");
                string revoked = await bridge.CallAsync(5, "tools/call", "{\"name\":\"status\",\"arguments\":{}}");
                AssertContains("\"error\"", revoked);
                AssertContains("armada mcp install", revoked, "what to do");
                AssertEqual(0, bridge.Close(), bridge.StandardError);
                AssertFalse(bridge.StandardError.Contains(owner.BearerToken, StringComparison.Ordinal), "the token is not logged");
            }
            finally
            {
                await store.ForgetAsync(fx.BaseUrl);
            }
        }

        private static async Task BridgeRunTokenAsync(E2EServerFixture fx)
        {
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(fx.AuthClient, "bridgerun");
            using HttpClient person = owner.CreateSessionClient(fx);
            Conversation thread = await JsonHelper.DeserializeAsync<Conversation>(await person.PostAsync("/api/v1/conversations", JsonHelper.ToJsonContent(new { })));
            string runToken = await RunTokenFixture.ForThreadAsync(fx, owner, thread.Id);
            await owner.UseHarnessTokenAsync(fx);

            List<string> asRun = await ToolNamesAsync(new McpToolClient(McpUrl(fx), runToken));
            List<string> asPerson = await ToolNamesAsync(owner.CreateMcpClient(fx));
            AssertFalse(asRun.SequenceEqual(asPerson), "a run and its person see different tools, so the two can be told apart");
            using (McpStdioProcess bridge = McpStdioProcess.Start(fx.BaseUrl, "http://127.0.0.1:1/mcp", owner.BearerToken, new Dictionary<string, string> { [McpBridgeCredential.RunTokenVariable] = runToken, [McpBridgeCredential.RunUrlVariable] = McpUrl(fx) }))
            {
                await bridge.InitializeAsync();
                AssertEqual(String.Join(",", asRun), String.Join(",", await ToolNamesAsync(bridge)), "the run's tools, not the person's");
            }

            using McpStdioProcess none = McpStdioProcess.Start(fx.BaseUrl, McpUrl(fx), owner.BearerToken, new Dictionary<string, string> { [McpBridgeCredential.RunTokenVariable] = "" });
            AssertTrue(none.Close() != 0, "a run without a token has no bridge");
            AssertContains("without a run token", none.StandardError);
        }

        private static async Task BridgeFailuresAsync(E2EServerFixture fx)
        {
            string harness = CredentialTokens.Create(CredentialKindEnum.Harness);
            using (McpStdioProcess bridge = McpStdioProcess.Start("http://127.0.0.1:1", "http://127.0.0.1:1/mcp", harness))
            {
                string answer = await bridge.CallAsync(1, "initialize", "{}");
                AssertContains("cannot be reached", answer);
                AssertContains("\"code\":-32000", answer);
            }

            using ForgetfulMcpServer server = new ForgetfulMcpServer();
            using StringWriter output = new StringWriter();
            using StringWriter errors = new StringWriter();
            using (McpStdioBridge bridge = new McpStdioBridge(server.Url, McpBridgeCredential.Select(null, harness, null, server.Url), output, errors))
            {
                await bridge.RunAsync(new StringReader(
                    "{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"initialize\",\"params\":{}}\n"
                    + "{\"jsonrpc\":\"2.0\",\"method\":\"notifications/initialized\"}\n"
                    + "{\"jsonrpc\":\"2.0\",\"id\":2,\"method\":\"tools/list\"}\n"));
            }

            string[] lines = output.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries);
            AssertEqual(2, lines.Length, "one line for each request: " + output);
            AssertContains("\"session\":\"s2\"", lines[1], "asked again in a new session");
            AssertContains("restarted", errors.ToString());
            AssertTrue(server.Requests.All(r => r.Contains(" Bearer " + harness + " ", StringComparison.Ordinal)), "every request carries the token");
            AssertTrue(server.Requests.Last().StartsWith("DELETE s2 ", StringComparison.Ordinal), "the session is closed at the end");
        }

        private static async Task LaunchesAsync(E2EServerFixture fx)
        {
            string root = RuntimeLoginTestKit.NewRoot("armada-harness-launch");
            string secret = CredentialTokens.Create(CredentialKindEnum.Harness);
            RuntimeLoginEnvironmentPlanner planner = new RuntimeLoginEnvironmentPlanner();
            try
            {
                foreach (AgentRuntimeEnum runtime in new[] { AgentRuntimeEnum.ClaudeCode, AgentRuntimeEnum.Codex, AgentRuntimeEnum.Gemini, AgentRuntimeEnum.Cursor, AgentRuntimeEnum.Mux })
                {
                    RuntimeLogin login = RuntimeLoginTestKit.NewLogin(root, runtime, RuntimeLoginModeEnum.ConfigDirectory);
                    File.WriteAllText(Path.Combine(login.ConfigDirectory!, "config.toml"), "[mcp_servers.armada]\nurl = \"http://localhost:7891/mcp\"\n");
                    EnvironmentEchoRecord record = await RuntimeLoginTestKit.LaunchAsync(root, runtime, login, planner, new RuntimeLoginLeases(), isolate: true);
                    AssertEqual(String.Empty, record.Get(McpBridgeCredential.RunTokenVariable), runtime + " is told that it has no run token");
                    string arguments = String.Join(" ", record.Arguments);
                    AssertFalse(arguments.Contains(secret, StringComparison.Ordinal), runtime + " arguments");
                    if (runtime == AgentRuntimeEnum.Codex)
                        AssertContains("mcp_servers.armada.enabled=false", arguments);
                    else if (runtime == AgentRuntimeEnum.Gemini)
                        AssertContains("--allowed-mcp-server-names", arguments);
                    else if (runtime != AgentRuntimeEnum.Cursor)
                        AssertContains("--strict-mcp-config", arguments, runtime.ToString());
                }

                RuntimeLogin antigravity = RuntimeLoginTestKit.NewLogin(root, AgentRuntimeEnum.Antigravity, RuntimeLoginModeEnum.ConfigDirectory);
                WriteAntigravityEntry(antigravity.ConfigDirectory!, secret);
                await AssertThrowsAsync<RuntimeLoginUnavailableException>(() => RuntimeLoginTestKit.LaunchAsync(root, AgentRuntimeEnum.Antigravity, antigravity, planner, new RuntimeLoginLeases(), isolate: true), "agy cannot leave the entry out");
            }
            finally
            {
                RuntimeLoginTestKit.DeleteRoot(root);
            }
        }

        private static async Task ChatAsync(E2EServerFixture fx)
        {
            string root = RuntimeLoginTestKit.NewRoot("armada-harness-chat");
            string recordFile = Path.Combine(root, "record.txt");
            string executable = EnvironmentEchoHarness.Write(Path.Combine(root, "bin"), "codex", recordFile);
            Captain captain = await CaptainWithLoginAsync(fx, root, AgentRuntimeEnum.Codex, login => File.WriteAllText(Path.Combine(login.ConfigDirectory!, "config.toml"), "[mcp_servers.armada]\nurl = \"http://localhost:7891/mcp\"\n"));
            fx.Server.RuntimeFactory.Override(AgentRuntimeEnum.Codex, () => new CodexRuntime(RuntimeLoginTestKit.QuietLogging()) { ExecutablePath = executable });
            try
            {
                HttpResponseMessage answer = await fx.AuthClient.PostAsync("/api/v1/captains/" + captain.Id + "/chat", JsonHelper.ToJsonContent(new { Message = "hello" }));
                AssertTrue(answer.IsSuccessStatusCode, await answer.Content.ReadAsStringAsync());
                EnvironmentEchoRecord record = await EnvironmentEchoHarness.ReadAsync(recordFile);
                AssertEqual(String.Empty, record.Get(McpBridgeCredential.RunTokenVariable), "no Armada token");
                AssertTrue(record.Arguments.Contains("mcp_servers.armada.enabled=false"), "the person's entry is off: " + String.Join(" ", record.Arguments));
                AssertFalse(record.Arguments.Any(a => a.Contains("env_http_headers", StringComparison.Ordinal)), "and none takes its place");
            }
            finally
            {
                fx.Server.RuntimeFactory.Override(AgentRuntimeEnum.Codex, fx.StubAgents.CreateRuntime);
                await fx.AuthClient.DeleteAsync("/api/v1/captains/" + captain.Id);
                RuntimeLoginTestKit.DeleteRoot(root);
            }
        }

        private static async Task AntigravityAsync(E2EServerFixture fx)
        {
            string root = RuntimeLoginTestKit.NewRoot("armada-harness-agy");
            string recordFile = Path.Combine(root, "record.txt");
            string executable = EnvironmentEchoHarness.Write(Path.Combine(root, "bin"), "agy", recordFile);
            string profile = "";
            Captain captain = await CaptainWithLoginAsync(fx, root, AgentRuntimeEnum.Antigravity, login =>
            {
                profile = login.ConfigDirectory!;
                WriteAntigravityEntry(profile, CredentialTokens.Create(CredentialKindEnum.Harness));
            });
            fx.Server.RuntimeFactory.Override(AgentRuntimeEnum.Antigravity, () => new AntigravityRuntime(RuntimeLoginTestKit.QuietLogging()) { ExecutablePath = executable });
            try
            {
                string answer = await (await fx.AuthClient.PostAsync("/api/v1/captains/" + captain.Id + "/chat", JsonHelper.ToJsonContent(new { Message = "hello" }))).Content.ReadAsStringAsync();
                AssertContains("mcp_config.json", answer, "the refusal names the file");
                AssertFalse(File.Exists(recordFile), "agy was not started");

                DoctorRow found = await HarnessRowAsync(fx);
                AssertEqual("Fail", found.Status, found.Message);
                AssertContains(captain.Name, found.Message);
                AssertContains(profile, found.Message);
                File.Delete(Path.Combine(profile, "config", "mcp_config.json"));
                AssertFalse((await HarnessRowAsync(fx)).Message.Contains(captain.Name, StringComparison.Ordinal), "gone with the entry");
            }
            finally
            {
                fx.Server.RuntimeFactory.Override(AgentRuntimeEnum.Antigravity, () => new AntigravityRuntime(RuntimeLoginTestKit.QuietLogging()));
                await fx.AuthClient.DeleteAsync("/api/v1/captains/" + captain.Id);
                RuntimeLoginTestKit.DeleteRoot(root);
            }
        }

        private static async Task<DoctorRow> HarnessRowAsync(E2EServerFixture fx)
        {
            List<DoctorRow> rows = JsonHelper.Deserialize<List<DoctorRow>>(await fx.AuthClient.GetStringAsync("/api/v1/doctor"));
            return rows.Single(r => r.Name == AntigravityProfileEntries.CheckName);
        }

        private static async Task<Captain> CaptainWithLoginAsync(E2EServerFixture fx, string root, AgentRuntimeEnum runtime, Action<RuntimeLogin> prepare)
        {
            RuntimeLogin login = RuntimeLoginTestKit.NewLogin(root, runtime, RuntimeLoginModeEnum.ConfigDirectory);
            login.Name = "harness-" + Guid.NewGuid().ToString("N").Substring(0, 8);
            login.TenantId = Armada.Core.Constants.DefaultTenantId;
            login.UserId = Armada.Core.Constants.DefaultUserId;
            login.Status = RuntimeLoginStatusEnum.SignedIn;
            prepare(login);
            LoggingModule quiet = RuntimeLoginTestKit.QuietLogging();
            using DatabaseDriver db = DatabaseDriverFactory.Create(fx.Settings.Database, quiet);
            await db.InitializeAsync();
            login = await db.RuntimeLogins.CreateAsync(login);
            return await db.Captains.CreateAsync(new Captain("harness-" + Guid.NewGuid().ToString("N").Substring(0, 8), runtime)
            {
                TenantId = login.TenantId,
                UserId = login.UserId,
                LoginId = login.Id
            });
        }

        private static async Task<string> SignInAsync(E2EServerFixture fx)
        {
            string name = "harness-" + Guid.NewGuid().ToString("N").Substring(0, 8);
            AssertEqual(0, (await HelmCliHarness.RunCapturedAsync("profile", "add", name, "--server", fx.BaseUrl, "--no-token")).ExitCode, "profile add");
            string session = (await CredentialApi.SignInAsync(fx.UnauthClient, TestAdmin.Password, CredentialClientEnum.Cli)).Token!;
            AdmiralTarget target = await AdmiralTargetResolver.CreateDefault(7890).ResolveAsync(new AdmiralTargetRequest { Profile = name });
            await HelmSessions.SaveAsync(target, session);
            return name;
        }

        private static async Task<string> MakeTokenAsync(string profile, string mcpUrl)
        {
            IAnsiConsole previous = AnsiConsole.Console;
            using StringWriter output = new StringWriter();
            AnsiConsole.Console = AnsiConsole.Create(new AnsiConsoleSettings { Ansi = AnsiSupport.No, Interactive = InteractionSupport.No, Out = new AnsiConsoleOutput(output) });
            try
            {
                CommandApp<HarnessTokenCommand> app = new CommandApp<HarnessTokenCommand>();
                app.Configure(config => config.PropagateExceptions());
                AssertEqual(0, await app.RunAsync(new[] { "--profile", profile, "--mcp-url", mcpUrl }), output.ToString());
                return HarnessTokenCommand.LastToken!;
            }
            finally
            {
                AnsiConsole.Console = previous;
            }
        }

        private static void WriteAntigravityEntry(string profile, string token)
        {
            Directory.CreateDirectory(Path.Combine(profile, "config"));
            File.WriteAllText(Path.Combine(profile, "config", "mcp_config.json"), "{ \"mcpServers\": { \"fleet\": { \"serverUrl\": \"http://localhost:7891/mcp\", \"headers\": { \"Authorization\": \"Bearer " + token + "\" } } } }");
        }

        private static void WriteStub(string directory, string name, string command)
        {
            string path = Path.Combine(directory, name);
            File.WriteAllText(path, "#!/bin/sh\n" + command + "\n");
            if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }

        private static string McpUrl(E2EServerFixture fx)
        {
            return "http://127.0.0.1:" + fx.McpPort + "/mcp";
        }

        private static async Task<List<string>> ToolNamesAsync(McpToolClient client)
        {
            using (client)
            {
                await client.InitializeAsync();
                return (await client.ListToolsAsync()).Select(t => t.Name).OrderBy(n => n, StringComparer.Ordinal).ToList();
            }
        }

        private static async Task<List<string>> ToolNamesAsync(McpStdioProcess bridge)
        {
            List<string> names = new List<string>();
            string parameters = "{}";
            for (int page = 100; ; page++)
            {
                string answer = await bridge.CallAsync(page, "tools/list", parameters);
                McpToolListAnswer list = JsonSerializer.Deserialize<McpToolListAnswer>(answer, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
                AssertNotNull(list.Result, answer);
                names.AddRange(list.Result!.Tools.Select(t => t.Name));
                if (String.IsNullOrEmpty(list.Result.NextCursor)) return names.OrderBy(n => n, StringComparer.Ordinal).ToList();
                parameters = JsonSerializer.Serialize(new { cursor = list.Result.NextCursor });
            }
        }

        private TestCaseDescriptor Case(string id, string name, string tag, Func<E2EServerFixture, Task> body, bool needsShell = false)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this);
                await body(fx);
            }, skip: needsShell && OperatingSystem.IsWindows(), skipReason: needsShell && OperatingSystem.IsWindows() ? "The stubs are shell scripts." : null, tags: new List<string> { TestTags.EndToEnd, tag });
        }
    }
}
