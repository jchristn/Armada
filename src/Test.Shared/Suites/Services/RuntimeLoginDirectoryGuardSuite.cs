namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Net;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Services;
    using Armada.Runtimes;
    using Armada.Runtimes.Logins;
    using Armada.Runtimes.Usage;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// ML-3.3 Services.RuntimeLoginDirectoryGuard: probing, scheduled verification, usage refresh, Keychain synchronization
    /// and renewal never create a login directory. A missing directory is reported (SignedOut or AuthMissing with
    /// "directory not found"), not recreated, even when the scoped Keychain still holds a sign-in for it. Only sign-in, API
    /// key writes and imports create one. Every case uses temp directories and an in-memory Keychain.
    /// </summary>
    public sealed class RuntimeLoginDirectoryGuardSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.RuntimeLoginDirectoryGuard";
        private const string TenantId = "ten_dirguard";
        private const string HostId = "host_dirguard";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            Add(cases, "keychain_sync_never_creates_directory", "A scoped Keychain item for a deleted directory is not written back as a new directory", async token =>
            {
                using LoginTestDirectory root = new LoginTestDirectory();
                string directory = Path.Combine(root.Root, "deleted");
                FakeClaudeKeychain keychain = new FakeClaudeKeychain();
                keychain.Items[ClaudeCredentialStore.ServiceName(directory)] = LoginTestDirectory.Claude("orphan", InMinutes(400));
                ClaudeKeychainBridge bridge = new ClaudeKeychainBridge(keychain);
                await bridge.SynchronizeAsync(directory, true, token).ConfigureAwait(false);
                ClaudeKeychainLaunch launch = await bridge.BeginLaunchAsync(directory, token).ConfigureAwait(false);
                await launch.EndAsync(token).ConfigureAwait(false);
                AssertFalse(Directory.Exists(directory), "synchronization must not create the login directory");
            });

            Add(cases, "renewal_never_creates_directory", "A due renewal for a deleted directory saves nothing to disk and creates no directory", async token =>
            {
                using LoginTestDirectory root = new LoginTestDirectory();
                string directory = Path.Combine(root.Root, "deleted-renewal");
                FakeClaudeKeychain keychain = new FakeClaudeKeychain();
                keychain.Items[ClaudeCredentialStore.ServiceName(directory)] = LoginTestDirectory.Claude("due", InMinutes(2));
                FakeOAuthHandler handler = new FakeOAuthHandler
                {
                    Respond = (uri, body) => FakeOAuthHandler.Json(HttpStatusCode.OK, "{\"access_token\":\"synthetic-new\",\"expires_in\":28800}")
                };
                ClaudeLoginRenewer renewer = new ClaudeLoginRenewer(new RuntimeLoginLeases(), new ClaudeKeychainBridge(keychain), new HttpClient(handler));
                await renewer.RenewIfDueAsync("rlg_dirguard_renew", directory, 30, null, token).ConfigureAwait(false);
                AssertFalse(Directory.Exists(directory), "renewal must not create the login directory");
            });

            Add(cases, "claude_usage_refresh_reports_missing_directory", "A Claude usage refresh of a login whose directory is gone answers AuthMissing (directory not found), renews nothing and creates nothing", async token =>
            {
                using LoginTestDirectory root = new LoginTestDirectory();
                string directory = Path.Combine(root.Root, "deleted-usage");
                FakeClaudeKeychain keychain = new FakeClaudeKeychain();
                keychain.Items[ClaudeCredentialStore.ServiceName(directory)] = LoginTestDirectory.Claude("due", InMinutes(2));
                FakeOAuthHandler handler = new FakeOAuthHandler
                {
                    Respond = (uri, body) => FakeOAuthHandler.Json(HttpStatusCode.OK, "{\"access_token\":\"synthetic-new\",\"expires_in\":28800}")
                };
                HttpClient client = new HttpClient(handler);
                RuntimeLoginLeases leases = new RuntimeLoginLeases();
                ClaudeUsageProbe probe = new ClaudeUsageProbe(Accounts(), client, null, keychain, new ClaudeLoginRenewer(leases, new ClaudeKeychainBridge(keychain), client), leases);
                UsageProbeResult result = await probe.CaptureAsync(Host(AgentRuntimeEnum.ClaudeCode, "rlg_dirguard_usage", directory), token).ConfigureAwait(false);
                AssertEqual(UsageSnapshotStatusEnum.AuthMissing, result.Status);
                AssertContains("directory not found", result.RawExcerpt ?? String.Empty);
                AssertEqual(0, handler.Requests.Count, "no renewal or usage request for a missing directory");
                AssertFalse(Directory.Exists(directory), "a usage refresh must not create the login directory");
            });

            Add(cases, "codex_and_gemini_usage_refresh_report_missing_directory", "Codex and Gemini usage refreshes of a missing login directory answer AuthMissing and create nothing", async token =>
            {
                using LoginTestDirectory root = new LoginTestDirectory();
                string codexDirectory = Path.Combine(root.Root, "deleted-codex");
                CodexUsageProbe codex = new CodexUsageProbe(Accounts(), Path.Combine(root.Root, "missing-codex-binary"));
                UsageProbeResult codexResult = await codex.CaptureAsync(Host(AgentRuntimeEnum.Codex, "rlg_dirguard_codex", codexDirectory), token).ConfigureAwait(false);
                AssertEqual(UsageSnapshotStatusEnum.AuthMissing, codexResult.Status, "codex");
                AssertFalse(Directory.Exists(codexDirectory), "codex usage refresh must not create CODEX_HOME");

                string geminiDirectory = Path.Combine(root.Root, "deleted-gemini");
                GeminiUsageProbe gemini = new GeminiUsageProbe(Accounts(), new HttpClient(new FakeOAuthHandler()));
                UsageProbeResult geminiResult = await gemini.CaptureAsync(Host(AgentRuntimeEnum.Gemini, "rlg_dirguard_gemini", geminiDirectory), token).ConfigureAwait(false);
                AssertEqual(UsageSnapshotStatusEnum.AuthMissing, geminiResult.Status, "gemini");
                AssertFalse(Directory.Exists(geminiDirectory), "gemini usage refresh must not create the login directory");
            });

            Add(cases, "probe_reports_missing_directory_as_signed_out", "Verification of a missing directory reports SignedOut and creates nothing", async token =>
            {
                using LoginTestDirectory root = new LoginTestDirectory();
                string directory = Path.Combine(root.Root, "deleted-probe");
                RuntimeLoginProber prober = new RuntimeLoginProber();
                RuntimeLoginProbeResult result = await prober.ProbeAsync(AgentRuntimeEnum.ClaudeCode, "rlg_dirguard_probe", RuntimeLoginModeEnum.ConfigDirectory, directory, false, 5, token).ConfigureAwait(false);
                AssertEqual(RuntimeLoginStatusEnum.SignedOut, result.Status);
                AssertContains("does not exist", result.StatusDetail ?? String.Empty);
                AssertFalse(Directory.Exists(directory), "a probe must not create the login directory");
            });

            Add(cases, "credential_store_write_requires_existing_directory", "The Claude credential store refuses to write into a directory that does not exist", token =>
            {
                using LoginTestDirectory root = new LoginTestDirectory();
                string directory = Path.Combine(root.Root, "absent");
                AssertThrows<DirectoryNotFoundException>(() => ClaudeCredentialStore.WriteFile(directory, LoginTestDirectory.Claude("x", InMinutes(60))));
                AssertFalse(Directory.Exists(directory));
                return Task.CompletedTask;
            });

            return new TestSuiteDescriptor(SuiteId, "Runtime login directories are never created by probes, usage or renewal", cases);
        }

        private static long InMinutes(int minutes)
        {
            return DateTimeOffset.UtcNow.AddMinutes(minutes).ToUnixTimeMilliseconds();
        }

        private static UsageAccountResolver Accounts()
        {
            return new UsageAccountResolver(HostId, new string('5', 64));
        }

        private static UsageProbeHost Host(AgentRuntimeEnum runtime, string loginId, string directory)
        {
            return new UsageProbeHost
            {
                TenantId = TenantId, HostId = HostId, Runtime = runtime, LoginId = loginId,
                LoginMode = RuntimeLoginModeEnum.ConfigDirectory, ConfigDirectory = directory, RenewalLeadMinutes = 30
            };
        }

        private static void Add(List<TestCaseDescriptor> cases, string id, string name, Func<CancellationToken, Task> body)
        {
            cases.Add(new TestCaseDescriptor(suiteId: SuiteId, caseId: id, displayName: name, executeAsync: body, tags: new List<string> { TestTags.Positive }));
        }
    }
}
