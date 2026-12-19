namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Diagnostics;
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
    /// The vault over REST and the socket (AG-4.1 to AG-4.3, D9): who writes a secret, who reveals it and how, the reveal
    /// scope of a personal token, what is recorded and told, that the value is kept nowhere else, and the tenant's allowed
    /// outbound networks.
    /// </summary>
    public sealed class SecretRevealSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.SecretReveal";
        private const string Value = "vault-canary-value-7f3e9a1c2b";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Secret reveal", new List<TestCaseDescriptor>
            {
                Case("admins_write_and_nothing_lists_a_value", "Only a tenant admin's elevated session writes a secret, and no list or read holds its value", TestTags.Negative, WriteAsync),
                Case("an_admin_reveals_with_elevation_and_reason", "A session reveals with elevation and a reason; the reveal is recorded", TestTags.Negative, AdminRevealAsync),
                Case("a_scoped_token_reveals_only_its_secrets", "A personal token reveals what its scope names, without a reason; every other credential is refused", TestTags.Negative, ScopedAsync),
                Case("a_scope_is_suspended_when_its_setter_loses_the_role", "A scope whose admin was demoted stops until another admin sets it again", TestTags.Negative, SuspendedAsync),
                Case("an_unreadable_value_is_not_revealable", "A value under another master key answers NotRevealable with where it lives", TestTags.Negative, NotRevealableAsync),
                Case("a_grant_is_told_to_the_tenant", "secret.granted and secret.grant_revoked reach the tenant's people without the value, and no other tenant", TestTags.Negative, GrantEventsAsync),
                Case("admins_are_told_without_the_value", "secret.revealed reaches the tenant's admins, without the value, and nobody else", TestTags.Negative, EventAsync),
                Case("the_value_is_kept_nowhere", "After writing and revealing over REST and the socket no file of the Admiral and no span holds the value", TestTags.Negative, TraceAsync),
                Case("no_relay_and_no_reveal_tool", "The relay refuses every write and reveal; MCP lists secrets without values and has no tool that reveals", TestTags.Negative, RelayAsync),
                Case("hosted_operator_reveals_no_customer_secret", "On a hosted Admiral a global admin cannot reveal another tenant's secret", TestTags.Negative, HostedAsync),
                Case("tenant_admins_set_allowed_networks", "Allowed outbound networks are addresses or ranges, set by a tenant admin", TestTags.Negative, NetworksAsync)
            });
        }

        private static async Task WriteAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            string session = (await CredentialApi.SignInAsync(client, TestAdmin.Password).ConfigureAwait(false)).Token!;
            object body = new { Name = "registry", Kind = "Token", Value = Value };
            await CredentialApi.AssertRefusedAsync(ActRefusal.ElevationRequired, 403, await Send(client, HttpMethod.Post, "/api/v1/secrets", body, session, null).ConfigureAwait(false), "no elevation").ConfigureAwait(false);
            await CredentialApi.AssertRefusedAsync(ActRefusal.PersonOnly, 403, await Send(client, HttpMethod.Post, "/api/v1/secrets", body, server.AdminToken, null).ConfigureAwait(false), "a token").ConfigureAwait(false);
            E2ETenantUser regular = await E2ETenantUser.CreateAsync(server.Client, "writer", false, Constants.DefaultTenantId).ConfigureAwait(false);
            TestAdmin user = await TestAdmin.SignInAsync(server.Server!, regular.TenantId, regular.UserId).ConfigureAwait(false);
            CredentialApi.AssertStatus(403, await Send(client, HttpMethod.Post, "/api/v1/secrets", body, user.Session, user.Elevation).ConfigureAwait(false), "a user");
            string unknownKind = await (await Send(client, HttpMethod.Post, "/api/v1/secrets", new { Name = "registry", Kind = "ApiKey", Value = Value }, server.Admin.Session, server.Admin.Elevation).ConfigureAwait(false)).Content.ReadAsStringAsync(ct).ConfigureAwait(false);
            AssertContains("Kind must be one of", unknownKind, "a wrong kind names the field and the kinds");

            Secret secret = await CreateAsync(server, client, "registry").ConfigureAwait(false);
            CredentialApi.AssertStatus(409, await Send(client, HttpMethod.Post, "/api/v1/secrets", body, server.Admin.Session, server.Admin.Elevation).ConfigureAwait(false), "the same name");
            CredentialApi.AssertStatus(400, await Send(client, HttpMethod.Post, "/api/v1/secrets", new { Name = "has space", Value = Value }, server.Admin.Session, server.Admin.Elevation).ConfigureAwait(false), "a bad name");
            foreach (string path in new[] { "/api/v1/secrets", "/api/v1/secrets/" + secret.Id, "/api/v1/secrets/registry" })
            {
                HttpResponseMessage read = await Send(client, HttpMethod.Get, path, null, user.Token, null).ConfigureAwait(false);
                CredentialApi.AssertStatus(200, read, path);
                string text = await read.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
                AssertFalse(text.Contains(Value, StringComparison.Ordinal), "no value in " + path);
                AssertContains("registry", text, path);
            }

            HttpResponseMessage page = await Send(client, HttpMethod.Post, "/api/v1/secrets/enumerate", new { MaxResults = 5 }, user.Token, null).ConfigureAwait(false);
            AssertFalse((await page.Content.ReadAsStringAsync(ct).ConfigureAwait(false)).Contains(Value, StringComparison.Ordinal), "no value in a page");

            HttpResponseMessage changed = await Send(client, HttpMethod.Put, "/api/v1/secrets/" + secret.Id, new { Description = "npm" }, server.Admin.Session, server.Admin.Elevation).ConfigureAwait(false);
            CredentialApi.AssertStatus(200, changed, "described");
            AssertEqual("npm", (await JsonHelper.DeserializeAsync<Secret>(changed).ConfigureAwait(false)).Description);
            CredentialApi.AssertStatus(403, await Send(client, HttpMethod.Delete, "/api/v1/secrets/" + secret.Id, null, user.Token, null).ConfigureAwait(false), "a user deletes nothing");
            CredentialApi.AssertStatus(200, await Send(client, HttpMethod.Delete, "/api/v1/secrets/" + secret.Id, null, server.Admin.Session, server.Admin.Elevation).ConfigureAwait(false), "deleted");
            CredentialApi.AssertStatus(404, await Send(client, HttpMethod.Get, "/api/v1/secrets/" + secret.Id, null, server.AdminToken, null).ConfigureAwait(false), "gone");
        }

        private static async Task AdminRevealAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            Secret secret = await CreateAsync(server, client, "deploy").ConfigureAwait(false);
            string session = (await CredentialApi.SignInAsync(client, TestAdmin.Password).ConfigureAwait(false)).Token!;
            await CredentialApi.AssertRefusedAsync(ActRefusal.ElevationRequired, 403, await RevealAsync(client, secret.Id, "why", session, null).ConfigureAwait(false), "no elevation").ConfigureAwait(false);
            CredentialApi.AssertStatus(400, await RevealAsync(client, secret.Id, null, server.Admin.Session, server.Admin.Elevation).ConfigureAwait(false), "no reason");
            CredentialApi.AssertStatus(400, await RevealAsync(client, secret.Id, new string('x', RevealRequest.MaxReasonLength + 1), server.Admin.Session, server.Admin.Elevation).ConfigureAwait(false), "a long reason");
            await CredentialApi.AssertRefusedAsync(ActRefusal.OutsideRevealScope, 403, await RevealAsync(client, secret.Id, "why", server.AdminToken, null).ConfigureAwait(false), "an admin's unscoped token").ConfigureAwait(false);
            AssertEqual(0L, (await RevealsAsync(client, server.Admin.Session).ConfigureAwait(false)).TotalRecords, "a refusal records nothing");

            HttpResponseMessage shown = await RevealAsync(client, "deploy", "Rotate the deploy key", server.Admin.Session, server.Admin.Elevation).ConfigureAwait(false);
            CredentialApi.AssertStatus(200, shown, "revealed by name");
            AssertContains("no-store", shown.Headers.CacheControl?.ToString() ?? "", "not cached");
            RevealedSecret revealed = await JsonHelper.DeserializeAsync<RevealedSecret>(shown).ConfigureAwait(false);
            AssertEqual(Value, revealed.Value);
            AssertEqual(secret.Id, revealed.SecretId);
            Reveal row = (await RevealsAsync(client, server.Admin.Session).ConfigureAwait(false)).Objects.Single();
            AssertEqual(revealed.RevealId, row.Id);
            AssertEqual(Reveal.SecretKind, row.SubjectKind);
            AssertEqual(secret.Id, row.SubjectId);
            AssertEqual("Rotate the deploy key", row.Reason);
            AssertNull(row.TokenId, "a person, not a token");
            Secret after = await JsonHelper.DeserializeAsync<Secret>(await Send(client, HttpMethod.Get, "/api/v1/secrets/" + secret.Id, null, server.AdminToken, null).ConfigureAwait(false)).ConfigureAwait(false);
            AssertNotNull(after.LastRevealedUtc, "last revealed");
        }

        private static async Task ScopedAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            Secret allowed = await CreateAsync(server, client, "ci-registry").ConfigureAwait(false);
            Secret other = await CreateAsync(server, client, "prod-db").ConfigureAwait(false);
            E2ETenantUser script = await E2ETenantUser.CreateAsync(server.Client, "script", false, Constants.DefaultTenantId).ConfigureAwait(false);
            string tokenId = (await server.Server!.Database.Credentials.ReadByBearerTokenAsync(script.BearerToken).ConfigureAwait(false))!.Id;

            await CredentialApi.AssertRefusedAsync(ActRefusal.PersonOnly, 403, await ScopeAsync(client, tokenId, new[] { "ci-registry" }, server.AdminToken, null).ConfigureAwait(false), "a token sets no scope").ConfigureAwait(false);
            CredentialApi.AssertStatus(403, await ScopeAsync(client, tokenId, new[] { "ci-registry" }, script.BearerToken, null).ConfigureAwait(false), "nor its own");
            CredentialApi.AssertStatus(400, await ScopeAsync(client, tokenId, new[] { "no-such" }, server.Admin.Session, server.Admin.Elevation).ConfigureAwait(false), "an unknown secret");
            HttpResponseMessage set = await ScopeAsync(client, tokenId, new[] { "ci-registry" }, server.Admin.Session, server.Admin.Elevation).ConfigureAwait(false);
            CredentialApi.AssertStatus(200, set, "scoped");
            RevealScope scope = await JsonHelper.DeserializeAsync<RevealScope>(set).ConfigureAwait(false);
            AssertEqual(allowed.Id, scope.Secrets.Single().SecretId);
            HttpResponseMessage own = await Send(client, HttpMethod.Get, "/api/v1/credentials/" + tokenId + "/reveal-scope", null, script.BearerToken, null).ConfigureAwait(false);
            CredentialApi.AssertStatus(200, own, "the owner reads the scope");

            HttpResponseMessage shown = await RevealAsync(client, "ci-registry", null, script.BearerToken, null).ConfigureAwait(false);
            CredentialApi.AssertStatus(200, shown, "the scoped token, no reason");
            AssertEqual(Value, (await JsonHelper.DeserializeAsync<RevealedSecret>(shown).ConfigureAwait(false)).Value);
            await CredentialApi.AssertRefusedAsync(ActRefusal.OutsideRevealScope, 403, await RevealAsync(client, other.Id, null, script.BearerToken, null).ConfigureAwait(false), "outside the scope").ConfigureAwait(false);
            Reveal row = (await RevealsAsync(client, server.Admin.Session).ConfigureAwait(false)).Objects.Single();
            AssertEqual(tokenId, row.TokenId, "which token");
            AssertEqual(Constants.DefaultUserId, row.ScopedByUserId, "who scoped it");
            AssertEqual(script.UserId, row.RevealedByUserId);

            TestAdmin person = await TestAdmin.SignInAsync(server.Server!, script.TenantId, script.UserId).ConfigureAwait(false);
            await CredentialApi.AssertRefusedAsync(ActRefusal.PersonOnly, 403, await RevealAsync(client, allowed.Id, "why", person.Session, person.Elevation).ConfigureAwait(false), "a user's session").ConfigureAwait(false);
            HttpResponseMessage made = await Send(client, HttpMethod.Post, "/api/v1/credentials/harness", new { Name = "vault-harness" }, server.Admin.Session, server.Admin.Elevation).ConfigureAwait(false);
            CredentialApi.AssertStatus(201, made, "harness token");
            Credential harness = await JsonHelper.DeserializeAsync<Credential>(made).ConfigureAwait(false);
            CredentialApi.AssertStatus(400, await ScopeAsync(client, harness.Id, new[] { "ci-registry" }, server.Admin.Session, server.Admin.Elevation).ConfigureAwait(false), "only a personal token is scoped");
            AssertFalse((await RevealAsync(client, allowed.Id, "why", harness.BearerToken!, null).ConfigureAwait(false)).IsSuccessStatusCode, "a harness token reveals nothing");

            CredentialApi.AssertStatus(200, await ScopeAsync(client, tokenId, Array.Empty<string>(), server.Admin.Session, server.Admin.Elevation).ConfigureAwait(false), "taken away");
            await CredentialApi.AssertRefusedAsync(ActRefusal.OutsideRevealScope, 403, await RevealAsync(client, allowed.Id, null, script.BearerToken, null).ConfigureAwait(false), "after").ConfigureAwait(false);
        }

        private static async Task SuspendedAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            await CreateAsync(server, client, "shared").ConfigureAwait(false);
            E2ETenantUser manager = await E2ETenantUser.CreateAsync(server.Client, "manager", true, Constants.DefaultTenantId).ConfigureAwait(false);
            E2ETenantUser script = await E2ETenantUser.CreateAsync(server.Client, "script", false, Constants.DefaultTenantId).ConfigureAwait(false);
            string tokenId = (await server.Server!.Database.Credentials.ReadByBearerTokenAsync(script.BearerToken).ConfigureAwait(false))!.Id;
            TestAdmin managerPerson = await TestAdmin.SignInAsync(server.Server!, manager.TenantId, manager.UserId).ConfigureAwait(false);
            CredentialApi.AssertStatus(200, await ScopeAsync(client, tokenId, new[] { "shared" }, managerPerson.Session, managerPerson.Elevation).ConfigureAwait(false), "a tenant admin scopes it");
            CredentialApi.AssertStatus(200, await RevealAsync(client, "shared", null, script.BearerToken, null).ConfigureAwait(false), "in force");

            UserMaster demoted = (await server.Server.Database.Users.ReadByIdAsync(manager.UserId, ct).ConfigureAwait(false))!;
            demoted.IsTenantAdmin = false;
            await server.Server.Database.Users.UpdateAsync(demoted, ct).ConfigureAwait(false);
            await CredentialApi.AssertRefusedAsync(ActRefusal.RevealScopeSuspended, 403, await RevealAsync(client, "shared", null, script.BearerToken, null).ConfigureAwait(false), "suspended").ConfigureAwait(false);
            RevealScope scope = await JsonHelper.DeserializeAsync<RevealScope>(await Send(client, HttpMethod.Get, "/api/v1/credentials/" + tokenId + "/reveal-scope", null, server.AdminToken, null).ConfigureAwait(false)).ConfigureAwait(false);
            AssertTrue(scope.Secrets.Single().Suspended, "the scope says so");

            CredentialApi.AssertStatus(200, await ScopeAsync(client, tokenId, new[] { "shared" }, server.Admin.Session, server.Admin.Elevation).ConfigureAwait(false), "another admin confirms it");
            CredentialApi.AssertStatus(200, await RevealAsync(client, "shared", null, script.BearerToken, null).ConfigureAwait(false), "in force again");
        }

        private static async Task NotRevealableAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            Secret secret = await CreateAsync(server, client, "moved").ConfigureAwait(false);
            Secret row = (await server.Server!.Database.VaultSecrets.ReadByIdAsync(secret.Id, ct).ConfigureAwait(false))!;
            row.EncryptedValue = "v1.0000000000000000.AAAA";
            await server.Server.Database.VaultSecrets.UpdateAsync(row, new SecretValueChange(), ct).ConfigureAwait(false);
            HttpResponseMessage response = await RevealAsync(client, secret.Id, "why", server.Admin.Session, server.Admin.Elevation).ConfigureAwait(false);
            await CredentialApi.AssertRefusedAsync(ActRefusal.NotRevealable, 409, response, "another key").ConfigureAwait(false);
            AssertEqual(0L, (await RevealsAsync(client, server.Admin.Session).ConfigureAwait(false)).TotalRecords, "nothing recorded");
        }

        private static async Task GrantEventsAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            Secret secret = await CreateAsync(server, client, "passed").ConfigureAwait(false);
            Employee employee = (await server.Server!.Database.Employees.EnumerateAsync(new ScopedEnumerationFilter { TenantId = Constants.DefaultTenantId }, null, ct).ConfigureAwait(false)).First(e => e.Duties.Contains(DutyEnum.Build));
            E2ETenantUser member = await E2ETenantUser.CreateAsync(server.Client, "member", false, Constants.DefaultTenantId).ConfigureAwait(false);
            E2ETenantUser stranger = await E2ETenantUser.CreateAsync(server.Client, "stranger", true).ConfigureAwait(false);
            int port = server.Settings.AdmiralPort;
            using WebSocketTestClient told = await WebSocketTestClient.ConnectAsync(port, member.BearerToken).ConfigureAwait(false);
            using WebSocketTestClient outside = await WebSocketTestClient.ConnectAsync(port, stranger.BearerToken).ConfigureAwait(false);
            foreach (WebSocketTestClient socket in new[] { told, outside })
            {
                await socket.SendAsync(new Dictionary<string, object> { ["Route"] = "subscribe" }).ConfigureAwait(false);
                AssertNotNull(await socket.WaitForAsync(m => E2eWebSocketFrame.IsType(m, "status.snapshot")).ConfigureAwait(false), "subscribed");
            }

            HttpResponseMessage granted = await Send(client, HttpMethod.Post, "/api/v1/secret-grants", new { Secret = secret.Id, Employee = employee.Id, VariableName = "TEST_KEY", Scopes = new[] { new { Kind = "Vessel", Value = "*" } } }, server.Admin.Session, server.Admin.Elevation).ConfigureAwait(false);
            AssertTrue(granted.IsSuccessStatusCode, await granted.Content.ReadAsStringAsync(ct).ConfigureAwait(false));
            SecretGrant grant = await JsonHelper.DeserializeAsync<SecretGrant>(granted).ConfigureAwait(false);
            AssertTrue((await Send(client, HttpMethod.Delete, "/api/v1/secret-grants/" + grant.Id, null, server.Admin.Session, server.Admin.Elevation).ConfigureAwait(false)).IsSuccessStatusCode, "revoked");
            foreach (string type in new[] { SecretGrant.GrantedEventType, SecretGrant.RevokedEventType })
            {
                string? frame = await told.WaitForAsync(m => E2eWebSocketFrame.IsType(m, type)).ConfigureAwait(false);
                AssertNotNull(frame, type);
                AssertContains(grant.Id, frame);
                AssertContains(employee.Id, frame);
                AssertFalse(frame.Contains(Value, StringComparison.Ordinal), "without its value");
                AssertFalse(outside.Received().Any(m => E2eWebSocketFrame.IsType(m, type)), "another tenant hears nothing");
            }
        }

        private static async Task EventAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            Secret secret = await CreateAsync(server, client, "told").ConfigureAwait(false);
            E2ETenantUser bystander = await E2ETenantUser.CreateAsync(server.Client, "bystander", false, Constants.DefaultTenantId).ConfigureAwait(false);
            int port = server.Settings.AdmiralPort;
            using WebSocketTestClient admins = await WebSocketTestClient.ConnectAsync(port, server.AdminToken).ConfigureAwait(false);
            using WebSocketTestClient bystanders = await WebSocketTestClient.ConnectAsync(port, bystander.BearerToken).ConfigureAwait(false);
            foreach (WebSocketTestClient socket in new[] { admins, bystanders })
            {
                await socket.SendAsync(new Dictionary<string, object> { ["Route"] = "subscribe" }).ConfigureAwait(false);
                AssertNotNull(await socket.WaitForAsync(m => E2eWebSocketFrame.IsType(m, "status.snapshot")).ConfigureAwait(false), "subscribed");
            }

            CredentialApi.AssertStatus(200, await RevealAsync(client, secret.Id, "Audit check", server.Admin.Session, server.Admin.Elevation).ConfigureAwait(false), "revealed");
            string? frame = await admins.WaitForAsync(m => E2eWebSocketFrame.IsType(m, Secret.RevealedEventType)).ConfigureAwait(false);
            AssertNotNull(frame, "admins are told");
            AssertContains("Audit check", frame, "with the reason");
            AssertContains(secret.Id, frame, "and which secret");
            AssertFalse(frame.Contains(Value, StringComparison.Ordinal), "without its value");
            AssertFalse(bystanders.Received().Any(m => E2eWebSocketFrame.IsType(m, Secret.RevealedEventType)), "a user is not told");
        }

        private static async Task TraceAsync(CancellationToken ct)
        {
            ConcurrentQueue<string> spans = new ConcurrentQueue<string>();
            using ActivityListener listener = new ActivityListener
            {
                ShouldListenTo = source => true,
                Sample = (ref ActivityCreationOptions<ActivityContext> options) => ActivitySamplingResult.AllDataAndRecorded,
                ActivityStopped = span => spans.Enqueue(span.DisplayName + " " + span.StatusDescription + " " + String.Join(" ", span.TagObjects.Concat(span.Events.SelectMany(e => e.Tags)).Select(t => t.Key + "=" + t.Value)))
            };
            ActivitySource.AddActivityListener(listener);
            using InProcessArmadaServer server = await StartAsync(settings => settings.RequestHistoryEnabled = true).ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            Secret secret = await CreateAsync(server, client, "traced").ConfigureAwait(false);
            string replacement = "vault-canary-replaced-41d8cd98f0";
            CredentialApi.AssertStatus(200, await Send(client, HttpMethod.Put, "/api/v1/secrets/" + secret.Id, new { Value = replacement }, server.Admin.Session, server.Admin.Elevation).ConfigureAwait(false), "replaced");
            CredentialApi.AssertStatus(200, await RevealAsync(client, secret.Id, "Trace", server.Admin.Session, server.Admin.Elevation).ConfigureAwait(false), "revealed");
            string socketValue = "vault-canary-socket-9e107d9d37";
            using (WebSocketTestClient socket = await WebSocketTestClient.ConnectAsync(server.Settings.AdmiralPort, server.Admin.Session).ConfigureAwait(false))
            {
                CommandReplyFrame created = await CommandReplyFrame.CallAsync(socket, "create_secret", new Dictionary<string, object> { ["data"] = new { Name = "socket", Value = socketValue }, ["elevation"] = server.Admin.Elevation }).ConfigureAwait(false);
                AssertEqual("command.result", created.Type, created.Error ?? "");
                CommandReplyFrame revealed = await CommandReplyFrame.CallAsync(socket, "reveal_secret", new Dictionary<string, object> { ["id"] = "socket", ["data"] = new { Reason = "Trace" }, ["elevation"] = server.Admin.Elevation }).ConfigureAwait(false);
                AssertEqual("command.result", revealed.Type, revealed.Error ?? "");
                AssertContains(socketValue, revealed.Data?.ToJsonString() ?? "", "the command answers the value");
            }

            MonotonicDeadline deadline = MonotonicDeadline.After(TimeSpan.FromSeconds(20));
            while (true)
            {
                EnumerationResult<RequestHistoryEntry> page = await server.Server!.Database.RequestHistory.EnumerateAsync(new RequestHistoryQuery { MaxResults = 100 }, ct).ConfigureAwait(false);
                if (page.Objects.Any(e => (e.Route ?? "").Contains("/secrets/", StringComparison.Ordinal) && (e.Route ?? "").Contains("/reveal", StringComparison.Ordinal))) break;
                AssertFalse(deadline.Passed, "the request record of the reveal exists");
                await Task.Delay(50, ct).ConfigureAwait(false);
            }

            await Task.Delay(500, ct).ConfigureAwait(false);
            server.Stop();
            int searched = 0;
            foreach (string file in Directory.GetFiles(server.Settings.DataDirectory, "*", SearchOption.AllDirectories))
            {
                string text = Encoding.Latin1.GetString(await File.ReadAllBytesAsync(file, ct).ConfigureAwait(false));
                searched++;
                foreach (string value in new[] { Value, replacement, socketValue })
                    AssertFalse(text.Contains(value, StringComparison.Ordinal), value + " is not in " + file);
            }

            AssertTrue(searched > 1, "files were searched");
            AssertFalse(spans.IsEmpty, "spans were recorded");
            foreach (string value in new[] { Value, replacement, socketValue })
                AssertFalse(spans.Any(s => s.Contains(value, StringComparison.Ordinal)), value + " is in no span");
        }

        private static async Task RelayAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            Secret secret = await CreateAsync(server, client, "listed-by-tool").ConfigureAwait(false);
            using (McpToolClient mcp = new McpToolClient("http://127.0.0.1:" + server.Settings.McpPort + "/mcp", null, new Dictionary<string, string> { ["Authorization"] = "Bearer " + server.AdminToken }))
            {
                await mcp.InitializeAsync(ct).ConfigureAwait(false);
                List<string> tools = (await mcp.ListToolsAsync(ct).ConfigureAwait(false)).Select(t => t.Name).ToList();
                AssertFalse(tools.Any(t => t.Contains("reveal", StringComparison.OrdinalIgnoreCase) || (t.Contains("secret", StringComparison.OrdinalIgnoreCase) && !t.Contains("grant", StringComparison.Ordinal))), "no tool writes or reveals a secret");
                string listed = await mcp.CallToolAsync("enumerate", "{\"entityType\":\"secrets\",\"maxResults\":10}", ct).ConfigureAwait(false);
                AssertContains(secret.Id, listed, "enumerate lists secrets");
                AssertFalse(listed.Contains(Value, StringComparison.Ordinal), "without values");
            }

            foreach (string[] request in new[]
            {
                new[] { "POST", "/api/v1/secrets/sec_x/reveal" },
                new[] { "POST", "/api/v1/secrets" },
                new[] { "PUT", "/api/v1/secrets/sec_x" },
                new[] { "DELETE", "/api/v1/secrets/sec_x" },
                new[] { "PUT", "/api/v1/credentials/crd_x/reveal-scope" },
                new[] { "PUT", "/api/v1/outbound/allowed-networks" }
            })
                AssertFalse(RelayedRoutePolicy.Evaluate(request[0], request[1]).Allowed, request[0] + " " + request[1] + " through the relay");
        }

        private static async Task HostedAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            E2ETenantUser customer = await E2ETenantUser.CreateAsync(server.Client, "customer").ConfigureAwait(false);
            TestAdmin customerAdmin = await TestAdmin.SignInAsync(server.Server!, customer.TenantId, customer.UserId).ConfigureAwait(false);
            HttpResponseMessage made = await Send(client, HttpMethod.Post, "/api/v1/secrets", new { Name = "theirs", Value = Value }, customerAdmin.Session, customerAdmin.Elevation).ConfigureAwait(false);
            CredentialApi.AssertStatus(201, made, "the customer's admin stores one");
            Secret theirs = await JsonHelper.DeserializeAsync<Secret>(made).ConfigureAwait(false);
            CredentialApi.AssertStatus(200, await RevealAsync(client, theirs.Id, "Support", server.Admin.Session, server.Admin.Elevation).ConfigureAwait(false), "a global admin of a self-hosted Admiral");
            server.Settings.HostedMode = true;
            try
            {
                CredentialApi.AssertStatus(404, await RevealAsync(client, theirs.Id, "Support", server.Admin.Session, server.Admin.Elevation).ConfigureAwait(false), "hosted");
                CredentialApi.AssertStatus(200, await RevealAsync(client, theirs.Id, "Own", customerAdmin.Session, customerAdmin.Elevation).ConfigureAwait(false), "the customer's own admin");
            }
            finally
            {
                server.Settings.HostedMode = false;
            }
        }

        private static async Task NetworksAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            const string path = "/api/v1/outbound/allowed-networks";
            object body = new { Networks = new[] { new { Network = "10.20.0.0/16", Reason = "build farm" } } };
            E2ETenantUser regular = await E2ETenantUser.CreateAsync(server.Client, "netuser", false, Constants.DefaultTenantId).ConfigureAwait(false);
            CredentialApi.AssertStatus(403, await Send(client, HttpMethod.Put, path, body, regular.BearerToken, null).ConfigureAwait(false), "a user");
            CredentialApi.AssertStatus(400, await Send(client, HttpMethod.Put, path, new { Networks = new[] { new { Network = "intranet.corp" } } }, server.Admin.Session, server.Admin.Elevation).ConfigureAwait(false), "a host name");
            HttpResponseMessage set = await Send(client, HttpMethod.Put, path, body, server.Admin.Session, server.Admin.Elevation).ConfigureAwait(false);
            CredentialApi.AssertStatus(200, set, "set");
            HttpResponseMessage misspelled = await Send(client, HttpMethod.Put, path, new { Cidrs = new[] { "10.20.0.0/16" } }, server.Admin.Session, server.Admin.Elevation).ConfigureAwait(false);
            CredentialApi.AssertStatus(400, misspelled, "a misspelled field never empties the list");
            AssertContains("Networks", await misspelled.Content.ReadAsStringAsync(ct).ConfigureAwait(false));
            OutboundAllowedNetworks list = await JsonHelper.DeserializeAsync<OutboundAllowedNetworks>(await Send(client, HttpMethod.Get, path, null, server.AdminToken, null).ConfigureAwait(false)).ConfigureAwait(false);
            AssertEqual("10.20.0.0/16", list.Networks.Single().Network);
            AssertFalse(list.IgnoredInHostedMode);
            AssertNull(await server.Server!.Components.OutboundPolicy.CheckAsync(Constants.DefaultTenantId, "http://10.20.1.1/", ct).ConfigureAwait(false), "the policy follows at once");
            AssertNotNull(await server.Server.Components.OutboundPolicy.CheckAsync(Constants.DefaultTenantId, "http://10.21.1.1/", ct).ConfigureAwait(false), "and only that range");
        }

        private static async Task<Secret> CreateAsync(InProcessArmadaServer server, HttpClient client, string name)
        {
            HttpResponseMessage created = await Send(client, HttpMethod.Post, "/api/v1/secrets", new { Name = name, Kind = "Token", Value = Value }, server.Admin.Session, server.Admin.Elevation).ConfigureAwait(false);
            CredentialApi.AssertStatus(201, created, name);
            Secret secret = await JsonHelper.DeserializeAsync<Secret>(created).ConfigureAwait(false);
            AssertTrue(secret.HasValue);
            return secret;
        }

        private static Task<HttpResponseMessage> Send(HttpClient client, HttpMethod method, string path, object? body, string token, string? elevation)
        {
            return CredentialApi.SendAsync(client, method, path, body, token, elevation);
        }

        private static Task<HttpResponseMessage> RevealAsync(HttpClient client, string id, string? reason, string token, string? elevation)
        {
            object body = reason == null ? new { } : new { Reason = reason };
            return CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/secrets/" + id + "/reveal", body, token, elevation);
        }

        private static Task<HttpResponseMessage> ScopeAsync(HttpClient client, string credentialId, string[] secrets, string token, string? elevation)
        {
            return CredentialApi.SendAsync(client, HttpMethod.Put, "/api/v1/credentials/" + credentialId + "/reveal-scope", new { Secrets = secrets }, token, elevation);
        }

        private static async Task<EnumerationResult<Reveal>> RevealsAsync(HttpClient client, string session)
        {
            HttpResponseMessage response = await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/reveals/enumerate", new { MaxResults = 10 }, session).ConfigureAwait(false);
            CredentialApi.AssertStatus(200, response, "reveals");
            return await JsonHelper.DeserializeAsync<EnumerationResult<Reveal>>(response).ConfigureAwait(false);
        }

        private static async Task<InProcessArmadaServer> StartAsync(Action<ArmadaSettings>? configure = null)
        {
            string data = TestTemp.NewDirectory("vault");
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
