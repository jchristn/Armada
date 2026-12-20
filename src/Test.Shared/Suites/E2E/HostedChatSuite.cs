namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Server;
    using Armada.Server.Responses;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// E2E.HostedChat (AG-16.18): on a hosted Admiral a chat connection belongs to one tenant, over REST, the live socket and the
    /// doctor. No address outside this computer is called: hosted mode refuses the loopback address that stands for Microsoft.
    /// </summary>
    public sealed class HostedChatSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.HostedChat";
        private const string _OtherTenant = "33333333-3333-3333-3333-333333333333";
        private const string _OtherBot = "44444444-4444-4444-4444-444444444444";

        /// <summary>
        /// Build the suite descriptor.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Chat connections of a hosted Admiral", new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(SuiteId, "belongs_to_one_tenant", "Another tenant, its admin and the operator can neither see nor use a connection, nor get its app package, and hear nothing of it; the other tenant connects its own bot under the same name", RunAsync, tags: new[] { TestTags.Negative, TestTags.EndToEnd })
            });
        }

        private static async Task RunAsync(CancellationToken token)
        {
            string data = TestTemp.NewDirectory("hosted-chat");
            Armada.Core.Settings.DatabaseSettings database = new Armada.Core.Settings.DatabaseSettings { Type = DatabaseTypeEnum.Sqlite, Filename = System.IO.Path.Combine(data, "armada.db") };
            TestDatabaseHelper.SeedDatabaseFile(database.Filename);
            using FakeTeams microsoft = new FakeTeams();
            using InProcessArmadaServer server = await InProcessArmadaServer.StartAsync(data, database, null).ConfigureAwait(false);
            ArmadaServerComponents components = server.Server!.Components;
            components.Chat.Teams.Addresses.Login = microsoft.Root + "login/";
            components.Chat.Teams.Addresses.OpenId = microsoft.Root + "openid";
            components.Chat.Teams.Addresses.Service = microsoft.Root + "service/";
            components.Chat.Teams.Addresses.AllowsPlainHttp = true;
            E2ETenantUser customer = await E2ETenantUser.CreateAsync(server.Client, "customer").ConfigureAwait(false);
            E2ETenantUser stranger = await E2ETenantUser.CreateAsync(server.Client, "stranger").ConfigureAwait(false);
            TestAdmin owner = await TestAdmin.SignInAsync(server.Server, customer.TenantId, customer.UserId, token).ConfigureAwait(false);
            TestAdmin outsider = await TestAdmin.SignInAsync(server.Server, stranger.TenantId, stranger.UserId, token).ConfigureAwait(false);
            using ArmadaClient mine = Client(server, owner);
            using ArmadaClient theirs = Client(server, outsider);
            using ArmadaClient platform = Client(server, server.Admin);
            server.Settings.HostedMode = true;
            using WebSocketTestClient socket = await WebSocketTestClient.ConnectAsync(server.Settings.AdmiralPort, stranger.BearerToken).ConfigureAwait(false);
            await socket.SendAsync(new Dictionary<string, object> { ["Route"] = "subscribe" }).ConfigureAwait(false);
            AssertNotNull(await socket.WaitForAsync(m => E2eWebSocketFrame.IsType(m, "status.snapshot")).ConfigureAwait(false), "subscribed");

            ChatConnection connection = (await mine.Chat.CreateConnectionAsync(new ChatConnectionRequest { Name = "acme-teams", Provider = ChatProviderEnum.Teams, WorkspaceId = FakeTeams.Tenant, AppId = FakeTeams.App, ClientSecret = FakeTeams.Secret }, token).ConfigureAwait(false))!;
            AssertEqual(customer.TenantId, connection.TenantId);
            AssertNotNull((await mine.Chat.CreateLinkCodeAsync(connection.Id, token).ConfigureAwait(false))!.Code);
            AssertTrue(await LiveServerSetup.WaitUntilAsync(async () => (await mine.Chat.GetConnectionAsync(connection.Id, token).ConfigureAwait(false))!.State == ChatConnectionStateEnum.Failed, 20000).ConfigureAwait(false), "hosted mode refuses the loopback address");
            AssertEqual("address_refused", (await mine.Chat.GetConnectionAsync(connection.Id, token).ConfigureAwait(false))!.LastErrorCode);
            AssertEqual(0, microsoft.Calls.Count, "nothing was called");
            // A link and a linked account, to have something to find.
            ChatLink link = await components.Database.ChatLinks.CreateAsync(new ChatLink { TenantId = customer.TenantId, ConnectionId = connection.Id, ChannelId = "19:a@thread.tacv2", ChannelName = "acme-plans", Kind = ChatLinkKindEnum.Office, EmployeeId = "emp_none" }, token).ConfigureAwait(false);
            ChatPerson person = await components.Database.ChatPeople.CreateAsync(new ChatPerson { TenantId = customer.TenantId, ConnectionId = connection.Id, AccountId = "29:ada", UserId = customer.UserId }, token).ConfigureAwait(false);
            await components.Chat.Outbox.QueueAsync(new ChatPost { TenantId = customer.TenantId, ConnectionId = connection.Id, LinkId = link.Id, ChannelId = link.ChannelId, SourceKey = "x", Text = "an answer" }, ChatShowEnum.Full, token).ConfigureAwait(false);
            AssertEqual("1,1,1,1", await CountsAsync(mine, token).ConfigureAwait(false), "the owner sees all of it");

            foreach (ArmadaClient other in new[] { theirs, platform })
            {
                string who = other == theirs ? "the admin of another tenant" : "the operator of the platform";
                AssertEqual("0,0,0,0", await CountsAsync(other, token).ConfigureAwait(false), who);
                await NotFoundAsync(() => other.Chat.GetConnectionAsync(connection.Id, token), who + " reads").ConfigureAwait(false);
                await NotFoundAsync(() => other.Chat.GetConnectionAsync(connection.Name, token), who + " reads by name").ConfigureAwait(false);
                await NotFoundAsync(() => other.Chat.UpdateConnectionAsync(connection.Id, new ChatConnectionRequest { Name = "taken" }, token), who + " changes").ConfigureAwait(false);
                await NotFoundAsync(() => other.Chat.CreateLinkCodeAsync(connection.Id, token), who + " links an account").ConfigureAwait(false);
                await NotFoundAsync(() => other.Chat.GetManifestAsync(ChatProviderEnum.Teams, null, connection.Id, null, null, token), who + " gets the app package and the endpoint").ConfigureAwait(false);
                await NotFoundAsync(() => other.Chat.CheckChannelAsync(connection.Id, "19:a@thread.tacv2", token), who + " checks a channel").ConfigureAwait(false);
                await NotFoundAsync(() => other.Chat.GetLinkAsync(link.Id, token), who + " reads a link").ConfigureAwait(false);
                await NotFoundAsync(() => other.Chat.UpdateLinkAsync(link.Id, new ChatLinkRequest { Enabled = false }, token), who + " changes a link").ConfigureAwait(false);
                await NotFoundAsync(() => other.Chat.TestLinkAsync(link.Id, token), who + " posts").ConfigureAwait(false);
                await RefusedAsync(400, () => other.Chat.CreateLinkAsync(new ChatLinkRequest { ConnectionId = connection.Id, ChannelId = "19:b@thread.tacv2", Kind = ChatLinkKindEnum.Office, Employee = "emp_none" }, token), who + " links a channel").ConfigureAwait(false);
                await NotFoundAsync(() => Done(other.Chat.UnlinkAccountAsync(person.Id, token)), who + " unlinks").ConfigureAwait(false);
                await NotFoundAsync(() => Done(other.Chat.DeleteLinkAsync(link.Id, token)), who + " deletes a link").ConfigureAwait(false);
                await NotFoundAsync(() => Done(other.Chat.DeleteConnectionAsync(connection.Id, token)), who + " deletes").ConfigureAwait(false);
            }

            AssertEqual("1,1,1,1", await CountsAsync(mine, token).ConfigureAwait(false), "and all of it is still there");
            AssertContains("acme-teams is down (address_refused)", await DoctorAsync(server, owner, token).ConfigureAwait(false));
            AssertFalse((await DoctorAsync(server, outsider, token).ConfigureAwait(false)).Contains("acme", StringComparison.Ordinal), "the doctor of another tenant");
            AssertFalse((await DoctorAsync(server, server.Admin, token).ConfigureAwait(false)).Contains("acme", StringComparison.Ordinal), "the doctor of the operator");
            AssertNull(await socket.WaitForAsync(m => E2eWebSocketFrame.IsType(m, "chat.changed"), 1000).ConfigureAwait(false), "the live socket of another tenant");

            // The other tenant connects a bot of its own under the same name, beside the first one.
            ChatConnection theirsToo = (await theirs.Chat.CreateConnectionAsync(new ChatConnectionRequest { Name = "acme-teams", Provider = ChatProviderEnum.Teams, WorkspaceId = _OtherTenant, AppId = _OtherBot, ClientSecret = "their-own-secret" }, token).ConfigureAwait(false))!;
            AssertEqual(stranger.TenantId + "," + _OtherTenant + "," + _OtherBot, theirsToo.TenantId + "," + theirsToo.WorkspaceId + "," + theirsToo.AppId);
            AssertEqual(FakeTeams.Tenant + "," + FakeTeams.App, (await mine.Chat.GetConnectionAsync("acme-teams", token).ConfigureAwait(false))!.WorkspaceId + "," + connection.AppId, "the name means its own in each tenant");
            AssertEqual(theirsToo.Id, (await theirs.Chat.GetConnectionAsync("acme-teams", token).ConfigureAwait(false))!.Id, "and the other's in the other");
            AssertEqual("1,1,1,1", await CountsAsync(mine, token).ConfigureAwait(false), "the first tenant sees none of it");
        }

        private static ArmadaClient Client(InProcessArmadaServer server, TestAdmin person)
        {
            return new ArmadaClient(new ArmadaClientOptions(server.BaseUrl) { Token = person.Session, Elevation = person.Elevation });
        }

        private static async Task<string> CountsAsync(ArmadaClient client, CancellationToken token)
        {
            return (await client.Chat.EnumerateConnectionsAsync(null, token).ConfigureAwait(false))!.TotalRecords + "," + (await client.Chat.EnumerateLinksAsync(null, token).ConfigureAwait(false))!.TotalRecords + ","
                + (await client.Chat.EnumeratePeopleAsync(null, token).ConfigureAwait(false))!.TotalRecords + "," + (await client.Chat.EnumeratePostsAsync(null, token).ConfigureAwait(false))!.TotalRecords;
        }

        private static async Task<string> DoctorAsync(InProcessArmadaServer server, TestAdmin person, CancellationToken token)
        {
            using HttpClient client = new HttpClient { BaseAddress = new Uri(server.BaseUrl) };
            person.SignIn(client);
            List<DoctorCheckResult> lines = JsonSerializer.Deserialize<List<DoctorCheckResult>>(await client.GetStringAsync("/api/v1/doctor", token).ConfigureAwait(false), ArmadaServer.JsonOptions)!;
            return String.Join("\n", lines.Select(l => l.Name + ": " + l.Message));
        }

        private static async Task<object?> Done(Task act)
        {
            await act.ConfigureAwait(false);
            return null;
        }

        private static Task NotFoundAsync<T>(Func<Task<T>> act, string why)
        {
            return RefusedAsync(404, act, why);
        }

        private static async Task RefusedAsync<T>(int status, Func<Task<T>> act, string why)
        {
            try
            {
                T answer = await act().ConfigureAwait(false);
                // The client answers null where the Admiral says that there is none.
                AssertTrue(status == 404 && answer == null && typeof(T) != typeof(object), why + " was not refused");
            }
            catch (ArmadaApiException ex)
            {
                AssertEqual(status, (int)ex.StatusCode, why);
            }
        }
    }
}
