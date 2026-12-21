namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Chat;
    using Armada.Core.Services.Releases;
    using Armada.Core.Settings;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-16.2 to AG-16.4 and AG-16.13: chat connections and their lease, channel links, linked people, what arrives and what
    /// is posted, on the scripted connector.
    /// </summary>
    public sealed class ChatSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.Chat";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("connection_is_an_admins_act", "A signed-in admin adds a connection; a member, a token and a run are refused, and a missing or wrong credential is named", TestTags.Negative, ConnectionActAsync),
                Case("credentials_stay_in_the_vault", "The credentials are vault secrets, are in no answer, are replaced by a change and deleted with the connection", TestTags.Positive, CredentialsAsync),
                Case("teams_connection", "Teams needs its tenant, app and secret, takes HTTPS unless a person chooses the socket, and Slack takes only the socket", TestTags.Negative, TeamsConnectionAsync),
                Case("one_admiral_holds_it", "One Admiral holds a connection; another takes it when the lease ran out or was given up, and an app is connected once", TestTags.Negative, LeaseAsync),
                Case("state_and_recovery", "A connection that cannot be opened says why, works after the credential is changed, and stops when it is turned off", TestTags.Positive, StateAsync),
                Case("a_change_is_not_written_over", "What the holder of a connection reports with an older record does not write over the app a person entered since", TestTags.Negative, StaleReportAsync),
                Case("links", "A link ties a channel to one thing, checks what it names, and learns from the provider that outsiders read it", TestTags.Negative, LinksAsync),
                Case("channel_check", "A channel is checked before it is linked, by its id or its link, and the check says what is in the way and stores nothing", TestTags.Negative, ChannelCheckAsync),
                Case("secret_date", "The date that a client secret runs out is kept in the vault, warns like a key, and goes when the secret is replaced", TestTags.Positive, SecretDateAsync),
                Case("missing_permissions", "What the app was not allowed is stored and said with what does not work without it", TestTags.Positive, MissingPermissionsAsync),
                Case("manifests", "The manifests ask for what the connectors need, and the one for Teams is a package with the address of its connection", TestTags.Positive, ManifestsAsync),
                Case("link_codes", "A code links the account it came from once, for ten minutes, on its own connection, and five wrong ones stop the account", TestTags.Negative, CodesAsync),
                Case("a_person_is_read_live", "A linked account counts as nobody at once when its user is turned off or it is unlinked, and is never a signed-in person", TestTags.Negative, PeopleAsync),
                Case("what_is_stored", "Own posts, other apps, unlinked channels and messages without a mention are not stored, and a repeat is handled once", TestTags.Negative, IntakeAsync),
                Case("edits_and_deletions", "An edit is answered once and a deletion noted, the preview of a link is no edit, and nothing is handled again", TestTags.Positive, EditsAsync),
                Case("cut_off_events", "An event that was being handled when the Admiral stopped is not handled again, and its writer is told", TestTags.Negative, CutOffAsync),
                Case("posts", "Posts keep their order and pace in a channel, hide secrets, post a key once and are cut to the provider's size", TestTags.Positive, PostsAsync),
                Case("undelivered", "A pause is waited for, a passing failure tried again, and a post that cannot be delivered is shown as undelivered", TestTags.Negative, UndeliveredAsync),
                Case("freeze", "A freeze stops listening and holds posts, which go out when it ends or are given up after four hours", TestTags.Negative, FreezeAsync),
                Case("guards", "A full channel lets posts wait, a thread without a person gets no more posts of employees, and a person's message opens it again", TestTags.Negative, GuardsAsync),
                Case("retention", "Handled events and finished posts are deleted when they are old, and what waits is kept", TestTags.Positive, RetentionAsync),
                Case("other_tenant", "Another tenant finds no connection, link or account, and deleting a connection deletes what belongs to it", TestTags.Negative, OtherTenantAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Chat connections, links, people, events and posts (AG-16.2 to AG-16.4, AG-16.13)", cases);
        }

        private static async Task ConnectionActAsync(ChatRig rig)
        {
            ChatConnectionRequest slack = new ChatConnectionRequest { Name = "a", Provider = ChatProviderEnum.Slack, BotToken = "xoxb-1", AppToken = "xapp-1" };
            AuthContext member = AuthorityFixture.AsPerson(rig.Fx.Employees.UserA);
            await AssertThrowsAsync<UnauthorizedAccessException>(() => rig.Connections.CreateAsync(member, slack), "a member");
            await AssertThrowsAsync<UnauthorizedAccessException>(() => rig.Connections.CreateAsync(rig.Fx.AsToken(rig.Fx.Admin), slack), "a token");
            await AssertThrowsAsync<UnauthorizedAccessException>(() => rig.Connections.CreateAsync(rig.Fx.RunOf(rig.Fx.Vp), slack), "a run");
            await AssertThrowsAsync<ArgumentException>(() => rig.Connections.CreateAsync(rig.Fx.Admin, new ChatConnectionRequest { Name = "a", Provider = ChatProviderEnum.Slack, BotToken = "xoxb-1" }), "no app token");
            ArgumentException wrong = await CatchAsync<ArgumentException>(() => rig.Connections.CreateAsync(rig.Fx.Admin, new ChatConnectionRequest { Name = "a", Provider = ChatProviderEnum.Slack, BotToken = "xoxp-secret", AppToken = "xapp-1" }));
            AssertContains("xoxb-", wrong.Message);
            AssertFalse(wrong.Message.Contains("xoxp-secret", StringComparison.Ordinal), "the value is not repeated");
            await rig.Connections.CreateAsync(rig.Fx.Admin, slack);
            await AssertThrowsAsync<ArgumentException>(() => rig.Connections.CreateAsync(rig.Fx.Admin, slack), "the name is taken");
            AssertEqual(1, await rig.Db.ChatConnections.CountAsync(EmployeeFixture.TenantA));
        }

        private static async Task CredentialsAsync(ChatRig rig)
        {
            ChatConnection created = await rig.SlackAsync();
            AssertStartsWith(Constants.ChatConnectionIdPrefix, created.Id);
            AssertTrue(created.HasCredentials);
            string json = JsonSerializer.Serialize(await rig.Connections.EnumerateAsync(rig.Fx.Admin, new ChatConnectionEnumerateRequest()));
            AssertFalse(json.Contains("scripted", StringComparison.Ordinal) || json.Contains("SecretId", StringComparison.Ordinal), "nothing of a credential: " + json);
            ChatConnection stored = (await rig.Db.ChatConnections.ReadAsync(created.Id))!;
            ChatConnectorContext opened = await rig.Connections.OpenAsync(stored, default);
            AssertEqual("xoxb-scripted-workspace", opened.Secret);
            AssertEqual("xapp-scripted-workspace", opened.AppSecret);
            await rig.Connections.UpdateAsync(rig.Fx.Admin, created.Id, new ChatConnectionRequest { BotToken = "xoxb-new" });
            ChatConnection changed = (await rig.Db.ChatConnections.ReadAsync(created.Id))!;
            AssertEqual(stored.SecretId, changed.SecretId, "the same secret with a new value");
            AssertEqual("xoxb-new", (await rig.Connections.OpenAsync(changed, default)).Secret);
            await rig.Vault.DeleteAsync(EmployeeFixture.TenantA, changed.AppSecretId!);
            ChatConnectorException missing = await CatchAsync<ChatConnectorException>(() => rig.Connections.OpenAsync(changed, default));
            AssertEqual("no_credentials", missing.Code);
            await rig.Connections.DeleteAsync(rig.Fx.Admin, created.Id);
            AssertNull(await rig.Vault.ReadAsync(EmployeeFixture.TenantA, changed.SecretId!), "the secret goes with it");
            List<AgentAct> acts = (await rig.Db.AgentActs.EnumerateAsync(new AgentActQuery { MaxResults = 100 }, new AgentActScopeFilter { TenantId = EmployeeFixture.TenantA })).Objects;
            AssertEqual(3, acts.Count(a => a.SubjectId == created.Id), "added, changed and deleted are audited");
        }

        private static async Task TeamsConnectionAsync(ChatRig rig)
        {
            ChatConnectionRequest teams = new ChatConnectionRequest { Name = "teams", Provider = ChatProviderEnum.Teams, WorkspaceId = Guid.NewGuid().ToString("D"), AppId = Guid.NewGuid().ToString("D"), ClientSecret = "value" };
            ChatConnection created = await rig.Connections.CreateAsync(rig.Fx.Admin, teams);
            AssertEqual(ChatDeliveryEnum.Https, created.Delivery);
            AssertEqual("/api/v1/chat/connections/" + created.Id + "/teams", created.InboundPath);
            ChatConnection socket = await rig.Connections.UpdateAsync(rig.Fx.Admin, created.Id, new ChatConnectionRequest { Delivery = ChatDeliveryEnum.Socket });
            AssertEqual(ChatDeliveryEnum.Socket, socket.Delivery);
            AssertNull(socket.InboundPath);
            teams.Name = "other";
            teams.WorkspaceId = "common";
            await AssertThrowsAsync<ArgumentException>(() => rig.Connections.CreateAsync(rig.Fx.Admin, teams), "a tenant that is no id");
            await AssertThrowsAsync<ArgumentException>(() => rig.Connections.CreateAsync(rig.Fx.Admin, new ChatConnectionRequest { Name = "s", Provider = ChatProviderEnum.Slack, BotToken = "xoxb-1", AppToken = "xapp-1", Delivery = ChatDeliveryEnum.Https }), "Slack over HTTPS");
            await AssertThrowsAsync<ArgumentException>(() => rig.Connections.UpdateAsync(rig.Fx.Admin, created.Id, new ChatConnectionRequest { Provider = ChatProviderEnum.Slack }), "the provider stays");
            await AssertThrowsAsync<ArgumentException>(() => rig.Connections.UpdateAsync(rig.Fx.Admin, created.Id, new ChatConnectionRequest { BotToken = "xoxb-1" }), "a Slack token for Teams");
        }

        private static async Task LeaseAsync(ChatRig rig)
        {
            ChatConnection connection = await rig.SlackAsync();
            ScriptedChatConnector second = new ScriptedChatConnector();
            await using ChatHost a = rig.Host();
            await using ChatHost b = rig.Host(second);
            AssertEqual(1, await a.PassAsync());
            AssertEqual(0, await b.PassAsync(), "another Admiral holds it");
            AssertTrue(await AskTestHarness.WaitUntilAsync(async () => (await rig.Db.ChatConnections.ReadAsync(connection.Id))!.State == ChatConnectionStateEnum.Connected));
            rig.Time.Advance(TimeSpan.FromSeconds(20));
            await a.PassAsync();
            rig.Time.Advance(TimeSpan.FromSeconds(20));
            AssertEqual(0, await b.PassAsync(), "it was renewed");
            rig.Time.Advance(TimeSpan.FromSeconds(31));
            AssertEqual(1, await b.PassAsync(), "the lease ran out");
            AssertEqual(0, await a.PassAsync(), "the first one stops when it notices");
            AssertTrue(await AskTestHarness.WaitUntilAsync(() => Task.FromResult(rig.Service.Receiving == 0 && second.Receiving == 1)));
            await b.DisposeAsync();
            AssertEqual(1, await a.PassAsync(), "given up, so taken at once");

            // The same Slack app a second time would get half of the events.
            ChatConnection twin = await rig.SlackAsync("twin");
            await a.PassAsync();
            AssertTrue(await AskTestHarness.WaitUntilAsync(async () => (await rig.Db.ChatConnections.ReadAsync(twin.Id))!.LastErrorCode == "app_in_use"));
            AssertEqual(ChatConnectionStateEnum.Connected, (await rig.Db.ChatConnections.ReadAsync(connection.Id))!.State, "the first one goes on");
        }

        private static async Task StaleReportAsync(ChatRig rig)
        {
            ChatConnection connection = await rig.SlackAsync();
            AssertTrue(await rig.Db.ChatConnections.TryLeaseAsync(connection.Id, "admiral-1", rig.Time.GetUtcNow().UtcDateTime, rig.Time.GetUtcNow().UtcDateTime.AddMinutes(5)));
            ChatConnection held = (await rig.Db.ChatConnections.ReadAsync(connection.Id))!;
            held.State = ChatConnectionStateEnum.Connecting;
            AssertTrue(await rig.Db.ChatConnections.RecordStateAsync(held, "admiral-1"), "nobody changed it");
            AssertTrue(await rig.Db.ChatConnections.RecordStateAsync(held, "admiral-1"), "its own report is no change by a person");

            ChatConnection entered = (await rig.Db.ChatConnections.ReadAsync(connection.Id))!;
            entered.AppId = "app-entered";
            await rig.Db.ChatConnections.UpdateAsync(entered);
            held.AppId = "app-before";
            held.State = ChatConnectionStateEnum.Connected;
            AssertFalse(await rig.Db.ChatConnections.RecordStateAsync(held, "admiral-1"), "the record is older than the change");
            AssertEqual("app-entered", (await rig.Db.ChatConnections.ReadAsync(connection.Id))!.AppId);
            AssertTrue(await rig.Db.ChatConnections.RecordStateAsync((await rig.Db.ChatConnections.ReadAsync(connection.Id))!, "admiral-1"), "with the new record it reports again");
        }

        private static async Task StateAsync(ChatRig rig)
        {
            rig.Service.ConnectFailure = new ChatConnectorException("invalid_auth", "Slack does not accept the token. Enter it again.", true);
            ChatConnection connection = await rig.SlackAsync();
            List<ChatConnectionStateEnum> states = new List<ChatConnectionStateEnum>();
            await using ChatHost host = rig.Host();
            host.OnState = c => { lock (states) states.Add(c.State); };
            await host.PassAsync();
            AssertTrue(await AskTestHarness.WaitUntilAsync(async () => (await rig.Db.ChatConnections.ReadAsync(connection.Id))!.State == ChatConnectionStateEnum.Failed));
            ChatConnection failed = await rig.Connections.ReadAsync(rig.Fx.Admin, connection.Id);
            AssertEqual("invalid_auth", failed.LastErrorCode);
            AssertContains("Enter it again", failed.LastError!);

            rig.Service.ConnectFailure = null;
            ChatConnection entered = await rig.Connections.UpdateAsync(rig.Fx.Admin, connection.Id, new ChatConnectionRequest { BotToken = "xoxb-right" });
            AssertEqual(ChatConnectionStateEnum.Connecting, entered.State);
            AssertNull(entered.LastError);
            await host.PassAsync();
            AssertTrue(await AskTestHarness.WaitUntilAsync(async () => (await rig.Db.ChatConnections.ReadAsync(connection.Id))!.State == ChatConnectionStateEnum.Connected));
            ChatConnection works = await rig.Connections.ReadAsync(rig.Fx.Admin, connection.Id);
            AssertEqual("Scripted", works.WorkspaceName);
            AssertEqual("BOT", works.BotUserId);
            AssertEqual("xoxb-right", rig.Service.Opened.Last().Secret);

            await rig.Connections.UpdateAsync(rig.Fx.Admin, connection.Id, new ChatConnectionRequest { Enabled = false });
            AssertEqual(0, await host.PassAsync());
            AssertEqual(0, rig.Service.Receiving);
            AssertEqual(ChatConnectionStateEnum.Off, (await rig.Db.ChatConnections.ReadAsync(connection.Id))!.State);
            lock (states) AssertEqual("Failed,Connected", String.Join(",", states));
        }

        private static async Task LinksAsync(ChatRig rig)
        {
            ChatConnection connection = await rig.SlackAsync();
            rig.Service.Channels["C1"] = new ChatChannel { Id = "C1", Name = "partners", HasOutsidePeople = true };
            rig.Links.FindChannel = (c, id, token) => rig.Service.FindChannelAsync(id, token);
            ChatLink link = await rig.OfficeAsync(connection);
            AssertEqual("partners", link.ChannelName);
            AssertTrue(link.HasOutsidePeople, "the provider says that outsiders read it");
            AssertEqual(ChatListenEnum.Mentions, link.Listen);
            AssertEqual(ChatShowEnum.Summaries, link.Show);
            AssertEqual(ChatPostersEnum.LinkedPeople, link.Posters);
            await AssertThrowsAsync<ArgumentException>(() => rig.OfficeAsync(connection), "a second link of the channel");
            await AssertThrowsAsync<ArgumentException>(() => rig.OfficeAsync(connection, "C2", r => r.Employee = rig.Fx.Builder.Id), "an employee without an office");
            await AssertThrowsAsync<ArgumentException>(() => rig.OfficeAsync(connection, "C2", r => r.Employee = null), "no employee");
            await AssertThrowsAsync<ArgumentException>(() => rig.OfficeAsync(connection, "C2", r => r.Posters = ChatPostersEnum.NamedPeople), "nobody named");
            await AssertThrowsAsync<ArgumentException>(() => rig.OfficeAsync(connection, "C2", r => { r.Posters = ChatPostersEnum.NamedPeople; r.UserIds = new List<string> { rig.Fx.Employees.AdminB.UserId! }; }), "a user of another tenant");
            await AssertThrowsAsync<ArgumentException>(() => rig.OfficeAsync(connection, ChatLink.Direct, r => r.Kind = ChatLinkKindEnum.TeamFeed), "a team in direct messages");
            await AssertThrowsAsync<ArgumentException>(() => rig.OfficeAsync(connection, "C2", r => { r.Kind = ChatLinkKindEnum.Lineage; r.Employee = null; }), "no lineage");
            await AssertThrowsAsync<UnauthorizedAccessException>(() => rig.Links.CreateAsync(rig.Fx.RunOf(rig.Fx.Vp), new ChatLinkRequest()), "a run");
            ChatLink direct = await rig.OfficeAsync(connection, ChatLink.Direct);
            ChatLink needs = await rig.Links.CreateAsync(rig.Fx.Admin, new ChatLinkRequest { ConnectionId = connection.Name, ChannelId = ChatLink.Direct, Kind = ChatLinkKindEnum.NeedsYou });
            AssertNotEqual(direct.Id, needs.Id);
            ChatLink named = await rig.Links.UpdateAsync(rig.Fx.Admin, link.Id, new ChatLinkRequest { Posters = ChatPostersEnum.NamedPeople, UserIds = new List<string> { rig.Fx.Admin.UserId! }, Show = ChatShowEnum.Full });
            AssertEqual(rig.Fx.Admin.UserId, (await rig.Links.ReadAsync(rig.Fx.Admin, named.Id)).UserIds.Single());
            AssertFalse(ChatLinkService.MayPost(named, rig.Fx.Grantor.UserId!));
            await AssertThrowsAsync<ArgumentException>(() => rig.Links.UpdateAsync(rig.Fx.Admin, link.Id, new ChatLinkRequest { ChannelId = "C9" }), "the channel stays");
            AssertEqual(3L, (await rig.Links.EnumerateAsync(rig.Fx.Admin, new ChatLinkEnumerateRequest { ConnectionId = connection.Id })).TotalRecords);
            await rig.Links.DeleteAsync(rig.Fx.Admin, link.Id);
            AssertEqual(1L, (await rig.Links.EnumerateAsync(rig.Fx.Admin, new ChatLinkEnumerateRequest { EmployeeId = rig.Fx.Vp.Id })).TotalRecords);
        }

        private static async Task ChannelCheckAsync(ChatRig rig)
        {
            ChatConnection connection = await rig.SlackAsync();
            ChatConnection off = await rig.Connections.CreateAsync(rig.Fx.Admin, new ChatConnectionRequest { Name = "off", Provider = ChatProviderEnum.Slack, BotToken = "xoxb-scripted-off", AppToken = "xapp-scripted-off", Enabled = false });
            rig.Service.Channels["C1"] = new ChatChannel { Id = "C1", Name = "builds", AppIsIn = true, HasOutsidePeople = true };
            rig.Service.Channels["C2"] = new ChatChannel { Id = "C2", Name = "private", AppIsIn = false };
            rig.Service.Channels["C3"] = new ChatChannel { Id = "C3", Name = "old", AppIsIn = true, IsArchived = true };
            rig.Links.FindChannel = rig.Host().LookUpAsync;
            async Task<string> CheckAsync(string channel, string? on = null)
            {
                ChatChannelCheck check = await rig.Links.CheckAsync(rig.Fx.Admin, on ?? connection.Name, new ChatChannelCheckRequest { ChannelId = channel });
                AssertTrue(check.Message.Length > 10, "it says what to do");
                return check.ChannelId + "," + check.Ready + "," + check.Exists + "," + check.AppIsIn + "," + check.Name + "," + check.HasOutsidePeople + "," + check.Code;
            }

            AssertEqual("C1,True,True,True,builds,True,", await CheckAsync("https://example.slack.com/archives/C1"));
            AssertEqual("C1,True,True,True,builds,True,", await CheckAsync("https://app.slack.com/client/T1/C1"));
            AssertEqual("C2,False,True,False,private,False,not_in_channel", await CheckAsync(" C2 "));
            AssertEqual("C3,False,True,True,old,False,archived", await CheckAsync("C3"));
            AssertEqual("C9,False,False,,,,not_found", await CheckAsync("C9"));
            rig.Service.Channels["#builds"] = rig.Service.Channels["C1"];
            AssertEqual("C1,True,True,True,builds,True,", await CheckAsync(" #Builds "), "by name");
            await AssertThrowsAsync<ArgumentException>(() => CheckAsync("#nowhere"), "a name that the app does not see");
            await AssertThrowsAsync<ArgumentException>(() => CheckAsync("#builds", off.Id), "nobody to ask");
            AssertEqual("direct,True,,,,,", await CheckAsync("direct"));
            AssertEqual("C1,False,,,,,off", await CheckAsync("C1", off.Id));
            AssertEqual(0L, (await rig.Links.EnumerateAsync(rig.Fx.Admin, new ChatLinkEnumerateRequest())).TotalRecords);
            ChatLink link = await rig.OfficeAsync(connection, "#builds");
            AssertEqual("C1,builds", link.ChannelId + "," + link.ChannelName);
            AssertEqual("C1,False,True,True,builds,True,linked", await CheckAsync("C1"));
            await AssertThrowsAsync<ArgumentException>(() => CheckAsync("https://example.com/archives/C1"), "another site");
            await AssertThrowsAsync<ArgumentException>(() => CheckAsync(" "), "no channel");
            await AssertThrowsAsync<KeyNotFoundException>(() => rig.Links.CheckAsync(AuthorityFixture.AsPerson(rig.Fx.Employees.AdminB), connection.Id, new ChatChannelCheckRequest { ChannelId = "C1" }), "another tenant");

            ChatConnection teams = await TeamsAsync(rig, null);
            rig.Service.Channels["19:abc@thread.tacv2"] = new ChatChannel { Id = "19:abc@thread.tacv2", AppIsIn = true };
            AssertEqual("19:abc@thread.tacv2,True,True,True,,,", await CheckAsync("https://teams.microsoft.com/l/channel/19%3Aabc%40thread.tacv2/General?groupId=1&tenantId=2", teams.Id));
        }

        private static Task<ChatConnection> TeamsAsync(ChatRig rig, DateTime? expires)
        {
            return rig.Connections.CreateAsync(rig.Fx.Admin, new ChatConnectionRequest
            {
                Name = "teams", Provider = ChatProviderEnum.Teams, WorkspaceId = "11111111-1111-1111-1111-111111111111", AppId = "22222222-2222-2222-2222-222222222222", ClientSecret = "scripted", SecretExpiresUtc = expires
            });
        }

        private static async Task SecretDateAsync(ChatRig rig)
        {
            await AssertThrowsAsync<ArgumentException>(() => TeamsAsync(rig, DateTime.UtcNow.AddDays(-1)), "a past date");
            DateTime expires = new DateTime(DateTime.UtcNow.Year + 1, 6, 1, 0, 0, 0, DateTimeKind.Utc);
            ChatConnection connection = await TeamsAsync(rig, expires);
            AssertEqual(expires, connection.SecretExpiresUtc);
            AssertEqual(expires, (await rig.Connections.ReadAsync(rig.Fx.Admin, "teams")).SecretExpiresUtc, "by name");
            AssertEqual(expires, (await rig.Connections.EnumerateAsync(rig.Fx.Admin, new ChatConnectionEnumerateRequest())).Objects.Single().SecretExpiresUtc);

            SettableTimeProvider time = new SettableTimeProvider();
            RegistryKeyReader keys = new RegistryKeyReader(rig.Db, time);
            time.Advance(DateTime.UtcNow - time.GetUtcNow().UtcDateTime);
            AssertEqual(0, (await keys.KeysNeedingAttentionAsync(EmployeeFixture.TenantA)).Count, "far off");
            time.Advance(expires.AddDays(-2) - time.GetUtcNow().UtcDateTime);
            RegistryKeyStatus key = (await keys.KeysNeedingAttentionAsync(EmployeeFixture.TenantA)).Single();
            AssertEqual(connection.Id + "," + RegistryKeyWindowEnum.Decision, key.ChatConnectionId + "," + key.Window);
            AssertContains("Teams connection teams expires on", RegistryKeyMessages.Title(key).Text);
            AssertContains("Microsoft Entra", RegistryKeyMessages.Detail(key).Text);

            connection = await rig.Connections.UpdateAsync(rig.Fx.Admin, connection.Id, new ChatConnectionRequest { ClientSecret = "next" });
            AssertNull(connection.SecretExpiresUtc, "the date was the old secret's");
            ChatConnection slack = await rig.SlackAsync();
            await AssertThrowsAsync<ArgumentException>(() => rig.Connections.UpdateAsync(rig.Fx.Admin, slack.Id, new ChatConnectionRequest { SecretExpiresUtc = expires }), "Slack");
        }

        private static async Task MissingPermissionsAsync(ChatRig rig)
        {
            ChatConnection connection = await rig.SlackAsync();
            rig.Service.Identity.MissingPermissions = new List<string> { "channels:read", "chat:write.customize" };
            await using ChatHost host = rig.Host();
            await host.PassAsync();
            AssertTrue(await AskTestHarness.WaitUntilAsync(async () => (await rig.Connections.ReadAsync(rig.Fx.Admin, connection.Id)).State == ChatConnectionStateEnum.Connected), "connected");
            connection = await rig.Connections.ReadAsync(rig.Fx.Admin, connection.Id);
            AssertEqual("chat:write.customize,channels:read", String.Join(",", connection.MissingPermissions.Select(p => p.Permission)));
            AssertContains("names of channels are not shown", connection.MissingPermissions[1].Effect);
        }

        private static async Task ManifestsAsync(ChatRig rig)
        {
            ChatAppManifest slack = ChatManifests.Slack("Our Armada");
            foreach (string needed in new[] { "\"name\": \"Our Armada\"", "\"socket_mode_enabled\": true", "\"token_rotation_enabled\": false", "\"im:history\"", "\"message.im\"", "\"messages_tab_read_only_enabled\": false" }) AssertContains(needed, slack.Content);
            AssertTrue(slack.CreateUrl.StartsWith("https://api.slack.com/apps?new_app=1&manifest_json=%7B", StringComparison.Ordinal));
            AssertThrows<ArgumentException>(() => ChatManifests.Slack(new string('x', 31)));
            AssertThrows<ArgumentException>(() => ChatManifests.Teams(null, null, null, null));

            ChatConnection connection = await TeamsAsync(rig, null);
            ChatAppManifest teams = ChatManifests.Teams(null, null, "https://armada.example.com/", connection);
            AssertEqual("https://armada.example.com/api/v1/chat/connections/" + connection.Id + "/teams", teams.MessagingEndpoint);
            AssertNull(teams.Note);
            AssertContains("\"botId\": \"22222222-2222-2222-2222-222222222222\"", teams.Content);
            AssertContains("ChannelMessage.Read.Group", teams.Content);
            using System.IO.Compression.ZipArchive zip = new System.IO.Compression.ZipArchive(new System.IO.MemoryStream(Convert.FromBase64String(teams.Package!)));
            AssertEqual("manifest.json,color.png,outline.png", String.Join(",", zip.Entries.Select(e => e.FullName)));
            AssertContains("public address is not known", ChatManifests.Teams(null, null, null, connection).Note!);
            AssertNull(ChatManifests.Teams(null, null, "http://localhost:7890", connection).MessagingEndpoint);
            AssertContains("Create the connection first", ChatManifests.Teams(null, connection.AppId, "https://armada.example.com", null).Note!);
            connection.Delivery = ChatDeliveryEnum.Socket;
            AssertNull(ChatManifests.Teams(null, null, "https://armada.example.com", connection).MessagingEndpoint);
            AssertFalse((slack.Content + teams.Content).Contains("xoxb", StringComparison.Ordinal));
        }

        private static async Task CodesAsync(ChatRig rig)
        {
            ChatConnection connection = await rig.SlackAsync();
            ChatConnection other = await rig.SlackAsync("other");
            AuthContext person = AuthorityFixture.AsPerson(rig.Fx.Employees.UserA);
            await AssertThrowsAsync<PersonOnlyException>(() => rig.People.CreateCodeAsync(rig.Fx.AsToken(rig.Fx.Admin), connection.Id), "a token");
            await AssertThrowsAsync<PersonOnlyException>(() => rig.People.CreateCodeAsync(rig.Fx.RunOf(rig.Fx.Vp), connection.Id), "a run");
            ChatLinkCodeResult first = await rig.People.CreateCodeAsync(person, connection.Id);
            ChatLinkCodeResult code = await rig.People.CreateCodeAsync(person, connection.Id);
            AssertContains("does not work", await rig.People.ClaimAsync(connection, "U1", null, first.Code));
            AssertContains("does not work", await rig.People.ClaimAsync(other, "U1", null, code.Code));

            // As it arrives: in a direct message, without any link, and never stored with the code.
            ChatEvent? arrived = await rig.Intake.AcceptAsync(connection, new ChatIncoming { MessageId = "1", ChannelId = "D1", IsDirect = true, AccountId = "U1", Text = "Link " + code.Code.ToLowerInvariant() });
            AssertFalse(arrived!.Text.Contains(code.Code, StringComparison.OrdinalIgnoreCase));
            AssertContains("Linked. From now on what you write here counts as " + person.UserId + "@example.com", await rig.PostsAsync(connection));
            AssertEqual(person.UserId, (await rig.People.FindAsync(connection, "U1"))!.Person.UserId);
            AssertNull(await rig.Intake.AcceptAsync(connection, new ChatIncoming { MessageId = "2", ChannelId = "C1", AccountId = "U2", Text = "link " + code.Code, Mentioned = true }), "no code is taken in a channel");
            AssertContains("does not work", await rig.People.ClaimAsync(connection, "U2", null, code.Code), "used up");
            AssertContains("linked already", await rig.LinkPersonAsync(connection, rig.Fx.Admin, "U1"));

            ChatLinkCodeResult late = await rig.People.CreateCodeAsync(person, connection.Id);
            rig.Time.Advance(TimeSpan.FromMinutes(11));
            AssertContains("does not work", await rig.People.ClaimAsync(connection, "U3", null, late.Code), "ran out");
            ChatLinkCodeResult right = await rig.People.CreateCodeAsync(person, connection.Id);
            for (int i = 0; i < ChatPeopleService.MaxWrongCodes; i++) await rig.People.ClaimAsync(connection, "U4", null, "AAAAAAAAA" + (char)('A' + i));
            AssertContains("Too many", await rig.People.ClaimAsync(connection, "U4", null, right.Code));
            AssertNull(await rig.People.FindAsync(connection, "U4"));
            AssertContains("Linked.", await rig.People.ClaimAsync(connection, "U5", null, right.Code), "another account is not held up");

            // O-29: wrong codes from many other accounts do not end a pause; they make room among themselves.
            ChatLinkCodeResult held = await rig.People.CreateCodeAsync(person, connection.Id);
            rig.People.MaxTracked = 20;
            for (int i = 0; i < 60; i++) await rig.People.ClaimAsync(connection, "F" + i, null, "AAAAAAAAAA");
            AssertContains("Too many", await rig.People.ClaimAsync(connection, "U4", null, held.Code), "the pause holds after a flood of other accounts");
            rig.Time.Advance(TimeSpan.FromMinutes(11));
            AssertContains("does not work", await rig.People.ClaimAsync(connection, "U4", null, "AAAAAAAAAA"), "and ends after ten minutes");
            AssertNull(ChatPeopleService.ReadCode("understand"), "an ordinary word is no code");
        }

        private static async Task PeopleAsync(ChatRig rig)
        {
            ChatConnection connection = await rig.SlackAsync();
            await rig.LinkPersonAsync(connection, rig.Fx.Admin, "U1");
            ChatSpeaker speaker = (await rig.People.FindAsync(connection, "U1"))!;
            AssertTrue(speaker.Caller.IsTenantAdmin, "the rights of the account now");
            AssertFalse(Armada.Core.Authorization.CallerKinds.IsPerson(speaker.Caller), "but no signed-in person");
            await AssertThrowsAsync<PersonOnlyException>(() => rig.People.CreateCodeAsync(speaker.Caller, connection.Id), "so it makes no code");

            UserMaster user = (await rig.Db.Users.ReadByIdAsync(rig.Fx.Admin.UserId!))!;
            user.IsTenantAdmin = false;
            await rig.Db.Users.UpdateAsync(user);
            AssertFalse((await rig.People.FindAsync(connection, "U1"))!.Caller.IsTenantAdmin, "a role that was taken away");
            user.Active = false;
            await rig.Db.Users.UpdateAsync(user);
            AssertNull(await rig.People.FindAsync(connection, "U1"), "a user who was turned off");
            AssertContains("Linked.", await rig.LinkPersonAsync(connection, rig.Fx.Grantor, "U1"), "gives way to another person");

            ChatPerson linked = (await rig.Db.ChatPeople.ReadByAccountAsync(connection.Id, "U1"))!;
            AuthContext member = AuthorityFixture.AsPerson(rig.Fx.Employees.UserA);
            AssertEqual(0L, (await rig.People.EnumerateAsync(member, new ChatPersonEnumerateRequest())).TotalRecords, "a member sees their own");
            await AssertThrowsAsync<KeyNotFoundException>(() => rig.People.UnlinkAsync(member, linked.Id), "and unlinks their own");
            await AssertThrowsAsync<UnauthorizedAccessException>(() => rig.People.UnlinkAsync(rig.Fx.RunOf(rig.Fx.Vp), linked.Id), "a run");
            await rig.People.UnlinkAsync(rig.Fx.Grantor, linked.Id);
            AssertNull(await rig.People.FindAsync(connection, "U1"));

            await rig.LinkPersonAsync(connection, member, "U2");
            TenantMetadata tenant = (await rig.Db.Tenants.ReadAsync(EmployeeFixture.TenantA))!;
            tenant.Active = false;
            await rig.Db.Tenants.UpdateAsync(tenant);
            AssertNull(await rig.People.FindAsync(connection, "U2"), "a tenant that was turned off");
        }

        private static async Task IntakeAsync(ChatRig rig)
        {
            ChatConnection connection = await rig.SlackAsync();
            ChatLink link = await rig.OfficeAsync(connection);
            RecordingHandler handler = new RecordingHandler();
            rig.Intake.Handlers[ChatLinkKindEnum.Office] = handler;
            ChatIncoming own = ChatRig.Says("1", "mine");
            own.IsOwn = true;
            AssertNull(await rig.Intake.AcceptAsync(connection, own), "its own");
            ChatIncoming bot = ChatRig.Says("2", "another app");
            bot.IsBot = true;
            AssertNull(await rig.Intake.AcceptAsync(connection, bot), "another app");
            AssertNull(await rig.Intake.AcceptAsync(connection, ChatRig.Says("3", "x", "U1", "C9")), "a channel without a link");
            ChatIncoming quiet = ChatRig.Says("4", "lunch?");
            quiet.Mentioned = false;
            AssertNull(await rig.Intake.AcceptAsync(connection, quiet), "no mention");
            AssertNotNull(await rig.Intake.AcceptAsync(connection, ChatRig.Says("5", "hello")));
            AssertNull(await rig.Intake.AcceptAsync(connection, ChatRig.Says("5", "hello")), "a repeat");
            AssertEqual(1, await rig.Intake.ProcessAsync(connection));
            AssertEqual(0, await rig.Intake.ProcessAsync(connection));
            AssertEqual("hello", String.Join(",", handler.Seen));

            await rig.Db.ChatPosts.TryCreateAsync(new ChatPost { TenantId = connection.TenantId, ConnectionId = connection.Id, ChannelId = "C1", ProviderMessageId = "6", State = ChatPostStateEnum.Sent });
            AssertNull(await rig.Intake.AcceptAsync(connection, ChatRig.Says("6", "said by Armada")), "its own, known by its id");
            await rig.Links.UpdateAsync(rig.Fx.Admin, link.Id, new ChatLinkRequest { Listen = ChatListenEnum.Everything });
            quiet.MessageId = "7";
            AssertNotNull(await rig.Intake.AcceptAsync(connection, quiet), "every message counts now");
            await rig.Links.UpdateAsync(rig.Fx.Admin, link.Id, new ChatLinkRequest { Enabled = false });
            AssertNull(await rig.Intake.AcceptAsync(connection, ChatRig.Says("8", "x")), "a link that is off");
            await rig.Intake.ProcessAsync(connection);
            AssertEqual(ChatEventStateEnum.Ignored, (await rig.Db.ChatEvents.ReadMessageAsync(connection.Id, "C1", "7"))!.State, "turned off before it was handled");
            AssertEqual(1, handler.Seen.Count);
        }

        private static async Task EditsAsync(ChatRig rig)
        {
            ChatConnection connection = await rig.SlackAsync();
            await rig.OfficeAsync(connection);
            RecordingHandler handler = new RecordingHandler { MessageId = "cmsg_1" };
            rig.Intake.Handlers[ChatLinkKindEnum.Office] = handler;
            await rig.Intake.AcceptAsync(connection, ChatRig.Says("1", "see https://example.com"));
            await rig.Intake.ProcessAsync(connection);
            ChatIncoming edit = ChatRig.Says("1", "see https://example.com");
            edit.Kind = ChatEventKindEnum.Edited;
            await rig.Intake.AcceptAsync(connection, edit);
            AssertEqual("", await rig.PostsAsync(connection), "the same words");
            edit.Text = "never mind";
            await rig.Intake.AcceptAsync(connection, edit);
            edit.Text = "never mind!";
            await rig.Intake.AcceptAsync(connection, edit);
            AssertEqual("Armada took this message as you first wrote it. Write a new message to change or add something.", await rig.PostsAsync(connection), "said once");
            await rig.Intake.AcceptAsync(connection, new ChatIncoming { Kind = ChatEventKindEnum.Deleted, ChannelId = "C1", MessageId = "1" });
            await rig.Intake.AcceptAsync(connection, new ChatIncoming { Kind = ChatEventKindEnum.Deleted, ChannelId = "C1", MessageId = "77" });
            AssertEqual(0, await rig.Intake.ProcessAsync(connection));
            ChatEvent stored = (await rig.Db.ChatEvents.ReadMessageAsync(connection.Id, "C1", "1"))!;
            AssertEqual("see https://example.com", stored.Text, "the record stays");
            AssertNotNull(stored.EditedUtc);
            AssertNotNull(stored.DeletedUtc);
            AssertEqual(1, handler.Seen.Count);
        }

        private static async Task CutOffAsync(ChatRig rig)
        {
            ChatConnection connection = await rig.SlackAsync();
            await rig.OfficeAsync(connection);
            RecordingHandler handler = new RecordingHandler();
            rig.Intake.Handlers[ChatLinkKindEnum.Office] = handler;
            ChatEvent stored = (await rig.Intake.AcceptAsync(connection, ChatRig.Says("1", "start the work")))!;
            AssertTrue(await rig.Db.ChatEvents.ClaimAsync(stored.Id));
            AssertFalse(await rig.Db.ChatEvents.ClaimAsync(stored.Id), "claimed once");
            AssertEqual(1, await rig.Intake.RecoverAsync(connection));
            AssertEqual(0, await rig.Intake.ProcessAsync(connection));
            AssertEqual(0, handler.Seen.Count);
            AssertContains("Armada stopped while it read this message", await rig.PostsAsync(connection));
            handler.Failure = new InvalidOperationException("broken");
            await rig.Intake.AcceptAsync(connection, ChatRig.Says("2", "again"));
            await rig.Intake.ProcessAsync(connection);
            AssertEqual(ChatEventStateEnum.Refused, (await rig.Db.ChatEvents.ReadMessageAsync(connection.Id, "C1", "2"))!.State);
            AssertFalse((await rig.PostsAsync(connection)).Contains("broken", StringComparison.Ordinal), "the reason stays in the log");
        }

        private static async Task PostsAsync(ChatRig rig)
        {
            ChatConnection connection = await rig.SlackAsync();
            ChatPost Post(string key, string text, string channel = "C1")
            {
                return new ChatPost { TenantId = connection.TenantId, ConnectionId = connection.Id, ChannelId = channel, SourceKey = key, Text = text };
            }

            await rig.Outbox.QueueAsync(Post("1", "one"), ChatShowEnum.Full);
            rig.Time.Advance(TimeSpan.FromMilliseconds(1));
            await rig.Outbox.QueueAsync(Post("2", "two"), ChatShowEnum.Full);
            await rig.Outbox.QueueAsync(Post("3", "elsewhere", "C2"), ChatShowEnum.Full);
            AssertEqual(0, (await rig.Outbox.QueueAsync(Post("1", "one again"), ChatShowEnum.Full)).Count, "a key is posted once");
            AssertEqual(2, await rig.Outbox.PumpAsync(connection, rig.Service), "one in each channel");
            AssertEqual(0, await rig.Outbox.PumpAsync(connection, rig.Service), "at the provider's pace");
            rig.Time.Advance(ChatOutbox.Pace);
            AssertEqual(1, await rig.Outbox.PumpAsync(connection, rig.Service));
            AssertEqual("one,elsewhere,two", String.Join(",", rig.Service.Sent.Select(s => s.Text)));
            AssertEqual("sent-1", (await rig.Db.ChatPosts.EnumerateByStateAsync(connection.Id, ChatPostStateEnum.Sent, 10))[0].ProviderMessageId);

            await rig.Outbox.QueueAsync(Post("4", "the key is ghp_0123456789abcdefghijABCDEFGHIJ012345"), ChatShowEnum.Full);
            AssertFalse((await rig.PostsAsync(connection)).Contains("ghp_0123", StringComparison.Ordinal), "a secret is removed before it is stored");

            string longText = String.Join("\n\n", Enumerable.Range(1, 200).Select(i => "Paragraph " + i + " " + new String('x', 40)));
            List<string> summary = ChatText.Posts(longText, ChatShowEnum.Summaries);
            AssertEqual(1, summary.Count);
            AssertTrue(summary[0].Length < ChatText.SummaryLength + 100);
            AssertContains(ChatText.MoreInArmada, summary[0]);
            List<string> full = ChatText.Posts(longText, ChatShowEnum.Full);
            AssertTrue(full.Count > 2 && full.All(p => p.Length <= ChatText.PostLength));
            AssertEqual(longText, String.Join("\n\n", full), "nothing is lost");
            List<string> code = ChatText.Posts("```\n" + String.Join("\n", Enumerable.Range(1, 900).Select(i => "line " + i)) + "\n```", ChatShowEnum.Full);
            AssertTrue(code.All(p => p.Split("```").Length == 3), "each part opens and closes its code block");
            AssertEqual(ChatText.MaxPosts, ChatText.Posts(new String('y', 100000), ChatShowEnum.Full).Count);
            AssertEqual(0, ChatText.Posts("  ", ChatShowEnum.Full).Count);
        }

        private static async Task UndeliveredAsync(ChatRig rig)
        {
            ChatConnection connection = await rig.SlackAsync();
            List<ChatPost> settled = new List<ChatPost>();
            rig.Outbox.OnChanged = post => { if (post.State != ChatPostStateEnum.Waiting) settled.Add(post); };
            ChatPost post = new ChatPost { TenantId = connection.TenantId, ConnectionId = connection.Id, ChannelId = "C1", SourceKey = "1", Text = "hello" };
            await rig.Outbox.QueueAsync(post, ChatShowEnum.Full);
            rig.Service.FailNextSend(new ChatConnectorException(ChatConnectorException.Limited, "slow down", false, TimeSpan.FromSeconds(30)));
            await rig.Outbox.PumpAsync(connection, rig.Service);
            rig.Time.Advance(TimeSpan.FromSeconds(29));
            AssertEqual(0, await rig.Outbox.PumpAsync(connection, rig.Service), "it waits as long as it was asked to");
            rig.Time.Advance(TimeSpan.FromSeconds(2));
            AssertEqual(1, await rig.Outbox.PumpAsync(connection, rig.Service));
            AssertEqual(1, settled.Single().Attempts, "a pause is no failed attempt");

            post.SourceKey = "2";
            await rig.Outbox.QueueAsync(post, ChatShowEnum.Full);
            rig.Time.Advance(TimeSpan.FromMinutes(1));
            rig.Service.FailNextSend(new ChatConnectorException("not_in_channel", "Invite the app to the channel.", true));
            await rig.Outbox.PumpAsync(connection, rig.Service);
            AssertEqual(ChatPostStateEnum.Undelivered, settled[1].State, "trying again cannot help");
            AssertEqual("Invite the app to the channel.", settled[1].Error);

            post.SourceKey = "3";
            await rig.Outbox.QueueAsync(post, ChatShowEnum.Full);
            rig.Time.Advance(TimeSpan.FromSeconds(2));
            for (int i = 0; i < ChatOutbox.MaxAttempts; i++)
            {
                rig.Service.FailNextSend(new ChatConnectorException(ChatConnectorException.Unreachable, "no answer", false));
                await rig.Outbox.PumpAsync(connection, rig.Service);
                rig.Time.Advance(TimeSpan.FromMinutes(6));
            }

            AssertEqual(3, settled.Count);
            AssertEqual(ChatOutbox.MaxAttempts, settled[2].Attempts);
            EnumerationResult<ChatPost> shown = await rig.Db.ChatPosts.EnumerateAsync(new ChatPostEnumerateRequest(), EmployeeFixture.TenantA, connection.Id, ChatPostStateEnum.Undelivered);
            AssertEqual(2L, shown.TotalRecords);

            post.SourceKey = "4";
            ChatPost sending = (await rig.Outbox.QueueAsync(post, ChatShowEnum.Full)).Single();
            sending.State = ChatPostStateEnum.Sending;
            await rig.Db.ChatPosts.UpdateAsync(sending);
            AssertEqual(1, await rig.Outbox.RecoverAsync(connection.Id), "cut off while it was sent");
            AssertEqual(1, await rig.Outbox.PumpAsync(connection, rig.Service));
        }

        private static async Task FreezeAsync(ChatRig rig)
        {
            ChatConnection connection = await rig.SlackAsync();
            await rig.OfficeAsync(connection);
            RecordingHandler handler = new RecordingHandler();
            rig.Intake.Handlers[ChatLinkKindEnum.Office] = handler;
            ChatPost post = new ChatPost { TenantId = connection.TenantId, ConnectionId = connection.Id, ChannelId = "C1", SourceKey = "1", Text = "held", EmployeeId = rig.Fx.Vp.Id };
            await rig.Outbox.QueueAsync(post, ChatShowEnum.Full);
            rig.Freezes.Hold = new FreezeHold { FreezeId = "frz_1" };
            ChatEvent frozen = (await rig.Intake.AcceptAsync(connection, ChatRig.Says("1", "go on")))!;
            AssertEqual(ChatEventStateEnum.Refused, frozen.State);
            AssertEqual("", frozen.Text, "what is written meanwhile is not kept");
            AssertEqual(0, await rig.Outbox.PumpAsync(connection, rig.Service));
            rig.Freezes.Hold = null;
            rig.Time.Advance(TimeSpan.FromMinutes(1));
            AssertEqual(0, await rig.Intake.ProcessAsync(connection), "and not handled later");
            AssertEqual(1, await rig.Outbox.PumpAsync(connection, rig.Service), "the post goes out");

            post.SourceKey = "2";
            await rig.Outbox.QueueAsync(post, ChatShowEnum.Full);
            rig.Freezes.Hold = new FreezeHold { FreezeId = "frz_2" };
            rig.Time.Advance(ChatOutbox.MaxWait + TimeSpan.FromMinutes(1));
            AssertEqual(1, await rig.Outbox.PumpAsync(connection, rig.Service));
            AssertEqual("frozen", (await rig.Db.ChatPosts.EnumerateByStateAsync(connection.Id, ChatPostStateEnum.Undelivered, 10)).Single().ErrorCode);
            AssertEqual(1, rig.Service.Sent.Count);
        }

        private static async Task GuardsAsync(ChatRig rig)
        {
            ArmadaSettings settings = new ArmadaSettings();
            settings.Guards.ChatPostRate.Limit = 4;
            settings.Guards.ChatReplies.Limit = 2;
            LoopGuard guard = new LoopGuard(rig.Db, settings, rig.Logging, new FreezeRegistry(rig.Db, rig.Logging), () => rig.Time.GetUtcNow().UtcDateTime);
            rig.Outbox.Guard = guard;
            ChatConnection connection = await rig.SlackAsync();
            await rig.OfficeAsync(connection);
            rig.Intake.Handlers[ChatLinkKindEnum.Office] = new RecordingHandler();
            await rig.Intake.AcceptAsync(connection, ChatRig.Says("t1", "begin"));
            async Task<string> PostAsync(string text, string? thread, bool employee = true)
            {
                rig.Time.Advance(TimeSpan.FromSeconds(2));
                ChatPost post = (await rig.Outbox.QueueAsync(new ChatPost { TenantId = connection.TenantId, ConnectionId = connection.Id, ChannelId = "C1", ThreadId = thread, Text = text, SourceKey = text, EmployeeId = employee ? rig.Fx.Vp.Id : null }, ChatShowEnum.Full)).Single();
                await rig.Outbox.PumpAsync(connection, rig.Service);
                post = (await rig.Db.ChatPosts.EnumerateAsync(new EnumerationQuery(), connection.TenantId, connection.Id, null)).Objects.Single(p => p.Id == post.Id);
                return post.State + "," + post.ErrorCode;
            }

            AssertEqual("Sent,", await PostAsync("one", "t1"));
            AssertEqual("Sent,", await PostAsync("two", "t1"));
            AssertEqual("Undelivered,ChatReplies", await PostAsync("three", "t1"));
            AssertEqual("Undelivered,ChatReplies", await PostAsync("four", "t1"));
            AssertEqual("Sent,", await PostAsync("Armada itself", "t1", false));
            AssertEqual("Sent,", await PostAsync("another thread", "t2"), "each thread has its own count");
            rig.Time.Advance(TimeSpan.FromMinutes(1));
            await rig.Intake.AcceptAsync(connection, ChatRig.Says("t3", "go on", "U1", "C1", "t1"));
            AssertEqual("Waiting,ChatPostRate", await PostAsync("five", "t1"), "a person wrote, and the channel is full");
            AssertEqual(1, (await rig.Db.GuardEvents.EnumeratePageAsync(new EnumerationQuery(), new ScopedEnumerationFilter(), new GuardEventCriteria { Guard = GuardEnum.ChatReplies })).Objects.Count, "the trips of an hour are one");
            rig.Time.Advance(TimeSpan.FromMinutes(62));
            await rig.Outbox.PumpAsync(connection, rig.Service);
            AssertEqual("one,two,Armada itself,another thread,five", String.Join(",", rig.Service.Sent.Select(s => s.Text)));
            AssertEqual("", await rig.PostsAsync(connection));
        }

        private static async Task RetentionAsync(ChatRig rig)
        {
            ChatConnection connection = await rig.SlackAsync();
            await rig.OfficeAsync(connection);
            rig.Intake.Handlers[ChatLinkKindEnum.Office] = new RecordingHandler();
            await rig.Intake.AcceptAsync(connection, ChatRig.Says("1", "handled"));
            await rig.Intake.ProcessAsync(connection);
            await rig.Intake.AcceptAsync(connection, ChatRig.Says("2", "waits"));
            await rig.Intake.ReplyAsync(connection, (await rig.Db.ChatEvents.ReadMessageAsync(connection.Id, "C1", "1"))!, "k1", "sent");
            await rig.Outbox.PumpAsync(connection, rig.Service);
            await rig.Intake.ReplyAsync(connection, (await rig.Db.ChatEvents.ReadMessageAsync(connection.Id, "C1", "2"))!, "k2", "waiting");
            ChatRetention rule = new ChatRetention(rig.Db);
            DateTime now = rig.Time.GetUtcNow().UtcDateTime;
            RetentionSettings settings = new RetentionSettings();
            AssertEqual(0, await rule.PruneAsync(settings, now.AddDays(1)), "not old yet");
            AssertEqual(2, await rule.PruneAsync(settings, now.AddDays(Math.Max(settings.TriggerFireRetentionDays, settings.NotificationDeliveryRetentionDays) + 1)));
            AssertNull(await rig.Db.ChatEvents.ReadMessageAsync(connection.Id, "C1", "1"));
            AssertNotNull(await rig.Db.ChatEvents.ReadMessageAsync(connection.Id, "C1", "2"));
            AssertEqual("waiting", await rig.PostsAsync(connection));
        }

        private static async Task OtherTenantAsync(ChatRig rig)
        {
            ChatConnection connection = await rig.SlackAsync();
            ChatLink link = await rig.OfficeAsync(connection);
            await rig.LinkPersonAsync(connection, rig.Fx.Admin, "U1");
            ChatPerson person = (await rig.Db.ChatPeople.ReadByAccountAsync(connection.Id, "U1"))!;
            AuthContext outsider = AuthorityFixture.AsPerson(rig.Fx.Employees.AdminB);
            await AssertThrowsAsync<KeyNotFoundException>(() => rig.Connections.ReadAsync(outsider, connection.Id), "connection");
            await AssertThrowsAsync<KeyNotFoundException>(() => rig.Connections.DeleteAsync(outsider, connection.Id), "delete");
            await AssertThrowsAsync<KeyNotFoundException>(() => rig.Links.ReadAsync(outsider, link.Id), "link");
            await AssertThrowsAsync<KeyNotFoundException>(() => rig.People.UnlinkAsync(outsider, person.Id), "person");
            await AssertThrowsAsync<KeyNotFoundException>(() => rig.People.CreateCodeAsync(outsider, connection.Id), "code");
            AssertEqual(0L, (await rig.Connections.EnumerateAsync(outsider, new ChatConnectionEnumerateRequest())).TotalRecords);
            await rig.Db.ChatThreads.CreateAsync(new ChatThread { TenantId = connection.TenantId, ConnectionId = connection.Id, LinkId = link.Id, ChannelId = "C1", ThreadId = "1", ConversationId = "cnv_1" });
            await rig.Intake.AcceptAsync(connection, ChatRig.Says("1", "x"));
            await rig.Connections.DeleteAsync(rig.Fx.Admin, connection.Id);
            AssertNull(await rig.Db.ChatLinks.ReadAsync(EmployeeFixture.TenantA, link.Id));
            AssertNull(await rig.Db.ChatPeople.ReadByAccountAsync(connection.Id, "U1"));
            AssertNull(await rig.Db.ChatThreads.ReadAsync(connection.Id, "C1", "1"));
            AssertNull(await rig.Db.ChatEvents.ReadMessageAsync(connection.Id, "C1", "1"));
        }

        private static async Task<T> CatchAsync<T>(Func<Task> act) where T : Exception
        {
            try
            {
                await act().ConfigureAwait(false);
            }
            catch (T ex)
            {
                return ex;
            }

            throw new InvalidOperationException("No " + typeof(T).Name + " was thrown.");
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<ChatRig, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                await using ChatRig rig = new ChatRig(await AuthorityFixture.CreateAsync().ConfigureAwait(false));
                await body(rig).ConfigureAwait(false);
            }, tags: new List<string> { tag, TestTags.Database });
        }

        private sealed class RecordingHandler : IChatMessageHandler
        {
            internal List<string> Seen { get; } = new List<string>();

            internal string? MessageId { get; set; } = null;

            internal Exception? Failure { get; set; } = null;

            /// <inheritdoc />
            public Task HandleAsync(ChatConnection connection, ChatLink link, ChatEvent chatEvent, ChatSpeaker? speaker, System.Threading.CancellationToken token = default)
            {
                if (Failure != null) throw Failure;
                Seen.Add(chatEvent.Text);
                chatEvent.ConversationMessageId = MessageId;
                return Task.CompletedTask;
            }
        }
    }
}
