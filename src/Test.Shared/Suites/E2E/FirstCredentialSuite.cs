namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net.Http;
    using System.Net.WebSockets;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Armada.Runtimes.Mcp;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// How the first person and the first machine get a credential, and what each kind of credential opens.
    /// </summary>
    public sealed class FirstCredentialSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.FirstCredential";
        private const string EnrollmentCode = "CANARY-ENROLL-CODE2-ABCDE-FGHJK";

        /// <summary>
        /// Build the descriptor.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "First credential", new List<TestCaseDescriptor>
            {
                Case("new_installation_shows_a_generated_password_once", "A new Admiral makes a password, shows it once in an owner-only file, and accepts nothing well-known", TestTags.Positive, GeneratedAsync),
                Case("initial_password_variable", "ARMADA_INITIAL_ADMIN_PASSWORD sets the first password, leaves no file, and is removed from the process", TestTags.Positive, InitialPasswordAsync),
                Case("enrollment_code_variable_works_once", "ARMADA_ENROLLMENT_CODE gives one token, also after a restart with the same value", TestTags.Positive, EnrollmentVariableAsync),
                Case("upgraded_admin_signs_in_with_a_code", "An administrator without a password signs in with the one-time code and sets one", TestTags.Positive, CodeAsync),
                Case("lost_password_is_reset_on_the_host", "Whoever holds the database resets an administrator: the old password and sessions end, a code signs in once and sets a password, and an event says so", TestTags.Positive, ResetAsync),
                Case("network_listener_needs_no_switch", "A network listener starts on a new installation, because nothing known opens it", TestTags.Positive, NetworkAsync),
                Case("the_route_decides_the_kind", "The server sets the kind from the route, and each kind opens only its own surface", TestTags.Negative, KindsAsync),
                Case("harbor_credential_opens_its_own_link_only", "A Harbor credential is accepted by the link for its Harbor, and no other token is", TestTags.Negative, HarborLinkAsync),
                Case("link_without_a_credential_is_refused_at_once", "A link that needs a credential and has none is answered and closed at once", TestTags.Negative, LinkWithoutCredentialAsync),
                Case("enrollment_code_for_a_harbor", "A code made in an elevated session gives one Harbor credential", TestTags.Positive, HarborCodeAsync),
                Case("no_token_acts_as_a_person", "No personal, harness or Harbor token creates a user, sets a password or restores a backup", TestTags.Negative, PersonActsAsync),
                Case("sessions_are_found_by_hash", "A session is stored as a hash of its value, found by it, and nowhere in the clear", TestTags.Positive, SessionHashAsync)
            });
        }

        private static async Task GeneratedAsync(CancellationToken ct)
        {
            string data = TestTemp.NewDirectory("first-credential");
            using InProcessArmadaServer server = await InProcessArmadaServer.StartAsync(data, Sqlite(data)).ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            string notice = Path.Combine(data, FirstCredentialService.NoticeFileName);
            AssertTrue(File.Exists(notice), "the notice exists until the first sign-in");
            if (!OperatingSystem.IsWindows()) AssertEqual(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(notice), "owner only");
            string password = Value(notice, "Password: ");
            AssertTrue(password.Length >= 16, "long");

            foreach (string known in new[] { Constants.DefaultUserPassword, TestAdmin.Password, "admin" })
                AssertFalse((await CredentialApi.SignInAsync(client, known).ConfigureAwait(false)).Success, "refuses " + known);
            CredentialApi.AssertStatus(401, await CredentialApi.SendAsync(client, HttpMethod.Get, "/api/v1/fleets", null, Constants.DefaultBearerToken).ConfigureAwait(false), "the former default token");

            foreach (string log in Directory.GetFiles(data, "*.log*", SearchOption.AllDirectories))
                AssertFalse((await ReadSharedAsync(log).ConfigureAwait(false)).Contains(password, StringComparison.Ordinal), "not in " + log);

            AuthenticateResult session = await CredentialApi.SignInAsync(client, password).ConfigureAwait(false);
            AssertTrue(session.Success, "the shown password signs in");
            AssertFalse(session.PasswordChangeRequired, "it is nobody else's, so it may stay");
            AssertFalse(File.Exists(notice), "the notice is gone after the sign-in");
            AssertTrue(session.GeneratedPassword, "a client is told to offer another password, because this one is written nowhere any more");
            AssertFalse((await CredentialApi.SignInAsync(client, password).ConfigureAwait(false)).GeneratedPassword, "once");

            server.Stop();
            await server.StartAgainAsync().ConfigureAwait(false);
            AssertFalse(File.Exists(notice), "a later start shows nothing");
            using HttpClient later = Anonymous(server);
            CredentialApi.AssertStatus(200, await CredentialApi.SendAsync(later, HttpMethod.Get, "/api/v1/whoami", null, session.Token).ConfigureAwait(false), "the session outlives the restart");
        }

        private static async Task InitialPasswordAsync(CancellationToken ct)
        {
            string data = TestTemp.NewDirectory("first-credential");
            Environment.SetEnvironmentVariable(FirstCredentialService.InitialAdminPasswordEnvironmentVariable, "canary-initial-password");
            try
            {
                using InProcessArmadaServer server = await InProcessArmadaServer.StartAsync(data, Sqlite(data)).ConfigureAwait(false);
                using HttpClient client = Anonymous(server);
                AssertNull(Environment.GetEnvironmentVariable(FirstCredentialService.InitialAdminPasswordEnvironmentVariable), "nothing the Admiral starts inherits it");
                AssertFalse(File.Exists(Path.Combine(data, FirstCredentialService.NoticeFileName)), "nothing to show");
                AssertTrue((await CredentialApi.SignInAsync(client, "canary-initial-password").ConfigureAwait(false)).Success, "signs in");
                server.Stop();

                // A password that exists is never replaced by the variable.
                Environment.SetEnvironmentVariable(FirstCredentialService.InitialAdminPasswordEnvironmentVariable, "another-canary-password");
                await server.StartAgainAsync().ConfigureAwait(false);
                using HttpClient later = Anonymous(server);
                AssertFalse((await CredentialApi.SignInAsync(later, "another-canary-password").ConfigureAwait(false)).Success, "not replaced");
            }
            finally
            {
                Environment.SetEnvironmentVariable(FirstCredentialService.InitialAdminPasswordEnvironmentVariable, null);
            }

            foreach (string bad in new[] { "short", Constants.DefaultUserPassword })
            {
                Environment.SetEnvironmentVariable(FirstCredentialService.InitialAdminPasswordEnvironmentVariable, bad);
                try
                {
                    string refused = TestTemp.NewDirectory("first-credential");
                    await AssertThrowsAsync<InvalidOperationException>(() => InProcessArmadaServer.StartAsync(refused, Sqlite(refused)), bad).ConfigureAwait(false);
                }
                finally
                {
                    Environment.SetEnvironmentVariable(FirstCredentialService.InitialAdminPasswordEnvironmentVariable, null);
                }
            }
        }

        private static async Task ResetAsync(CancellationToken ct)
        {
            string data = TestTemp.NewDirectory("first-credential");
            using InProcessArmadaServer server = await InProcessArmadaServer.StartAsync(data, Sqlite(data)).ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            string lost = Value(Path.Combine(data, FirstCredentialService.NoticeFileName), "Password: ");
            AuthenticateResult old = await CredentialApi.SignInAsync(client, lost).ConfigureAwait(false);

            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            string code;
            using (DatabaseDriver driver = DatabaseDriverFactory.Create(Sqlite(data), logging))
            {
                FirstCredentialService service = new FirstCredentialService(driver, logging, data);
                await AssertThrowsAsync<KeyNotFoundException>(() => service.ResetAsync("nobody@example.net", "ops")).ConfigureAwait(false);
                code = (await service.ResetAsync(null, "ops").ConfigureAwait(false)).Code!;
                ArmadaEvent told = (await driver.Events.EnumerateRecentAsync(50).ConfigureAwait(false)).Single(e => e.EventType == FirstCredentialService.ResetEvent);
                AssertContains("by the account ops", told.Message);
                AssertFalse(told.Message.Contains(code, StringComparison.Ordinal), "the code is not in the event");
                AssertNull(await service.EnsureAsync(null).ConfigureAwait(false), "an Admiral that starts after the reset keeps the code that the person was given");
                AssertFalse(File.Exists(Path.Combine(data, FirstCredentialService.NoticeFileName)), "the old first password is written nowhere any more");
            }

            AssertFalse((await CredentialApi.SignInAsync(client, lost).ConfigureAwait(false)).Success, "the old password");
            CredentialApi.AssertStatus(401, await CredentialApi.SendAsync(client, HttpMethod.Get, "/api/v1/whoami", null, old.Token).ConfigureAwait(false), "the old session");
            HttpResponseMessage entered = await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/authenticate", new { Code = code }, null).ConfigureAwait(false);
            AuthenticateResult session = await JsonHelper.DeserializeAsync<AuthenticateResult>(entered).ConfigureAwait(false);
            AssertTrue(session.PasswordChangeRequired, "a new password comes first");
            CredentialApi.AssertStatus(401, await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/authenticate", new { Code = code }, null).ConfigureAwait(false), "once");
        }

        private static async Task EnrollmentVariableAsync(CancellationToken ct)
        {
            string data = TestTemp.NewDirectory("first-credential");
            Environment.SetEnvironmentVariable(FirstCredentialService.EnrollmentCodeEnvironmentVariable, EnrollmentCode);
            try
            {
                using InProcessArmadaServer server = await InProcessArmadaServer.StartAsync(data, Sqlite(data)).ConfigureAwait(false);
                AssertNull(Environment.GetEnvironmentVariable(FirstCredentialService.EnrollmentCodeEnvironmentVariable), "nothing the Admiral starts inherits it");
                using HttpClient client = Anonymous(server);
                CredentialApi.AssertStatus(401, await EnrollAsync(client, "CANARY-WRONG-CODE2-ABCDE-FGHJK").ConfigureAwait(false), "another code");
                CredentialApi.AssertStatus(401, await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/authenticate", new { Code = EnrollmentCode }, null).ConfigureAwait(false), "it opens no session");
                HttpResponseMessage first = await EnrollAsync(client, EnrollmentCode).ConfigureAwait(false);
                CredentialApi.AssertStatus(201, first, "the first use");
                AssertContains("no-store", first.Headers.CacheControl?.ToString() ?? "", "not cached");
                Credential token = await JsonHelper.DeserializeAsync<Credential>(first).ConfigureAwait(false);
                AssertEqual(CredentialKindEnum.Personal, token.Kind);
                CredentialApi.AssertStatus(200, await CredentialApi.SendAsync(client, HttpMethod.Get, "/api/v1/fleets", null, token.BearerToken).ConfigureAwait(false), "the token works");
                CredentialApi.AssertStatus(401, await EnrollAsync(client, EnrollmentCode).ConfigureAwait(false), "the second use");

                server.Stop();
                Environment.SetEnvironmentVariable(FirstCredentialService.EnrollmentCodeEnvironmentVariable, EnrollmentCode);
                await server.StartAgainAsync().ConfigureAwait(false);
                using HttpClient later = Anonymous(server);
                CredentialApi.AssertStatus(401, await EnrollAsync(later, EnrollmentCode).ConfigureAwait(false), "a container that restarts with the same value does not renew it");
            }
            finally
            {
                Environment.SetEnvironmentVariable(FirstCredentialService.EnrollmentCodeEnvironmentVariable, null);
            }
        }

        private static async Task CodeAsync(CancellationToken ct)
        {
            string data = TestTemp.NewDirectory("first-credential");
            DatabaseSettings database = Sqlite(data);
            TestDatabaseHelper.SeedDatabaseFile(database.Filename);
            using (DatabaseDriver driver = DatabaseDriverFactory.Create(database, Quiet()))
            {
                UserMaster admin = (await driver.Users.ReadByIdAsync(Constants.DefaultUserId, ct).ConfigureAwait(false))!;
                admin.PasswordSha256 = UserMaster.PasswordDisabled;
                await driver.Users.UpdateAsync(admin, ct).ConfigureAwait(false);
            }

            using InProcessArmadaServer server = await InProcessArmadaServer.StartAsync(data, database).ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            string code = Value(Path.Combine(data, FirstCredentialService.NoticeFileName), "One-time sign-in code: ");
            CredentialApi.AssertStatus(401, await EnrollAsync(client, code).ConfigureAwait(false), "a sign-in code gives no token");
            HttpResponseMessage signed = await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/authenticate", new { Code = code, Client = "Dashboard" }, null).ConfigureAwait(false);
            CredentialApi.AssertStatus(200, signed, "the code signs in");
            AuthenticateResult session = await JsonHelper.DeserializeAsync<AuthenticateResult>(signed).ConfigureAwait(false);
            AssertTrue(session.PasswordChangeRequired, "a password has to be set");
            CredentialApi.AssertStatus(401, await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/authenticate", new { Code = code }, null).ConfigureAwait(false), "once");
            CredentialApi.AssertStatus(200, await CredentialApi.SendAsync(client, HttpMethod.Put, "/api/v1/account/password", new { NewPassword = "canary-chosen-password" }, session.Token).ConfigureAwait(false), "sets the first password");
            CredentialApi.AssertStatus(400, await CredentialApi.SendAsync(client, HttpMethod.Put, "/api/v1/account/password", new { NewPassword = "canary-other-password" }, session.Token).ConfigureAwait(false), "the next change needs the current one");
            AssertTrue((await CredentialApi.SignInAsync(client, "canary-chosen-password").ConfigureAwait(false)).Success, "and signs in with it");
        }

        private static async Task NetworkAsync(CancellationToken ct)
        {
            string data = TestTemp.NewDirectory("first-credential");
            using InProcessArmadaServer server = await InProcessArmadaServer.StartAsync(data, Sqlite(data), settings => settings.Rest.Hostname = "*").ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            CredentialApi.AssertStatus(401, await CredentialApi.SendAsync(client, HttpMethod.Get, "/api/v1/fleets", null, null).ConfigureAwait(false), "anonymous");
        }

        private static async Task KindsAsync(CancellationToken ct)
        {
            E2EServerFixture fx = await FixtureAsync().ConfigureAwait(false);
            CredentialApi.AssertStatus(400, await CredentialApi.SendAsync(fx.UnauthClient, HttpMethod.Post, "/api/v1/credentials", new { Name = "kind", Kind = "Session" }, fx.Admin.Session, fx.Admin.Elevation).ConfigureAwait(false), "another kind on this route is refused, not turned into a personal token");
            HttpResponseMessage created = await CredentialApi.SendAsync(fx.UnauthClient, HttpMethod.Post, "/api/v1/credentials", new { Name = "kind" }, fx.Admin.Session, fx.Admin.Elevation).ConfigureAwait(false);
            CredentialApi.AssertStatus(201, created, "create");
            Credential personal = await JsonHelper.DeserializeAsync<Credential>(created).ConfigureAwait(false);
            AssertEqual(CredentialKindEnum.Personal, personal.Kind, "the route decides the kind");
            CredentialApi.AssertStatus(403, await CredentialApi.SendAsync(fx.UnauthClient, HttpMethod.Post, "/api/v1/credentials/provisioning", new { Name = "p" }, fx.Admin.Session, fx.Admin.Elevation).ConfigureAwait(false), "provisioning exists in hosted mode only");

            Credential harness = await CreateAsync(fx, "/api/v1/credentials/harness", new { Name = "harness" }).ConfigureAwait(false);
            AssertEqual(CredentialKindEnum.Harness, harness.Kind);
            AssertFalse((await CredentialApi.SendAsync(fx.UnauthClient, HttpMethod.Get, "/api/v1/fleets", null, harness.BearerToken).ConfigureAwait(false)).IsSuccessStatusCode, "a harness token opens no REST");
            AssertFalse(await SocketOpensAsync(fx, harness.BearerToken!).ConfigureAwait(false), "and no socket");
            using (McpToolClient mcp = new McpToolClient(Mcp(fx), null, new Dictionary<string, string> { ["Authorization"] = "Bearer " + harness.BearerToken }))
            {
                await mcp.InitializeAsync(ct).ConfigureAwait(false);
                AssertTrue((await mcp.ListToolsAsync(ct).ConfigureAwait(false)).Count > 0, "it opens MCP");
            }

            Credential harbor = await CreateAsync(fx, "/api/v1/credentials/harbor", new { Name = "harbor", HarborId = "hbr_kinds" }).ConfigureAwait(false);
            AssertEqual("hbr_kinds", harbor.Scope);
            CredentialApi.AssertStatus(200, await CredentialApi.SendAsync(fx.UnauthClient, HttpMethod.Get, "/api/v1/status", null, harbor.BearerToken).ConfigureAwait(false), "a Harbor reads the status");
            foreach (string path in new[] { "/api/v1/fleets", "/api/v1/harbors/hbr_other", "/api/v1/settings", "/api/v1/credentials" })
                AssertFalse((await CredentialApi.SendAsync(fx.UnauthClient, HttpMethod.Get, path, null, harbor.BearerToken).ConfigureAwait(false)).IsSuccessStatusCode, "a Harbor credential does not open " + path);
            AssertFalse(await SocketOpensAsync(fx, harbor.BearerToken!).ConfigureAwait(false), "and no socket");
            foreach (string refused in new[] { harbor.BearerToken!, fx.Admin.Session })
            {
                using McpToolClient mcp = new McpToolClient(Mcp(fx), null, new Dictionary<string, string> { ["Authorization"] = "Bearer " + refused });
                bool opened = true;
                try { await mcp.InitializeAsync(ct).ConfigureAwait(false); }
                catch (Exception) { opened = false; }
                AssertFalse(opened, "neither a Harbor credential nor a session opens MCP");
            }

            CredentialApi.AssertStatus(400, await CredentialApi.SendAsync(fx.UnauthClient, HttpMethod.Post, "/api/v1/credentials/harbor", new { Name = "none" }, fx.Admin.Session, fx.Admin.Elevation).ConfigureAwait(false), "a Harbor credential names its Harbor");
        }

        private static async Task HarborLinkAsync(CancellationToken ct)
        {
            E2EServerFixture fx = await FixtureAsync().ConfigureAwait(false);
            Credential harbor = await CreateAsync(fx, "/api/v1/credentials/harbor", new { Name = "link", HarborId = "hbr_link_one" }).ConfigureAwait(false);
            AssertTrue(await LinkAcceptsAsync(fx, harbor.BearerToken!, "hbr_link_one", ct).ConfigureAwait(false), "its own Harbor");
            AssertFalse(await LinkAcceptsAsync(fx, harbor.BearerToken!, "hbr_link_two", ct).ConfigureAwait(false), "another Harbor");
            AssertFalse(await LinkAcceptsAsync(fx, fx.AdminToken, "hbr_link_three", ct).ConfigureAwait(false), "a person's token");
            AssertFalse(await LinkAcceptsAsync(fx, fx.Admin.Session, "hbr_link_three", ct).ConfigureAwait(false), "a session");
        }

        private static async Task LinkWithoutCredentialAsync(CancellationToken ct)
        {
            E2EServerFixture fx = await FixtureAsync().ConfigureAwait(false);
            bool before = fx.Settings.Harbor.RequireAuth;
            fx.Settings.Harbor.RequireAuth = true;
            using WebSocketHarborTransport link = new WebSocketHarborTransport(new Uri("ws://127.0.0.1:" + fx.RestPort + fx.Settings.Harbor.LinkPath), new Dictionary<string, string>());
            using CancellationTokenSource soon = CancellationTokenSource.CreateLinkedTokenSource(ct);
            soon.CancelAfter(TimeSpan.FromSeconds(10));
            try
            {
                await link.ConnectAsync(soon.Token).ConfigureAwait(false);
                string? reply = await link.ReceiveAsync(soon.Token).ConfigureAwait(false);
                HarborHandshakeAck ack = (HarborHandshakeAck)HarborProtocol.Deserialize(reply!);
                AssertFalse(ack.Accepted, "refused before the Harbor says anything");
                AssertContains("armada token create --kind harbor", ack.Reason ?? "", "and told what to do");
                AssertContains("Pair This Harbor...", ack.Reason ?? "", "or how to pair it in the Harbor app");
                AssertNull(await link.ReceiveAsync(soon.Token).ConfigureAwait(false), "then the link closes");
            }
            finally
            {
                fx.Settings.Harbor.RequireAuth = before;
            }
        }

        private static async Task HarborCodeAsync(CancellationToken ct)
        {
            E2EServerFixture fx = await FixtureAsync().ConfigureAwait(false);
            HttpResponseMessage made = await CredentialApi.SendAsync(fx.UnauthClient, HttpMethod.Post, "/api/v1/credentials/enrollment-codes", new { HarborId = "hbr_enrolled" }, fx.Admin.Session, fx.Admin.Elevation).ConfigureAwait(false);
            CredentialApi.AssertStatus(201, made, "code");
            OneTimeCode code = await JsonHelper.DeserializeAsync<OneTimeCode>(made).ConfigureAwait(false);
            HttpResponseMessage first = await EnrollAsync(fx.UnauthClient, code.Code!).ConfigureAwait(false);
            CredentialApi.AssertStatus(201, first, "exchanged");
            Credential credential = await JsonHelper.DeserializeAsync<Credential>(first).ConfigureAwait(false);
            AssertEqual(CredentialKindEnum.Harbor, credential.Kind);
            AssertEqual("hbr_enrolled", credential.Scope);
            CredentialApi.AssertStatus(401, await EnrollAsync(fx.UnauthClient, code.Code!).ConfigureAwait(false), "once");
        }

        private static async Task PersonActsAsync(CancellationToken ct)
        {
            E2EServerFixture fx = await FixtureAsync().ConfigureAwait(false);
            Credential personal = await CreateAsync(fx, "/api/v1/credentials", new { Name = "person-acts" }).ConfigureAwait(false);
            Credential harness = await CreateAsync(fx, "/api/v1/credentials/harness", new { Name = "person-acts" }).ConfigureAwait(false);
            Credential harbor = await CreateAsync(fx, "/api/v1/credentials/harbor", new { Name = "person-acts", HarborId = "hbr_person_acts" }).ConfigureAwait(false);
            string email = "person-acts-" + Guid.NewGuid().ToString("N").Substring(0, 8) + "@example.com";
            object user = new { TenantId = Constants.DefaultTenantId, Email = email, PasswordSha256 = UserMaster.ComputePasswordHash("canary-person-acts-password") };
            object password = new { NewPassword = "canary-person-acts-password" };

            // The administrator's own personal token: the server names the refusal.
            await CredentialApi.AssertRefusedAsync(ActRefusal.PersonOnly, 403, await CredentialApi.SendAsync(fx.UnauthClient, HttpMethod.Post, "/api/v1/users", user, personal.BearerToken).ConfigureAwait(false), "a personal token creates no user").ConfigureAwait(false);
            await CredentialApi.AssertRefusedAsync(ActRefusal.PersonOnly, 403, await CredentialApi.SendAsync(fx.UnauthClient, HttpMethod.Put, "/api/v1/account/password", password, personal.BearerToken).ConfigureAwait(false), "a personal token sets no password").ConfigureAwait(false);
            await CredentialApi.AssertRefusedAsync(ActRefusal.PersonOnly, 403, await CredentialApi.SendAsync(fx.UnauthClient, HttpMethod.Post, "/api/v1/restore", new { }, personal.BearerToken).ConfigureAwait(false), "a personal token restores no backup").ConfigureAwait(false);

            // A harness token and a Harbor credential do not reach the routes at all.
            foreach (Credential token in new[] { harness, harbor })
            {
                string kind = token.Kind.ToString();
                AssertFalse((await CredentialApi.SendAsync(fx.UnauthClient, HttpMethod.Post, "/api/v1/users", user, token.BearerToken).ConfigureAwait(false)).IsSuccessStatusCode, kind + " creates no user");
                AssertFalse((await CredentialApi.SendAsync(fx.UnauthClient, HttpMethod.Put, "/api/v1/account/password", password, token.BearerToken).ConfigureAwait(false)).IsSuccessStatusCode, kind + " sets no password");
                AssertFalse((await CredentialApi.SendAsync(fx.UnauthClient, HttpMethod.Post, "/api/v1/restore", new { }, token.BearerToken).ConfigureAwait(false)).IsSuccessStatusCode, kind + " restores no backup");
            }

            AssertNull(await fx.Server.Database.Users.ReadByEmailAsync(Constants.DefaultTenantId, email, ct).ConfigureAwait(false), "no user was created");
            CredentialApi.AssertStatus(201, await CredentialApi.SendAsync(fx.UnauthClient, HttpMethod.Post, "/api/v1/users", user, fx.Admin.Session, fx.Admin.Elevation).ConfigureAwait(false), "a person in an elevated session may");
        }

        private static async Task SessionHashAsync(CancellationToken ct)
        {
            E2EServerFixture fx = await FixtureAsync().ConfigureAwait(false);
            Credential? row = await fx.Server.Database.Credentials.ReadByBearerTokenAsync(fx.Admin.Session, ct).ConfigureAwait(false);
            AssertNotNull(row, "the session is found by its value");
            AssertEqual(CredentialKindEnum.Session, row!.Kind);
            AssertEqual(CredentialTokens.Hash(fx.Admin.Session), row.TokenHash, "it is stored as the hash of its value");
            AssertNull(row.EncryptedToken, "with no copy");
            AssertFalse(String.Equals(fx.Admin.Session, row.BearerToken, StringComparison.Ordinal), "and not in the clear");
            AssertNull(await fx.Server.Database.Credentials.ReadByBearerTokenAsync(fx.Admin.Session + "x", ct).ConfigureAwait(false), "another value finds nothing");
        }

        private static async Task<bool> LinkAcceptsAsync(E2EServerFixture fx, string token, string harborId, CancellationToken ct)
        {
            WebSocketHarborTransport link = new WebSocketHarborTransport(new Uri("ws://127.0.0.1:" + fx.RestPort + fx.Settings.Harbor.LinkPath), new Dictionary<string, string> { ["Authorization"] = "Bearer " + token });
            try
            {
                await link.ConnectAsync(ct).ConfigureAwait(false);
                await link.SendAsync(HarborProtocol.Serialize(new HarborHandshake { ProtocolVersion = HarborProtocol.Version, HarborId = harborId, Name = harborId }), ct).ConfigureAwait(false);
                string? reply = await link.ReceiveAsync(ct).ConfigureAwait(false);
                return reply != null && HarborProtocol.Deserialize(reply) is HarborHandshakeAck ack && ack.Accepted;
            }
            catch (Exception ex) when (ex is WebSocketException || ex is IOException || ex is InvalidOperationException)
            {
                return false;
            }
            finally
            {
                link.Dispose();
            }
        }

        private static async Task<bool> SocketOpensAsync(E2EServerFixture fx, string token)
        {
            try
            {
                using WebSocketTestClient client = await WebSocketTestClient.ConnectAsync(fx.RestPort, token).ConfigureAwait(false);
                await client.SendAsync(new Dictionary<string, object> { ["Route"] = "subscribe" }).ConfigureAwait(false);
                return await client.WaitForAsync(m => E2eWebSocketFrame.IsType(m, "status.snapshot"), 3000).ConfigureAwait(false) != null;
            }
            catch (WebSocketException)
            {
                return false;
            }
        }

        private static async Task<Credential> CreateAsync(E2EServerFixture fx, string path, object body)
        {
            HttpResponseMessage response = await CredentialApi.SendAsync(fx.UnauthClient, HttpMethod.Post, path, body, fx.Admin.Session, fx.Admin.Elevation).ConfigureAwait(false);
            CredentialApi.AssertStatus(201, response, path);
            return await JsonHelper.DeserializeAsync<Credential>(response).ConfigureAwait(false);
        }

        private static Task<HttpResponseMessage> EnrollAsync(HttpClient client, string code)
        {
            return CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/credentials/enroll", new { Code = code }, null);
        }

        private static readonly object _FixtureKey = new object();

        private static Task<E2EServerFixture> FixtureAsync()
        {
            return E2EServerFixture.AcquireAsync(_FixtureKey);
        }

        private static string Mcp(E2EServerFixture fx)
        {
            return "http://127.0.0.1:" + fx.McpPort + "/mcp";
        }

        private static HttpClient Anonymous(InProcessArmadaServer server)
        {
            return new HttpClient { BaseAddress = new Uri(server.BaseUrl), Timeout = TimeSpan.FromSeconds(30) };
        }

        private static DatabaseSettings Sqlite(string directory)
        {
            return new DatabaseSettings { Type = DatabaseTypeEnum.Sqlite, Filename = Path.Combine(directory, "armada.db") };
        }

        private static string Value(string notice, string label)
        {
            foreach (string line in File.ReadAllLines(notice))
                if (line.StartsWith(label, StringComparison.Ordinal)) return line.Substring(label.Length).Trim();
            throw new AssertionException("the notice has no line " + label);
        }

        private static async Task<string> ReadSharedAsync(string path)
        {
            using FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using StreamReader reader = new StreamReader(stream);
            return await reader.ReadToEndAsync().ConfigureAwait(false);
        }

        private static LoggingModule Quiet()
        {
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            return logging;
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, caseId, displayName, body, tags: new List<string> { tag, TestTags.EndToEnd });
        }
    }
}
