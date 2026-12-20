namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Authority;
    using Armada.Core.Services.Chat;
    using Armada.Core.Services.Chat.Teams;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Services.ChatTenants: two tenants of one Admiral each connect their own Slack app and Teams bot at the same time, with
    /// values of their own. What arrives goes to the tenant of the connection it came through, and neither tenant can see,
    /// use, link to or grant the other's connection, links or credentials.
    /// </summary>
    public sealed class ChatTenantsSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.ChatTenants";
        private const string TenantOfA = "aaaaaaaa-0000-0000-0000-000000000001";
        private const string BotOfA = "aaaaaaaa-0000-0000-0000-000000000002";
        private const string TenantOfB = "bbbbbbbb-0000-0000-0000-000000000001";
        private const string BotOfB = "bbbbbbbb-0000-0000-0000-000000000002";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Chat connections of two tenants on one Admiral", new List<TestCaseDescriptor>
            {
                Case("each_connects_its_own", "Two tenants connect a Slack app and a Teams bot each, under the same names, with their own values, and one Admiral holds all four at once", TestTags.Positive, EachConnectsAsync),
                Case("inbound_goes_to_its_tenant", "What arrives through a tenant's Slack app or Teams bot links an account of that tenant only, and a Teams call for one tenant's bot is refused at the other's endpoint", TestTags.Negative, InboundAsync),
                Case("nothing_of_the_other", "A tenant admin cannot read, change, remove, link to, check or grant UseChat on the other tenant's connection or link", TestTags.Negative, NothingOfTheOtherAsync)
            });
        }

        private static async Task EachConnectsAsync(ChatRig rig)
        {
            Pair a = await Pair.ConnectAsync(rig, rig.Fx.Admin, "a");
            Pair b = await Pair.ConnectAsync(rig, AdminB(rig), "b");
            AssertEqual(a.Slack.Name, b.Slack.Name, "the same name in two tenants");
            AssertEqual("Slack,Teams", Names(await rig.Connections.EnumerateAsync(rig.Fx.Admin, new ChatConnectionEnumerateRequest())), "tenant A sees its own two");
            AssertEqual("Slack,Teams", Names(await rig.Connections.EnumerateAsync(AdminB(rig), new ChatConnectionEnumerateRequest())), "tenant B sees its own two");
            AssertEqual(a.Slack.Id, (await rig.Connections.ReadAsync(rig.Fx.Admin, "Slack")).Id, "a name is read in the caller's tenant");
            AssertEqual(b.Slack.Id, (await rig.Connections.ReadAsync(AdminB(rig), "Slack")).Id, "and in the other one");

            // Each credential is in the vault of its own tenant, and opens only its own connection.
            foreach (Pair pair in new[] { a, b })
            {
                string other = pair == a ? b.TenantId : a.TenantId;
                foreach (ChatConnection connection in new[] { pair.Slack, pair.Teams })
                {
                    ChatConnection stored = (await rig.Db.ChatConnections.ReadAsync(connection.Id))!;
                    AssertNotNull(await rig.Vault.ReadAsync(pair.TenantId, stored.SecretId!), "in the vault of " + pair.TenantId);
                    AssertNull(await rig.Vault.ReadAsync(other, stored.SecretId!), "not in the other vault");
                    AssertNull(await rig.Vault.ReadAsync(other, "chat." + connection.Id), "not by name either");
                }

                ChatConnectorContext slack = await rig.Connections.OpenAsync((await rig.Db.ChatConnections.ReadAsync(pair.Slack.Id))!, default);
                AssertEqual("xoxb-" + pair.Key + "|xapp-" + pair.Key, slack.Secret + "|" + slack.AppSecret, "Slack of " + pair.Key);
                ChatConnectorContext teams = await rig.Connections.OpenAsync((await rig.Db.ChatConnections.ReadAsync(pair.Teams.Id))!, default);
                AssertEqual("secret-" + pair.Key, teams.Secret, "Teams of " + pair.Key);
            }

            AssertEqual(TenantOfA + "," + BotOfA, a.Teams.WorkspaceId + "," + a.Teams.AppId);
            AssertEqual(TenantOfB + "," + BotOfB, b.Teams.WorkspaceId + "," + b.Teams.AppId);

            // One Admiral holds all four, and no app is taken for another's.
            Services services = new Services();
            await using ChatHost host = rig.Host(services);
            AssertEqual(4, await host.PassAsync());
            foreach (ChatConnection connection in new[] { a.Slack, a.Teams, b.Slack, b.Teams })
                AssertTrue(await AskTestHarness.WaitUntilAsync(async () => (await rig.Db.ChatConnections.ReadAsync(connection.Id))!.State == ChatConnectionStateEnum.Connected), connection.Name + " of " + connection.TenantId + ": " + (await rig.Db.ChatConnections.ReadAsync(connection.Id))!.LastError);
            AssertEqual("W-xoxb-a", (await rig.Db.ChatConnections.ReadAsync(a.Slack.Id))!.WorkspaceId, "tenant A's app is in its own workspace");
            AssertEqual("W-xoxb-b", (await rig.Db.ChatConnections.ReadAsync(b.Slack.Id))!.WorkspaceId, "and tenant B's in its own");

            // The same Slack app in the other tenant is refused, without naming the tenant that has it.
            ChatConnection twin = await rig.Connections.CreateAsync(AdminB(rig), new ChatConnectionRequest { Name = "twin", Provider = ChatProviderEnum.Slack, BotToken = "xoxb-a", AppToken = "xapp-a" });
            await host.PassAsync();
            AssertTrue(await AskTestHarness.WaitUntilAsync(async () => (await rig.Db.ChatConnections.ReadAsync(twin.Id))!.LastErrorCode == "app_in_use"));
            string said = (await rig.Db.ChatConnections.ReadAsync(twin.Id))!.LastError!;
            AssertFalse(said.Contains(a.TenantId, StringComparison.Ordinal) || said.Contains("Admiral", StringComparison.Ordinal), "the other tenant is not named: " + said);
            AssertEqual(ChatConnectionStateEnum.Connected, (await rig.Db.ChatConnections.ReadAsync(a.Slack.Id))!.State, "tenant A's goes on");
        }

        private static async Task InboundAsync(ChatRig rig)
        {
            Pair a = await Pair.ConnectAsync(rig, rig.Fx.Admin, "a");
            Pair b = await Pair.ConnectAsync(rig, AdminB(rig), "b");
            AuthContext personA = AuthorityFixture.AsPerson(rig.Fx.Admin);
            AuthContext personB = AdminB(rig);

            // Slack: a code is good only on the connection, and so in the tenant, that made it.
            ChatLinkCodeResult codeA = await rig.People.CreateCodeAsync(personA, a.Slack.Id);
            await rig.Intake.AcceptAsync(b.Slack, Direct("1", "UA", codeA.Code));
            AssertNull(await rig.People.FindAsync(b.Slack, "UA"), "a code of tenant A links nothing through tenant B's app");
            ChatLinkCodeResult codeB = await rig.People.CreateCodeAsync(personB, b.Slack.Id);
            await rig.Intake.AcceptAsync(b.Slack, Direct("2", "UB", codeB.Code));
            ChatSpeaker? linkedB = await rig.People.FindAsync(b.Slack, "UB");
            AssertEqual(b.TenantId + "," + personB.UserId, linkedB?.Person.TenantId + "," + linkedB?.Person.UserId, "tenant B's account");
            await rig.Intake.AcceptAsync(a.Slack, Direct("1", "UA", codeA.Code));
            AssertEqual(a.TenantId, (await rig.People.FindAsync(a.Slack, "UA"))?.Person.TenantId, "tenant A's account");
            AssertEqual(a.TenantId, (await rig.Db.ChatEvents.ReadMessageAsync(a.Slack.Id, "D1", "1"))?.TenantId, "stored in tenant A");
            AssertEqual(b.TenantId, (await rig.Db.ChatEvents.ReadMessageAsync(b.Slack.Id, "D1", "1"))?.TenantId, "the same message id in tenant B stays B's");
            AssertEqual(1L, (await rig.People.EnumerateAsync(personA, new ChatPersonEnumerateRequest())).TotalRecords, "tenant A lists one account");
            AssertEqual(1L, (await rig.People.EnumerateAsync(personB, new ChatPersonEnumerateRequest())).TotalRecords, "tenant B lists one account");

            // Teams: Microsoft signs a call for one bot of one tenant; the endpoint of the other tenant's connection refuses it.
            using FakeTeams microsoft = new FakeTeams();
            ChatConnectorFactory factory = new ChatConnectorFactory(new OutboundAddressPolicy("127.0.0.0/8"), rig.Logging);
            factory.Teams.Login = microsoft.Root + "login/";
            factory.Teams.OpenId = microsoft.Root + "openid";
            factory.Teams.Service = microsoft.Root + "service/";
            factory.Teams.AllowsPlainHttp = true;
            TeamsInbound inbound = factory.Inbound(rig.Db, rig.Intake, TimeProvider.System);
            ChatLinkCodeResult teamsB = await rig.People.CreateCodeAsync(personB, b.Teams.Id);
            byte[] fromB = Encoding.UTF8.GetBytes(Activity(microsoft, TenantOfB, BotOfB, "29:bea", "t1", "link " + teamsB.Code));
            AssertEqual(401, await inbound.ReceiveAsync(a.Teams.Id, microsoft.Sign(Claims(microsoft, BotOfB)), fromB), "B's bot at A's endpoint");
            AssertEqual(403, await inbound.ReceiveAsync(a.Teams.Id, microsoft.Sign(Claims(microsoft, BotOfA)), fromB), "signed for A's bot, but from B's Microsoft tenant");
            AssertNull(await rig.People.FindAsync(a.Teams, "29:bea"), "nothing reached tenant A");
            AssertNull(await rig.Db.ChatEvents.ReadMessageAsync(a.Teams.Id, "a:t1", "t1"), "nothing stored in tenant A");
            AssertEqual(200, await inbound.ReceiveAsync(b.Teams.Id, microsoft.Sign(Claims(microsoft, BotOfB)), fromB), "B's bot at its own endpoint");
            AssertEqual(b.TenantId, (await rig.People.FindAsync(b.Teams, "29:bea"))?.Person.TenantId, "the account is tenant B's");
            AssertEqual(b.TenantId, (await rig.Db.ChatEvents.ReadMessageAsync(b.Teams.Id, "a:t1", "t1"))?.TenantId, "stored in tenant B");
            AssertEqual(0, microsoft.CallsOf("POST /login").Count, "no Microsoft token was asked for to take a call");
        }

        private static async Task NothingOfTheOtherAsync(ChatRig rig)
        {
            Pair a = await Pair.ConnectAsync(rig, rig.Fx.Admin, "a");
            await Pair.ConnectAsync(rig, AdminB(rig), "b");
            ChatLink linkA = await rig.OfficeAsync(a.Slack);
            AuthContext adminB = AdminB(rig);
            await AssertThrowsAsync<KeyNotFoundException>(() => rig.Connections.ReadAsync(adminB, a.Slack.Id), "read by id");
            await AssertThrowsAsync<KeyNotFoundException>(() => rig.Connections.UpdateAsync(adminB, a.Teams.Id, new ChatConnectionRequest { ClientSecret = "mine" }), "replace the secret");
            await AssertThrowsAsync<KeyNotFoundException>(() => rig.Connections.UpdateAsync(adminB, a.Slack.Id, new ChatConnectionRequest { Enabled = false }), "turn off");
            await AssertThrowsAsync<KeyNotFoundException>(() => rig.Connections.DeleteAsync(adminB, a.Slack.Id), "remove");
            await AssertThrowsAsync<KeyNotFoundException>(() => rig.People.CreateCodeAsync(adminB, a.Slack.Id), "get a code");
            await AssertThrowsAsync<KeyNotFoundException>(() => rig.Links.CheckAsync(adminB, a.Slack.Id, new ChatChannelCheckRequest { ChannelId = "C1" }), "check a channel");
            await AssertThrowsAsync<ArgumentException>(() => rig.Links.CreateAsync(adminB, new ChatLinkRequest { ConnectionId = a.Slack.Id, ChannelId = "C7", Kind = ChatLinkKindEnum.NeedsYou }), "link a channel");
            await AssertThrowsAsync<KeyNotFoundException>(() => rig.Links.ReadAsync(adminB, linkA.Id), "read a link");
            await AssertThrowsAsync<KeyNotFoundException>(() => rig.Links.UpdateAsync(adminB, linkA.Id, new ChatLinkRequest { Enabled = false }), "change a link");
            await AssertThrowsAsync<KeyNotFoundException>(() => rig.Links.DeleteAsync(adminB, linkA.Id), "remove a link");
            AssertEqual(0L, (await rig.Links.EnumerateAsync(adminB, new ChatLinkEnumerateRequest())).TotalRecords, "tenant B lists no link of A");

            // UseChat names a link or a connection of the grantor's own tenant only. Tenant B's admin is one in the database too.
            UserMaster ownerB = (await rig.Db.Users.ReadByIdAsync(adminB.UserId!))!;
            ownerB.IsTenantAdmin = true;
            await rig.Db.Users.UpdateAsync(ownerB);
            Employee bea = await rig.Fx.Employees.HireAsync(rig.Fx.Employees.AdminB, "Bea");
            ChatConnection ownB = await rig.Connections.ReadAsync(adminB, "Slack");
            foreach (string scope in new[] { linkA.Id, a.Slack.Id, a.Teams.Id })
            {
                AuthorityResult<AuthorityItem> refused = await rig.Fx.Grants.GrantAsync(adminB, bea.Id, UseChat(scope));
                AssertFalse(refused.Status == EmployeeWriteStatusEnum.Ok, "UseChat on " + scope + " of tenant A");
            }

            AuthorityResult<AuthorityItem> granted = await rig.Fx.Grants.GrantAsync(adminB, bea.Id, UseChat(ownB.Id));
            AssertEqual(EmployeeWriteStatusEnum.Ok, granted.Status, "UseChat on tenant B's own connection: " + granted.Message);

            AssertEqual(ChatConnectionStateEnum.Connecting, (await rig.Db.ChatConnections.ReadAsync(a.Slack.Id))!.State, "tenant A's connection is as it was");
            AssertNotNull(await rig.Db.ChatLinks.ReadAsync(a.TenantId, linkA.Id), "and its link");
        }

        private static AuthorityGrantRequest UseChat(string scope)
        {
            return new AuthorityGrantRequest { Kind = AuthorityKindEnum.UseChat, RatePerHour = 3, Scopes = new List<AuthorityScope> { new AuthorityScope(AuthorityScopeKindEnum.Channel, scope) } };
        }

        private static AuthContext AdminB(ChatRig rig)
        {
            return AuthorityFixture.AsPerson(rig.Fx.Employees.AdminB);
        }

        private static string Names(EnumerationResult<ChatConnection> page)
        {
            return String.Join(",", page.Objects.Select(c => c.Name).OrderBy(n => n, StringComparer.Ordinal));
        }

        private static ChatIncoming Direct(string id, string account, string code)
        {
            return new ChatIncoming { MessageId = id, ChannelId = "D1", IsDirect = true, AccountId = account, Text = "link " + code };
        }

        private static string Claims(FakeTeams microsoft, string bot)
        {
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            return "{\"serviceurl\":\"" + microsoft.Root + "emea/\",\"nbf\":" + (now - 60) + ",\"exp\":" + (now + 3600) + ",\"iss\":\"https://api.botframework.com\",\"aud\":\"" + bot + "\"}";
        }

        private static string Activity(FakeTeams microsoft, string tenant, string bot, string from, string id, string text)
        {
            return "{\"type\":\"message\",\"id\":\"" + id + "\",\"timestamp\":\"2026-12-20T10:00:00Z\",\"serviceUrl\":\"" + microsoft.Root + "emea/\",\"channelId\":\"msteams\",\"from\":{\"id\":\"" + from + "\",\"name\":\"Bea\"},"
                + "\"conversation\":{\"conversationType\":\"personal\",\"tenantId\":\"" + tenant + "\",\"id\":\"a:" + id + "\"},\"recipient\":{\"id\":\"28:" + bot + "\",\"name\":\"Armada\"},"
                + "\"textFormat\":\"plain\",\"text\":\"" + text + "\",\"channelData\":{\"tenant\":{\"id\":\"" + tenant + "\"}}}";
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<ChatRig, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                await using ChatRig rig = new ChatRig(await AuthorityFixture.CreateAsync().ConfigureAwait(false));
                await body(rig).ConfigureAwait(false);
            }, tags: new List<string> { tag, TestTags.Database });
        }

        // The Slack app and the Teams bot of one tenant.
        private sealed class Pair
        {
            internal string Key { get; private set; } = String.Empty;

            internal string TenantId { get; private set; } = String.Empty;

            internal ChatConnection Slack { get; private set; } = null!;

            internal ChatConnection Teams { get; private set; } = null!;

            internal static async Task<Pair> ConnectAsync(ChatRig rig, AuthContext admin, string key)
            {
                AuthContext person = AuthorityFixture.AsPerson(admin);
                bool first = key == "a";
                Pair pair = new Pair { Key = key, TenantId = admin.TenantId! };
                // The names the dashboard gives a first connection of each service.
                pair.Slack = await rig.Connections.CreateAsync(person, new ChatConnectionRequest { Name = "Slack", Provider = ChatProviderEnum.Slack, BotToken = "xoxb-" + key, AppToken = "xapp-" + key });
                pair.Teams = await rig.Connections.CreateAsync(person, new ChatConnectionRequest
                {
                    Name = "Teams", Provider = ChatProviderEnum.Teams, WorkspaceId = first ? TenantOfA : TenantOfB, AppId = first ? BotOfA : BotOfB, ClientSecret = "secret-" + key,
                    SecretExpiresUtc = DateTime.UtcNow.AddDays(first ? 90 : 180)
                });
                AssertEqual(pair.TenantId + "," + pair.TenantId, pair.Slack.TenantId + "," + pair.Teams.TenantId);
                return pair;
            }
        }

        // A scripted service for each credential, so that every connection has an identity of its own.
        private sealed class Services : IChatConnectorFactory
        {
            private readonly ConcurrentDictionary<string, ScriptedChatConnector> _Made = new ConcurrentDictionary<string, ScriptedChatConnector>(StringComparer.Ordinal);

            public IChatConnector Create(ChatConnectorContext context)
            {
                ChatConnection connection = context.Connection;
                bool teams = connection.Provider == ChatProviderEnum.Teams;
                ScriptedChatConnector made = _Made.GetOrAdd(context.Secret, secret => new ScriptedChatConnector
                {
                    Identity = new ChatIdentity { WorkspaceId = teams ? connection.WorkspaceId : "W-" + secret, WorkspaceName = secret, AppId = teams ? connection.AppId : "A-" + secret, BotUserId = "B-" + secret }
                });
                return made.Create(context);
            }
        }
    }
}
