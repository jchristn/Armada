namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Net.Sockets;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Runtimes.Mcp;
    using Armada.Server;
    using Armada.Server.Mcp;
    using Armada.Server.RuntimeTools;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Generated Armada MCP client URLs use the host the MCP listener is bound with. Regression coverage for an Admiral
    /// configured with rest.hostname 127.0.0.1: the listener only answers that exact host, but every generated client URL
    /// hard-coded localhost, so captains and 'armada mcp install' got HTTP 404. Also covers recognition of an existing
    /// client entry written with localhost as the same Armada server.
    /// </summary>
    public sealed class McpClientHostSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.McpClientHost";
        private const int _Port = 7891;
        private const string _Loopback = "127.0.0.1";
        private const string _Token = "tok_host_secret";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the suite descriptor.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("client_host_for_maps_bindings", "ClientHostFor maps wildcards to localhost, brackets IPv6, and keeps named hosts", TestTags.Positive, () =>
            {
                AssertEqual("localhost", ArmadaMcpConfigBuilder.ClientHostFor(null));
                AssertEqual("localhost", ArmadaMcpConfigBuilder.ClientHostFor(""));
                AssertEqual("localhost", ArmadaMcpConfigBuilder.ClientHostFor("  "));
                AssertEqual("localhost", ArmadaMcpConfigBuilder.ClientHostFor("*"));
                AssertEqual("localhost", ArmadaMcpConfigBuilder.ClientHostFor("+"));
                AssertEqual("localhost", ArmadaMcpConfigBuilder.ClientHostFor("0.0.0.0"));
                AssertEqual("localhost", ArmadaMcpConfigBuilder.ClientHostFor("::"));
                AssertEqual("localhost", ArmadaMcpConfigBuilder.ClientHostFor("[::]"));
                AssertEqual("localhost", ArmadaMcpConfigBuilder.ClientHostFor("localhost"));
                AssertEqual("127.0.0.1", ArmadaMcpConfigBuilder.ClientHostFor("127.0.0.1"));
                AssertEqual("[::1]", ArmadaMcpConfigBuilder.ClientHostFor("::1"));
                AssertEqual("[::1]", ArmadaMcpConfigBuilder.ClientHostFor("[::1]"));
                AssertEqual("192.168.1.20", ArmadaMcpConfigBuilder.ClientHostFor("192.168.1.20"));
                AssertEqual("admiral.example.com", ArmadaMcpConfigBuilder.ClientHostFor(" admiral.example.com "));
            }));

            cases.Add(Case("default_urls_stay_localhost", "Builder overloads without a host still generate localhost URLs", TestTags.Positive, () =>
            {
                AssertEqual("http://localhost:7891/mcp", ArmadaMcpConfigBuilder.GetMcpUrl(_Port));
                AssertEqual("http://localhost:7891/mcp", ArmadaMcpConfigBuilder.GetMcpUrl(_Port, ""));
                AssertEqual("http://localhost:7891", ArmadaMcpConfigBuilder.GetMcpBaseUrl(_Port, "localhost"));
                AssertEqual("localhost", new CaptainThreadMcpPlanRequest().McpHost);
            }));

            cases.Add(Case("urls_use_supplied_host", "GetMcpUrl and GetMcpBaseUrl use the supplied host, including bracketed IPv6", TestTags.Positive, () =>
            {
                AssertEqual("http://127.0.0.1:7891/mcp", ArmadaMcpConfigBuilder.GetMcpUrl(_Port, _Loopback));
                AssertEqual("http://127.0.0.1:7891", ArmadaMcpConfigBuilder.GetMcpBaseUrl(_Port, _Loopback));
                AssertEqual("http://[::1]:7891/mcp", ArmadaMcpConfigBuilder.GetMcpUrl(_Port, ArmadaMcpConfigBuilder.ClientHostFor("::1")));
                Uri parsed = new Uri(ArmadaMcpConfigBuilder.GetMcpUrl(_Port, ArmadaMcpConfigBuilder.ClientHostFor("::1")));
                AssertEqual(_Port, parsed.Port, "IPv6 URL must parse with the MCP port");
            }));

            cases.Add(Case("launch_plans_use_request_host", "Launch plans use the request's McpHost for every runtime", TestTags.Positive, () =>
            {
                CaptainLaunchIsolationPlan claude = CaptainLaunchIsolationPlanner.Plan(ThreadRequest(AgentRuntimeEnum.ClaudeCode));
                AssertEqual("http://127.0.0.1:7891/mcp", JsonHelper.Deserialize<KeyedMcpServersDocument>(claude.FilesToWrite[0].Contents).McpServers!["armada"].Url);

                CaptainLaunchIsolationPlan codex = CaptainLaunchIsolationPlanner.Plan(ThreadRequest(AgentRuntimeEnum.Codex));
                AssertTrue(codex.ExtraArguments[1].Contains("url = \"http://127.0.0.1:7891/mcp\""), "codex -c url: " + codex.ExtraArguments[1]);

                CaptainLaunchIsolationPlan gemini = CaptainLaunchIsolationPlanner.Plan(ThreadRequest(AgentRuntimeEnum.Gemini));
                AssertEqual("http://127.0.0.1:7891/mcp", JsonHelper.Deserialize<KeyedMcpServersDocument>(gemini.FilesToWrite[0].Contents).McpServers!["armada"].HttpUrl);

                CaptainLaunchIsolationPlan cursor = CaptainLaunchIsolationPlanner.Plan(ThreadRequest(AgentRuntimeEnum.Cursor));
                AssertEqual("http://127.0.0.1:7891/mcp", JsonHelper.Deserialize<KeyedMcpServersDocument>(cursor.FilesToWrite[0].Contents).McpServers!["armada"].Url);

                CaptainLaunchIsolationPlan mux = CaptainLaunchIsolationPlanner.Plan(ThreadRequest(AgentRuntimeEnum.Mux));
                AssertEqual("http://127.0.0.1:7891", JsonHelper.Deserialize<MuxServersDocument>(mux.FilesToWrite[0].Contents).Servers![0].Url);

                CaptainLaunchIsolationPlan openCode = CaptainLaunchIsolationPlanner.Plan(ThreadRequest(AgentRuntimeEnum.OpenCode));
                KeyedMcpServersDocument openCodeDoc = JsonHelper.Deserialize<KeyedMcpServersDocument>(openCode.EnvironmentOverrides["OPENCODE_CONFIG_CONTENT"]);
                AssertEqual("http://127.0.0.1:7891/mcp", openCodeDoc.Mcp!["armada"].Url);

                CaptainLaunchIsolationPlan pi = CaptainLaunchIsolationPlanner.Plan(ThreadRequest(AgentRuntimeEnum.Pi));
                AssertEqual("http://127.0.0.1:7891/mcp", JsonHelper.Deserialize<PiMcpConfigFile>(pi.FilesToWrite[0].Contents).McpServers!["armada"].Url);
            }));

            cases.Add(Case("loopback_aliases_are_the_same_armada_server", "Entries at localhost, 127.0.0.1 or ::1 on the MCP port are recognized as Armada; other hosts and ports are not", TestTags.Positive, () =>
            {
                string json = "{ \"mcpServers\": {"
                    + " \"fleet-local\": { \"url\": \"http://localhost:7891/mcp\" },"
                    + " \"fleet-v4\": { \"url\": \"http://127.0.0.1:7891/mcp\" },"
                    + " \"fleet-v6\": { \"url\": \"http://[::1]:7891/mcp\" },"
                    + " \"mux-style\": { \"url\": \"http://localhost:7891\" },"
                    + " \"other-port\": { \"url\": \"http://localhost:7999/mcp\" },"
                    + " \"remote-base\": { \"url\": \"http://remote.example.com:7891\" },"
                    + " \"github\": { \"command\": \"gh-mcp\" } } }";
                List<string> names = CaptainThreadMcpPlanner.FindKeyedArmadaServerNames(json, _Port, _Loopback);
                AssertTrue(names.Contains("fleet-local"), "localhost entry");
                AssertTrue(names.Contains("fleet-v4"), "127.0.0.1 entry");
                AssertTrue(names.Contains("fleet-v6"), "::1 entry");
                AssertTrue(names.Contains("mux-style"), "loopback base URL without the path");
                AssertFalse(names.Contains("other-port"), "another port is not Armada");
                AssertFalse(names.Contains("remote-base"), "a remote base URL is not Armada");
                AssertFalse(names.Contains("github"), "unrelated server");

                string toml = "[mcp_servers.fleet]\nurl = \"http://localhost:7891/mcp\"\n[mcp_servers.v6]\nurl = \"http://[::1]:7891\"\n[mcp_servers.docs]\nurl = \"http://localhost:9000/mcp\"\n";
                List<string> codexNames = CaptainThreadMcpPlanner.FindCodexArmadaServerNames(toml, _Port, _Loopback);
                AssertEqual(2, codexNames.Count);
                AssertEqual("fleet", codexNames[0]);
                AssertEqual("v6", codexNames[1]);
            }));

            cases.Add(Case("is_armada_mcp_url_and_rewrite", "IsArmadaMcpUrl accepts loopback aliases and the configured host; RewriteArmadaMcpUrlHost moves them to the bound host", TestTags.Positive, () =>
            {
                AssertTrue(ArmadaMcpConfigBuilder.IsArmadaMcpUrl("http://localhost:7891/mcp", _Port, _Loopback), "localhost");
                AssertTrue(ArmadaMcpConfigBuilder.IsArmadaMcpUrl("http://[::1]:7891/mcp", _Port, _Loopback), "::1");
                AssertTrue(ArmadaMcpConfigBuilder.IsArmadaMcpUrl("http://admiral.example.com:7891/mcp", _Port, "admiral.example.com"), "configured host");
                AssertFalse(ArmadaMcpConfigBuilder.IsArmadaMcpUrl("http://localhost:7891/other", _Port, _Loopback), "other path");
                AssertFalse(ArmadaMcpConfigBuilder.IsArmadaMcpUrl("http://localhost:7892/mcp", _Port, _Loopback), "other port");
                AssertFalse(ArmadaMcpConfigBuilder.IsArmadaMcpUrl("not a url", _Port, _Loopback), "not a url");
                AssertFalse(ArmadaMcpConfigBuilder.IsArmadaMcpUrl(null, _Port, _Loopback), "null");

                AssertEqual("http://127.0.0.1:7891/mcp", ArmadaMcpConfigBuilder.RewriteArmadaMcpUrlHost("http://localhost:7891/mcp", _Port, _Loopback));
                AssertEqual("http://localhost:7891/mcp", ArmadaMcpConfigBuilder.RewriteArmadaMcpUrlHost("http://127.0.0.1:7891/mcp", _Port, "localhost"));
                AssertEqual("http://[::1]:7891/mcp", ArmadaMcpConfigBuilder.RewriteArmadaMcpUrlHost("http://localhost:7891/mcp", _Port, "[::1]"));
                AssertEqual("http://localhost:9000/mcp", ArmadaMcpConfigBuilder.RewriteArmadaMcpUrlHost("http://localhost:9000/mcp", _Port, _Loopback));
            }));

            cases.Add(CaseAsync("loopback_names_all_answer", "A listener bound to a loopback name answers to localhost, 127.0.0.1 and ::1; no other Host is let in", TestTags.Positive, async () =>
            {
                foreach (string bound in new string[] { "localhost", _Loopback })
                {
                    int port = FreePort();
                    using Voltaic.Mcp.McpHttpServer server = new Voltaic.Mcp.McpHttpServer(bound, port);
                    using CancellationTokenSource stop = new CancellationTokenSource();
                    Task listening = server.StartAsync(stop.Token);
                    AssertTrue(VoltaicHostGuard.Install(server, bound), "the guard finds the listener");
                    List<string> failed = VoltaicLoopbackHosts.AddMissing(server, bound, port);
                    using HttpClient http = new HttpClient();
                    foreach (string host in new string[] { "localhost", _Loopback, "[::1]" })
                    {
                        // A machine without IPv6 says so, and that is the only name it may lack.
                        if (host == "[::1]" && failed.Any(f => f.StartsWith("[::1]", StringComparison.Ordinal))) continue;
                        using HttpResponseMessage answer = await http.GetAsync("http://" + host + ":" + port + "/").ConfigureAwait(false);
                        AssertEqual(HttpStatusCode.OK, answer.StatusCode, bound + " asked as " + host);
                    }

                    using HttpRequestMessage foreign = new HttpRequestMessage(HttpMethod.Get, "http://" + _Loopback + ":" + port + "/");
                    foreign.Headers.Host = "evil.example.com:" + port;
                    using HttpResponseMessage refused = await http.SendAsync(foreign).ConfigureAwait(false);
                    // Windows hands the request over whatever its Host says, so Armada's own check refuses it, with a 403.
                    AssertEqual(OperatingSystem.IsWindows() ? HttpStatusCode.Forbidden : HttpStatusCode.NotFound, refused.StatusCode, "another Host");
                    stop.Cancel();
                    server.Stop();
                }

                AssertEqual(0, VoltaicLoopbackHosts.AddMissing(new Voltaic.Mcp.McpHttpServer("*", 1), "*", 1).Count, "a wildcard needs nothing");
            }));

            cases.Add(Case("host_header_rule", "Which Host a bound name answers to: itself, the loopback names for one another, and any for all interfaces", TestTags.Negative, () =>
            {
                foreach (string bound in new string[] { "localhost", _Loopback, "::1", "[::1]" })
                {
                    foreach (string own in new string[] { "localhost", "LOCALHOST:7891", _Loopback + ":7891", "[::1]:7891", "[::1]" })
                        AssertTrue(VoltaicHostGuard.Allows(bound, own), bound + " asked as " + own);
                    foreach (string? other in new string?[] { "evil.example.com:7891", "localhost.evil.example.com", "127.0.0.1.evil.example.com:7891", "evil.example.com:127.0.0.1", "[evil.example.com]", "[::1", "192.168.1.5", "", null })
                        AssertFalse(VoltaicHostGuard.Allows(bound, other), bound + " asked as " + other);
                }

                AssertTrue(VoltaicHostGuard.Allows("192.168.1.5", "192.168.1.5:7891"), "its own address");
                AssertFalse(VoltaicHostGuard.Allows("192.168.1.5", "localhost:7891"), "another name of the same computer");
                AssertTrue(VoltaicHostGuard.Allows("Armada.example.com", "armada.example.com"), "its own name");
                foreach (string all in new string[] { "*", "+", "0.0.0.0" }) AssertTrue(VoltaicHostGuard.Allows(all, "any.example.com"), all);
            }));

            cases.Add(CaseAsync("host_guard_where_the_system_checks_none", "Where the system hands over a request whatever its Host says, as Windows does for 127.0.0.1, the guard refuses it, the health check too", TestTags.Negative, async () =>
            {
                // A listener on all interfaces takes every Host on each system, so it stands in for the one of Windows. There it
                // needs an administrator, and loopback_names_all_answer meets the real one.
                if (OperatingSystem.IsWindows()) return;
                int port = FreePort();
                using Voltaic.Mcp.McpHttpServer server = new Voltaic.Mcp.McpHttpServer("*", port);
                using CancellationTokenSource stop = new CancellationTokenSource();
                Task listening = server.StartAsync(stop.Token);
                AssertTrue(VoltaicHostGuard.Install(server, _Loopback), "installed");
                using HttpClient http = new HttpClient();
                foreach (string path in new string[] { "/", "/mcp" })
                {
                    using HttpRequestMessage foreign = new HttpRequestMessage(HttpMethod.Get, "http://" + _Loopback + ":" + port + path);
                    foreign.Headers.Host = "evil.example.com:" + port;
                    using HttpResponseMessage refused = await http.SendAsync(foreign).ConfigureAwait(false);
                    AssertEqual(HttpStatusCode.Forbidden, refused.StatusCode, "another Host asks for " + path);
                }

                using HttpResponseMessage own = await http.GetAsync("http://" + _Loopback + ":" + port + "/").ConfigureAwait(false);
                AssertEqual(HttpStatusCode.OK, own.StatusCode, "its own name after a refusal");
                stop.Cancel();
                server.Stop();
            }));

            cases.Add(CaseAsync("tool_catalog_recognizes_localhost_entry", "The tool catalog probes a localhost Armada entry at the bound host and counts its tools as Armada tools", TestTags.Positive, async () =>
            {
                RecordingRuntimeToolDiscoverySource discovery = new RecordingRuntimeToolDiscoverySource();
                discovery.ProfileDirectory = Path.Combine(Path.GetTempPath(), "armada-mcp-host-profile-" + Guid.NewGuid().ToString("N"));
                discovery.ConfigFiles[Path.Combine(discovery.ProfileDirectory, ".claude.json")] =
                    "{ \"mcpServers\": { \"fleet\": { \"type\": \"http\", \"url\": \"http://localhost:7891/mcp\" }, \"docs\": { \"type\": \"http\", \"url\": \"http://localhost:9000/mcp\" } } }";
                discovery.ServerTools["fleet"] = new List<McpRemoteTool> { new McpRemoteTool { Name = "armada_status" }, new McpRemoteTool { Name = "armada_enumerate" } };
                discovery.ServerTools["docs"] = new List<McpRemoteTool> { new McpRemoteTool { Name = "search_docs" } };

                LoggingModule logging = new LoggingModule();
                logging.Settings.EnableConsole = false;
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    CaptainRuntimeToolCatalogService catalog = new CaptainRuntimeToolCatalogService(logging, null, discovery, _Port, _Loopback);
                    Captain captain = new Captain("host-test") { Runtime = AgentRuntimeEnum.ClaudeCode };
                    CaptainRuntimeToolCatalogService.RuntimeToolCatalogSnapshot? snapshot = await catalog.TryDescribeAsync(captain, testDb.Driver).ConfigureAwait(false);

                    AssertNotNull(snapshot, "snapshot");
                    AssertEqual(2, snapshot!.ArmadaToolCount, "tools of the localhost Armada entry count as Armada tools");
                    AssertEqual(3, snapshot.EffectiveToolCount, "all tools");
                    List<string> urls = discovery.ServerProbeUrls.ToList();
                    AssertTrue(urls.Contains("http://127.0.0.1:7891/mcp"), "Armada entry probed at the bound host: " + String.Join(", ", urls));
                    AssertTrue(urls.Contains("http://localhost:9000/mcp"), "unrelated entry probed unchanged");
                    AssertFalse(urls.Contains("http://localhost:7891/mcp"), "Armada entry not probed at the unbound host");
                }
            }));

            cases.Add(CaseAsync("tool_catalog_api_endpoint_is_mcp_client", "The tool catalog reports API-endpoint captains as having tools and as Armada MCP clients", TestTags.Negative, async () =>
            {
                RecordingRuntimeToolDiscoverySource discovery = new RecordingRuntimeToolDiscoverySource();
                LoggingModule logging = new LoggingModule();
                logging.Settings.EnableConsole = false;
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    CaptainRuntimeToolCatalogService catalog = new CaptainRuntimeToolCatalogService(logging, null, discovery, _Port, _Loopback);
                    Captain captain = new Captain("api-test") { Runtime = AgentRuntimeEnum.ApiEndpoint };
                    CaptainRuntimeToolCatalogService.RuntimeToolCatalogSnapshot? snapshot = await catalog.TryDescribeAsync(captain, testDb.Driver).ConfigureAwait(false);

                    AssertNotNull(snapshot, "snapshot");
                    AssertTrue(snapshot!.ToolsAccessible, "API-endpoint captains always have the built-in coding tools");
                    AssertFalse(snapshot.Summary.Contains("do not act as an MCP client", StringComparison.Ordinal), "summary must not deny MCP client behavior: " + snapshot.Summary);
                    AssertContains("ARMADA_MCP_URL", snapshot.Summary);
                }
            }));

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "MCP Client Host", cases: cases);
        }

        #endregion

        #region Private-Methods

        private static CaptainThreadMcpPlanRequest ThreadRequest(AgentRuntimeEnum runtime)
        {
            return new CaptainThreadMcpPlanRequest
            {
                Runtime = runtime,
                McpPort = _Port,
                McpHost = _Loopback,
                ScopedConfigDirectory = Path.Combine(Path.GetTempPath(), "armada-mcp-host-test", "scoped"),
                WorkingDirectory = Path.Combine(Path.GetTempPath(), "armada-mcp-host-test", "work"),
                SessionToken = _Token
            };
        }

        private static int FreePort()
        {
            using TcpListener probe = new TcpListener(IPAddress.Loopback, 0);
            probe.Start();
            return ((IPEndPoint)probe.LocalEndpoint).Port;
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Action body)
        {
            return new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: caseId,
                displayName: displayName,
                executeAsync: (CancellationToken ct) =>
                {
                    body();
                    return Task.CompletedTask;
                },
                tags: new List<string> { tag });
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
