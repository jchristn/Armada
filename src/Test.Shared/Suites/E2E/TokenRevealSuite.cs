namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net.Http;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Armada.Runtimes.Mcp;
    using Armada.Server;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Showing a stored token again: who may, what is recorded, who is told, and that the value is kept nowhere else.
    /// </summary>
    public sealed class TokenRevealSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.TokenReveal";

        /// <summary>
        /// Build the descriptor.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Token reveal", new List<TestCaseDescriptor>
            {
                Case("reveal_needs_a_person_and_a_reason", "A reveal needs an elevated session, an administrator and a reason, and is recorded", TestTags.Negative, RevealAsync),
                Case("who_may_reveal_whose", "A tenant admin reveals the tenant's tokens, never a global admin's, and a user reveals nothing of others", TestTags.Negative, ScopeAsync),
                Case("sessions_are_not_revealable", "A session has no stored copy", TestTags.Negative, SessionAsync),
                Case("run_tokens_are_not_revealable", "A run token has no stored copy, and no token of any kind reveals", TestTags.Negative, RunTokenAsync),
                Case("administrators_and_the_owner_are_told", "credential.revealed reaches tenant admins and the owner, without the value, and nobody else", TestTags.Negative, EventAsync),
                Case("the_value_is_kept_nowhere", "After a reveal and a sign-in no request record, event, log or database row holds the value", TestTags.Negative, TraceAsync),
                Case("no_tool_and_no_relay", "No MCP tool reveals, and a relayed request or command is refused", TestTags.Negative, RelayAsync),
                Case("hosted_operator_sees_no_customer_token", "On a hosted Admiral a global admin cannot reveal another tenant's token", TestTags.Negative, HostedAsync)
            }.Concat(TokenRevealHostedCases.Build(SuiteId)).ToList());
        }

        private static async Task RevealAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            Credential token = await TokenAsync(server, client, "canary").ConfigureAwait(false);
            string session = (await CredentialApi.SignInAsync(client, TestAdmin.Password).ConfigureAwait(false)).Token!;
            await CredentialApi.AssertRefusedAsync(ActRefusal.ElevationRequired, 403, await PostAsync(client, token.Id, "why", session, null).ConfigureAwait(false), "a browser session without elevation").ConfigureAwait(false);
            await CredentialApi.AssertRefusedAsync(ActRefusal.PersonOnly, 403, await PostAsync(client, token.Id, "why", server.AdminToken, null).ConfigureAwait(false), "a token").ConfigureAwait(false);
            CredentialApi.AssertStatus(400, await PostAsync(client, token.Id, "  ", server.Admin.Session, server.Admin.Elevation).ConfigureAwait(false), "no reason");
            CredentialApi.AssertStatus(400, await PostAsync(client, token.Id, new string('x', RevealRequest.MaxReasonLength + 1), server.Admin.Session, server.Admin.Elevation).ConfigureAwait(false), "a long reason");
            AssertEqual(0L, (await RevealsAsync(client, server.Admin.Session).ConfigureAwait(false)).TotalRecords, "a refusal records no reveal");

            HttpResponseMessage shown = await PostAsync(client, token.Id, "Set up the new build agent", server.Admin.Session, server.Admin.Elevation).ConfigureAwait(false);
            CredentialApi.AssertStatus(200, shown, "revealed");
            AssertContains("no-store", shown.Headers.CacheControl?.ToString() ?? "", "not cached");
            RevealedCredential revealed = await JsonHelper.DeserializeAsync<RevealedCredential>(shown).ConfigureAwait(false);
            AssertEqual(token.BearerToken, revealed.BearerToken, "the value");
            Reveal row = (await RevealsAsync(client, server.Admin.Session).ConfigureAwait(false)).Objects.Single();
            AssertEqual(revealed.RevealId, row.Id);
            AssertEqual(token.Id, row.SubjectId);
            AssertEqual("Set up the new build agent", row.Reason);
            AssertEqual(Constants.DefaultUserId, row.RevealedByUserId);
            AssertEqual("Dashboard", row.Client);
            AssertFalse(String.IsNullOrEmpty(row.Address), "from where");

            HttpResponseMessage listed = await CredentialApi.SendAsync(client, HttpMethod.Get, "/api/v1/reveals?maxResults=1", null, server.Admin.Session).ConfigureAwait(false);
            AssertEqual(1, (await JsonHelper.DeserializeAsync<EnumerationResult<Reveal>>(listed).ConfigureAwait(false)).Objects.Count, "the GET route");
        }

        private static async Task ScopeAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            E2ETenantUser manager = await E2ETenantUser.CreateAsync(server.Client, "manager", true, Constants.DefaultTenantId).ConfigureAwait(false);
            E2ETenantUser regular = await E2ETenantUser.CreateAsync(server.Client, "regular", false, Constants.DefaultTenantId).ConfigureAwait(false);
            E2ETenantUser other = await E2ETenantUser.CreateAsync(server.Client, "other").ConfigureAwait(false);
            string admins = (await TokenAsync(server, client, "admins").ConfigureAwait(false)).Id;
            string regulars = await IdAsync(server, regular).ConfigureAwait(false);
            string others = await IdAsync(server, other).ConfigureAwait(false);

            TestAdmin person = await ElevatedAsync(server, manager).ConfigureAwait(false);
            CredentialApi.AssertStatus(200, await PostAsync(client, regulars, "why", person.Session, person.Elevation).ConfigureAwait(false), "the tenant's user");
            CredentialApi.AssertStatus(403, await PostAsync(client, admins, "why", person.Session, person.Elevation).ConfigureAwait(false), "a global admin's token");
            CredentialApi.AssertStatus(404, await PostAsync(client, others, "why", person.Session, person.Elevation).ConfigureAwait(false), "another tenant's");
            AssertEqual(1L, (await RevealsAsync(client, person.Session).ConfigureAwait(false)).TotalRecords, "the tenant's record");

            TestAdmin user = await ElevatedAsync(server, regular).ConfigureAwait(false);
            string managers = await IdAsync(server, manager).ConfigureAwait(false);
            AssertFalse((await PostAsync(client, managers, "why", user.Session, user.Elevation).ConfigureAwait(false)).IsSuccessStatusCode, "a user, somebody else's");
            AssertFalse((await PostAsync(client, regulars, "why", user.Session, user.Elevation).ConfigureAwait(false)).IsSuccessStatusCode, "a user's own token is revealed by an administrator only");
            AssertEqual(1L, (await RevealsAsync(client, user.Session).ConfigureAwait(false)).TotalRecords, "a user sees who revealed their token");
            TestAdmin stranger = await ElevatedAsync(server, other).ConfigureAwait(false);
            AssertEqual(0L, (await RevealsAsync(client, stranger.Session).ConfigureAwait(false)).TotalRecords, "another tenant sees nothing");
            CredentialApi.AssertStatus(200, await PostAsync(client, others, "why", server.Admin.Session, server.Admin.Elevation).ConfigureAwait(false), "a global admin of a self-hosted Admiral");
        }

        private static async Task SessionAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            string session = (await CredentialApi.SignInAsync(client, TestAdmin.Password).ConfigureAwait(false)).Token!;
            Credential row = (await server.Server!.Database.Credentials.ReadByBearerTokenAsync(session, ct).ConfigureAwait(false))!;
            AssertNull(row.EncryptedToken, "no copy");
            await CredentialApi.AssertRefusedAsync(ActRefusal.NotRevealable, 409, await PostAsync(client, row.Id, "why", server.Admin.Session, server.Admin.Elevation).ConfigureAwait(false), "a session").ConfigureAwait(false);
        }

        private static async Task RunTokenAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            Armada.Core.Database.DatabaseDriver db = server.Server!.Database;
            Captain captain = await db.Captains.CreateAsync(new Captain("reveal-run") { TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId, State = CaptainStateEnum.Working }, ct).ConfigureAwait(false);
            Mission mission = await db.Missions.CreateAsync(new Mission("reveal run", "x") { TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId, CaptainId = captain.Id, Status = MissionStatusEnum.InProgress }, ct).ConfigureAwait(false);
            SyslogLogging.LoggingModule quiet = new SyslogLogging.LoggingModule();
            quiet.Settings.EnableConsole = false;
            MintedRunToken run = (await new RunTokenService(db, quiet).MintForMissionAsync(mission, captain, TimeSpan.FromMinutes(10), ct).ConfigureAwait(false))!;
            await CredentialApi.AssertRefusedAsync(ActRefusal.NotRevealable, 409, await PostAsync(client, run.Token.Id, "why", server.Admin.Session, server.Admin.Elevation).ConfigureAwait(false), "a run token").ConfigureAwait(false);

            Credential token = await TokenAsync(server, client, "revealed-by-tokens").ConfigureAwait(false);
            HttpResponseMessage made = await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/credentials/harness", new { Name = "reveal-harness" }, server.Admin.Session, server.Admin.Elevation).ConfigureAwait(false);
            CredentialApi.AssertStatus(201, made, "harness token");
            Credential harness = await JsonHelper.DeserializeAsync<Credential>(made).ConfigureAwait(false);
            foreach (string caller in new[] { run.Value, harness.BearerToken!, token.BearerToken! })
                AssertFalse((await PostAsync(client, token.Id, "why", caller, server.Admin.Elevation).ConfigureAwait(false)).IsSuccessStatusCode, "a token reveals nothing, even with an elevation beside it");
            AssertEqual(0L, (await RevealsAsync(client, server.Admin.Session).ConfigureAwait(false)).TotalRecords, "and nothing was recorded");
        }

        private static async Task EventAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(server.Client, "owner", false, Constants.DefaultTenantId).ConfigureAwait(false);
            E2ETenantUser bystander = await E2ETenantUser.CreateAsync(server.Client, "bystander", false, Constants.DefaultTenantId).ConfigureAwait(false);
            string id = await IdAsync(server, owner).ConfigureAwait(false);
            int port = server.Settings.AdmiralPort;
            using WebSocketTestClient admins = await WebSocketTestClient.ConnectAsync(port, server.AdminToken).ConfigureAwait(false);
            using WebSocketTestClient owners = await WebSocketTestClient.ConnectAsync(port, owner.BearerToken).ConfigureAwait(false);
            using WebSocketTestClient bystanders = await WebSocketTestClient.ConnectAsync(port, bystander.BearerToken).ConfigureAwait(false);
            foreach (WebSocketTestClient socket in new[] { admins, owners, bystanders })
            {
                await socket.SendAsync(new Dictionary<string, object> { ["Route"] = "subscribe" }).ConfigureAwait(false);
                AssertNotNull(await socket.WaitForAsync(m => E2eWebSocketFrame.IsType(m, "status.snapshot")).ConfigureAwait(false), "subscribed");
            }

            CredentialApi.AssertStatus(200, await PostAsync(client, id, "Lost laptop", server.Admin.Session, server.Admin.Elevation).ConfigureAwait(false), "revealed");
            foreach (WebSocketTestClient socket in new[] { admins, owners })
            {
                string? frame = await socket.WaitForAsync(m => E2eWebSocketFrame.IsType(m, Reveal.EventType)).ConfigureAwait(false);
                AssertNotNull(frame, "told");
                AssertContains("Lost laptop", frame!, "with the reason");
                AssertContains(id, frame!, "and which token");
                AssertFalse(frame!.Contains(owner.BearerToken, StringComparison.Ordinal), "without its value");
            }

            AssertFalse(bystanders.Received().Any(m => E2eWebSocketFrame.IsType(m, Reveal.EventType)), "a user it does not concern is not told");
        }

        private static async Task TraceAsync(CancellationToken ct)
        {
            string password = "canary-password-of-the-trace-case";
            using InProcessArmadaServer server = await StartAsync(settings => settings.RequestHistoryEnabled = true).ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            UserMaster admin = (await server.Server!.Database.Users.ReadByIdAsync(Constants.DefaultUserId, ct).ConfigureAwait(false))!;
            admin.PasswordSha256 = UserMaster.ComputePasswordHash(password);
            await server.Server.Database.Users.UpdateAsync(admin, ct).ConfigureAwait(false);

            List<string> secrets = new List<string> { password };
            string session = (await CredentialApi.SignInAsync(client, password).ConfigureAwait(false)).Token!;
            string elevation = await CredentialApi.ElevateAsync(client, session, password).ConfigureAwait(false);
            HttpResponseMessage created = await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/credentials", new { Name = "trace" }, session, elevation).ConfigureAwait(false);
            Credential token = await JsonHelper.DeserializeAsync<Credential>(created).ConfigureAwait(false);
            CredentialApi.AssertStatus(200, await PostAsync(client, token.Id, "Trace", session, elevation).ConfigureAwait(false), "revealed");
            HttpResponseMessage rotated = await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/credentials/" + token.Id + "/rotate", null, session, elevation).ConfigureAwait(false);
            CredentialApi.AssertStatus(201, rotated, "rotated");
            HttpResponseMessage code = await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/credentials/enrollment-codes", new { Name = "trace" }, session, elevation).ConfigureAwait(false);
            CredentialApi.AssertStatus(201, code, "code");
            string codeValue = (await JsonHelper.DeserializeAsync<OneTimeCode>(code).ConfigureAwait(false)).Code!;
            HttpResponseMessage enrolled = await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/credentials/enroll", new { Code = codeValue }, null).ConfigureAwait(false);
            CredentialApi.AssertStatus(201, enrolled, "enrolled");
            secrets.AddRange(new[]
            {
                session, elevation, token.BearerToken!, codeValue,
                (await JsonHelper.DeserializeAsync<Credential>(rotated).ConfigureAwait(false)).BearerToken!,
                (await JsonHelper.DeserializeAsync<Credential>(enrolled).ConfigureAwait(false)).BearerToken!
            });

            // The same over the socket, whose commands reach the routes with a message in between.
            using (WebSocketTestClient socket = await WebSocketTestClient.ConnectAsync(server.Settings.AdmiralPort, session).ConfigureAwait(false))
            {
                CommandReplyFrame revealed = await CommandReplyFrame.CallAsync(socket, "reveal_credential", new Dictionary<string, object> { ["id"] = token.Id, ["data"] = new { Reason = "Trace" }, ["elevation"] = elevation }).ConfigureAwait(false);
                AssertEqual("command.result", revealed.Type, revealed.Error ?? "");
            }

            // A request record is written after the response is sent.
            MonotonicDeadline deadline = MonotonicDeadline.After(TimeSpan.FromSeconds(20));
            while (true)
            {
                EnumerationResult<RequestHistoryEntry> page = await server.Server.Database.RequestHistory.EnumerateAsync(new RequestHistoryQuery { MaxResults = 100 }, ct).ConfigureAwait(false);
                if (page.Objects.Any(e => (e.Route ?? "").Contains("/reveal", StringComparison.Ordinal) || (e.RouteTemplate ?? "").Contains("/reveal", StringComparison.Ordinal))) break;
                AssertFalse(deadline.Passed, "the request record of the reveal exists");
                await Task.Delay(50, ct).ConfigureAwait(false);
            }

            await Task.Delay(500, ct).ConfigureAwait(false);
            server.Stop();

            // Every file of the Admiral: the database with its request records, events, traces and black box rows, and the logs.
            int searched = 0;
            foreach (string file in Directory.GetFiles(server.Settings.DataDirectory, "*", SearchOption.AllDirectories))
            {
                string text = Encoding.Latin1.GetString(await File.ReadAllBytesAsync(file, ct).ConfigureAwait(false));
                searched++;
                for (int i = 0; i < secrets.Count; i++) AssertFalse(text.Contains(secrets[i], StringComparison.Ordinal), "secret " + i + " is not in " + file);
            }

            AssertTrue(searched > 1, "files were searched");
        }

        private static async Task RelayAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            using (McpToolClient mcp = new McpToolClient("http://127.0.0.1:" + server.Settings.McpPort + "/mcp", null, new Dictionary<string, string> { ["Authorization"] = "Bearer " + server.AdminToken }))
            {
                await mcp.InitializeAsync(ct).ConfigureAwait(false);
                List<string> tools = (await mcp.ListToolsAsync(ct).ConfigureAwait(false)).Select(t => t.Name).ToList();
                AssertFalse(tools.Any(t => t.Contains("reveal", StringComparison.OrdinalIgnoreCase) || t.Contains("credential", StringComparison.OrdinalIgnoreCase)), "no tool: " + String.Join(",", tools.Where(t => t.Contains("credential", StringComparison.OrdinalIgnoreCase))));
            }

            AssertFalse(RelayedRoutePolicy.Evaluate("POST", "/api/v1/credentials/crd_x/reveal").Allowed, "a relayed reveal; Services.RelayedTraffic sends one, as a request and as a command");
            AssertEqual(0L, (await RevealsAsync(client, server.Admin.Session).ConfigureAwait(false)).TotalRecords);
        }

        private static async Task HostedAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            E2ETenantUser customer = await E2ETenantUser.CreateAsync(server.Client, "customer").ConfigureAwait(false);
            string id = await IdAsync(server, customer).ConfigureAwait(false);
            server.Settings.HostedMode = true;
            try
            {
                CredentialApi.AssertStatus(404, await PostAsync(client, id, "why", server.Admin.Session, server.Admin.Elevation).ConfigureAwait(false), "another tenant's token");
            }
            finally
            {
                server.Settings.HostedMode = false;
            }
        }

        private static async Task<TestAdmin> ElevatedAsync(InProcessArmadaServer server, E2ETenantUser user)
        {
            return await TestAdmin.SignInAsync(server.Server!, user.TenantId, user.UserId).ConfigureAwait(false);
        }

        private static async Task<string> IdAsync(InProcessArmadaServer server, E2ETenantUser user)
        {
            return (await server.Server!.Database.Credentials.ReadByBearerTokenAsync(user.BearerToken).ConfigureAwait(false))!.Id;
        }

        private static async Task<Credential> TokenAsync(InProcessArmadaServer server, HttpClient client, string name)
        {
            HttpResponseMessage created = await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/credentials", new { Name = name }, server.Admin.Session, server.Admin.Elevation).ConfigureAwait(false);
            CredentialApi.AssertStatus(201, created, name);
            return await JsonHelper.DeserializeAsync<Credential>(created).ConfigureAwait(false);
        }

        private static Task<HttpResponseMessage> PostAsync(HttpClient client, string id, string reason, string token, string? elevation)
        {
            return CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/credentials/" + id + "/reveal", new { Reason = reason }, token, elevation);
        }

        private static async Task<EnumerationResult<Reveal>> RevealsAsync(HttpClient client, string session)
        {
            HttpResponseMessage response = await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/reveals/enumerate", new { MaxResults = 10 }, session).ConfigureAwait(false);
            CredentialApi.AssertStatus(200, response, "reveals");
            return await JsonHelper.DeserializeAsync<EnumerationResult<Reveal>>(response).ConfigureAwait(false);
        }

        private static async Task<InProcessArmadaServer> StartAsync(Action<ArmadaSettings>? configure = null)
        {
            string data = TestTemp.NewDirectory("reveal");
            DatabaseSettings database = new DatabaseSettings { Type = DatabaseTypeEnum.Sqlite, Filename = Path.Combine(data, "armada.db") };
            TestDatabaseHelper.SeedDatabaseFile(database.Filename);
            return await InProcessArmadaServer.StartAsync(data, database, configure).ConfigureAwait(false);
        }

        private static HttpClient Anonymous(InProcessArmadaServer server)
        {
            return new HttpClient { BaseAddress = new Uri(server.BaseUrl), Timeout = TimeSpan.FromSeconds(30) };
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, caseId, displayName, body, tags: new List<string> { tag, TestTags.EndToEnd });
        }
    }
}
