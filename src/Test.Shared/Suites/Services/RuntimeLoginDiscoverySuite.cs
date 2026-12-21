namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Armada.Runtimes;
    using Armada.Runtimes.Logins;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Discovery, adoption and sign-in end to end at the service level (ML-3.4, ML-3.5), the equivalent of
    /// <c>E2E.RuntimeLoginDiscovery</c> until the REST routes exist: real host operations over a scratch home and managed
    /// root with fake harness CLIs, and the Admiral's <see cref="RuntimeLoginOperations"/> over a test database. Nothing
    /// touches a real login.
    /// </summary>
    public sealed class RuntimeLoginDiscoverySuite : IArmadaTestSuite
    {
        #region Private-Members

        private static readonly string _ClaudeSignedIn = "{\"loggedIn\": true, \"authMethod\": \"claude.ai\", \"email\": \"personal@example.com\", \"subscriptionType\": \"max\"}";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("host_candidates", "The host lists each installed harness's default login and each identifiable directory under the managed root, probed", TestTags.Positive, async ct =>
            {
                using RuntimeLoginHostTestKit kit = new RuntimeLoginHostTestKit("armada-discover-host");
                kit.Install(AgentRuntimeEnum.ClaudeCode, _ClaudeSignedIn, "", 0);
                string claude = kit.LoginDirectory("claude-a");
                RuntimeLoginHostTestKit.WriteFile(Path.Combine(claude, ".claude.json"), "{}");
                string codex = kit.LoginDirectory("codex-b");
                RuntimeLoginHostTestKit.WriteFile(Path.Combine(codex, "auth.json"), "{\"OPENAI_API_KEY\":\"synthetic\"}");
                string keyed = kit.LoginDirectory("claude-key");
                RuntimeLoginHostTestKit.WriteFile(Path.Combine(keyed, ".claude.json"), "{}");
                kit.Platform.WritePrivateFile(kit.Planner.ApiKeyFilePath(keyed), "sk-test-0002");
                kit.LoginDirectory("unrelated");

                List<RuntimeLoginCandidate> candidates = await kit.Operations.Discovery.DiscoverAsync(null, 0, ct).ConfigureAwait(false);
                RuntimeLoginCandidate? hostDefault = candidates.SingleOrDefault(c => c.Mode == RuntimeLoginModeEnum.HostDefault);
                AssertNotNull(hostDefault, "the installed harness's host default");
                AssertEqual(AgentRuntimeEnum.ClaudeCode, hostDefault!.Runtime, "only Claude Code is installed");
                AssertEqual(RuntimeLoginStatusEnum.SignedIn, hostDefault.Status);
                AssertEqual("personal@example.com", hostDefault.AccountEmail);

                AssertTrue(candidates.Any(c => c.Runtime == AgentRuntimeEnum.ClaudeCode && c.Mode == RuntimeLoginModeEnum.ConfigDirectory && c.ConfigDirectory == claude), "managed Claude directory");
                AssertTrue(candidates.Any(c => c.Runtime == AgentRuntimeEnum.Codex && c.ConfigDirectory == codex), "managed Codex directory");
                AssertTrue(candidates.Any(c => c.Runtime == AgentRuntimeEnum.ClaudeCode && c.Mode == RuntimeLoginModeEnum.ApiKey && c.ConfigDirectory == keyed), "API-key directory");
                AssertFalse(candidates.Any(c => c.ConfigDirectory != null && c.ConfigDirectory.EndsWith("unrelated", StringComparison.Ordinal)), "an unidentified directory is skipped");
                AssertEqual(4, candidates.Count);
            }));

            cases.Add(Case("discover_filters_tracked_and_adopts", "The Admiral removes tracked candidates; Adopt creates the login and verifies it; GetSignIn creates and records a managed directory", TestTags.Database, async ct =>
            {
                using RuntimeLoginHostTestKit kit = new RuntimeLoginHostTestKit("armada-discover-adopt");
                kit.Install(AgentRuntimeEnum.ClaudeCode, _ClaudeSignedIn, "", 0);
                string claude = kit.LoginDirectory("claude-a");
                RuntimeLoginHostTestKit.WriteFile(Path.Combine(claude, ".claude.json"), "{}");
                string codex = kit.LoginDirectory("codex-b");
                RuntimeLoginHostTestKit.WriteFile(Path.Combine(codex, "config.toml"), "");

                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                RuntimeLoginSettings settings = new RuntimeLoginSettings { ManagedRoot = kit.Platform.ManagedRoot };
                RuntimeLoginOperationsFixture fixture = new RuntimeLoginOperationsFixture(testDb.Driver, kit.Operations, settings);
                string tenant = await fixture.NewTenantAsync("discover").ConfigureAwait(false);

                // Paths compare by the host's case rules: case-insensitive on macOS and Windows.
                await fixture.Logins.CreateAsync(new RuntimeLogin { TenantId = tenant, Name = "Tracked codex", Runtime = AgentRuntimeEnum.Codex, ConfigDirectory = OperatingSystem.IsLinux() ? codex : codex.ToUpperInvariant() }, ct).ConfigureAwait(false);
                await fixture.Logins.CreateAsync(new RuntimeLogin { TenantId = tenant, Name = "Tracked default", Runtime = AgentRuntimeEnum.ClaudeCode, Mode = RuntimeLoginModeEnum.HostDefault }, ct).ConfigureAwait(false);

                List<RuntimeLoginCandidate> candidates = await fixture.Operations.DiscoverAsync(tenant, null, ct).ConfigureAwait(false);
                AssertEqual(1, candidates.Count, "only the untracked Claude directory is left");
                AssertEqual(claude, candidates[0].ConfigDirectory);
                AssertNull(candidates[0].HarborId, "the Admiral host");

                List<RuntimeLoginCandidate> otherTenant = await fixture.Operations.DiscoverAsync(await fixture.NewTenantAsync("discover-other").ConfigureAwait(false), null, ct).ConfigureAwait(false);
                AssertEqual(2, otherTenant.Count, "ML-13.7: another tenant's tracked directory is not offered; the host default still is");
                AssertFalse(otherTenant.Any(c => c.Runtime == AgentRuntimeEnum.Codex && c.Mode != RuntimeLoginModeEnum.HostDefault), "the other tenant's Codex directory is hidden");

                RuntimeLogin adopted = await fixture.Operations.AdoptAsync(tenant, new RuntimeLoginAdoptRequest
                {
                    Name = "personal@example.com",
                    Runtime = AgentRuntimeEnum.ClaudeCode,
                    Mode = RuntimeLoginModeEnum.ConfigDirectory,
                    ConfigDirectory = claude
                }, ct).ConfigureAwait(false);
                AssertEqual(tenant, adopted.TenantId);
                AssertEqual(claude, adopted.ConfigDirectory);
                AssertEqual(RuntimeLoginStatusEnum.SignedIn, adopted.Status, adopted.StatusDetail);
                AssertEqual("personal@example.com", adopted.AccountEmail);
                AssertEqual(RuntimeLoginPlatforms.CurrentPlatform(), adopted.HostPlatform);
                AssertEqual(0, (await fixture.Operations.DiscoverAsync(tenant, null, ct).ConfigureAwait(false)).Count, "nothing left to adopt");

                await AssertThrowsAsync<ArgumentException>(() => fixture.Operations.AdoptAsync(tenant, new RuntimeLoginAdoptRequest { Name = "", Runtime = AgentRuntimeEnum.Codex }, ct), "no name").ConfigureAwait(false);
                await AssertThrowsAsync<ArgumentException>(() => fixture.Operations.AdoptAsync(tenant, new RuntimeLoginAdoptRequest { Name = "x", Runtime = AgentRuntimeEnum.Codex, Mode = RuntimeLoginModeEnum.ConfigDirectory }, ct), "no directory").ConfigureAwait(false);
                await AssertThrowsAsync<ArgumentException>(() => fixture.Operations.AdoptAsync(tenant, new RuntimeLoginAdoptRequest { Name = "x", Runtime = AgentRuntimeEnum.Codex, HarborId = "hbr_missing" }, ct), "unknown Harbor").ConfigureAwait(false);

                RuntimeLogin fresh = await fixture.Logins.CreateAsync(new RuntimeLogin { TenantId = tenant, Name = "work@example.net", Runtime = AgentRuntimeEnum.ClaudeCode }, ct).ConfigureAwait(false);
                RuntimeLoginSignIn signIn = await fixture.Operations.GetSignInAsync(tenant, fresh.Id, ct).ConfigureAwait(false);
                string expected = Path.Combine(kit.Platform.ManagedRoot, fresh.Id);
                AssertEqual(expected, signIn.ConfigDirectory);
                AssertFalse(Directory.Exists(expected), "showing sign-in commands creates nothing on the host (UX2-T20)");
                AssertTrue(signIn.Commands.Count >= 2, "a command per shell");
                AssertContains(OperatingSystem.IsWindows() ? "--email 'work@example.net'" : "--email work@example.net", signIn.Commands[0].Command, "the first command on Windows is PowerShell, where the address is quoted");
                AssertFalse(signIn.CanOpenTerminal, "the Admiral host has no Harbor terminal");
                RuntimeLogin? stored = await fixture.Logins.ReadAsync(tenant, fresh.Id, ct).ConfigureAwait(false);
                AssertEqual(expected, stored!.ConfigDirectory, "the directory is recorded on the login");
            }));

            cases.Add(Case("import_through_operations", "ImportAsync copies on the host, then verifies; a busy host lease surfaces as RuntimeLoginBusyException and an OS-store sign-in as NotSupportedException", TestTags.Database, async ct =>
            {
                using RuntimeLoginHostTestKit kit = new RuntimeLoginHostTestKit("armada-discover-import");
                kit.Install(AgentRuntimeEnum.ClaudeCode, _ClaudeSignedIn, "", 0);
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                RuntimeLoginOperationsFixture fixture = new RuntimeLoginOperationsFixture(testDb.Driver, kit.Operations, new RuntimeLoginSettings { ManagedRoot = kit.Platform.ManagedRoot });
                string tenant = await fixture.NewTenantAsync("import").ConfigureAwait(false);
                string directory = kit.LoginDirectory("claude-import");
                RuntimeLogin login = await fixture.Logins.CreateAsync(new RuntimeLogin { TenantId = tenant, Name = "Imported", Runtime = AgentRuntimeEnum.ClaudeCode, ConfigDirectory = directory }, ct).ConfigureAwait(false);
                string source = RuntimeLoginHostTestKit.WriteFile(Path.Combine(kit.Root, "export", "credentials.json"), "{\"claudeAiOauth\":{\"accessToken\":\"synthetic-access\",\"refreshToken\":\"synthetic-refresh\",\"expiresAt\":1900000000000}}");

                RuntimeLogin imported = await fixture.Operations.ImportAsync(tenant, login.Id, new RuntimeLoginImportRequest { Source = RuntimeLoginImportSourceEnum.CredentialFile, Path = source }, ct).ConfigureAwait(false);
                AssertTrue(File.Exists(Path.Combine(directory, ".credentials.json")));
                AssertEqual(RuntimeLoginStatusEnum.SignedIn, imported.Status, "verified after import");
                AssertFalse((imported.StatusDetail ?? "").Contains("synthetic", StringComparison.Ordinal), "no token in the login");

                using (await kit.Leases.AcquireSharedAsync(login.Id, ct).ConfigureAwait(false))
                {
                    await AssertThrowsAsync<RuntimeLoginBusyException>(() => fixture.Operations.ImportAsync(tenant, login.Id, new RuntimeLoginImportRequest { Source = RuntimeLoginImportSourceEnum.CredentialFile, Path = source }, ct), "busy on the host").ConfigureAwait(false);
                }

                RuntimeLogin codex = await fixture.Logins.CreateAsync(new RuntimeLogin { TenantId = tenant, Name = "Codex", Runtime = AgentRuntimeEnum.Codex, ConfigDirectory = kit.LoginDirectory("codex-import") }, ct).ConfigureAwait(false);
                await AssertThrowsAsync<NotSupportedException>(() => fixture.Operations.ImportAsync(tenant, codex.Id, new RuntimeLoginImportRequest(), ct), "sign in instead").ConfigureAwait(false);
            }));

            cases.Add(Case("harbor_round_trip", "A Harbor login is verified, signed in and discovered on the Harbor over the runtimeLogin messages; a Harbor without a handler answers Unsupported", TestTags.EndToEnd, async ct =>
            {
                using RuntimeLoginHostTestKit kit = new RuntimeLoginHostTestKit("armada-discover-harbor");
                kit.Install(AgentRuntimeEnum.ClaudeCode, _ClaudeSignedIn, "", 0);
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                LoggingModule logging = RuntimeLoginTestKit.QuietLogging();
                HarborConnectionManager manager = new HarborConnectionManager(new HarborService(testDb.Driver, logging), logging, null);
                RuntimeLoginOperationsFixture fixture = new RuntimeLoginOperationsFixture(testDb.Driver, new ScriptedRuntimeLoginHandler(), new RuntimeLoginSettings { ManagedRoot = kit.Platform.ManagedRoot }, manager);
                string tenant = await fixture.NewTenantAsync("harbor").ConfigureAwait(false);
                Harbor row = await testDb.Driver.Harbors.CreateAsync(new Harbor { TenantId = tenant, Name = "Laptop" }, ct).ConfigureAwait(false);
                RuntimeLogin login = await fixture.Logins.CreateAsync(new RuntimeLogin { TenantId = tenant, Name = "personal@example.com", Runtime = AgentRuntimeEnum.ClaudeCode, HarborId = row.Id }, ct).ConfigureAwait(false);

                using InProcessHarbor harbor = await InProcessHarbor.ConnectAsync(manager, row.Id, tenant, null, new AgentRuntimeFactory(logging), new List<string> { "git", "ClaudeCode", HarborCapabilityFlags.RuntimeLogins }, logging).ConfigureAwait(false);
                RuntimeLogin unsupported = await fixture.Operations.VerifyAsync(tenant, login.Id, ct).ConfigureAwait(false);
                AssertEqual(RuntimeLoginStatusEnum.Error, unsupported.Status, "no handler on the Harbor");
                AssertContains("cannot run runtime login operations", unsupported.StatusDetail ?? "");

                harbor.Client.RuntimeLoginHandler = kit.Operations;
                RuntimeLoginSignIn signIn = await fixture.Operations.GetSignInAsync(tenant, login.Id, ct).ConfigureAwait(false);
                AssertEqual(Path.Combine(kit.Platform.ManagedRoot, login.Id), signIn.ConfigDirectory, "assigned on the Harbor host");
                AssertFalse(Directory.Exists(signIn.ConfigDirectory!), "showing sign-in commands creates nothing on the Harbor host (UX2-T20)");
                AssertEqual(RuntimeLoginPlatforms.CurrentPlatform(), signIn.HostPlatform);
                // The operator runs the sign-in command, which creates the directory owner-only.
                kit.Platform.CreatePrivateDirectory(signIn.ConfigDirectory!);
                RuntimeLogin verified = await fixture.Operations.VerifyAsync(tenant, login.Id, ct).ConfigureAwait(false);
                AssertEqual(RuntimeLoginStatusEnum.SignedIn, verified.Status, verified.StatusDetail);
                AssertEqual("personal@example.com", verified.AccountEmail);
                AssertEqual(0, fixture.Host.Probes, "nothing ran on the Admiral host");

                List<RuntimeLoginCandidate> candidates = await fixture.Operations.DiscoverAsync(tenant, row.Id, ct).ConfigureAwait(false);
                AssertTrue(candidates.All(c => c.HarborId == row.Id), "candidates name the Harbor");
                AssertTrue(candidates.Any(c => c.Mode == RuntimeLoginModeEnum.HostDefault && c.Runtime == AgentRuntimeEnum.ClaudeCode), "the Harbor's host default");
                AssertFalse(candidates.Any(c => c.ConfigDirectory == signIn.ConfigDirectory), "the tracked login is not offered");
            }));

            return new TestSuiteDescriptor(
                suiteId: "Services.RuntimeLoginDiscovery",
                displayName: "Runtime Login Discovery",
                cases: cases);
        }

        #endregion

        #region Private-Methods

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(
                suiteId: "Services.RuntimeLoginDiscovery",
                caseId: caseId,
                displayName: displayName,
                executeAsync: body,
                tags: new List<string> { tag });
        }

        #endregion
    }
}
