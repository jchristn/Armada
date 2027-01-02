namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics.Metrics;
    using System.Globalization;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Armada.Runtimes;
    using Armada.Runtimes.Logins;
    using Armada.Runtimes.Usage;
    using Armada.Server;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// ML-4.1 to ML-4.4 and ML-4.8 Services.UsagePerLogin: usage is captured per runtime login. Three Claude logins on one
    /// host read three directories and produce three account keys and three independent windows; a captain bound to a login
    /// resolves to that login's directory on that login's host and never falls back to the host default; captains with no
    /// login keep their 1.5.0 group, revision and key; an idle login that is due is renewed before it is read; a renewal
    /// report reaches the login sink and the renewal metric; Codex logins read their own session logs; and an exhausted
    /// login holds only its own captains. Every case uses temp directories, an in-memory Keychain and an in-process HTTP
    /// handler, so nothing contacts a provider and the real ~/.claude, ~/.codex and Keychain are never read.
    /// </summary>
    public sealed class UsagePerLoginSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.UsagePerLogin";
        private const string TenantId = "ten_usage_per_login";
        private const string HostId = "host-usage-per-login";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            Add(cases, "three_logins_three_keys_three_windows", "Three Claude logins on one host read their own directories and produce three account keys and three independent windows", async token =>
            {
                using LoginTestDirectory root = new LoginTestDirectory();
                UsageAccountResolver accounts = Accounts();
                FakeOAuthHandler handler = UsageByBearer(new Dictionary<string, double> { ["synthetic-personal"] = 12, ["synthetic-foundation"] = 55, ["synthetic-work"] = 91 });
                ClaudeUsageProbe probe = new ClaudeUsageProbe(accounts, new HttpClient(handler), null, new FakeClaudeKeychain());
                List<string> keys = new List<string>();
                List<double?> used = new List<double?>();
                foreach (string name in new[] { "personal", "foundation", "work" })
                {
                    string directory = root.Login(name);
                    LoginTestDirectory.WriteFile(directory, LoginTestDirectory.Claude(name, InMinutes(300)));
                    // The same provider account behind two logins still yields two keys: the login namespaces the account.
                    File.WriteAllText(Path.Combine(directory, ".claude.json"), "{\"oauthAccount\":{\"accountUuid\":\"acct-shared\",\"organizationUuid\":\"org-1\"}}");
                    UsageProbeResult result = await probe.CaptureAsync(Host("rlg_" + name, directory), token).ConfigureAwait(false);
                    AssertEqual(UsageSnapshotStatusEnum.Ok, result.Status, name + " reads: " + result.ErrorCode);
                    keys.Add(result.AccountKey!);
                    used.Add(result.Windows.Single(w => w.Name == "five_hour").UsedPercent);
                    AssertEqual(accounts.DeriveAccountKey(TenantId, AgentRuntimeEnum.ClaudeCode, "acct-shared|organization=org-1", "rlg_" + name), result.AccountKey, "the key is the login-namespaced HMAC");
                }

                AssertEqual(3, keys.Distinct().Count(), "three logins, three account keys");
                AssertEqual((double?)12.0, used[0]); AssertEqual((double?)55.0, used[1]); AssertEqual((double?)91.0, used[2]);
                AssertEqual("synthetic-personal,synthetic-foundation,synthetic-work", String.Join(",", handler.Bearers), "each login presented its own token");
            });

            Add(cases, "login_reads_the_fresher_scoped_keychain_item", "A login reads its scoped Keychain item when it is fresher than the file, not the process-wide CLAUDE_CONFIG_DIR", async token =>
            {
                using LoginTestDirectory root = new LoginTestDirectory();
                string directory = root.Login("keychain");
                FakeClaudeKeychain keychain = new FakeClaudeKeychain();
                LoginTestDirectory.WriteFile(directory, LoginTestDirectory.Claude("file", InMinutes(60)));
                keychain.Items[ClaudeCredentialStore.ServiceName(directory)] = LoginTestDirectory.Claude("keychain", InMinutes(400));
                FakeOAuthHandler handler = UsageByBearer(new Dictionary<string, double> { ["synthetic-keychain"] = 5 });
                UsageProbeResult result = await new ClaudeUsageProbe(Accounts(), new HttpClient(handler), null, keychain).CaptureAsync(Host("rlg_keychain", directory), token).ConfigureAwait(false);
                AssertEqual(UsageSnapshotStatusEnum.Ok, result.Status);
                AssertEqual("synthetic-keychain", handler.Bearers.Single());
                AssertNull(result.LoginRenewal, "no renewer means no report");
            });

            Add(cases, "due_login_is_renewed_before_it_is_read", "An idle login inside the lead time is renewed under its exclusive lease, then read with the new token, and the report is attached", async token =>
            {
                using LoginTestDirectory root = new LoginTestDirectory();
                string directory = root.Login("due");
                LoginTestDirectory.WriteFile(directory, LoginTestDirectory.Claude("due", InMinutes(5)));
                FakeOAuthHandler handler = new FakeOAuthHandler
                {
                    Respond = (uri, body) => uri.AbsolutePath.EndsWith("/oauth/token", StringComparison.Ordinal)
                        ? FakeOAuthHandler.Json(HttpStatusCode.OK, "{\"access_token\":\"synthetic-due-new\",\"expires_in\":28800}")
                        : FakeOAuthHandler.Json(HttpStatusCode.OK, Usage(33))
                };
                RuntimeLoginLeases leases = new RuntimeLoginLeases();
                HttpClient client = new HttpClient(handler);
                ClaudeLoginRenewer renewer = new ClaudeLoginRenewer(leases, new ClaudeKeychainBridge(null), client);
                ClaudeUsageProbe probe = new ClaudeUsageProbe(Accounts(), client, null, new FakeClaudeKeychain(), renewer, leases);
                UsageProbeResult result = await probe.CaptureAsync(Host("rlg_due", directory), token).ConfigureAwait(false);
                AssertEqual(UsageSnapshotStatusEnum.Ok, result.Status);
                AssertEqual(1, handler.Count("/v1/oauth/token"), "renewed once");
                AssertEqual("synthetic-due-new", handler.Bearers.Last(), "read with the renewed token");
                AssertEqual(RuntimeLoginRenewalOutcomeEnum.Renewed, result.LoginRenewal!.Outcome);
                AssertEqual(0, leases.SharedCount("rlg_due"), "the usage read released its shared lease");
            });

            Add(cases, "renewal_disabled_leaves_due_login_alone", "With RuntimeLogins.RenewalEnabled=false a due login is read as it is: no token request, no renewal report", async token =>
            {
                using LoginTestDirectory root = new LoginTestDirectory();
                string directory = root.Login("due-disabled");
                LoginTestDirectory.WriteFile(directory, LoginTestDirectory.Claude("due-disabled", InMinutes(5)));
                FakeOAuthHandler handler = new FakeOAuthHandler
                {
                    Respond = (uri, body) => uri.AbsolutePath.EndsWith("/oauth/token", StringComparison.Ordinal)
                        ? FakeOAuthHandler.Json(HttpStatusCode.OK, "{\"access_token\":\"synthetic-should-not-happen\",\"expires_in\":28800}")
                        : FakeOAuthHandler.Json(HttpStatusCode.OK, Usage(12))
                };
                RuntimeLoginLeases leases = new RuntimeLoginLeases();
                HttpClient client = new HttpClient(handler);
                ClaudeUsageProbe probe = new ClaudeUsageProbe(Accounts(), client, null, new FakeClaudeKeychain(), new ClaudeLoginRenewer(leases, new ClaudeKeychainBridge(null), client), leases);
                UsageProbeHost host = Host("rlg_due_disabled", directory);
                host.RenewalEnabled = false;
                AssertTrue(UsageProbeHost.Deserialize(host.Serialize()).RenewalEnabled == false, "the flag crosses the Harbor link");
                AssertTrue(UsageProbeHost.Deserialize("{}").RenewalEnabled, "an older Admiral that sends no flag keeps renewal on");
                UsageProbeResult result = await probe.CaptureAsync(host, token).ConfigureAwait(false);
                AssertEqual(UsageSnapshotStatusEnum.Ok, result.Status);
                AssertEqual(0, handler.Count("/v1/oauth/token"), "no renewal while disabled");
                AssertEqual("synthetic-due-disabled", handler.Bearers.Last(), "read with the saved token");
                AssertNull(result.LoginRenewal, "no renewal report while disabled");
            });

            Add(cases, "rejected_read_is_renewed_and_retried_once", "A 401 from the usage endpoint renews the login and retries the read once with the new token", async token =>
            {
                using LoginTestDirectory root = new LoginTestDirectory();
                string directory = root.Login("rotated");
                LoginTestDirectory.WriteFile(directory, LoginTestDirectory.Claude("rotated", InMinutes(300)));
                FakeOAuthHandler handler = new FakeOAuthHandler();
                handler.Respond = (uri, body) =>
                {
                    if (uri.AbsolutePath.EndsWith("/oauth/token", StringComparison.Ordinal))
                        return FakeOAuthHandler.Json(HttpStatusCode.OK, "{\"access_token\":\"synthetic-rotated-new\",\"expires_in\":28800}");
                    return handler.Bearers.Last() == "synthetic-rotated-new" ? FakeOAuthHandler.Json(HttpStatusCode.OK, Usage(44)) : new HttpResponseMessage(HttpStatusCode.Unauthorized);
                };
                RuntimeLoginLeases leases = new RuntimeLoginLeases();
                HttpClient client = new HttpClient(handler);
                ClaudeUsageProbe probe = new ClaudeUsageProbe(Accounts(), client, null, new FakeClaudeKeychain(), new ClaudeLoginRenewer(leases, new ClaudeKeychainBridge(null), client), leases);
                UsageProbeResult result = await probe.CaptureAsync(Host("rlg_rotated", directory), token).ConfigureAwait(false);
                AssertEqual(UsageSnapshotStatusEnum.Ok, result.Status, "the retry read usage: " + result.ErrorCode);
                AssertEqual((double?)44.0, result.Windows.Single(w => w.Name == "five_hour").UsedPercent);
                AssertEqual(RuntimeLoginRenewalOutcomeEnum.Renewed, result.LoginRenewal!.Outcome);
            });

            Add(cases, "api_key_and_unsigned_logins", "An API-key login has no plan windows; a login without a directory is AuthMissing, never the host default", async token =>
            {
                ClaudeUsageProbe probe = new ClaudeUsageProbe(Accounts(), new HttpClient(new FakeOAuthHandler()), null, new FakeClaudeKeychain());
                UsageProbeHost apiKey = Host("rlg_key", "/nonexistent/armada-login");
                apiKey.LoginMode = RuntimeLoginModeEnum.ApiKey;
                AssertEqual(UsageSnapshotStatusEnum.Unsupported, (await probe.CaptureAsync(apiKey, token).ConfigureAwait(false)).Status);
                UsageProbeHost unsigned = Host("rlg_unsigned", null);
                AssertEqual(UsageSnapshotStatusEnum.AuthMissing, (await probe.CaptureAsync(unsigned, token).ConfigureAwait(false)).Status);
                using LoginTestDirectory root = new LoginTestDirectory();
                UsageProbeResult empty = await probe.CaptureAsync(Host("rlg_empty", root.Login("empty")), token).ConfigureAwait(false);
                AssertEqual(UsageSnapshotStatusEnum.AuthMissing, empty.Status, "an empty login directory has no sign-in");
            });

            Add(cases, "capture_discriminator_keeps_unbound_captains_on_1_5_0_keys", "Unbound captains keep the 1.5.0 fingerprint, group and revision; bound captains get one per login", token =>
            {
                Captain unbound = new Captain("unbound") { TenantId = TenantId };
                Captain custom = new Captain("custom") { TenantId = TenantId, UsageCaptureMode = UsageCaptureModeEnum.Custom, UsageCaptureCommand = "{\"executable\":\"probe\"}" };
                Captain first = new Captain("first") { TenantId = TenantId, LoginId = "rlg_first" };
                Captain second = new Captain("second") { TenantId = TenantId, LoginId = "rlg_second" };
                AssertNull(UsageAccountResolver.CaptureFingerprint(unbound), "an unbound Auto captain has no discriminator, as in 1.5.0");
                AssertEqual(UsageAccountResolver.CommandFingerprint(custom.UsageCaptureCommand), UsageAccountResolver.CaptureFingerprint(custom), "an unbound Custom captain keeps its command fingerprint");
                string? a = UsageAccountResolver.CaptureFingerprint(first);
                string? b = UsageAccountResolver.CaptureFingerprint(second);
                AssertNotEqual(a, b, "two logins never share a group");
                AssertEqual(4, UsageAccountResolver.SplitGroupKey(UsageAccountResolver.GroupKey(TenantId, HostId, AgentRuntimeEnum.ClaudeCode, a))!.Length, "a login group key still splits into four parts");
                AssertNotEqual(UsageAccountResolver.ConfigurationRevision(HostId, AgentRuntimeEnum.ClaudeCode, a), UsageAccountResolver.ConfigurationRevision(HostId, AgentRuntimeEnum.ClaudeCode, null), "binding a login changes the revision");
                Captain sameLogin = new Captain("same") { TenantId = TenantId, LoginId = "rlg_first" };
                AssertEqual(a, UsageAccountResolver.CaptureFingerprint(sameLogin), "captains on one login share one group");
                return Task.CompletedTask;
            });

            Add(cases, "bound_captain_resolves_to_its_login_host", "A bound captain is probed on its login's host with its directory; a missing, inactive or foreign-runtime login has no capture source", async token =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                UsageAccountResolver accounts = Accounts();
                ArmadaSettings settings = new ArmadaSettings();
                settings.RuntimeLogins.RenewalLeadMinutes = 45;
                Captain bound = new Captain("bound") { TenantId = TenantId, LoginId = "rlg_harbor" };
                AssertNull(await accounts.TryResolveHostAsync(db.Driver, null, bound, settings, token).ConfigureAwait(false), "without a login reader there is no source");
                FakeRuntimeLoginReader logins = new FakeRuntimeLoginReader();
                accounts.RuntimeLogins = logins;
                AssertNull(await accounts.TryResolveHostAsync(db.Driver, null, bound, settings, token).ConfigureAwait(false), "a missing login has no source");
                RuntimeLogin login = logins.Add(new RuntimeLogin { Id = "rlg_harbor", TenantId = TenantId, Name = "work@example.net", HarborId = "hbr_login_host", ConfigDirectory = TestLoginPaths.HostForm("work"), Mode = RuntimeLoginModeEnum.ConfigDirectory });
                UsageProbeHost? host = await accounts.TryResolveHostAsync(db.Driver, null, bound, settings, token).ConfigureAwait(false);
                AssertNotNull(host);
                AssertEqual("hbr_login_host", host.HostId, "the credential host is the login's Harbor");
                AssertEqual("hbr_login_host", host.HarborId);
                AssertEqual("rlg_harbor", host.LoginId);
                AssertEqual(TestLoginPaths.HostForm("work"), host.ConfigDirectory, "the directory travels in its host's form, unresolved");
                AssertEqual(45, host.RenewalLeadMinutes);
                AssertEqual(UsageAccountResolver.ConfigurationRevision("hbr_login_host", AgentRuntimeEnum.ClaudeCode, UsageAccountResolver.CaptureFingerprint(bound)), host.ConfigurationRevision);
                UsageProbeHost roundTrip = UsageProbeHost.Deserialize(host.Serialize());
                AssertEqual("rlg_harbor", roundTrip.LoginId, "the login crosses the Harbor link");
                AssertEqual(RuntimeLoginModeEnum.ConfigDirectory, roundTrip.LoginMode);
                login.HarborId = null;
                AssertEqual(accounts.HostId, (await accounts.TryResolveHostAsync(db.Driver, null, bound, settings, token).ConfigureAwait(false))!.HostId, "an Admiral-host login is probed on the Admiral");
                login.Active = false;
                AssertNull(await accounts.TryResolveHostAsync(db.Driver, null, bound, settings, token).ConfigureAwait(false), "an inactive login has no source");
                login.Active = true;
                login.Runtime = AgentRuntimeEnum.Codex;
                AssertNull(await accounts.TryResolveHostAsync(db.Driver, null, bound, settings, token).ConfigureAwait(false), "a login of another runtime has no source");
            });

            Add(cases, "renewal_report_reaches_the_sink_and_the_metric", "A capture of a bound login records its renewal report on the login sink and counts armada_runtime_login_renewals_total", async token =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                await SeedTenantAsync(db).ConfigureAwait(false);
                LoggingModule logging = Logging();
                ArmadaSettings settings = new ArmadaSettings();
                settings.UsageCapture = new UsageCaptureSettings { Enabled = true, MinimumIntervalSeconds = 60 };
                UsageAccountResolver accounts = Accounts();
                ScriptedUsageProbe scripted = new ScriptedUsageProbe();
                LocalHostCommandExecutor executor = new LocalHostCommandExecutor { UsageProbe = new UsageProbeHostRunner(logging, accounts, runtime => scripted) };
                RecordingLoginObservationSink sink = new RecordingLoginObservationSink();
                UsageCaptureService service = new UsageCaptureService(db.Driver, settings, accounts, executor, null, logging, null, () => 1.0) { LoginObservations = sink };
                string fingerprint = UsageAccountResolver.CaptureFingerprint(UsageCaptureModeEnum.Auto, null, "rlg_metric")!;
                UsageCaptureGroup group = new UsageCaptureGroup
                {
                    GroupKey = UsageAccountResolver.GroupKey(TenantId, HostId, AgentRuntimeEnum.ClaudeCode, fingerprint),
                    ConfigurationRevision = UsageAccountResolver.ConfigurationRevision(HostId, AgentRuntimeEnum.ClaudeCode, fingerprint),
                    TenantId = TenantId, HostId = HostId, Runtime = AgentRuntimeEnum.ClaudeCode, Mode = UsageCaptureModeEnum.Auto, EffectiveIntervalSeconds = 300,
                    LoginId = "rlg_metric", LoginMode = RuntimeLoginModeEnum.ConfigDirectory, ConfigDirectory = TestLoginPaths.HostForm("metric"),
                    MemberCaptainIds = new List<string> { "cpt_usage_metric" }
                };
                scripted.Next = host =>
                {
                    UsageProbeResult result = new UsageProbeResult { Status = UsageSnapshotStatusEnum.Ok, Source = UsageCaptureSourceEnum.OAuthEndpoint, Provider = "anthropic", CapturedUtc = DateTime.UtcNow,
                        AccountKey = accounts.DeriveAccountKey(TenantId, AgentRuntimeEnum.ClaudeCode, "acct-metric", host.LoginId),
                        Windows = new List<UsageWindow> { new UsageWindow { Name = "five_hour", UsedPercent = 20, Unit = "percent" } } };
                    result.LoginRenewal = RuntimeLoginRenewalReport.Create(RuntimeLoginRenewalOutcomeEnum.Renewed, DateTime.UtcNow, DateTime.UtcNow.AddHours(8));
                    return result;
                };
                long counted = 0;
                using MeterListener listener = new MeterListener();
                listener.InstrumentPublished = (instrument, l) => { if (instrument.Meter.Name == ArmadaMetrics.MeterName && instrument.Name == "armada.runtime_login.renewals") l.EnableMeasurementEvents(instrument); };
                listener.SetMeasurementEventCallback<long>((instrument, value, tags, state) =>
                {
                    bool renewed = false; bool claude = false;
                    foreach (KeyValuePair<string, object?> tag in tags) { if (tag.Key == "result" && "Renewed".Equals(tag.Value)) renewed = true; if (tag.Key == "runtime" && "ClaudeCode".Equals(tag.Value)) claude = true; }
                    if (renewed && claude) Interlocked.Add(ref counted, value);
                });
                listener.Start();
                UsageCaptureAttempt attempt = await service.TryStartAsync(group, null, token).ConfigureAwait(false);
                AssertTrue(attempt.Started, "the capture starts: " + attempt.SkippedReason);
                UsageCaptureAttemptResult outcome = await attempt.Completion!.WaitAsync(TimeSpan.FromSeconds(30), token).ConfigureAwait(false);
                AssertEqual(UsageSnapshotStatusEnum.Ok, outcome.Status);
                AssertEqual("rlg_metric", scripted.Hosts.Single().LoginId, "the probe ran for the login");
                AssertEqual(TestLoginPaths.HostForm("metric"), scripted.Hosts.Single().ConfigDirectory, "the probe got the login's directory");
                AssertEqual("rlg_metric:Renewed", String.Join(",", sink.Reports), "the sink received the report");
                AssertTrue(Interlocked.Read(ref counted) >= 1, "the renewal metric counted the renewal");
                List<UsageAccountMembership> memberships = await db.Driver.UsageMemberships.ReadActiveAsync(TenantId, "cpt_usage_metric", token).ConfigureAwait(false);
                AssertEqual(accounts.DeriveAccountKey(TenantId, AgentRuntimeEnum.ClaudeCode, "acct-metric", "rlg_metric"), memberships.Single().AccountKey, "the membership is the login's account");
            });

            Add(cases, "codex_login_falls_back_to_its_session_log", "A Codex login whose app-server cannot run reads the newest token_count limits from its own sessions directory", async token =>
            {
                using LoginTestDirectory root = new LoginTestDirectory();
                string directory = root.Login("codex-a");
                string sessions = Path.Combine(directory, "sessions", "2026", "11", "27");
                Directory.CreateDirectory(sessions);
                DateTime stamp = DateTime.UtcNow.AddMinutes(-3);
                long reset = DateTimeOffset.UtcNow.AddHours(2).ToUnixTimeSeconds();
                long passed = DateTimeOffset.UtcNow.AddHours(-1).ToUnixTimeSeconds();
                string line = "{\"timestamp\":\"" + stamp.ToString("o", CultureInfo.InvariantCulture) + "\",\"type\":\"event_msg\",\"payload\":{\"type\":\"token_count\",\"rate_limits\":{\"primary\":{\"used_percent\":61.0,\"window_minutes\":300,\"resets_at\":" + reset + "},\"secondary\":{\"used_percent\":80.0,\"window_minutes\":10080,\"resets_at\":" + passed + "}}}}";
                File.WriteAllText(Path.Combine(sessions, "rollout-a.jsonl"), "{\"timestamp\":\"x\",\"payload\":{}}\n" + line + "\n");
                File.WriteAllText(Path.Combine(directory, "auth.json"), "{\"tokens\":{\"account_id\":\"acct-codex-a\"}}");
                UsageAccountResolver accounts = Accounts();
                CodexUsageProbe probe = new CodexUsageProbe(accounts, Path.Combine(root.Root, "missing-codex-binary"));
                UsageProbeHost host = Host("rlg_codex_a", directory);
                host.Runtime = AgentRuntimeEnum.Codex;
                UsageProbeResult result = await probe.CaptureAsync(host, token).ConfigureAwait(false);
                AssertEqual(UsageSnapshotStatusEnum.Ok, result.Status, "the session log answered: " + result.ErrorCode);
                AssertEqual(UsageCaptureSourceEnum.SessionLog, result.Source);
                AssertEqual((double?)61.0, result.Windows.Single(w => w.Name.EndsWith(":primary", StringComparison.Ordinal)).UsedPercent);
                AssertEqual((double?)0.0, result.Windows.Single(w => w.Name.EndsWith(":secondary", StringComparison.Ordinal)).UsedPercent, "a window whose reset passed reads as reset");
                AssertEqual(accounts.DeriveAccountKey(TenantId, AgentRuntimeEnum.Codex, "acct-codex-a", "rlg_codex_a"), result.AccountKey, "the key is the login's account from auth.json");
                UsageProbeResult unbound = await probe.CaptureAsync(new UsageProbeHost { TenantId = TenantId, HostId = HostId, Runtime = AgentRuntimeEnum.Codex }, token).ConfigureAwait(false);
                AssertEqual(UsageSnapshotStatusEnum.Unsupported, unbound.Status, "the host default never reads a login's session log");
            });

            Add(cases, "exhausted_login_holds_only_its_captains", "An exhausted observation for one login quota-holds that login's idle captain and leaves another login's captain idle", async token =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                await SeedTenantAsync(db).ConfigureAwait(false);
                LoggingModule logging = Logging();
                ArmadaSettings settings = new ArmadaSettings();
                StubGitService git = new StubGitService { IsRepositoryResult = true };
                CaptainService captains = new CaptainService(logging, db.Driver, settings, git, new DockService(logging, db.Driver, settings, git));
                Captain onA = await CaptainAssignmentFixture.CreateAsync(db.Driver, new Captain("login-a-" + Guid.NewGuid().ToString("N").Substring(0, 6)) { TenantId = TenantId, LoginId = "rlg_a" }).ConfigureAwait(false);
                Captain onB = await CaptainAssignmentFixture.CreateAsync(db.Driver, new Captain("login-b-" + Guid.NewGuid().ToString("N").Substring(0, 6)) { TenantId = TenantId, LoginId = "rlg_b" }).ConfigureAwait(false);
                UsageQuotaApplier applier = new UsageQuotaApplier(db.Driver, captains, logging);
                DateTime now = DateTime.UtcNow;
                UsageProbeResult exhausted = new UsageProbeResult { Status = UsageSnapshotStatusEnum.Ok, Source = UsageCaptureSourceEnum.OAuthEndpoint, CapturedUtc = now, AccountKey = "login-a-account",
                    Windows = new List<UsageWindow> { new UsageWindow { Name = "five_hour", UsedPercent = 100, Unit = "percent", ResetsUtc = now.AddHours(2) } } };
                AssertEqual(1, await applier.ApplyAsync(new List<string> { onA.Id }, exhausted, 300, now, token).ConfigureAwait(false));
                Captain heldA = (await db.Driver.Captains.ReadAsync(onA.Id, token).ConfigureAwait(false))!;
                Captain idleB = (await db.Driver.Captains.ReadAsync(onB.Id, token).ConfigureAwait(false))!;
                AssertEqual(CaptainStateEnum.Quarantined, heldA.State, "the exhausted login's captain is held");
                AssertEqual(now.AddHours(2), heldA.QuarantineUntilUtc, "until the window resets");
                AssertEqual(CaptainStateEnum.Idle, idleB.State, "another login's captain keeps working");
                UsageProbeResult recovered = new UsageProbeResult { Status = UsageSnapshotStatusEnum.Ok, Source = UsageCaptureSourceEnum.OAuthEndpoint, CapturedUtc = now.AddMinutes(1), AccountKey = "login-a-account",
                    Windows = new List<UsageWindow> { new UsageWindow { Name = "five_hour", UsedPercent = 10, Unit = "percent", ResetsUtc = now.AddHours(5) } } };
                AssertEqual(1, await applier.ApplyAsync(new List<string> { onA.Id }, recovered, 300, now.AddMinutes(1), token).ConfigureAwait(false));
                AssertEqual(CaptainStateEnum.Idle, (await db.Driver.Captains.ReadAsync(onA.Id, token).ConfigureAwait(false))!.State, "a fresh read below the limit releases the hold");
            });

            Add(cases, "sibling_quarantine_ignores_unbound_captains", "A usage limit on an unbound captain never quarantines anyone else", async token =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                await SeedTenantAsync(db).ConfigureAwait(false);
                Captain source = await CaptainAssignmentFixture.CreateAsync(db.Driver, new Captain("unbound-source-" + Guid.NewGuid().ToString("N").Substring(0, 6)) { TenantId = TenantId }).ConfigureAwait(false);
                Captain sibling = await CaptainAssignmentFixture.CreateAsync(db.Driver, new Captain("unbound-sibling-" + Guid.NewGuid().ToString("N").Substring(0, 6)) { TenantId = TenantId }).ConfigureAwait(false);
                List<Captain> held = await RuntimeLoginSiblingQuarantine.QuarantineAsync(db.Driver, source, "provider usage limit", DateTime.UtcNow.AddHours(1), token).ConfigureAwait(false);
                AssertEqual(0, held.Count);
                AssertEqual(CaptainStateEnum.Idle, (await db.Driver.Captains.ReadAsync(sibling.Id, token).ConfigureAwait(false))!.State);
            });

            Add(cases, "login_refresh_interval_settings", "UsageProbeHost carries the clamped renewal lead time; RuntimeLogins.UsageRefreshMinutes bounds login capture", token =>
            {
                UsageProbeHost host = new UsageProbeHost { RenewalLeadMinutes = 1 };
                AssertEqual(5, host.RenewalLeadMinutes);
                host.RenewalLeadMinutes = 9999;
                AssertEqual(240, host.RenewalLeadMinutes);
                AssertEqual(30, new UsageProbeHost().RenewalLeadMinutes);
                AssertEqual(15, new ArmadaSettings().RuntimeLogins.UsageRefreshMinutes);
                return Task.CompletedTask;
            });

            Add(cases, "antigravity_login_reads_its_own_limits_as_its_captains_launch", "An Antigravity login is read with its captains' arguments and environment, and gets its own numbers and key; the host default gets the host's", async token =>
            {
                if (OperatingSystem.IsWindows()) return;
                using LoginTestDirectory root = new LoginTestDirectory();
                using FakeAgyUsage agy = new FakeAgyUsage("ok");
                UsageAccountResolver accounts = Accounts();
                AntigravityUsageProbe probe = agy.Probe(accounts);
                string directory = SignedInAntigravity(root, "antigravity");
                UsageProbeResult own = await probe.CaptureAsync(AntigravityHost("rlg_agy", directory), token).ConfigureAwait(false);
                AssertEqual(UsageSnapshotStatusEnum.Ok, own.Status, "the login reads: " + own.ErrorCode);
                AssertEqual((double?)75.0, own.Windows.Single(w => w.Name == "gemini-5h").UsedPercent, "the login's own number");
                string last = agy.UsageCalls().Single();
                AssertContains("--gemini_dir " + directory + " --settings {\"modelProvider\":\"\"} --no-server usage --json", last, "the captain launch arguments come first, and no shared server is used");
                AssertContains("force=true update=true ssh=yes", last, "file token storage, no auto-update, an SSH indicator");

                UsageProbeHost hostDefault = AntigravityHost("rlg_host", null);
                hostDefault.LoginMode = RuntimeLoginModeEnum.HostDefault;
                UsageProbeResult host = await probe.CaptureAsync(hostDefault, token).ConfigureAwait(false);
                AssertEqual((double?)1.0, host.Windows.Single(w => w.Name == "gemini-5h").UsedPercent, "the host default login reads the host's own account");
                AssertFalse(agy.UsageCalls().Last().Contains("--gemini_dir", StringComparison.Ordinal), "with the host's own profile");
                UsageProbeResult unbound = await probe.CaptureAsync(AntigravityHost(null, null), token).ConfigureAwait(false);
                AssertEqual(3, new[] { own.AccountKey, host.AccountKey, unbound.AccountKey }.Where(k => !String.IsNullOrEmpty(k)).Distinct().Count(), "every login and the unbound host have their own key");
            });

            Add(cases, "antigravity_isolated_login_never_gets_the_host_account", "Without a sign-in, a directory or proven isolation, a login gets no numbers, usage is never asked and nothing is created", async token =>
            {
                if (OperatingSystem.IsWindows()) return;
                using LoginTestDirectory root = new LoginTestDirectory();
                string empty = root.Login("empty");
                string missing = Path.Combine(root.Root, "missing");
                using (FakeAgyUsage agy = new FakeAgyUsage("ok"))
                {
                    foreach (string? directory in new[] { empty, missing, null })
                    {
                        UsageProbeResult result = await agy.Probe(Accounts()).CaptureAsync(AntigravityHost("rlg_agy", directory), token).ConfigureAwait(false);
                        AssertEqual(UsageSnapshotStatusEnum.AuthMissing, result.Status, directory ?? "no directory");
                        AssertEqual(0, result.Windows.Count);
                        AssertNull(result.AccountKey);
                    }

                    AssertEqual(0, agy.UsageCalls().Count, "agy, which would answer with the host account, is not asked");
                }

                AssertEqual(0, Directory.GetFileSystemEntries(empty).Length, "nothing is created in the login directory");
                AssertFalse(Directory.Exists(missing), "a missing login directory is never created");

                // An agy that ignores the isolation variables would answer with the host account even for a signed-in directory.
                string signedIn = SignedInAntigravity(root, "signed-in");
                using (FakeAgyUsage leaking = new FakeAgyUsage("leak"))
                {
                    UsageProbeResult result = await leaking.Probe(Accounts()).CaptureAsync(AntigravityHost("rlg_agy", signedIn), token).ConfigureAwait(false);
                    AssertEqual("AccountIsolationUnavailable", result.ErrorCode);
                    AssertEqual(0, result.Windows.Count);
                    AssertEqual(0, leaking.UsageCalls().Count, "usage is not asked when the profile is not kept apart");
                }

                UsageProbeHost apiKey = AntigravityHost("rlg_key", signedIn);
                apiKey.LoginMode = RuntimeLoginModeEnum.ApiKey;
                UsageProbeResult key = await new AntigravityUsageProbe(Accounts(), "/nonexistent/armada-agy").CaptureAsync(apiKey, token).ConfigureAwait(false);
                AssertEqual(UsageSnapshotStatusEnum.Unsupported, key.Status);
                AssertEqual("ApiKeyMode", key.ErrorCode);
            });

            Add(cases, "antigravity_failures_are_told_apart", "Signed out, old versions, no agy, oversize and other failures each have their own status, and no output reaches the result", async token =>
            {
                if (OperatingSystem.IsWindows()) return;
                using LoginTestDirectory root = new LoginTestDirectory();
                string directory = SignedInAntigravity(root, "antigravity");
                Dictionary<string, string> expected = new Dictionary<string, string>
                {
                    ["signedout"] = "AuthMissing/CredentialUnavailable", ["old"] = "Unsupported/RuntimeVersionUnsupported", ["nocommand"] = "Unsupported/RuntimeVersionUnsupported",
                    ["oversize"] = "Failed/OversizeOutput", ["fail"] = "Failed/CommandFailed", ["garbage"] = "Failed/MalformedOutput"
                };
                foreach (KeyValuePair<string, string> entry in expected)
                {
                    using FakeAgyUsage agy = new FakeAgyUsage(entry.Key);
                    UsageProbeResult result = await agy.Probe(Accounts()).CaptureAsync(AntigravityHost("rlg_agy", directory), token).ConfigureAwait(false);
                    AssertEqual(entry.Value, result.Status + "/" + result.ErrorCode, entry.Key);
                    AssertEqual(0, result.Windows.Count, entry.Key);
                    AssertFalse((result.RawExcerpt ?? String.Empty).Contains("someone", StringComparison.Ordinal), entry.Key + " keeps the command's output out of the result");
                    AssertFalse((result.RawExcerpt ?? String.Empty).Contains(root.Root, StringComparison.Ordinal), entry.Key + " keeps the path out of the result");
                    if (entry.Value.StartsWith("Unsupported", StringComparison.Ordinal)) AssertContains("1.5.22", result.RawExcerpt ?? String.Empty, "the reason names the version to install");
                    if (entry.Key == "old") AssertEqual(0, agy.UsageCalls().Count, "an old agy is not asked for a command it does not have");
                }

                UsageProbeResult absent = await new AntigravityUsageProbe(Accounts(), "/nonexistent/armada-agy").CaptureAsync(AntigravityHost("rlg_agy", directory), token).ConfigureAwait(false);
                AssertEqual("Unsupported/RuntimeNotInstalled", absent.Status + "/" + absent.ErrorCode);
            });

            Add(cases, "antigravity_old_version_reaches_the_latest_view", "The first capture with an agy that is too old gives a latest view that names the version to install; a good capture clears it", async token =>
            {
                if (OperatingSystem.IsWindows()) return;
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                await SeedTenantAsync(db).ConfigureAwait(false);
                using LoginTestDirectory root = new LoginTestDirectory();
                string directory = SignedInAntigravity(root, "antigravity");
                RuntimeLogin login = await db.Driver.RuntimeLogins.CreateAsync(new RuntimeLogin { TenantId = TenantId, Name = "agy", Runtime = AgentRuntimeEnum.Antigravity, Mode = RuntimeLoginModeEnum.ConfigDirectory, ConfigDirectory = directory }, token).ConfigureAwait(false);
                FakeRuntimeLoginReader reader = new FakeRuntimeLoginReader();
                reader.Add(login);
                Captain captain = AntigravityCaptain(null);
                captain.LoginId = login.Id;
                captain = await db.Driver.Captains.CreateAsync(captain, token).ConfigureAwait(false);
                UsageAccessService access = new UsageAccessService(db.Driver, null!, null!);
                AuthContext admin = AuthContext.Authenticated(TenantId, "usr_admin", true, true, "Test");

                // The fixture's reset times are near this date; each capture is a minute after the one before.
                DateTime captured = new DateTime(2026, 10, 31, 17, 0, 0, DateTimeKind.Utc);
                foreach (string mode in new[] { "old", "nocommand", "ok", "old" })
                {
                    captured = captured.AddMinutes(1);
                    using FakeAgyUsage agy = new FakeAgyUsage(mode);
                    await CaptureAntigravityAsync(db, reader, agy, login, captain.Id, captured, token).ConfigureAwait(false);
                    UsageSnapshotView view = (await access.LatestAsync(admin, new UsageQuery { TenantId = TenantId, CaptainId = captain.Id }).ConfigureAwait(false)).Objects.Single();
                    AssertEqual(login.Id, view.LoginId, mode);
                    AssertEqual("google", view.Provider, mode);
                    if (mode == "ok")
                    {
                        AssertEqual(UsageSnapshotStatusEnum.Ok, view.Status);
                        AssertNull(view.CapabilityReason, "nothing is missing after a good capture");
                        AssertTrue(view.Windows.Count > 0, "and its limits are shown");
                        continue;
                    }

                    AssertEqual("Unsupported/RuntimeVersionUnsupported", view.Status + "/" + view.ErrorCode, mode);
                    AssertContains("install agy 1.5.22 or later", view.CapabilityReason ?? String.Empty, mode);
                    AssertFalse(view.CapabilityReason!.Contains("someone", StringComparison.Ordinal), "the command's output is not shown");
                }
            });

            Add(cases, "antigravity_timeout_ends_the_process_tree", "An agy that hangs is stopped at the host deadline with its child process", async token =>
            {
                if (OperatingSystem.IsWindows()) return;
                using LoginTestDirectory root = new LoginTestDirectory();
                using FakeAgyUsage agy = new FakeAgyUsage("hang");
                UsageAccountResolver accounts = Accounts();
                AntigravityUsageProbe probe = agy.Probe(accounts);
                UsageProbeHostRunner runner = new UsageProbeHostRunner(Logging(), accounts, runtime => probe);
                UsageProbeHost host = AntigravityHost("rlg_agy", SignedInAntigravity(root, "antigravity"));
                host.TimeoutSeconds = 3;
                UsageProbeResult result = await runner.CaptureAsync(host, token).ConfigureAwait(false);
                AssertEqual("ProbeTimeout", result.ErrorCode);
                AssertEqual(UsageSnapshotStatusEnum.Failed, result.Status);
                int child = agy.ChildPid();
                AssertTrue(child > 0, "the fake started a child");
                bool gone = false;
                for (int i = 0; i < 50 && !gone; i++)
                {
                    try
                    {
                        using System.Diagnostics.Process process = System.Diagnostics.Process.GetProcessById(child);
                        gone = process.HasExited;
                    }
                    catch (ArgumentException) { gone = true; }
                    if (!gone) await Task.Delay(100, token).ConfigureAwait(false);
                }

                AssertTrue(gone, "the child is stopped with the tree");
            });

            Add(cases, "antigravity_group_rule_in_routing_and_quota_holds", "A used-up Claude and GPT group blocks and holds only captains that may use it; no known model is judged by the tightest group", token =>
            {
                DateTime now = DateTime.UtcNow;
                List<UsageWindow> windows = GroupWindows(now, geminiUsed: 30, claudeAndGptUsed: 100);
                Captain gemini = AntigravityCaptain("gemini-4-neon-high");
                Captain claude = AntigravityCaptain("claude-opus-5-5-high");
                Captain unknown = AntigravityCaptain(null);
                UsageSelectionSettings settings = new UsageSelectionSettings { Mode = UsageSelectionModeEnum.Enforce, Strategy = CaptainSelectionStrategyEnum.MostRemainingAllowance };
                UsageSelectionEvaluation evaluation = UsageSelectionPolicy.Evaluate(new[] { claude, unknown, gemini }.Select(c => GroupCandidate(c, windows, now)).ToList(), settings, now);
                AssertEqual(gemini.Id, evaluation.SelectedCaptainId, "the Gemini captain is chosen: " + evaluation.ReasonCode);
                Dictionary<string, UsageSelectionCandidateResult> results = evaluation.Candidates.ToDictionary(c => c.Candidate.CaptainId);
                AssertEqual((double?)70.0, results[gemini.Id].AvailablePercent, "judged by its own group");
                AssertFalse(results[claude.Id].CanSelect, "its group is used up");
                AssertFalse(results[unknown.Id].CanSelect, "no known model: the tightest group decides");

                windows = GroupWindows(now, geminiUsed: 80, claudeAndGptUsed: 20);
                evaluation = UsageSelectionPolicy.Evaluate(new[] { gemini, unknown, claude }.Select(c => GroupCandidate(c, windows, now)).ToList(), settings, now);
                AssertEqual(claude.Id, evaluation.SelectedCaptainId, "lowest usage ranks by the captain's own group");
                results = evaluation.Candidates.ToDictionary(c => c.Candidate.CaptainId);
                AssertEqual((double?)80.0, results[claude.Id].AvailablePercent);
                AssertEqual((double?)20.0, results[unknown.Id].AvailablePercent);

                UsageProbeResult observation = new UsageProbeResult { Status = UsageSnapshotStatusEnum.Ok, Source = UsageCaptureSourceEnum.AppServer, CapturedUtc = now, AccountKey = "k", Windows = GroupWindows(now, 30, 100) };
                AssertNotEqual(UsageQuotaActionEnum.Hold, UsageQuotaPolicy.Evaluate(gemini, observation, "k", 300, now).Action, "another group never holds a captain");
                AssertEqual(UsageQuotaActionEnum.Hold, UsageQuotaPolicy.Evaluate(claude, observation, "k", 300, now).Action);
                AssertEqual(UsageQuotaActionEnum.Hold, UsageQuotaPolicy.Evaluate(unknown, observation, "k", 300, now).Action);

                // A scope this rule does not own stays as it was: not applied.
                UsageSelectionCandidate other = GroupCandidate(gemini, new List<UsageWindow> { new UsageWindow { Name = "weekly", Scope = "project", UsedPercent = 10, Unit = "percent", WindowMinutes = 10080 } }, now);
                AssertFalse(other.Windows.Single().ScopeApplies, "an unrelated scope still does not apply");
                return Task.CompletedTask;
            });

            Add(cases, "antigravity_sibling_quarantine_stays_in_the_group", "A usage limit on an Antigravity captain holds siblings of its group and those with no known model, never the other group", async token =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                await SeedTenantAsync(db).ConfigureAwait(false);
                RuntimeLogin login = await db.Driver.RuntimeLogins.CreateAsync(new RuntimeLogin { TenantId = TenantId, Name = "agy", Runtime = AgentRuntimeEnum.Antigravity, Mode = RuntimeLoginModeEnum.HostDefault }, token).ConfigureAwait(false);
                List<Captain> captains = new List<Captain>();
                foreach (string? model in new[] { "claude-opus-5-5-high", "gpt-oss", "gemini-4-neon-high", null })
                {
                    Captain captain = AntigravityCaptain(model);
                    captain.LoginId = login.Id;
                    captains.Add(await CaptainAssignmentFixture.CreateAsync(db.Driver, captain).ConfigureAwait(false));
                }

                List<Captain> held = await RuntimeLoginSiblingQuarantine.QuarantineAsync(db.Driver, captains[3], "provider usage limit", DateTime.UtcNow.AddHours(1), token).ConfigureAwait(false);
                AssertEqual(0, held.Count, "a limit of an unknown group holds no captain of a known group");
                held = await RuntimeLoginSiblingQuarantine.QuarantineAsync(db.Driver, captains[0], "provider usage limit", DateTime.UtcNow.AddHours(1), token).ConfigureAwait(false);
                AssertEqual(String.Join(",", new[] { captains[1].Id, captains[3].Id }.OrderBy(i => i, StringComparer.Ordinal)), String.Join(",", held.Select(c => c.Id).OrderBy(i => i, StringComparer.Ordinal)));
                AssertEqual(CaptainStateEnum.Idle, (await db.Driver.Captains.ReadAsync(captains[2].Id, token).ConfigureAwait(false))!.State, "the Gemini captain keeps working");
            });

            Add(cases, "antigravity_summary_keeps_the_groups", "The compact login summary lists both groups and its own values are the fullest; other runtimes have no groups", token =>
            {
                DateTime now = DateTime.UtcNow;
                RuntimeLoginUsageSummaryBuilder builder = new RuntimeLoginUsageSummaryBuilder();
                UsageSnapshotView view = new UsageSnapshotView { Runtime = AgentRuntimeEnum.Antigravity, Status = UsageSnapshotStatusEnum.Ok, CapturedUtc = now, ObservedUtc = now, Windows = GroupWindows(now, 30, 90) };
                view.Windows.Add(new UsageWindow { Name = "gemini-5h", Scope = "model-group:gemini", UsedPercent = null, Unit = "percent", WindowMinutes = 300 });
                RuntimeLoginUsageSummary summary = builder.Build(new[] { view });
                AssertEqual("Gemini Models|30|,Claude and GPT models|90|", String.Join(",", summary.Groups!.Select(g => g.Name + "|" + g.WeeklyUsedPercent + "|" + g.FiveHourUsedPercent)), "an unknown or absent window stays unknown");
                AssertEqual((double?)90.0, summary.WeeklyUsedPercent, "the fullest window stands for the login");
                view.Windows = new List<UsageWindow> { new UsageWindow { Name = "seven_day", UsedPercent = 5, Unit = "percent", WindowMinutes = 10080 } };
                AssertNull(builder.Build(new[] { view }).Groups, "no groups without group windows");
                return Task.CompletedTask;
            });

            return new TestSuiteDescriptor(SuiteId, "Usage capture, keys and quota per runtime login", cases);
        }

        private static UsageAccountResolver Accounts()
        {
            return new UsageAccountResolver(HostId, new string('7', 64));
        }

        private static UsageProbeHost Host(string loginId, string? directory)
        {
            return new UsageProbeHost
            {
                TenantId = TenantId, HostId = HostId, Runtime = AgentRuntimeEnum.ClaudeCode, LoginId = loginId,
                LoginMode = RuntimeLoginModeEnum.ConfigDirectory, ConfigDirectory = directory, RenewalLeadMinutes = 30
            };
        }

        private static UsageProbeHost AntigravityHost(string? loginId, string? directory)
        {
            return new UsageProbeHost
            {
                TenantId = TenantId, HostId = HostId, Runtime = AgentRuntimeEnum.Antigravity, LoginId = loginId,
                LoginMode = loginId == null ? null : RuntimeLoginModeEnum.ConfigDirectory, ConfigDirectory = directory, TimeoutSeconds = 20
            };
        }

        private static string SignedInAntigravity(LoginTestDirectory root, string name)
        {
            string directory = root.Login(name);
            string token = Path.Combine(directory, AntigravityLoginEnvironment.TokenFileRelativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(token)!);
            File.WriteAllText(token, "synthetic");
            return directory;
        }

        private static Captain AntigravityCaptain(string? model)
        {
            return new Captain("agy-" + Guid.NewGuid().ToString("N").Substring(0, 8)) { TenantId = TenantId, Runtime = AgentRuntimeEnum.Antigravity, Model = model, UsageCaptureEnabled = true };
        }

        private static async Task CaptureAntigravityAsync(TestDatabase db, FakeRuntimeLoginReader reader, FakeAgyUsage agy, RuntimeLogin login, string captainId, DateTime captured, CancellationToken token)
        {
            LoggingModule logging = Logging();
            ArmadaSettings settings = new ArmadaSettings();
            settings.UsageCapture = new UsageCaptureSettings { Enabled = true, MinimumIntervalSeconds = 60 };
            UsageAccountResolver accounts = Accounts();
            accounts.RuntimeLogins = reader;
            AntigravityUsageProbe probe = agy.Probe(accounts, () => captured);
            LocalHostCommandExecutor executor = new LocalHostCommandExecutor { UsageProbe = new UsageProbeHostRunner(logging, accounts, runtime => probe) };
            UsageCaptureService service = new UsageCaptureService(db.Driver, settings, accounts, executor, null, logging, null, () => 1.0);
            string fingerprint = UsageAccountResolver.CaptureFingerprint(UsageCaptureModeEnum.Auto, null, login.Id)!;
            UsageCaptureGroup group = new UsageCaptureGroup
            {
                GroupKey = UsageAccountResolver.GroupKey(TenantId, HostId, AgentRuntimeEnum.Antigravity, fingerprint),
                ConfigurationRevision = UsageAccountResolver.ConfigurationRevision(HostId, AgentRuntimeEnum.Antigravity, fingerprint),
                TenantId = TenantId, HostId = HostId, Runtime = AgentRuntimeEnum.Antigravity, Mode = UsageCaptureModeEnum.Auto, EffectiveIntervalSeconds = 300,
                LoginId = login.Id, LoginMode = login.Mode, ConfigDirectory = login.ConfigDirectory, MemberCaptainIds = new List<string> { captainId }
            };
            UsageCaptureAttempt attempt = await service.TryStartAsync(group, null, token).ConfigureAwait(false);
            AssertTrue(attempt.Started, "the capture starts: " + attempt.SkippedReason);
            await attempt.Completion!.WaitAsync(TimeSpan.FromSeconds(60), token).ConfigureAwait(false);
        }

        private static List<UsageWindow> GroupWindows(DateTime now, double geminiUsed, double claudeAndGptUsed)
        {
            return new List<UsageWindow>
            {
                new UsageWindow { Name = "gemini-weekly", Scope = "model-group:gemini", UsedPercent = geminiUsed, Unit = "percent", WindowMinutes = 10080, ResetsUtc = now.AddDays(3), ResetKind = UsageWindowResetKindEnum.Fixed },
                new UsageWindow { Name = "3p-weekly", Scope = "model-group:3p", UsedPercent = claudeAndGptUsed, Unit = "percent", WindowMinutes = 10080, ResetsUtc = now.AddDays(3), ResetKind = UsageWindowResetKindEnum.Fixed }
            };
        }

        private static UsageSelectionCandidate GroupCandidate(Captain captain, List<UsageWindow> windows, DateTime now)
        {
            string fingerprint = UsageAccountResolver.CaptureFingerprint(captain)!;
            string revision = UsageAccountResolver.ConfigurationRevision(HostId, captain.Runtime, fingerprint);
            UsageSelectionAccountEvidence evidence = new UsageSelectionAccountEvidence
            {
                CaptainId = captain.Id, HostId = HostId, Runtime = captain.Runtime, AccountKey = "k", Provider = "google", ConfigurationRevision = revision,
                CaptureContextKey = UsageAccountResolver.CaptureContextKey(UsageAccountResolver.GroupKey(TenantId, HostId, captain.Runtime, fingerprint), revision),
                CapturedUtc = now, ProbeStartedUtc = now, EffectiveFromUtc = now, Status = UsageSnapshotStatusEnum.Ok, Source = UsageCaptureSourceEnum.AppServer,
                EffectiveIntervalSeconds = 300, WindowsJson = UsageWindowsJson.Serialize(windows)
            };
            UsageSelectionCandidate candidate = new UsageSelectionCandidate { CaptainId = captain.Id, Model = captain.Model, Capacity = 1 };
            UsageSelectionEvidenceBuilder.Apply(candidate, captain, evidence, new List<UsageSelectionBudgetTotals>(), TenantId, true);
            return candidate;
        }

        private static long InMinutes(int minutes)
        {
            return DateTimeOffset.UtcNow.AddMinutes(minutes).ToUnixTimeMilliseconds();
        }

        private static string Usage(double fiveHour)
        {
            string reset = DateTime.UtcNow.AddHours(3).ToString("o", CultureInfo.InvariantCulture);
            return "{\"five_hour\":{\"utilization\":" + fiveHour.ToString(CultureInfo.InvariantCulture) + ",\"resets_at\":\"" + reset + "\"},\"seven_day\":{\"utilization\":4,\"resets_at\":\"" + DateTime.UtcNow.AddDays(3).ToString("o", CultureInfo.InvariantCulture) + "\"}}";
        }

        private static FakeOAuthHandler UsageByBearer(Dictionary<string, double> used)
        {
            FakeOAuthHandler handler = new FakeOAuthHandler();
            handler.Respond = (uri, body) =>
            {
                string bearer = handler.Bearers.Last();
                return used.TryGetValue(bearer, out double percent) ? FakeOAuthHandler.Json(HttpStatusCode.OK, Usage(percent)) : new HttpResponseMessage(HttpStatusCode.Unauthorized);
            };
            return handler;
        }

        private static async Task SeedTenantAsync(TestDatabase db)
        {
            try { await db.Driver.Tenants.CreateAsync(new TenantMetadata { Id = TenantId, Name = "Usage Per Login Tenant" }).ConfigureAwait(false); }
            catch (Exception) { }
        }

        private static LoggingModule Logging()
        {
            LoggingModule logging = LocalLogging.Create();
            return logging;
        }

        private static void Add(List<TestCaseDescriptor> cases, string id, string name, Func<CancellationToken, Task> body)
        {
            cases.Add(new TestCaseDescriptor(suiteId: SuiteId, caseId: id, displayName: name, executeAsync: body, tags: new List<string> { TestTags.Positive }));
        }

        /// <summary>
        /// A fake <c>agy</c> with the behavior that makes isolation matter: without forced file storage it answers any profile
        /// with the host account. It records each <c>usage</c> call with the variables that decide the account.
        /// </summary>
        private sealed class FakeAgyUsage : IDisposable
        {
            private readonly string _Directory;
            private readonly string _Executable;

            public FakeAgyUsage(string mode)
            {
                _Directory = Path.Combine(Path.GetTempPath(), "armada-fake-agy-usage-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(_Directory);
                _Executable = Path.Combine(_Directory, "agy");
                string own = File.ReadAllText(Path.Combine(DashboardSource.RepoRoot(), "src", "Test.Shared", "Fixtures", "Usage", "antigravity-usage-v1.sanitized.json"));
                File.WriteAllText(Path.Combine(_Directory, "own.json"), own);
                File.WriteAllText(Path.Combine(_Directory, "host.json"), own.Replace("0.25", "0.99"));
                string script = "#!/bin/sh\n"
                    + "here='" + _Directory + "'\nmode='" + mode + "'\n"
                    + "if [ \"$1\" = \"--version\" ]; then if [ $mode = old ]; then echo 1.5.18; else echo 1.6.7; fi; exit 0; fi\n"
                    + "dir=''\nprev=''\nusage=''\nfor a in \"$@\"; do if [ \"$prev\" = \"--gemini_dir\" ]; then dir=\"$a\"; fi; if [ \"$a\" = usage ]; then usage=1; fi; prev=\"$a\"; done\n"
                    + "if [ -n \"$dir\" ]; then mkdir -p \"$dir/antigravity-cli\"; fi\n"
                    + "account=host\nif [ -n \"$dir\" ] && [ $mode != leak ] && [ \"$AGY_CLI_FORCE_FILE_TOKEN_STORAGE\" = true ]; then account=own; fi\n"
                    + "if [ -n \"$usage\" ]; then ssh=no; if [ -n \"$SSH_CONNECTION\" ]; then ssh=yes; fi; echo \"$* force=$AGY_CLI_FORCE_FILE_TOKEN_STORAGE update=$AGY_CLI_DISABLE_AUTO_UPDATE ssh=$ssh\" >> \"$here/usage.txt\"; fi\n"
                    + "if [ $account = own ] && [ ! -f \"$dir/antigravity-cli/antigravity-oauth-token\" ]; then echo 'Error: Please sign in to view available models.' >&2; exit 1; fi\n"
                    + "if [ -z \"$usage\" ]; then echo gemini-4-neon-high; exit 0; fi\n"
                    + "case $mode in\n"
                    + "  signedout) echo 'Error: Please sign in to view account usage. someone' >&2; exit 1 ;;\n"
                    + "  nocommand) echo 'Error: unexpected argument \"usage\" someone' >&2; exit 2 ;;\n"
                    + "  fail) echo 'someone: backend failed' >&2; exit 5 ;;\n"
                    + "  garbage) echo 'someone is not json' ;;\n"
                    + "  oversize) head -c 70000 /dev/zero | tr '\\0' 'a' ;;\n"
                    + "  hang) sleep 60 & echo $! > \"$here/child.pid\"; wait ;;\n"
                    + "  *) cat \"$here/$account.json\" ;;\n"
                    + "esac\n";
                File.WriteAllText(_Executable, script);
                if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(_Executable, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            }

            public AntigravityUsageProbe Probe(UsageAccountResolver accounts, Func<DateTime>? clock = null)
            {
                return new AntigravityUsageProbe(accounts, _Executable, new AntigravityCompatibilityProbe(), clock ?? (() => new DateTime(2026, 10, 31, 17, 0, 0, DateTimeKind.Utc)));
            }

            public List<string> UsageCalls()
            {
                string path = Path.Combine(_Directory, "usage.txt");
                return File.Exists(path) ? File.ReadAllLines(path).ToList() : new List<string>();
            }

            public int ChildPid()
            {
                string path = Path.Combine(_Directory, "child.pid");
                return File.Exists(path) && Int32.TryParse(File.ReadAllText(path).Trim(), out int pid) ? pid : 0;
            }

            public void Dispose()
            {
                try { Directory.Delete(_Directory, true); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }
    }
}
