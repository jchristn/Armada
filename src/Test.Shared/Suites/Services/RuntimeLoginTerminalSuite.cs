namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Hosting;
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
    /// Opening a login's sign-in terminal from the Admiral (ML-10 follow-up): <c>CanOpenTerminal</c> follows the login
    /// Harbor's <c>runtime-login-terminal</c> capability (not the checkout terminal capability), the
    /// <c>runtimeLoginOpenTerminal</c> message round-trips to the Harbor's launcher, and Admiral-host logins open a terminal
    /// only when the host allows it. Every launcher here is fake: no terminal is started and nothing touches a real home or
    /// login.
    /// </summary>
    public sealed class RuntimeLoginTerminalSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.RuntimeLoginTerminal";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("capability_declared_not_expected", "runtime-login-terminal is declared but not expected of every Harbor, and the message pair round-trips by wire type", TestTags.Positive, ct =>
            {
                AssertTrue(HarborCapabilityFlags.All.Contains(HarborCapabilityFlags.RuntimeLoginTerminal), "declared");
                AssertFalse(HarborCapabilityFlags.Advertised.Contains(HarborCapabilityFlags.RuntimeLoginTerminal), "a headless Harbor is current without it");

                HarborMessage request = new HarborRuntimeLoginOpenTerminalRequest { RequestId = "rlq_1", LoginId = "rlg_1", Name = "work@example.net", Mode = RuntimeLoginModeEnum.ConfigDirectory, ConfigDirectory = "/tmp/armada-terminal/work" };
                string json = JsonSerializer.Serialize(request);
                AssertContains("\"runtimeLoginOpenTerminal\"", json, "wire type");
                HarborRuntimeLoginOpenTerminalRequest? back = JsonSerializer.Deserialize<HarborMessage>(json) as HarborRuntimeLoginOpenTerminalRequest;
                AssertNotNull(back, "request type restored");
                AssertEqual("/tmp/armada-terminal/work", back!.ConfigDirectory);
                string reply = JsonSerializer.Serialize<HarborMessage>(back.CreateReply());
                AssertContains("\"runtimeLoginOpenTerminalResult\"", reply, "reply wire type");
                return Task.CompletedTask;
            }));

            cases.Add(Case("host_without_launcher_unsupported", "A host handler without a terminal launcher answers the request Unsupported", TestTags.Negative, async ct =>
            {
                using RuntimeLoginHostTestKit kit = new RuntimeLoginHostTestKit("armada-terminal-nolauncher");
                HarborRuntimeLoginReply reply = await kit.Operations.HandleAsync(new HarborRuntimeLoginOpenTerminalRequest { RequestId = "rlq_2", LoginId = "rlg_2", ConfigDirectory = kit.LoginDirectory("no-launcher") }, ct).ConfigureAwait(false);
                AssertFalse(reply.Success, "refused");
                AssertEqual(RuntimeLoginHostErrorEnum.Unsupported, reply.ErrorKind);
                AssertTrue(reply is HarborRuntimeLoginOpenTerminalResult, "typed reply");
            }));

            cases.Add(Case("harbor_capability_gates_terminal", "A Harbor that opens checkout terminals but lacks runtime-login-terminal reports CanOpenTerminal false and refuses; one that advertises it opens the sign-in terminal through its launcher", TestTags.EndToEnd, async ct =>
            {
                using RuntimeLoginHostTestKit kit = new RuntimeLoginHostTestKit("armada-terminal-harbor");
                kit.Install(AgentRuntimeEnum.ClaudeCode, "{\"loggedIn\": false}", "", 0);
                List<ShellLaunch> started = new List<ShellLaunch>();
                kit.Operations.TerminalLauncher = FakeLauncher(kit, started, null, null);

                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                LoggingModule logging = RuntimeLoginTestKit.QuietLogging();
                HarborConnectionManager manager = new HarborConnectionManager(new HarborService(testDb.Driver, logging), logging, null);
                RuntimeLoginOperationsFixture fixture = new RuntimeLoginOperationsFixture(testDb.Driver, new ScriptedRuntimeLoginHandler(), new RuntimeLoginSettings { ManagedRoot = kit.Platform.ManagedRoot }, manager);
                string tenant = await fixture.NewTenantAsync("terminal").ConfigureAwait(false);

                Harbor oldRow = await testDb.Driver.Harbors.CreateAsync(new Harbor { TenantId = tenant, Name = "Checkout terminals only" }, ct).ConfigureAwait(false);
                RuntimeLogin oldLogin = await fixture.Logins.CreateAsync(new RuntimeLogin { TenantId = tenant, Name = "personal@example.com", Runtime = AgentRuntimeEnum.ClaudeCode, HarborId = oldRow.Id, ConfigDirectory = kit.LoginDirectory("old-harbor") }, ct).ConfigureAwait(false);
                List<string> checkoutTerminals = new List<string> { "git", "ClaudeCode", HarborCapabilityFlags.RuntimeLogins, HarborProtocol.DockCapability, HarborProtocol.CheckoutCapability, HarborProtocol.OpenTerminalCapability };
                using (InProcessHarbor old = await InProcessHarbor.ConnectAsync(manager, oldRow.Id, tenant, null, new AgentRuntimeFactory(logging), checkoutTerminals, logging).ConfigureAwait(false))
                {
                    old.Client.RuntimeLoginHandler = kit.Operations;
                    AssertTrue(manager.OpensTerminals(oldRow.Id), "the Harbor opens checkout terminals");
                    RuntimeLoginSignIn oldSignIn = await fixture.Operations.GetSignInAsync(tenant, oldLogin.Id, ct).ConfigureAwait(false);
                    AssertFalse(oldSignIn.CanOpenTerminal, "a checkout terminal is not a sign-in terminal");
                    await AssertThrowsAsync<NotSupportedException>(() => fixture.Operations.OpenTerminalAsync(tenant, oldLogin.Id, ct), "refused without the capability").ConfigureAwait(false);
                    AssertEqual(0, started.Count, "nothing started");
                }

                Harbor row = await testDb.Driver.Harbors.CreateAsync(new Harbor { TenantId = tenant, Name = "Desktop" }, ct).ConfigureAwait(false);
                string directory = kit.LoginDirectory("desktop-login", false);
                RuntimeLogin login = await fixture.Logins.CreateAsync(new RuntimeLogin { TenantId = tenant, Name = "work@example.net", Runtime = AgentRuntimeEnum.ClaudeCode, HarborId = row.Id, ConfigDirectory = directory }, ct).ConfigureAwait(false);
                RuntimeLogin keyed = await fixture.Logins.CreateAsync(new RuntimeLogin { TenantId = tenant, Name = "keyed", Runtime = AgentRuntimeEnum.ClaudeCode, HarborId = row.Id, Mode = RuntimeLoginModeEnum.ApiKey, ConfigDirectory = kit.LoginDirectory("keyed") }, ct).ConfigureAwait(false);
                List<string> desktop = new List<string> { "git", "ClaudeCode", HarborCapabilityFlags.RuntimeLogins, HarborCapabilityFlags.RuntimeLoginTerminal };
                using (InProcessHarbor harbor = await InProcessHarbor.ConnectAsync(manager, row.Id, tenant, null, new AgentRuntimeFactory(logging), desktop, logging).ConfigureAwait(false))
                {
                    harbor.Client.RuntimeLoginHandler = kit.Operations;
                    RuntimeLoginSignIn signIn = await fixture.Operations.GetSignInAsync(tenant, login.Id, ct).ConfigureAwait(false);
                    AssertTrue(signIn.CanOpenTerminal, "the Harbor advertises runtime-login-terminal");

                    RuntimeLoginTerminalResult opened = await fixture.Operations.OpenTerminalAsync(tenant, login.Id, ct).ConfigureAwait(false);
                    AssertTrue(opened.Opened, opened.Message);
                    AssertNull(opened.Message, "no reason when opened");
                    AssertEqual(row.Id, opened.HarborId);
                    AssertEqual(login.Id, opened.LoginId);
                    AssertFalse(String.IsNullOrWhiteSpace(opened.Command), "the command is returned");
                    AssertEqual(1, started.Count, "one terminal launch");
                    AssertTrue(Directory.Exists(directory), "the sign-in terminal creates the login directory, as a sign-in does");
                    AssertEqual(0, fixture.Host.Probes, "nothing ran on the Admiral host");

                    kit.Operations.TerminalLauncher = FakeLauncher(kit, started, null, "No terminal program was found.");
                    RuntimeLoginTerminalResult failed = await fixture.Operations.OpenTerminalAsync(tenant, login.Id, ct).ConfigureAwait(false);
                    AssertFalse(failed.Opened, "the launch failed");
                    AssertContains("No terminal program was found.", failed.Message ?? "", "the host's reason");
                    AssertFalse(String.IsNullOrWhiteSpace(failed.Command), "the command to run by hand");

                    kit.Operations.TerminalLauncher = FakeLauncher(kit, started, "This Harbor has no desktop session.", null);
                    RuntimeLoginTerminalResult headless = await fixture.Operations.OpenTerminalAsync(tenant, login.Id, ct).ConfigureAwait(false);
                    AssertFalse(headless.Opened, "no desktop");
                    AssertContains("no desktop session", headless.Message ?? "");

                    RuntimeLoginSignIn keyedSignIn = await fixture.Operations.GetSignInAsync(tenant, keyed.Id, ct).ConfigureAwait(false);
                    AssertFalse(keyedSignIn.CanOpenTerminal, "an API-key login has nothing to sign in");
                    await AssertThrowsAsync<ArgumentException>(() => fixture.Operations.OpenTerminalAsync(tenant, keyed.Id, ct), "API-key login").ConfigureAwait(false);
                }

                await AssertThrowsAsync<InvalidOperationException>(() => fixture.Operations.OpenTerminalAsync(tenant, login.Id, ct), "a disconnected Harbor is unreachable").ConfigureAwait(false);
                await AssertThrowsAsync<KeyNotFoundException>(() => fixture.Operations.OpenTerminalAsync("ten_other", login.Id, ct), "another tenant").ConfigureAwait(false);
            }));

            cases.Add(Case("admiral_host_needs_permission", "An Admiral-host login reports CanOpenTerminal false and refuses by default; with the host's permission it opens through the local launcher", TestTags.Positive, async ct =>
            {
                using RuntimeLoginHostTestKit kit = new RuntimeLoginHostTestKit("armada-terminal-admiral");
                kit.Install(AgentRuntimeEnum.Codex, "Not logged in", "", 1);
                List<ShellLaunch> started = new List<ShellLaunch>();
                kit.Operations.TerminalLauncher = FakeLauncher(kit, started, null, null);
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                RuntimeLoginOperationsFixture fixture = new RuntimeLoginOperationsFixture(testDb.Driver, kit.Operations, new RuntimeLoginSettings { ManagedRoot = kit.Platform.ManagedRoot });
                string tenant = await fixture.NewTenantAsync("admiral-terminal").ConfigureAwait(false);
                RuntimeLogin login = await fixture.Logins.CreateAsync(new RuntimeLogin { TenantId = tenant, Name = "codex-a@example.com", Runtime = AgentRuntimeEnum.Codex, ConfigDirectory = kit.LoginDirectory("codex-a") }, ct).ConfigureAwait(false);

                RuntimeLoginSignIn signIn = await fixture.Operations.GetSignInAsync(tenant, login.Id, ct).ConfigureAwait(false);
                AssertFalse(signIn.CanOpenTerminal, "off by default on the Admiral host");
                await AssertThrowsAsync<NotSupportedException>(() => fixture.Operations.OpenTerminalAsync(tenant, login.Id, ct), "refused by default").ConfigureAwait(false);
                AssertEqual(0, started.Count, "nothing started");

                bool allowed = true;
                fixture.Operations.LocalOpensTerminals = () => allowed;
                AssertTrue((await fixture.Operations.GetSignInAsync(tenant, login.Id, ct).ConfigureAwait(false)).CanOpenTerminal, "allowed");
                RuntimeLoginTerminalResult opened = await fixture.Operations.OpenTerminalAsync(tenant, login.Id, ct).ConfigureAwait(false);
                AssertTrue(opened.Opened, opened.Message);
                AssertNull(opened.HarborId, "the Admiral host");
                AssertEqual(1, started.Count, "one terminal launch");

                allowed = false;
                AssertFalse((await fixture.Operations.GetSignInAsync(tenant, login.Id, ct).ConfigureAwait(false)).CanOpenTerminal, "read live");
                AssertThrows<ArgumentNullException>(() => fixture.Operations.LocalOpensTerminals = null!, "null refused");
            }));

            cases.Add(Case("settings_default_off", "RuntimeLogins.AdmiralOpensSignInTerminal defaults to false", TestTags.Positive, ct =>
            {
                AssertFalse(new RuntimeLoginSettings().AdmiralOpensSignInTerminal, "an Admiral opens no terminal unless allowed");
                return Task.CompletedTask;
            }));

            return new TestSuiteDescriptor(SuiteId, "Runtime Login Sign-in Terminal", cases);
        }

        #endregion

        #region Private-Methods

        private static RuntimeLoginTerminalLauncher FakeLauncher(RuntimeLoginHostTestKit kit, List<ShellLaunch> started, string? noDesktop, string? startError)
        {
            return new RuntimeLoginTerminalLauncher(kit.Operations, Path.Combine(kit.Root, "launchers"))
            {
                DesktopCheck = () => noDesktop,
                Starter = launches =>
                {
                    if (startError != null) return startError;
                    started.Add(launches.First());
                    return null;
                }
            };
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: caseId,
                displayName: displayName,
                executeAsync: body,
                tags: new List<string> { tag });
        }

        #endregion
    }
}
