namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.IO;
    using System.Security.Cryptography;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Runtimes.Interfaces;
    using Armada.Runtimes.Logins;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// ML-2.16 Services.ClaudeKeychainBridge: a Claude Code login directory's scoped macOS Keychain item and its
    /// .credentials.json stay in step. The Keychain item wins while it can sign in and is at least as fresh; the file is
    /// restored only at launch and only over a missing, blanked or older item; an unreadable Keychain changes nothing and
    /// stops the launch; logins never cross; a second launch on the same login skips the restore. Every case uses an
    /// in-memory Keychain and temp directories, so it runs the same on Windows, macOS and Linux and never touches the real
    /// Keychain or ~/.claude.
    /// </summary>
    public sealed class ClaudeKeychainBridgeSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.ClaudeKeychainBridge";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            Add(cases, "refreshed_keychain_login_is_kept", "A login a session refreshed in the Keychain is saved to the file, never replaced by the older file", async token =>
            {
                using LoginTestDirectory root = new LoginTestDirectory();
                string directory = root.Login("work");
                FakeClaudeKeychain keychain = new FakeClaudeKeychain();
                LoginTestDirectory.WriteFile(directory, LoginTestDirectory.Claude("stale", 1000));
                keychain.Items[ClaudeCredentialStore.ServiceName(directory)] = LoginTestDirectory.Claude("refreshed", 2000);
                await new ClaudeKeychainBridge(keychain).SynchronizeAsync(directory, true, token).ConfigureAwait(false);
                AssertEqual(0, keychain.Writes, "a launch never replaces a refreshed Keychain login");
                AssertEqual(LoginTestDirectory.Claude("refreshed", 2000), keychain.Items[ClaudeCredentialStore.ServiceName(directory)]);
                AssertEqual(LoginTestDirectory.Claude("refreshed", 2000), LoginTestDirectory.ReadFile(directory), "the refreshed login is saved to the login's file");
            });

            Add(cases, "linked_credential_file_is_not_read", "ML-13.7: a .credentials.json that is a symbolic link to another account's file is not read, so it is never restored to the Keychain or renewed (where the host can create a link)", async token =>
            {
                using LoginTestDirectory root = new LoginTestDirectory();
                string directory = root.Login("work");
                string other = root.Login("other");
                LoginTestDirectory.WriteFile(other, LoginTestDirectory.Claude("someone-else", 1000));
                try
                {
                    File.CreateSymbolicLink(Path.Combine(directory, ClaudeCredentialStore.CredentialFileName), Path.Combine(other, ClaudeCredentialStore.CredentialFileName));
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    return;
                }

                AssertNull(await ClaudeCredentialStore.ReadFileAsync(directory, token).ConfigureAwait(false), "the linked file is not read");
                FakeClaudeKeychain keychain = new FakeClaudeKeychain();
                await new ClaudeKeychainBridge(keychain).SynchronizeAsync(directory, true, token).ConfigureAwait(false);
                AssertFalse(keychain.Items.ContainsKey(ClaudeCredentialStore.ServiceName(directory)), "nothing from the other account reaches this login's Keychain item");
            });

            Add(cases, "missing_keychain_login_is_restored", "A launch restores the saved login when the Keychain item is missing", async token =>
            {
                using LoginTestDirectory root = new LoginTestDirectory();
                string directory = root.Login("work");
                FakeClaudeKeychain keychain = new FakeClaudeKeychain();
                LoginTestDirectory.WriteFile(directory, LoginTestDirectory.Claude("saved", 1000));
                await new ClaudeKeychainBridge(keychain).SynchronizeAsync(directory, true, token).ConfigureAwait(false);
                AssertEqual(LoginTestDirectory.Claude("saved", 1000), keychain.Items[ClaudeCredentialStore.ServiceName(directory)], "the saved login was restored");
            });

            Add(cases, "cleared_keychain_login_is_restored_only_at_launch", "A blanked Keychain item never overwrites a usable file; exit leaves it, launch restores it", async token =>
            {
                using LoginTestDirectory root = new LoginTestDirectory();
                string directory = root.Login("work");
                FakeClaudeKeychain keychain = new FakeClaudeKeychain();
                string cleared = "{\"claudeAiOauth\":{\"accessToken\":\"\",\"refreshToken\":\"\",\"expiresAt\":0}}";
                LoginTestDirectory.WriteFile(directory, LoginTestDirectory.Claude("saved", 1000));
                keychain.Items[ClaudeCredentialStore.ServiceName(directory)] = cleared;
                ClaudeKeychainBridge bridge = new ClaudeKeychainBridge(keychain);
                await bridge.SynchronizeAsync(directory, false, token).ConfigureAwait(false);
                AssertEqual(LoginTestDirectory.Claude("saved", 1000), LoginTestDirectory.ReadFile(directory), "exit never saves a cleared login");
                AssertEqual(0, keychain.Writes, "exit never writes the Keychain");
                await bridge.SynchronizeAsync(directory, true, token).ConfigureAwait(false);
                AssertEqual(LoginTestDirectory.Claude("saved", 1000), keychain.Items[ClaudeCredentialStore.ServiceName(directory)], "launch restores over a cleared item");
            });

            Add(cases, "newer_saved_login_is_restored_only_at_launch", "A newer file replaces an older Keychain item at launch, never at exit", async token =>
            {
                using LoginTestDirectory root = new LoginTestDirectory();
                string directory = root.Login("work");
                FakeClaudeKeychain keychain = new FakeClaudeKeychain();
                LoginTestDirectory.WriteFile(directory, LoginTestDirectory.Claude("newer", 3000));
                keychain.Items[ClaudeCredentialStore.ServiceName(directory)] = LoginTestDirectory.Claude("older", 2000);
                ClaudeKeychainBridge bridge = new ClaudeKeychainBridge(keychain);
                await bridge.SynchronizeAsync(directory, false, token).ConfigureAwait(false);
                AssertEqual(0, keychain.Writes, "exit never writes the Keychain");
                AssertEqual(LoginTestDirectory.Claude("newer", 3000), LoginTestDirectory.ReadFile(directory), "exit never replaces a newer file");
                await bridge.SynchronizeAsync(directory, true, token).ConfigureAwait(false);
                AssertEqual(LoginTestDirectory.Claude("newer", 3000), keychain.Items[ClaudeCredentialStore.ServiceName(directory)], "launch restores the newer file");
            });

            Add(cases, "no_login_writes_nothing", "Synchronizing an empty login directory writes neither copy", async token =>
            {
                using LoginTestDirectory root = new LoginTestDirectory();
                string directory = root.Login("empty");
                FakeClaudeKeychain keychain = new FakeClaudeKeychain();
                await new ClaudeKeychainBridge(keychain).SynchronizeAsync(directory, true, token).ConfigureAwait(false);
                AssertEqual(0, keychain.Writes);
                AssertNull(LoginTestDirectory.ReadFile(directory), "no file was invented");
            });

            Add(cases, "unreadable_keychain_keeps_both_copies_and_stops_the_launch", "A locked Keychain throws and changes neither copy; a launch on it is refused", async token =>
            {
                using LoginTestDirectory root = new LoginTestDirectory();
                string directory = root.Login("work");
                FakeClaudeKeychain keychain = new FakeClaudeKeychain();
                keychain.Items[ClaudeCredentialStore.ServiceName(directory)] = LoginTestDirectory.Claude("live", 2000);
                LoginTestDirectory.WriteFile(directory, LoginTestDirectory.Claude("saved", 1000));
                keychain.Locked = true;
                ClaudeKeychainBridge bridge = new ClaudeKeychainBridge(keychain);
                await AssertThrowsAsync<InvalidOperationException>(() => bridge.SynchronizeAsync(directory, true, token), "an unreadable Keychain is an error").ConfigureAwait(false);
                await AssertThrowsAsync<InvalidOperationException>(async () => await bridge.BeginLaunchAsync(directory, token).ConfigureAwait(false), "a launch on an unreadable Keychain is refused").ConfigureAwait(false);
                AssertEqual(0, keychain.Writes);
                AssertEqual(LoginTestDirectory.Claude("saved", 1000), LoginTestDirectory.ReadFile(directory), "the file is unchanged");
                AssertEqual(0, bridge.ActiveLaunches(directory), "a refused launch is not counted");
            });

            Add(cases, "accounts_synchronize_independently", "Two logins never cross: each directory has its own scoped item", async token =>
            {
                using LoginTestDirectory root = new LoginTestDirectory();
                string first = root.Login("first");
                string second = root.Login("second");
                FakeClaudeKeychain keychain = new FakeClaudeKeychain();
                ClaudeKeychainBridge bridge = new ClaudeKeychainBridge(keychain);
                LoginTestDirectory.WriteFile(first, LoginTestDirectory.Claude("first-saved", 1000));
                LoginTestDirectory.WriteFile(second, LoginTestDirectory.Claude("second-saved", 1000));
                await bridge.SynchronizeAsync(first, true, token).ConfigureAwait(false);
                await bridge.SynchronizeAsync(second, true, token).ConfigureAwait(false);
                keychain.Items[ClaudeCredentialStore.ServiceName(first)] = LoginTestDirectory.Claude("first-refreshed", 2000);
                await bridge.SynchronizeAsync(first, false, token).ConfigureAwait(false);
                await bridge.SynchronizeAsync(second, true, token).ConfigureAwait(false);
                AssertEqual(LoginTestDirectory.Claude("first-refreshed", 2000), LoginTestDirectory.ReadFile(first));
                AssertEqual(LoginTestDirectory.Claude("second-saved", 1000), LoginTestDirectory.ReadFile(second));
                AssertEqual(LoginTestDirectory.Claude("second-saved", 1000), keychain.Items[ClaudeCredentialStore.ServiceName(second)]);
                AssertNotEqual(ClaudeCredentialStore.ServiceName(first), ClaudeCredentialStore.ServiceName(second), "distinct directories have distinct items");
            });

            Add(cases, "usage_prefers_the_usable_login", "The freshest usable copy is chosen; blanked, malformed and missing logins are unusable", token =>
            {
                ClaudeStoredLogin? fromFile = ClaudeCredentialStore.Freshest(null, LoginTestDirectory.Claude("saved", 1000));
                AssertNotNull(fromFile);
                AssertEqual((long?)1000, fromFile.Freshness);
                AssertFalse(fromFile.FromKeychain);
                ClaudeStoredLogin? tie = ClaudeCredentialStore.Freshest(LoginTestDirectory.Claude("live", 1000), LoginTestDirectory.Claude("saved", 1000));
                AssertTrue(tie!.FromKeychain, "the Keychain copy wins a tie");
                ClaudeStoredLogin? newerFile = ClaudeCredentialStore.Freshest(LoginTestDirectory.Claude("live", 1000), LoginTestDirectory.Claude("saved", 5000));
                AssertFalse(newerFile!.FromKeychain, "a newer file wins");
                AssertNull(ClaudeCredentialStore.Freshness("{\"claudeAiOauth\":{\"accessToken\":\"\",\"refreshToken\":\"\",\"expiresAt\":5}}"), "a blanked login is unusable");
                AssertNull(ClaudeCredentialStore.Freshness("not json"), "malformed text is unusable");
                AssertNull(ClaudeCredentialStore.Freshness(null), "a missing login is unusable");
                AssertEqual((long?)0, ClaudeCredentialStore.Freshness("{\"claudeAiOauth\":{\"accessToken\":\"a\",\"refreshToken\":\"r\"}}"), "a login without expiresAt is usable with freshness 0");
                return Task.CompletedTask;
            });

            Add(cases, "service_name_is_scoped_by_the_normalized_directory", "Default item for no directory; otherwise the prefix plus 8 lowercase hex of SHA-256 over the NFC directory", token =>
            {
                AssertEqual("Claude Code-credentials", ClaudeCredentialStore.ServiceName(null));
                string directory = "/tmp/armada-logins/café";
                string expected = "Claude Code-credentials-" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(directory))).ToLowerInvariant().Substring(0, 8);
                AssertEqual(expected, ClaudeCredentialStore.ServiceName(directory));
                AssertEqual(expected, ClaudeCredentialStore.ServiceName("/tmp/armada-logins/café"), "a decomposed directory hashes as its NFC form");
                return Task.CompletedTask;
            });

            Add(cases, "second_launch_on_a_login_skips_the_restore", "A launch while another mission on the login runs does not touch the Keychain; exits save a refreshed login", async token =>
            {
                using LoginTestDirectory root = new LoginTestDirectory();
                string directory = root.Login("shared");
                FakeClaudeKeychain keychain = new FakeClaudeKeychain();
                ClaudeKeychainBridge bridge = new ClaudeKeychainBridge(keychain);
                LoginTestDirectory.WriteFile(directory, LoginTestDirectory.Claude("saved", 1000));
                ClaudeKeychainLaunch first = await bridge.BeginLaunchAsync(directory, token).ConfigureAwait(false);
                AssertTrue(first.Synchronized, "the first launch synchronizes");
                AssertEqual(1, keychain.Writes, "the first launch restored the login");
                // The running session refreshed its login; a second mission starts while it runs.
                keychain.Items[ClaudeCredentialStore.ServiceName(directory)] = LoginTestDirectory.Claude("refreshed", 2000);
                LoginTestDirectory.WriteFile(directory, LoginTestDirectory.Claude("saved", 1000));
                ClaudeKeychainLaunch second = await bridge.BeginLaunchAsync(directory, token).ConfigureAwait(false);
                AssertFalse(second.Synchronized, "a second launch on a running login is skipped");
                AssertEqual(2, bridge.ActiveLaunches(directory));
                await first.EndAsync(token).ConfigureAwait(false);
                await first.EndAsync(token).ConfigureAwait(false);
                AssertEqual(1, bridge.ActiveLaunches(directory), "ending a launch twice counts once");
                AssertEqual(LoginTestDirectory.Claude("refreshed", 2000), LoginTestDirectory.ReadFile(directory), "exit saved the refreshed login");
                await second.EndAsync(token).ConfigureAwait(false);
                AssertEqual(0, bridge.ActiveLaunches(directory));
                AssertEqual(1, keychain.Writes, "no launch or exit wrote the Keychain again");
            });

            Add(cases, "no_keychain_is_a_no_op", "A bridge without a Keychain (every OS other than macOS) changes nothing", async token =>
            {
                using LoginTestDirectory root = new LoginTestDirectory();
                string directory = root.Login("work");
                ClaudeKeychainBridge bridge = new ClaudeKeychainBridge(null);
                AssertFalse(bridge.Enabled);
                await bridge.SynchronizeAsync(directory, true, token).ConfigureAwait(false);
                ClaudeKeychainLaunch launch = await bridge.BeginLaunchAsync(directory, token).ConfigureAwait(false);
                await launch.EndAsync(token).ConfigureAwait(false);
                await bridge.DeleteScopedAsync(directory, token).ConfigureAwait(false);
                AssertNull(LoginTestDirectory.ReadFile(directory));
                AssertEqual(OperatingSystem.IsMacOS(), ClaudeKeychainBridge.Default.Enabled, "the process-wide bridge uses the Keychain only on macOS");
            });

            Add(cases, "deleting_a_login_removes_only_its_scoped_item", "Delete removes the login's scoped item and leaves the default login alone", async token =>
            {
                using LoginTestDirectory root = new LoginTestDirectory();
                string directory = root.Login("work");
                FakeClaudeKeychain keychain = new FakeClaudeKeychain();
                keychain.Items[ClaudeCredentialStore.DefaultServiceName] = LoginTestDirectory.Claude("default", 1000);
                keychain.Items[ClaudeCredentialStore.ServiceName(directory)] = LoginTestDirectory.Claude("scoped", 1000);
                await new ClaudeKeychainBridge(keychain).DeleteScopedAsync(directory, token).ConfigureAwait(false);
                AssertFalse(keychain.Items.ContainsKey(ClaudeCredentialStore.ServiceName(directory)), "the scoped item is gone");
                AssertTrue(keychain.Items.ContainsKey(ClaudeCredentialStore.DefaultServiceName), "the default login is untouched");
            });

            Add(cases, "claude_runtime_bridges_only_bound_launches", "ClaudeCodeRuntime synchronizes at launch only for a launch bound to a subscription login whose CLAUDE_CONFIG_DIR is the login directory", async token =>
            {
                using LoginTestDirectory root = new LoginTestDirectory();
                string directory = root.Login("bound");
                FakeClaudeKeychain keychain = new FakeClaudeKeychain();
                LoginTestDirectory.WriteFile(directory, LoginTestDirectory.Claude("saved", 1000));
                LoggingModule logging = new LoggingModule();
                logging.Settings.EnableConsole = false;
                CredentialSessionClaudeRuntime runtime = new CredentialSessionClaudeRuntime(logging) { KeychainBridge = new ClaudeKeychainBridge(keychain) };
                ProcessStartInfo info = new ProcessStartInfo("claude");
                info.Environment["CLAUDE_CONFIG_DIR"] = directory;
                AssertNull(await runtime.BeginAsync(info, new Captain("unbound"), new RuntimeLoginLaunchPlan(), token).ConfigureAwait(false), "a host default launch is never bridged");
                AssertEqual(0, keychain.Writes);
                Captain bound = new Captain("bound") { LoginId = "rlg_bridge_test" };
                RuntimeLoginLaunchPlan plan = new RuntimeLoginLaunchPlan { LoginId = "rlg_bridge_test", Mode = RuntimeLoginModeEnum.ConfigDirectory, ConfigDirectory = directory };
                IRuntimeCredentialSession? session = await runtime.BeginAsync(info, bound, plan, token).ConfigureAwait(false);
                AssertNotNull(session, "a bound launch is bridged");
                AssertEqual(LoginTestDirectory.Claude("saved", 1000), keychain.Items[ClaudeCredentialStore.ServiceName(directory)], "the login was restored before launch");
                await session!.EndAsync(token).ConfigureAwait(false);
                RuntimeLoginLaunchPlan apiKey = new RuntimeLoginLaunchPlan { LoginId = "rlg_bridge_test", Mode = RuntimeLoginModeEnum.ApiKey, ConfigDirectory = directory };
                AssertNull(await runtime.BeginAsync(info, bound, apiKey, token).ConfigureAwait(false), "an API-key launch is never bridged");
                ProcessStartInfo otherDirectory = new ProcessStartInfo("claude");
                otherDirectory.Environment["CLAUDE_CONFIG_DIR"] = directory + "-other";
                await AssertThrowsAsync<InvalidOperationException>(() => runtime.BeginAsync(otherDirectory, bound, plan, token), "a CLAUDE_CONFIG_DIR that is not the login directory stops the launch");
            });

            return new TestSuiteDescriptor(SuiteId, "Claude Code Keychain bridge for runtime logins", cases);
        }

        private static void Add(List<TestCaseDescriptor> cases, string id, string name, Func<CancellationToken, Task> body)
        {
            cases.Add(new TestCaseDescriptor(suiteId: SuiteId, caseId: id, displayName: name, executeAsync: body, tags: new List<string> { TestTags.Positive }));
        }
    }
}
