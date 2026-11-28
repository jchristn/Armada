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
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            return logging;
        }

        private static void Add(List<TestCaseDescriptor> cases, string id, string name, Func<CancellationToken, Task> body)
        {
            cases.Add(new TestCaseDescriptor(suiteId: SuiteId, caseId: id, displayName: name, executeAsync: body, tags: new List<string> { TestTags.Positive }));
        }
    }
}
