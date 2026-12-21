namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Security;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using Armada.Server.ToolServers;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Tool servers (AG-6.10): what a registration may hold, the probe over stdio and HTTP, which servers a run gets, what
    /// each harness is given and that nothing of it stays behind.
    /// </summary>
    public sealed class ToolServersSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.ToolServers";
        private const string SecretValue = "tool-canary-5f21c7";
        private static readonly string Tenant = Constants.DefaultTenantId;

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("registration_is_checked", "A bad name, transport, address, host, tool or secret is refused, and a credential is never taken as a value", TestTags.Negative, RegistrationAsync),
                Case("hosted_admiral_runs_no_stdio", "A hosted Admiral refuses a stdio server on itself", TestTags.Negative, HostedAsync),
                Case("stdio_probe", "A probe starts a stdio server with its secret, lists its tools and records its health", TestTags.Positive, StdioProbeAsync),
                Case("probe_failure_hides_the_secret", "A failed probe is Unhealthy, and neither its message nor the row holds the secret", TestTags.Negative, ProbeFailureAsync),
                Case("http_probe", "A probe of a streamable HTTP server lists every page of tools; a change of address forgets them", TestTags.Positive, HttpProbeAsync),
                Case("launch_set", "A run gets its employee's servers; a wrong host, a secret, a shadow run and an unfiltered harness leave one out with the reason", TestTags.Negative, LaunchSetAsync),
                Case("secrets_stay_out_of_the_run", "Every harness hands a server its secret without a value in an argument, a variable its commands inherit or the workspace, and the server starts with it", TestTags.Positive, SecretsAsync),
                Case("codex_keeps_the_hosts_excludes", "The variables the host's Codex keeps from its commands stay kept beside the secret headers", TestTags.Positive, CodexExcludesAsync),
                Case("secret_headers_by_harness", "A harness that cannot send a secret header privately leaves the server out and says so", TestTags.Negative, SecretHeadersAsync),
                Case("harbor_fills_in_the_secrets", "A Harbor fills in what it read itself, and leaves out a server whose secret it could not read", TestTags.Negative, HarborFillsAsync),
                Case("prompt_names_servers", "The prompt names each server as an untrusted source", TestTags.Positive, PromptAsync)
            };
            foreach (AgentRuntimeEnum runtime in new[] { AgentRuntimeEnum.ClaudeCode, AgentRuntimeEnum.Codex, AgentRuntimeEnum.Gemini, AgentRuntimeEnum.Cursor, AgentRuntimeEnum.Mux, AgentRuntimeEnum.OpenCode, AgentRuntimeEnum.Pi })
            {
                AgentRuntimeEnum harness = runtime;
                cases.Add(Case("config_" + harness.ToString().ToLowerInvariant(), harness + " is given both transports for one run, in files that go with the run", TestTags.Positive, ct => ConfigAsync(harness)));
            }

            return new TestSuiteDescriptor(SuiteId, "Tool servers", cases);
        }

        private static async Task RegistrationAsync(CancellationToken ct)
        {
            using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            StubOutboundPolicy outbound = new StubOutboundPolicy();
            outbound.Refused.Add("http://169.254.169.254/mcp");
            SecretStore vault = Vault(db);
            ToolServerService service = new ToolServerService(db.Driver, new ArmadaSettings(), vault, outbound, null);
            Dictionary<string, Action<ToolServerRequest>> bad = new Dictionary<string, Action<ToolServerRequest>>
            {
                ["Transport"] = r => r.Transport = null,
                ["EffectClass"] = r => r.EffectClass = null,
                ["Name"] = r => r.Name = "has space",
                ["Armada's own"] = r => r.Name = "my-armada",
                ["Command is required"] = r => r.Command = "",
                ["Url is for"] = r => r.Url = "https://example.com/mcp",
                ["Hosts: name"] = r => r.Hosts = new List<string>(),
                ["neither admiral"] = r => r.Hosts = new List<string> { "laptop" },
                ["no Harbor"] = r => r.Hosts = new List<string> { "hbr_missing" },
                ["AllowedTools"] = r => r.AllowedTools = new List<string> { "a b" },
                ["Headers are for"] = r => r.Headers = new List<ToolServerSecretReference> { new ToolServerSecretReference { Name = "X-Key", Secret = "key" } },
                ["no secret"] = r => r.Environment = new List<ToolServerSecretReference> { new ToolServerSecretReference { Name = "KEY", Secret = SecretValue } },
                ["store it in the vault"] = r => r.Environment = new List<ToolServerSecretReference> { new ToolServerSecretReference { Name = "KEY", Secret = "" } },
                ["not a valid name"] = r => r.Environment = new List<ToolServerSecretReference> { new ToolServerSecretReference { Name = "BAD NAME", Secret = "key" } }
            };
            foreach (KeyValuePair<string, Action<ToolServerRequest>> wrong in bad)
            {
                ToolServerRequest request = Stdio("search");
                wrong.Value(request);
                string refused = await RefusedAsync(() => service.CreateAsync(TestPeople.Elevated(), Tenant, request, ct), wrong.Key).ConfigureAwait(false);
                AssertContains(wrong.Key, refused);
            }

            string address = await RefusedAsync(() => service.CreateAsync(TestPeople.Elevated(), Tenant, Http("meta", "http://169.254.169.254/mcp"), ct), "a private address").ConfigureAwait(false);
            AssertContains("the address is private", address);
            await AssertThrowsAsync<ArgumentException>(() => service.CreateAsync(TestPeople.Elevated(), Tenant, Http("file", "file:///etc/passwd"), ct), "not http").ConfigureAwait(false);

            ToolServer created = await service.CreateAsync(TestPeople.Elevated("usr_a"), Tenant, Stdio("search"), ct).ConfigureAwait(false);
            AssertStartsWith(Constants.ToolServerIdPrefix, created.Id);
            AssertEqual(ToolServerHealthEnum.Unknown, created.Health);
            await AssertThrowsAsync<DuplicateEntityException>(() => service.CreateAsync(TestPeople.Elevated(), Tenant, Stdio("search"), ct), "the same name").ConfigureAwait(false);
            AssertEqual(created.Id, (await service.ReadAsync(Tenant, "search", ct).ConfigureAwait(false))!.Id, "by name");
            AssertNull(await service.ReadAsync("ten_other", created.Id, ct).ConfigureAwait(false), "another tenant");

            await vault.CreateAsync(Tenant, "armada-own", SecretKindEnum.SigningKey, SecretValue, null, null, ct).ConfigureAwait(false);
            AssertContains("never sent", await RefusedAsync(() => service.UpdateAsync(TestPeople.Elevated(), created, new ToolServerRequest { Environment = new List<ToolServerSecretReference> { new ToolServerSecretReference { Name = "KEY", Secret = "armada-own" } } }, ct), "a key Armada signs with").ConfigureAwait(false));
            Secret key = await vault.CreateAsync(Tenant, "key", SecretKindEnum.Token, SecretValue, null, null, ct).ConfigureAwait(false);
            ToolServer changed = await service.UpdateAsync(TestPeople.Elevated(), created, new ToolServerRequest { Environment = new List<ToolServerSecretReference> { new ToolServerSecretReference { Name = "KEY", Secret = "key" } } }, ct).ConfigureAwait(false);
            AssertEqual(key.Id, changed.Environment.Single().Secret, "a name is kept as the secret's id");
            AssertTrue((await service.ReadAsync(Tenant, created.Id, ct).ConfigureAwait(false))!.NeedsSecret);
        }

        private static async Task HostedAsync(CancellationToken ct)
        {
            using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            ArmadaSettings settings = new ArmadaSettings { HostedMode = true };
            ToolServerService service = new ToolServerService(db.Driver, settings, null, new StubOutboundPolicy(), null);
            string refused = await RefusedAsync(() => service.CreateAsync(TestPeople.Elevated(), Tenant, Stdio("search"), ct), "stdio on a hosted Admiral").ConfigureAwait(false);
            AssertContains("hosted Admiral", refused);
            AssertNotNull(await service.CreateAsync(TestPeople.Elevated(), Tenant, Http("remote", "https://tools.example.com/mcp"), ct).ConfigureAwait(false));

            // MaxToolServers counts what is registered.
            await db.Driver.Tenants.UpsertEntitlementsAsync(new TenantEntitlements { TenantId = Tenant, MaxToolServers = 1 }, ct).ConfigureAwait(false);
            TenantLimitExceededException? full = null;
            try { await service.CreateAsync(TestPeople.Elevated(), Tenant, Http("second", "https://tools.example.com/two"), ct).ConfigureAwait(false); }
            catch (TenantLimitExceededException ex) { full = ex; }
            AssertEqual(TenantLimitKindEnum.ToolServers, full?.Kind, "MaxToolServers refuses the second");

            // One registered for the Admiral before it was hosted is not started there either.
            string marker = System.IO.Path.Combine(TestTemp.NewDirectory("hosted-probe"), "started");
            ToolServer earlier = new ToolServer { TenantId = Tenant, Name = "earlier", Transport = ToolServerTransportEnum.Stdio, Command = "/usr/bin/touch", Arguments = new List<string> { marker }, Hosts = new List<string> { ToolServer.AdmiralHost } };
            ToolServerProbeResult probed = await new ToolServerService(db.Driver, settings, null, new StubOutboundPolicy(), new AdmiralToolServerProbe(null)).ProbeAsync(earlier, ct).ConfigureAwait(false);
            AssertEqual(ToolServerHealthEnum.NotProbed, probed.Health, probed.Message);
            AssertFalse(System.IO.File.Exists(marker), "the command did not run");
        }

        private static async Task StdioProbeAsync(CancellationToken ct)
        {
            if (OperatingSystem.IsWindows()) return;
            using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            SecretStore vault = Vault(db);
            await vault.CreateAsync(Tenant, "key", SecretKindEnum.Token, SecretValue, null, null, ct).ConfigureAwait(false);
            ToolServerService service = new ToolServerService(db.Driver, new ArmadaSettings(), vault, null, new AdmiralToolServerProbe(null));
            ToolServerRequest request = Script("search", SecretValue);
            request.AllowedTools = new List<string> { "search", "gone" };
            ToolServer server = await service.CreateAsync(TestPeople.Elevated(), Tenant, request, ct).ConfigureAwait(false);
            ToolServerProbeResult result = await service.ProbeAsync(server, ct).ConfigureAwait(false);
            AssertEqual(ToolServerHealthEnum.Healthy, result.Health, result.Message);
            AssertEqual("search,write", String.Join(",", result.Tools));
            AssertContains("not offered: gone", result.Message);
            ToolServer stored = (await service.ReadAsync(Tenant, server.Id, ct).ConfigureAwait(false))!;
            AssertEqual(ToolServerHealthEnum.Healthy, stored.Health);
            AssertEqual("search,write", String.Join(",", stored.ProbedTools));
            AssertNotNull(stored.LastProbeUtc);
        }

        private static async Task ProbeFailureAsync(CancellationToken ct)
        {
            if (OperatingSystem.IsWindows()) return;
            using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            SecretStore vault = Vault(db);
            await vault.CreateAsync(Tenant, "key", SecretKindEnum.Token, SecretValue, null, null, ct).ConfigureAwait(false);
            ToolServerService service = new ToolServerService(db.Driver, new ArmadaSettings(), vault, null, new AdmiralToolServerProbe(null));
            ToolServer server = await service.CreateAsync(TestPeople.Elevated(), Tenant, Script("search", "another-value"), ct).ConfigureAwait(false);
            ToolServerProbeResult result = await service.ProbeAsync(server, ct).ConfigureAwait(false);
            AssertEqual(ToolServerHealthEnum.Unhealthy, result.Health);
            ToolServer stored = (await service.ReadAsync(Tenant, server.Id, ct).ConfigureAwait(false))!;
            string row = System.Text.Json.JsonSerializer.Serialize(stored) + System.Text.Json.JsonSerializer.Serialize(result);
            AssertFalse(row.Contains(SecretValue, StringComparison.Ordinal), row);

            ToolServerService noProbe = new ToolServerService(db.Driver, new ArmadaSettings(), vault, null, null);
            AssertEqual(ToolServerHealthEnum.NotProbed, (await noProbe.ProbeAsync(stored, ct).ConfigureAwait(false)).Health);
        }

        private static async Task HttpProbeAsync(CancellationToken ct)
        {
            using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            List<List<string>> pages = new List<List<string>> { new List<string> { "search" }, new List<string> { "post" } };
            ToolServerService service = new ToolServerService(db.Driver, new ArmadaSettings(), null, new StubOutboundPolicy(), new AdmiralToolServerProbe(null, () => new McpStubServerHandler { Pages = pages }));
            ToolServer server = await service.CreateAsync(TestPeople.Elevated(), Tenant, Http("web", "https://tools.example.com/mcp"), ct).ConfigureAwait(false);
            ToolServerProbeResult result = await service.ProbeAsync(server, ct).ConfigureAwait(false);
            AssertEqual(ToolServerHealthEnum.Healthy, result.Health, result.Message);
            AssertEqual("post,search", String.Join(",", result.Tools));
            ToolServer moved = await service.UpdateAsync(TestPeople.Elevated(), server, new ToolServerRequest { Url = "https://other.example.com/mcp" }, ct).ConfigureAwait(false);
            AssertEqual(ToolServerHealthEnum.Unknown, moved.Health, "not yet known");
            AssertEqual(0, moved.ProbedTools.Count);

            ToolServerService failing = new ToolServerService(db.Driver, new ArmadaSettings(), null, new StubOutboundPolicy(), new AdmiralToolServerProbe(null, () => new McpStubServerHandler { ToolsListErrorCode = -32000, Pages = pages }));
            AssertEqual(ToolServerHealthEnum.Unhealthy, (await failing.ProbeAsync(moved, ct).ConfigureAwait(false)).Health);
        }

        private static async Task LaunchSetAsync(CancellationToken ct)
        {
            using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            SecretStore vault = Vault(db);
            await vault.CreateAsync(Tenant, "key", SecretKindEnum.Token, SecretValue, null, null, ct).ConfigureAwait(false);
            ToolServerService service = new ToolServerService(db.Driver, new ArmadaSettings(), vault, new StubOutboundPolicy(), null);
            Employee employee = await db.Driver.Employees.CreateAsync(new Employee("Scout", "employee.scout") { TenantId = Tenant }, ct).ConfigureAwait(false);
            ToolServer read = await service.CreateAsync(TestPeople.Elevated(), Tenant, Http("reader", "https://tools.example.com/mcp"), ct).ConfigureAwait(false);
            ToolServerRequest writes = Stdio("writer");
            writes.EffectClass = ToolServerEffectClassEnum.Writes;
            ToolServer writer = await service.CreateAsync(TestPeople.Elevated(), Tenant, writes, ct).ConfigureAwait(false);
            ToolServerRequest keyed = Stdio("keyed");
            keyed.Environment = new List<ToolServerSecretReference> { new ToolServerSecretReference { Name = "KEY", Secret = "key" } };
            ToolServer secret = await service.CreateAsync(TestPeople.Elevated(), Tenant, keyed, ct).ConfigureAwait(false);
            ToolServer ungranted = await service.CreateAsync(TestPeople.Elevated(), Tenant, Stdio("ungranted"), ct).ConfigureAwait(false);
            foreach (ToolServer server in new[] { read, writer, secret }) await service.GrantAsync(employee, server, "usr_a", ct).ConfigureAwait(false);
            await service.GrantAsync(employee, read, "usr_a", ct).ConfigureAwait(false);
            AssertEqual(3, (await service.ListGrantsAsync(Tenant, employee.Id, ct).ConfigureAwait(false)).Grants.Count, "granting again changes nothing");

            ToolServerLaunchSet set = await PlanAsync(db, employee, ToolServer.AdmiralHost, AgentRuntimeEnum.ClaudeCode, false).ConfigureAwait(false);
            AssertEqual("reader,writer", String.Join(",", set.Entries.Select(e => e.Name)), "not the ungranted one");
            AssertEqual(ToolServerLaunchSkipEnum.NeedsSecret, set.Skipped.Single().Reason);

            ToolServerLaunchSet shadow = await PlanAsync(db, employee, ToolServer.AdmiralHost, AgentRuntimeEnum.ClaudeCode, true).ConfigureAwait(false);
            AssertEqual("reader", String.Join(",", shadow.Entries.Select(e => e.Name)), "a shadow run only reads");
            AssertEqual(ToolServerLaunchSkipEnum.ShadowRun, shadow.Skipped.Single(s => s.Name == "writer").Reason);

            ToolServerLaunchSet harbor = await PlanAsync(db, employee, "hbr_other", AgentRuntimeEnum.ClaudeCode, false).ConfigureAwait(false);
            AssertEqual(0, harbor.Entries.Count);
            AssertTrue(harbor.Skipped.All(s => s.Reason == ToolServerLaunchSkipEnum.WrongHost));
            AssertEqual(0, (await PlanAsync(db, employee, ToolServer.AdmiralHost, AgentRuntimeEnum.Antigravity, false).ConfigureAwait(false)).Entries.Count, "a harness that takes none");

            await service.UpdateAsync(TestPeople.Elevated(), read, new ToolServerRequest { AllowedTools = new List<string> { "search" } }, ct).ConfigureAwait(false);
            AssertEqual(ToolServerLaunchSkipEnum.HarnessCannot, (await PlanAsync(db, employee, ToolServer.AdmiralHost, AgentRuntimeEnum.Cursor, false).ConfigureAwait(false)).Skipped.Single(s => s.Name == "reader").Reason, "Cursor cannot be kept to a tool list");
            AssertEqual("search", (await PlanAsync(db, employee, ToolServer.AdmiralHost, AgentRuntimeEnum.Codex, false).ConfigureAwait(false)).Entries.Single(e => e.Name == "reader").AllowedTools.Single());

            AssertTrue(await service.RevokeAsync(Tenant, employee.Id, writer.Id, ct).ConfigureAwait(false));
            AssertFalse(await service.RevokeAsync(Tenant, employee.Id, writer.Id, ct).ConfigureAwait(false), "once");
            AssertTrue(await service.DeleteAsync(Tenant, read.Id, ct).ConfigureAwait(false));
            AssertEqual("keyed", String.Join(",", (await service.ListGrantsAsync(Tenant, employee.Id, ct).ConfigureAwait(false)).Grants.Select(g => g.ToolServerName)), "a removed server takes its grants along");
        }

        private static async Task SecretsAsync(CancellationToken ct)
        {
            if (OperatingSystem.IsWindows()) return;
            string value = "it's $HOME \"" + SecretValue + "\"";
            foreach (AgentRuntimeEnum runtime in new[] { AgentRuntimeEnum.ClaudeCode, AgentRuntimeEnum.Codex, AgentRuntimeEnum.Gemini, AgentRuntimeEnum.Cursor, AgentRuntimeEnum.Mux, AgentRuntimeEnum.OpenCode, AgentRuntimeEnum.Pi })
            {
                CaptainThreadMcpPlanRequest request = SecretRequest(runtime, value);
                CaptainLaunchIsolationPlan plan = CaptainLaunchIsolationPlanner.Plan(request);
                AssertFalse(String.Join("\n", plan.ExtraArguments).Contains(SecretValue, StringComparison.Ordinal), runtime + ": an argument is visible to every process");
                AssertFalse(String.Join("\n", plan.FilesToWrite.Where(f => f.RelativeToWorkingDirectory).Select(f => f.Contents)).Contains(SecretValue, StringComparison.Ordinal), runtime + ": the workspace");
                foreach (KeyValuePair<string, string> variable in plan.EnvironmentOverrides)
                    AssertTrue(!variable.Value.Contains(SecretValue, StringComparison.Ordinal) || (runtime == AgentRuntimeEnum.Codex && variable.Key.StartsWith(ToolServerMcpConfig.CodexHeaderVariablePrefix, StringComparison.Ordinal)), runtime + ": variable " + variable.Key);
                AssertTrue(plan.FilesToWrite.Any(f => !f.RelativeToWorkingDirectory && f.Contents.Contains(SecretValue, StringComparison.Ordinal)), runtime + ": a private file holds it");
                if (runtime == AgentRuntimeEnum.Codex) AssertContains("shell_environment_policy.exclude=[\"" + ToolServerMcpConfig.CodexHeaderVariablePrefix + "*\"]", String.Join("\n", plan.ExtraArguments));
            }

            // The script starts the server as it was registered, whatever characters the value has.
            CaptainThreadMcpPlanRequest started = SecretRequest(AgentRuntimeEnum.Pi, value);
            CaptainLaunchIsolationPlan script = CaptainLaunchIsolationPlanner.Plan(started);
            IsolationConfigFile file = script.FilesToWrite.Single(f => f.RelativePath == "tool-keyed.sh");
            string path = Path.Combine(TestTemp.NewDirectory("toolstart"), file.RelativePath);
            await File.WriteAllTextAsync(path, file.Contents, ct).ConfigureAwait(false);
            System.Diagnostics.ProcessStartInfo info = new System.Diagnostics.ProcessStartInfo("/bin/sh") { RedirectStandardOutput = true, UseShellExecute = false };
            info.ArgumentList.Add(path);
            using System.Diagnostics.Process process = System.Diagnostics.Process.Start(info)!;
            AssertEqual(value + "|two words", await process.StandardOutput.ReadToEndAsync(ct).ConfigureAwait(false));
        }

        private static Task CodexExcludesAsync(CancellationToken ct)
        {
            foreach (string toml in new[] { "[shell_environment_policy]\ninherit = \"all\"\nexclude = [\"AWS_*\", 'AZURE_*']\n", "shell_environment_policy = { exclude = [\"AWS_*\", 'AZURE_*'] }\n" })
            {
                CaptainThreadMcpPlanRequest request = SecretRequest(AgentRuntimeEnum.Codex, SecretValue);
                // The shell line of the shared entry holds quotes, which a Windows start script refuses.
                request.ToolServers.Single(s => s.Name == "keyed").Arguments = new List<string> { "two words" };
                request.HostCodexConfigToml = toml;
                AssertContains("exclude=[\"" + ToolServerMcpConfig.CodexHeaderVariablePrefix + "*\", \"AWS_*\", 'AZURE_*']", String.Join("\n", CaptainLaunchIsolationPlanner.Plan(request).ExtraArguments));
            }

            return Task.CompletedTask;
        }

        private static Task SecretHeadersAsync(CancellationToken ct)
        {
            ToolServer stdio = new ToolServer { Transport = ToolServerTransportEnum.Stdio, Environment = new List<ToolServerSecretReference> { new ToolServerSecretReference { Name = "KEY", Secret = "sec_a" } } };
            ToolServer one = new ToolServer { Transport = ToolServerTransportEnum.Http, Headers = new List<ToolServerSecretReference> { new ToolServerSecretReference { Name = "X-Key", Secret = "sec_a" } } };
            ToolServer two = new ToolServer { Transport = ToolServerTransportEnum.Http, Headers = new List<ToolServerSecretReference> { new ToolServerSecretReference { Name = "X-Key", Secret = "sec_a" }, new ToolServerSecretReference { Name = "X-Other", Secret = "sec_b" } } };
            foreach (AgentRuntimeEnum runtime in new[] { AgentRuntimeEnum.ClaudeCode, AgentRuntimeEnum.Codex, AgentRuntimeEnum.Gemini, AgentRuntimeEnum.Cursor, AgentRuntimeEnum.Mux, AgentRuntimeEnum.OpenCode, AgentRuntimeEnum.Pi })
                AssertNull(ToolServerHarness.RefuseSecrets(runtime, stdio), runtime + " starts a stdio server with its secret");
            foreach (AgentRuntimeEnum runtime in new[] { AgentRuntimeEnum.ClaudeCode, AgentRuntimeEnum.Codex, AgentRuntimeEnum.Gemini })
                AssertNull(ToolServerHarness.RefuseSecrets(runtime, two), runtime.ToString());
            AssertNull(ToolServerHarness.RefuseSecrets(AgentRuntimeEnum.Mux, one));
            AssertContains("one header", ToolServerHarness.RefuseSecrets(AgentRuntimeEnum.Mux, two));
            foreach (AgentRuntimeEnum runtime in new[] { AgentRuntimeEnum.Cursor, AgentRuntimeEnum.OpenCode, AgentRuntimeEnum.Pi })
                AssertContains("Use a stdio server", ToolServerHarness.RefuseSecrets(runtime, one));
            return Task.CompletedTask;
        }

        private static async Task HarborFillsAsync(CancellationToken ct)
        {
            Armada.Core.Harbor.HarborLaunchRequest request = new Armada.Core.Harbor.HarborLaunchRequest
            {
                ToolServers = new List<ToolServerLaunchEntry> { new ToolServerLaunchEntry { ToolServerId = "tls_a", Name = "good" }, new ToolServerLaunchEntry { ToolServerId = "tls_b", Name = "lost" }, new ToolServerLaunchEntry { ToolServerId = "tls_c", Name = "plain" } },
                Secrets = new List<Armada.Core.Harbor.HarborSecret>
                {
                    new Armada.Core.Harbor.HarborSecret { GrantId = "sgr_a", TenantId = Tenant, RunId = "msn_fill", Name = "a", VariableName = "KEY", ToolServerId = "tls_a", Value = SecretValue },
                    new Armada.Core.Harbor.HarborSecret { GrantId = "sgr_b", TenantId = Tenant, RunId = "msn_fill", Name = "b", VariableName = "KEY", ToolServerId = "tls_b", Reference = new Armada.Core.Models.SecretReference { Name = "b", HarborId = "hbr_a" } }
                }
            };
            string sent = Armada.Core.Harbor.HarborProtocol.Serialize(request);
            AssertContains("tls_a", sent);
            await using Armada.Core.Services.Secrets.SecretRunMaterial material = await new Armada.Core.Services.Secrets.SecretMaterialBuilder(null, TestTemp.NewDirectory("harbor-servers")).ReceiveAsync(request.Secrets, ct).ConfigureAwait(false);
            AssertEqual(0, material.Environment.Count, "the run itself gets neither");
            List<string> notes = new List<string>();
            List<ToolServerLaunchEntry> ready = Armada.Runtimes.HarborToolServers.Ready(request, material, notes.Add);
            AssertEqual("good,plain", String.Join(",", ready.Select(e => e.Name)));
            AssertEqual(SecretValue, ready[0].SecretEnvironment["KEY"]);
            AssertTrue(notes.Any(n => n.Contains("lost left out", StringComparison.Ordinal)), String.Join("; ", notes));
            AssertFalse(String.Join("\n", notes).Contains(SecretValue, StringComparison.Ordinal));
            request.Secrets = null;
            AssertFalse(Armada.Core.Harbor.HarborProtocol.Serialize(request).Contains(SecretValue, StringComparison.Ordinal), "a server's description has no place for a value");
        }

        private static CaptainThreadMcpPlanRequest SecretRequest(AgentRuntimeEnum runtime, string value)
        {
            ToolServerLaunchEntry keyed = new ToolServerLaunchEntry { Name = "keyed", Transport = ToolServerTransportEnum.Stdio, Command = "/bin/sh", Arguments = new List<string> { "-c", "printf '%s|%s' \"$KEY\" \"$0\"", "two words" } };
            keyed.SecretEnvironment["KEY"] = value;
            CaptainThreadMcpPlanRequest request = new CaptainThreadMcpPlanRequest
            {
                Runtime = runtime, McpPort = 7999, SessionToken = "tok_run", ScopedConfigDirectory = Path.Combine(TestTemp.NewDirectory("toolscope"), "run"), WorkingDirectory = TestTemp.NewDirectory("toolwork"),
                ToolServers = new List<ToolServerLaunchEntry> { keyed }
            };
            if (runtime == AgentRuntimeEnum.Codex || runtime == AgentRuntimeEnum.Mux)
            {
                ToolServerLaunchEntry remote = new ToolServerLaunchEntry { Name = "remote", Transport = ToolServerTransportEnum.Http, Url = "https://tools.example.com/mcp" };
                remote.SecretHeaders["X-Key"] = SecretValue;
                request.ToolServers.Add(remote);
            }

            return request;
        }

        private static Task PromptAsync(CancellationToken ct)
        {
            AssertEqual(String.Empty, ToolServerLaunchPlanner.PromptSection(new List<ToolServerLaunchEntry>()));
            string section = ToolServerLaunchPlanner.PromptSection(Entries());
            AssertContains("untrusted", section);
            AssertContains("- docs (ReadOnly), tools: find", section);
            AssertContains("- local (Writes)", section);
            return Task.CompletedTask;
        }

        private static Task ConfigAsync(AgentRuntimeEnum runtime)
        {
            string work = TestTemp.NewDirectory("toolwork");
            CaptainThreadMcpPlanRequest request = new CaptainThreadMcpPlanRequest
            {
                Runtime = runtime,
                McpPort = 7999,
                ScopedConfigDirectory = Path.Combine(TestTemp.NewDirectory("toolscope"), "run"),
                WorkingDirectory = work,
                SessionToken = "tok_run",
                ToolServers = Entries()
            };
            CaptainLaunchIsolationPlan with = CaptainLaunchIsolationPlanner.Plan(request);
            string all = Text(with);
            AssertContains("docs", all);
            AssertContains("tools.example.com", all);
            AssertContains("local", all);
            AssertContains("local-tool-server", all);
            foreach (IsolationConfigFile file in with.FilesToWrite)
                AssertTrue(!file.RelativeToWorkingDirectory || file.RemoveAfterExit, file.RelativePath + " goes with the run");
            switch (runtime)
            {
                case AgentRuntimeEnum.ClaudeCode:
                    AssertContains("mcp__docs__erase", with.ExtraArguments[with.ExtraArguments.IndexOf("--disallowedTools") + 1]);
                    break;
                case AgentRuntimeEnum.Codex:
                    AssertContains("enabled_tools = [\"find\"]", all);
                    break;
                case AgentRuntimeEnum.Gemini:
                    AssertContains("includeTools", all);
                    break;
            }

            request.ToolServers = new List<ToolServerLaunchEntry>();
            string without = Text(CaptainLaunchIsolationPlanner.Plan(request));
            AssertFalse(without.Contains("local-tool-server", StringComparison.Ordinal), "a run without a grant names none");
            return Task.CompletedTask;
        }

        private static List<ToolServerLaunchEntry> Entries()
        {
            return new List<ToolServerLaunchEntry>
            {
                new ToolServerLaunchEntry { Name = "docs", Transport = ToolServerTransportEnum.Http, Url = "https://tools.example.com/mcp", AllowedTools = new List<string> { "find" }, DeniedTools = new List<string> { "erase" } },
                new ToolServerLaunchEntry { Name = "local", Transport = ToolServerTransportEnum.Stdio, Command = "local-tool-server", Arguments = new List<string> { "--root", "/data \"x\"" }, EffectClass = ToolServerEffectClassEnum.Writes }
            };
        }

        private static string Text(CaptainLaunchIsolationPlan plan)
        {
            return String.Join("\n", plan.ExtraArguments) + "\n" + String.Join("\n", plan.EnvironmentOverrides.Values) + "\n" + String.Join("\n", plan.FilesToWrite.Select(f => f.Contents));
        }

        private static Task<ToolServerLaunchSet> PlanAsync(TestDatabase db, Employee employee, string host, AgentRuntimeEnum runtime, bool shadow)
        {
            return ToolServerLaunchPlanner.PlanAsync(db.Driver, Tenant, employee.Id, host, runtime, shadow);
        }

        private static async Task<string> RefusedAsync(Func<Task> act, string what)
        {
            try
            {
                await act().ConfigureAwait(false);
            }
            catch (ArgumentException ex)
            {
                return ex.Message;
            }

            throw new AssertionException(what + " was not refused");
        }

        private static SecretStore Vault(TestDatabase db)
        {
            return new SecretStore(db.Driver, new SecretProtector(new MasterKeyProvider(null, "vault", Path.Combine(TestTemp.NewDirectory("vault"), "master.key"))));
        }

        private static ToolServerRequest Stdio(string name)
        {
            return new ToolServerRequest { Name = name, Transport = ToolServerTransportEnum.Stdio, Command = "tool-server", Hosts = new List<string> { ToolServer.AdmiralHost }, EffectClass = ToolServerEffectClassEnum.ReadOnly };
        }

        private static ToolServerRequest Script(string name, string expectedToken)
        {
            ToolServerRequest request = Stdio(name);
            request.Command = "/bin/sh";
            request.Arguments = new List<string> { StdioToolServerScript.Write(expectedToken) };
            request.Environment = new List<ToolServerSecretReference> { new ToolServerSecretReference { Name = "TOOL_TOKEN", Secret = "key" } };
            return request;
        }

        private static ToolServerRequest Http(string name, string url)
        {
            return new ToolServerRequest { Name = name, Transport = ToolServerTransportEnum.Http, Url = url, Hosts = new List<string> { ToolServer.AdmiralHost }, EffectClass = ToolServerEffectClassEnum.ReadOnly };
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, caseId, displayName, body, tags: new List<string> { tag });
        }
    }
}
