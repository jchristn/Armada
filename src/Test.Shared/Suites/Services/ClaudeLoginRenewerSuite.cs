namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Net;
    using System.Net.Http;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Runtimes;
    using Armada.Runtimes.Logins;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// ML-4.7 and ML-4.9 Services.ClaudeLoginRenewer: an idle Claude Code sign-in is renewed on its host within the lead
    /// time or after a 401, only under the login's exclusive lease, after re-reading the freshest copy (so another process's
    /// renewal is never repeated), file first and then the scoped Keychain item; invalid_grant signs the login out and every
    /// other failure changes nothing. The request shape is pinned to Claude Code 2.1.332. Every case runs against an
    /// in-process token endpoint, an in-memory Keychain and temp directories, on every OS.
    /// </summary>
    public sealed class ClaudeLoginRenewerSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.ClaudeLoginRenewer";
        private const string LoginId = "rlg_renewer_test";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            Add(cases, "near_expiry_renews_file_then_keychain", "A sign-in inside the lead time is renewed with Claude Code's request shape and saved to the file and the Keychain", async token =>
            {
                using LoginTestDirectory root = new LoginTestDirectory();
                string directory = root.Login("near");
                FakeClaudeKeychain keychain = new FakeClaudeKeychain();
                LoginTestDirectory.WriteFile(directory, LoginTestDirectory.Claude("old", InMinutes(10)));
                FakeOAuthHandler handler = Grant("synthetic-new", "synthetic-new-refresh", 28800);
                ClaudeLoginRenewer renewer = Renewer(new RuntimeLoginLeases(), keychain, handler);
                long before = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                RuntimeLoginRenewalReport report = await renewer.RenewIfDueAsync(LoginId, directory, 30, null, token).ConfigureAwait(false);
                AssertEqual(RuntimeLoginRenewalOutcomeEnum.Renewed, report.Outcome);
                AssertEqual(1, handler.Requests.Count, "one token request");
                AssertEqual("POST https://platform.claude.com/v1/oauth/token", handler.Requests[0], "Claude Code's token endpoint");
                ClaudeTokenRequest sent = JsonSerializer.Deserialize<ClaudeTokenRequest>(handler.Bodies[0])!;
                AssertEqual("refresh_token", sent.GrantType);
                AssertEqual("synthetic-old-refresh", sent.RefreshToken, "the saved refresh token is sent");
                AssertEqual("9d1c250a-e61b-44d9-88ed-5944d1962f5e", sent.ClientId, "Claude Code's client id when the login records none");
                AssertEqual("user:inference user:profile", sent.Scope, "the saved scopes, space separated");
                ClaudeOAuthCredential saved = Stored(LoginTestDirectory.ReadFile(directory));
                AssertEqual("synthetic-new", saved.AccessToken);
                AssertEqual("synthetic-new-refresh", saved.RefreshToken, "a rotated refresh token is saved");
                AssertTrue(saved.ExpiresAt >= before + 28800L * 1000 && saved.ExpiresAt <= DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + 28800L * 1000, "expiresAt is now plus expires_in");
                AssertEqual("max", saved.SubscriptionType, "fields the renewer does not change are kept");
                AssertEqual(LoginTestDirectory.ReadFile(directory), keychain.Items[ClaudeCredentialStore.ServiceName(directory)], "the scoped Keychain item matches the file");
                AssertNull(report.LoginExpiresUtc, "no refresh chain end is stored, so no sign-in end is reported (never the access token's expiry)");
                AssertFalse(JsonSerializer.Serialize(report).Contains("synthetic", StringComparison.Ordinal), "the report carries no token material");
            });

            Add(cases, "fresh_sign_in_is_not_renewed", "A sign-in outside the lead time is left alone and nothing is sent", async token =>
            {
                using LoginTestDirectory root = new LoginTestDirectory();
                string directory = root.Login("fresh");
                LoginTestDirectory.WriteFile(directory, LoginTestDirectory.Claude("fresh", InMinutes(120)));
                FakeOAuthHandler handler = Grant("synthetic-x", null, 100);
                RuntimeLoginRenewalReport report = await Renewer(new RuntimeLoginLeases(), null, handler).RenewIfDueAsync(LoginId, directory, 30, null, token).ConfigureAwait(false);
                AssertEqual(RuntimeLoginRenewalOutcomeEnum.NotNeeded, report.Outcome);
                AssertEqual(0, handler.Requests.Count);
                AssertFalse(report.Attempted, "a fresh check is not a renewal attempt");
            });

            Add(cases, "report_carries_sign_in_end_not_token_expiry", "A renewal and a fresh check report when the sign-in ends (refreshTokenExpiresAt), kept through a refresh unless the server sends a new one, never the access token's expiry", async token =>
            {
                using LoginTestDirectory root = new LoginTestDirectory();
                string directory = root.Login("chain");
                long chainEnd = DateTimeOffset.UtcNow.AddDays(25).ToUnixTimeMilliseconds();
                DateTime chainEndUtc = DateTimeOffset.FromUnixTimeMilliseconds(chainEnd).UtcDateTime;
                LoginTestDirectory.WriteFile(directory, WithChainEnd(LoginTestDirectory.Claude("chain", InMinutes(120)), chainEnd));
                RuntimeLoginRenewalReport fresh = await Renewer(new RuntimeLoginLeases(), null, Grant("synthetic-x", null, 100)).RenewIfDueAsync(LoginId, directory, 30, null, token).ConfigureAwait(false);
                AssertEqual(RuntimeLoginRenewalOutcomeEnum.NotNeeded, fresh.Outcome);
                AssertEqual(chainEndUtc, fresh.LoginExpiresUtc, "a fresh check reports the sign-in end");

                LoginTestDirectory.WriteFile(directory, WithChainEnd(LoginTestDirectory.Claude("chain", InMinutes(10)), chainEnd));
                RuntimeLoginRenewalReport kept = await Renewer(new RuntimeLoginLeases(), null, Grant("synthetic-new", "synthetic-new-refresh", 28800)).RenewIfDueAsync(LoginId, directory, 30, null, token).ConfigureAwait(false);
                AssertEqual(RuntimeLoginRenewalOutcomeEnum.Renewed, kept.Outcome);
                AssertEqual(chainEndUtc, kept.LoginExpiresUtc, "renewing the access token does not move the sign-in end");
                AssertTrue(kept.LoginExpiresUtc!.Value > DateTime.UtcNow.AddDays(7), "not the new access token's expiry, eight hours out");

                LoginTestDirectory.WriteFile(directory, WithChainEnd(LoginTestDirectory.Claude("chain", InMinutes(10)), chainEnd));
                FakeOAuthHandler extended = new FakeOAuthHandler { Respond = (uri, body) => FakeOAuthHandler.Json(HttpStatusCode.OK, "{\"access_token\":\"synthetic-ext\",\"refresh_token\":\"synthetic-ext-refresh\",\"expires_in\":28800,\"refresh_token_expires_in\":2592000,\"token_type\":\"Bearer\"}") };
                DateTime before = DateTime.UtcNow;
                RuntimeLoginRenewalReport moved = await Renewer(new RuntimeLoginLeases(), null, extended).RenewIfDueAsync(LoginId, directory, 30, null, token).ConfigureAwait(false);
                AssertEqual(RuntimeLoginRenewalOutcomeEnum.Renewed, moved.Outcome);
                AssertTrue(moved.LoginExpiresUtc >= before.AddDays(30).AddSeconds(-1) && moved.LoginExpiresUtc <= DateTime.UtcNow.AddDays(30).AddSeconds(1), "a chain end the server sends is reported");
            });

            Add(cases, "rejected_by_usage_renews_before_expiry", "A 401 from the usage endpoint renews a sign-in that has not reached its lead time", async token =>
            {
                using LoginTestDirectory root = new LoginTestDirectory();
                string directory = root.Login("rejected");
                long expires = InMinutes(240);
                LoginTestDirectory.WriteFile(directory, LoginTestDirectory.Claude("rejected", expires));
                FakeOAuthHandler handler = Grant("synthetic-after-401", null, 3600);
                RuntimeLoginRenewalReport report = await Renewer(new RuntimeLoginLeases(), null, handler).RenewIfDueAsync(LoginId, directory, 30, expires, token).ConfigureAwait(false);
                AssertEqual(RuntimeLoginRenewalOutcomeEnum.Renewed, report.Outcome);
                ClaudeOAuthCredential saved = Stored(LoginTestDirectory.ReadFile(directory));
                AssertEqual("synthetic-after-401", saved.AccessToken);
                AssertEqual("synthetic-rejected-refresh", saved.RefreshToken, "an omitted refresh token keeps the existing one");
            });

            Add(cases, "already_renewed_by_another_process_is_not_repeated", "Under the lock the freshest copy is re-read; a newer Keychain login renewed elsewhere is not refreshed again", async token =>
            {
                using LoginTestDirectory root = new LoginTestDirectory();
                string directory = root.Login("raced");
                FakeClaudeKeychain keychain = new FakeClaudeKeychain();
                long rejected = InMinutes(5);
                LoginTestDirectory.WriteFile(directory, LoginTestDirectory.Claude("stale", rejected));
                keychain.Items[ClaudeCredentialStore.ServiceName(directory)] = LoginTestDirectory.Claude("renewed-elsewhere", InMinutes(480));
                FakeOAuthHandler handler = Grant("synthetic-should-not-happen", null, 3600);
                RuntimeLoginRenewalReport report = await Renewer(new RuntimeLoginLeases(), keychain, handler).RenewIfDueAsync(LoginId, directory, 30, rejected, token).ConfigureAwait(false);
                AssertEqual(RuntimeLoginRenewalOutcomeEnum.NotNeeded, report.Outcome, "the other process's renewal stands");
                AssertEqual(0, handler.Requests.Count, "no request with a spent refresh token");
                AssertEqual(0, keychain.Writes);
            });

            Add(cases, "keychain_refresh_token_is_preferred_when_fresher", "A due login renews with the Keychain's newer refresh token, never the file's older one", async token =>
            {
                using LoginTestDirectory root = new LoginTestDirectory();
                string directory = root.Login("prefer");
                FakeClaudeKeychain keychain = new FakeClaudeKeychain();
                LoginTestDirectory.WriteFile(directory, LoginTestDirectory.Claude("file", InMinutes(1)));
                keychain.Items[ClaudeCredentialStore.ServiceName(directory)] = LoginTestDirectory.Claude("keychain", InMinutes(10));
                FakeOAuthHandler handler = Grant("synthetic-new", null, 3600);
                await Renewer(new RuntimeLoginLeases(), keychain, handler).RenewIfDueAsync(LoginId, directory, 30, null, token).ConfigureAwait(false);
                AssertEqual("synthetic-keychain-refresh", JsonSerializer.Deserialize<ClaudeTokenRequest>(handler.Bodies[0])!.RefreshToken);
            });

            Add(cases, "running_mission_holds_the_lease", "While a mission holds the login's shared lease the renewer answers InUse and sends nothing", async token =>
            {
                using LoginTestDirectory root = new LoginTestDirectory();
                string directory = root.Login("busy");
                string original = LoginTestDirectory.Claude("busy", InMinutes(1));
                LoginTestDirectory.WriteFile(directory, original);
                RuntimeLoginLeases leases = new RuntimeLoginLeases();
                FakeOAuthHandler handler = Grant("synthetic-x", null, 3600);
                using (IDisposable mission = await leases.AcquireSharedAsync(LoginId, token).ConfigureAwait(false))
                {
                    RuntimeLoginRenewalReport report = await Renewer(leases, null, handler).RenewIfDueAsync(LoginId, directory, 30, null, token).ConfigureAwait(false);
                    AssertEqual(RuntimeLoginRenewalOutcomeEnum.InUse, report.Outcome);
                }

                AssertEqual(0, handler.Requests.Count);
                AssertEqual(original, LoginTestDirectory.ReadFile(directory), "the running session keeps ownership of its tokens");
                AssertEqual(0, leases.SharedCount(LoginId));
                AssertTrue(leases.TryAcquireExclusive(LoginId, out IDisposable? after), "the renewer released nothing it did not hold");
                after!.Dispose();
            });

            Add(cases, "invalid_grant_signs_the_login_out", "invalid_grant is Rejected, changes no copy, and the applier moves the login to SignedOut", async token =>
            {
                using LoginTestDirectory root = new LoginTestDirectory();
                string directory = root.Login("revoked");
                string original = LoginTestDirectory.Claude("revoked", InMinutes(1));
                LoginTestDirectory.WriteFile(directory, original);
                FakeOAuthHandler handler = new FakeOAuthHandler { Respond = (uri, body) => FakeOAuthHandler.Json(HttpStatusCode.BadRequest, "{\"error\":\"invalid_grant\"}") };
                RuntimeLoginRenewalReport report = await Renewer(new RuntimeLoginLeases(), null, handler).RenewIfDueAsync(LoginId, directory, 30, null, token).ConfigureAwait(false);
                AssertEqual(RuntimeLoginRenewalOutcomeEnum.Rejected, report.Outcome);
                AssertEqual(original, LoginTestDirectory.ReadFile(directory));
                RuntimeLogin login = new RuntimeLogin { Name = "personal@example.com", Status = RuntimeLoginStatusEnum.SignedIn };
                RuntimeLoginRenewalApplier.Apply(login, report);
                AssertEqual(RuntimeLoginStatusEnum.SignedOut, login.Status);
                AssertContains("Sign in again", login.StatusDetail ?? "");
                AssertEqual(RuntimeLoginRenewalOutcomeEnum.Rejected, login.LastRenewalOutcome);
                AssertNull(login.LastRenewedUtc, "a rejected renewal is not a renewal");
            });

            Add(cases, "other_failures_change_nothing", "A 500, a 400 without invalid_grant, a malformed answer and an oversize answer fail without changing the login", async token =>
            {
                using LoginTestDirectory root = new LoginTestDirectory();
                string directory = root.Login("failing");
                string original = LoginTestDirectory.Claude("failing", InMinutes(1));
                LoginTestDirectory.WriteFile(directory, original);
                List<Func<HttpResponseMessage>> answers = new List<Func<HttpResponseMessage>>
                {
                    () => FakeOAuthHandler.Json(HttpStatusCode.InternalServerError, "{}"),
                    () => FakeOAuthHandler.Json(HttpStatusCode.BadRequest, "{\"error\":\"invalid_request\"}"),
                    () => FakeOAuthHandler.Json(HttpStatusCode.OK, "{\"access_token\":\"\"}"),
                    () => FakeOAuthHandler.Json(HttpStatusCode.OK, "not json"),
                    () => FakeOAuthHandler.Json(HttpStatusCode.OK, "{\"access_token\":\"synthetic-big\",\"expires_in\":3600,\"pad\":\"" + new string('x', 70000) + "\"}")
                };
                foreach (Func<HttpResponseMessage> answer in answers)
                {
                    FakeOAuthHandler handler = new FakeOAuthHandler { Respond = (uri, body) => answer() };
                    RuntimeLoginRenewalReport report = await Renewer(new RuntimeLoginLeases(), null, handler).RenewIfDueAsync(LoginId, directory, 30, null, token).ConfigureAwait(false);
                    AssertEqual(RuntimeLoginRenewalOutcomeEnum.Failed, report.Outcome);
                    AssertEqual(original, LoginTestDirectory.ReadFile(directory), "a failed renewal changes nothing");
                }
            });

            Add(cases, "unreadable_keychain_fails_without_a_request", "A locked Keychain fails the renewal before any request, so an older refresh token is never spent", async token =>
            {
                using LoginTestDirectory root = new LoginTestDirectory();
                string directory = root.Login("locked");
                LoginTestDirectory.WriteFile(directory, LoginTestDirectory.Claude("locked", InMinutes(1)));
                FakeClaudeKeychain keychain = new FakeClaudeKeychain { Locked = true };
                FakeOAuthHandler handler = Grant("synthetic-x", null, 3600);
                RuntimeLoginRenewalReport report = await Renewer(new RuntimeLoginLeases(), keychain, handler).RenewIfDueAsync(LoginId, directory, 30, null, token).ConfigureAwait(false);
                AssertEqual(RuntimeLoginRenewalOutcomeEnum.Failed, report.Outcome);
                AssertEqual(0, handler.Requests.Count);
            });

            Add(cases, "keychain_write_failure_keeps_the_file", "When the Keychain rejects the new login the file still holds it, so the next launch restores it", async token =>
            {
                using LoginTestDirectory root = new LoginTestDirectory();
                string directory = root.Login("half");
                LoginTestDirectory.WriteFile(directory, LoginTestDirectory.Claude("half", InMinutes(1)));
                FakeClaudeKeychain keychain = new FakeClaudeKeychain { RejectWrites = true };
                FakeOAuthHandler handler = Grant("synthetic-half-new", null, 3600);
                RuntimeLoginRenewalReport report = await Renewer(new RuntimeLoginLeases(), keychain, handler).RenewIfDueAsync(LoginId, directory, 30, null, token).ConfigureAwait(false);
                AssertEqual(RuntimeLoginRenewalOutcomeEnum.Renewed, report.Outcome);
                AssertEqual("synthetic-half-new", Stored(LoginTestDirectory.ReadFile(directory)).AccessToken);
            });

            Add(cases, "missing_login_is_rejected", "A directory with no usable sign-in reports Rejected without a request", async token =>
            {
                using LoginTestDirectory root = new LoginTestDirectory();
                string directory = root.Login("missing");
                FakeOAuthHandler handler = Grant("synthetic-x", null, 3600);
                RuntimeLoginRenewalReport report = await Renewer(new RuntimeLoginLeases(), null, handler).RenewIfDueAsync(LoginId, directory, 30, null, token).ConfigureAwait(false);
                AssertEqual(RuntimeLoginRenewalOutcomeEnum.Rejected, report.Outcome);
                AssertEqual(0, handler.Requests.Count);
            });

            Add(cases, "settings_are_validated", "Timeout, response cap and endpoint are configurable with clamped bounds", token =>
            {
                ClaudeLoginRenewer renewer = new ClaudeLoginRenewer(new RuntimeLoginLeases(), new ClaudeKeychainBridge(null), new HttpClient(new FakeOAuthHandler()));
                renewer.TimeoutSeconds = 0; AssertEqual(1, renewer.TimeoutSeconds);
                renewer.TimeoutSeconds = 9999; AssertEqual(120, renewer.TimeoutSeconds);
                renewer.MaximumResponseBytes = 1; AssertEqual(1024, renewer.MaximumResponseBytes);
                renewer.MaximumResponseBytes = int.MaxValue; AssertEqual(1048576, renewer.MaximumResponseBytes);
                AssertThrows<ArgumentNullException>(() => renewer.Endpoint = null!);
                Armada.Core.Settings.RuntimeLoginSettings settings = new Armada.Core.Settings.RuntimeLoginSettings();
                AssertEqual(30, settings.RenewalLeadMinutes); AssertEqual(15, settings.UsageRefreshMinutes);
                settings.RenewalLeadMinutes = 1; AssertEqual(5, settings.RenewalLeadMinutes);
                settings.RenewalLeadMinutes = 1000; AssertEqual(240, settings.RenewalLeadMinutes);
                settings.UsageRefreshMinutes = 1; AssertEqual(5, settings.UsageRefreshMinutes);
                settings.UsageRefreshMinutes = 1000; AssertEqual(120, settings.UsageRefreshMinutes);
                settings.VerifyIntervalMinutes = 1; AssertEqual(5, settings.VerifyIntervalMinutes);
                settings.ProbeTimeoutSeconds = 1000; AssertEqual(120, settings.ProbeTimeoutSeconds);
                settings.ManagedRoot = " "; AssertEqual(TestLoginPaths.DefaultManagedRoot, settings.ManagedRoot);
                return Task.CompletedTask;
            });

            Add(cases, "renewal_applier_tracks_streaks", "Two failures in a row ask for a notification once; a renewal resets the streak and records the time", token =>
            {
                RuntimeLogin login = new RuntimeLogin { Name = "work@example.net", Status = RuntimeLoginStatusEnum.SignedIn };
                DateTime now = DateTime.UtcNow;
                AssertFalse(RuntimeLoginRenewalApplier.Apply(login, RuntimeLoginRenewalReport.Create(RuntimeLoginRenewalOutcomeEnum.NotNeeded, now, now.AddHours(3))));
                AssertEqual(now.AddHours(3), login.LoginExpiresUtc, "a fresh check still reports the expiry");
                AssertNull(login.LastRenewalOutcome, "a fresh check is not an attempt");
                AssertFalse(RuntimeLoginRenewalApplier.Apply(login, RuntimeLoginRenewalReport.Create(RuntimeLoginRenewalOutcomeEnum.InUse, now, null)));
                AssertFalse(RuntimeLoginRenewalApplier.Apply(login, RuntimeLoginRenewalReport.Create(RuntimeLoginRenewalOutcomeEnum.Failed, now, null)));
                AssertTrue(RuntimeLoginRenewalApplier.Apply(login, RuntimeLoginRenewalReport.Create(RuntimeLoginRenewalOutcomeEnum.Failed, now, null)), "the second failure in a row notifies");
                AssertFalse(RuntimeLoginRenewalApplier.Apply(login, RuntimeLoginRenewalReport.Create(RuntimeLoginRenewalOutcomeEnum.Failed, now, null)), "only once");
                AssertEqual(3, login.RenewalFailureStreak);
                AssertEqual(RuntimeLoginStatusEnum.SignedIn, login.Status, "a network failure never signs a login out");
                AssertFalse(RuntimeLoginRenewalApplier.Apply(login, RuntimeLoginRenewalReport.Create(RuntimeLoginRenewalOutcomeEnum.Renewed, now, now.AddHours(8))));
                AssertEqual(0, login.RenewalFailureStreak);
                AssertEqual(now, login.LastRenewedUtc);
                AssertEqual(RuntimeLoginRenewalOutcomeEnum.Renewed, login.LastRenewalOutcome);
                return Task.CompletedTask;
            });

            return new TestSuiteDescriptor(SuiteId, "Claude idle sign-in renewal for runtime logins", cases);
        }

        private static long InMinutes(int minutes)
        {
            return DateTimeOffset.UtcNow.AddMinutes(minutes).ToUnixTimeMilliseconds();
        }

        private static string WithChainEnd(string credential, long refreshTokenExpiresAt)
        {
            return credential.Replace("\"scopes\":", "\"refreshTokenExpiresAt\":" + refreshTokenExpiresAt.ToString(System.Globalization.CultureInfo.InvariantCulture) + ",\"scopes\":", StringComparison.Ordinal);
        }

        private static FakeOAuthHandler Grant(string accessToken, string? refreshToken, long expiresIn)
        {
            string refresh = refreshToken == null ? "" : ",\"refresh_token\":\"" + refreshToken + "\"";
            string json = "{\"access_token\":\"" + accessToken + "\"" + refresh + ",\"expires_in\":" + expiresIn + ",\"token_type\":\"Bearer\"}";
            return new FakeOAuthHandler { Respond = (uri, body) => FakeOAuthHandler.Json(HttpStatusCode.OK, json) };
        }

        private static ClaudeLoginRenewer Renewer(RuntimeLoginLeases leases, FakeClaudeKeychain? keychain, FakeOAuthHandler handler)
        {
            return new ClaudeLoginRenewer(leases, new ClaudeKeychainBridge(keychain), new HttpClient(handler));
        }

        private static ClaudeOAuthCredential Stored(string? text)
        {
            ClaudeCredentialDocument? document = ClaudeCredentialStore.Parse(text);
            AssertNotNull(document?.ClaudeAiOauth, "the saved login parses");
            return document.ClaudeAiOauth;
        }

        private static void Add(List<TestCaseDescriptor> cases, string id, string name, Func<CancellationToken, Task> body)
        {
            cases.Add(new TestCaseDescriptor(suiteId: SuiteId, caseId: id, displayName: name, executeAsync: body, tags: new List<string> { TestTags.Positive }));
        }
    }
}
