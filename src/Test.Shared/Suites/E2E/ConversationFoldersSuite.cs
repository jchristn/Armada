namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Text;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Models;
    using Armada.Core.Models;
    using Armada.Runtimes.Mcp;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Folders of conversations through the real server: REST with the typed client, MCP, and the WebSocket event.
    /// </summary>
    public sealed class ConversationFoldersSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.ConversationFolders";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("rest_tree", "A nested tree is built, filled, rearranged and deleted over REST", TestTags.Positive, RestAsync),
                Case("rest_refusals", "A missing FolderId, an unreadable keepConversations and both filters are 400; a loop is 409 with its code", TestTags.Negative, RefusalsAsync),
                Case("strangers", "Another user, another tenant and an admin get 404 for a folder on every route", TestTags.Negative, StrangersAsync),
                Case("mcp_tree", "The same tree is built and deleted over MCP", TestTags.Positive, McpAsync),
                Case("event", "Only the owner's sockets get conversation.folders.changed", TestTags.Negative, EventAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Folders of conversations", cases);
        }

        private static async Task RestAsync(E2EServerFixture fx)
        {
            E2ETenantUser user = await E2ETenantUser.CreateAsync(fx.AuthClient, "fold-rest").ConfigureAwait(false);
            using ArmadaClient client = Client(fx, user);
            ConversationFolder release = await FolderAsync(client, "Release").ConfigureAwait(false);
            ConversationFolder docs = await FolderAsync(client, "Docs", release.Id).ConfigureAwait(false);
            ConversationFolder hiring = await FolderAsync(client, "Hiring").ConfigureAwait(false);
            AssertEqual("Hiring/1 Release/1 Docs/2", await TreeAsync(client).ConfigureAwait(false));

            Conversation inDocs = (await client.Conversations.CreateAsync(new ConversationCreateRequest { Title = "in docs", FolderId = docs.Id }).ConfigureAwait(false))!;
            Conversation a = (await client.Conversations.CreateAsync(new ConversationCreateRequest { Title = "a" }).ConfigureAwait(false))!;
            Conversation b = (await client.Conversations.CreateAsync(new ConversationCreateRequest { Title = "b" }).ConfigureAwait(false))!;
            AssertEqual(docs.Id, inDocs.FolderId);
            AssertEqual(2, (await client.Conversations.MoveAsync(new List<string> { a.Id, b.Id }, docs.Id).ConfigureAwait(false))!.Moved);
            await client.Conversations.MoveAsync(new List<string> { inDocs.Id }, docs.Id, b.Id).ConfigureAwait(false);
            AssertEqual(String.Join(" ", a.Id, inDocs.Id, b.Id), await IdsAsync(client, new ConversationEnumerateQuery { FolderId = docs.Id }).ConfigureAwait(false));
            AssertEqual(String.Empty, await IdsAsync(client, new ConversationEnumerateQuery { Unfiled = true }).ConfigureAwait(false), "none outside folders");
            await client.Conversations.MoveAsync(new List<string> { b.Id }, null).ConfigureAwait(false);
            AssertEqual(b.Id, await IdsAsync(client, new ConversationEnumerateQuery { Unfiled = true }).ConfigureAwait(false));

            ConversationFolder nested = (await client.ConversationFolders.UpdateAsync(release.Id, new ConversationFolderUpdateRequest { ParentFolderId = hiring.Id, Collapsed = true }).ConfigureAwait(false))!;
            AssertTrue(nested.Collapsed && nested.Depth == 2 && nested.TotalConversations == 2 && nested.TotalFolders == 1, "the moved folder with its branch");
            AssertEqual("Hiring/1 Release/2 Docs/3", await TreeAsync(client).ConfigureAwait(false));
            AssertEqual("Release", (await client.ConversationFolders.GetAsync(release.Id).ConfigureAwait(false))!.Name);

            ConversationFolderDeleteResult kept = (await client.ConversationFolders.DeleteAsync(docs.Id, true).ConfigureAwait(false))!;
            AssertTrue(kept.Complete && kept.DeletedConversations == 0, "only the folder");
            AssertEqual(release.Id, (await client.Conversations.GetAsync(a.Id).ConfigureAwait(false))!.Conversation.FolderId, "one level up");
            ConversationFolderDeleteResult gone = (await client.ConversationFolders.DeleteAsync(hiring.Id).ConfigureAwait(false))!;
            AssertTrue(gone.Complete && gone.DeletedFolders == 2 && gone.DeletedConversations == 2, "the whole branch");
            AssertEqual(b.Id, await IdsAsync(client, new ConversationEnumerateQuery()).ConfigureAwait(false), "what was outside stays");
        }

        private static async Task RefusalsAsync(E2EServerFixture fx)
        {
            E2ETenantUser user = await E2ETenantUser.CreateAsync(fx.AuthClient, "fold-bad").ConfigureAwait(false);
            using ArmadaClient client = Client(fx, user);
            using HttpClient http = user.CreateClient(fx.BaseUrl);
            ConversationFolder outer = await FolderAsync(client, "Outer").ConfigureAwait(false);
            ConversationFolder inner = await FolderAsync(client, "Inner", outer.Id).ConfigureAwait(false);
            Conversation talk = (await client.Conversations.CreateAsync(new ConversationCreateRequest { FolderId = inner.Id }).ConfigureAwait(false))!;
            await PostAsync(http, HttpStatusCode.BadRequest, "/api/v1/conversations/move", new { ConversationIds = new[] { talk.Id } }).ConfigureAwait(false);
            AssertEqual(inner.Id, (await client.Conversations.GetAsync(talk.Id).ConfigureAwait(false))!.Conversation.FolderId, "a typo takes nothing out");
            await PostAsync(http, HttpStatusCode.BadRequest, "/api/v1/conversations/enumerate", new { FolderId = inner.Id, Unfiled = true }).ConfigureAwait(false);
            await PostAsync(http, HttpStatusCode.NotFound, "/api/v1/conversations/enumerate", new { FolderId = "cfl_gone" }).ConfigureAwait(false);
            await PostAsync(http, HttpStatusCode.BadRequest, "/api/v1/conversation-folders", new { Name = " " }).ConfigureAwait(false);
            using (HttpResponseMessage unreadable = await http.DeleteAsync("/api/v1/conversation-folders/" + outer.Id + "?keepConversations=yes").ConfigureAwait(false))
                AssertStatusCode(HttpStatusCode.BadRequest, unreadable);
            AssertEqual("Outer/1 Inner/2", await TreeAsync(client).ConfigureAwait(false), "nothing was deleted");
            using HttpResponseMessage loop = await http.PutAsync("/api/v1/conversation-folders/" + outer.Id, JsonHelper.ToJsonContent(new { ParentFolderId = inner.Id })).ConfigureAwait(false);
            AssertStatusCode(HttpStatusCode.Conflict, loop);
            AssertContains("FolderCycle", await loop.Content.ReadAsStringAsync().ConfigureAwait(false));
        }

        private static async Task StrangersAsync(E2EServerFixture fx)
        {
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(fx.AuthClient, "fold-own").ConfigureAwait(false);
            E2ETenantUser colleague = await E2ETenantUser.CreateAsync(fx.AuthClient, "fold-col", true, owner.TenantId).ConfigureAwait(false);
            E2ETenantUser foreigner = await E2ETenantUser.CreateAsync(fx.AuthClient, "fold-for").ConfigureAwait(false);
            using ArmadaClient client = Client(fx, owner);
            ConversationFolder folder = await FolderAsync(client, "Mine").ConfigureAwait(false);
            Conversation talk = (await client.Conversations.CreateAsync(new ConversationCreateRequest { FolderId = folder.Id }).ConfigureAwait(false))!;
            using HttpClient one = colleague.CreateClient(fx.BaseUrl);
            using HttpClient two = foreigner.CreateClient(fx.BaseUrl);
            string path = "/api/v1/conversation-folders/" + folder.Id;
            foreach (HttpClient stranger in new[] { one, two, fx.AuthClient })
            {
                using HttpResponseMessage read = await stranger.GetAsync(path).ConfigureAwait(false);
                using HttpResponseMessage put = await stranger.PutAsync(path, JsonHelper.ToJsonContent(new { Name = "x" })).ConfigureAwait(false);
                using HttpResponseMessage delete = await stranger.DeleteAsync(path).ConfigureAwait(false);
                foreach (HttpResponseMessage response in new[] { read, put, delete }) AssertStatusCode(HttpStatusCode.NotFound, response);
                await PostAsync(stranger, HttpStatusCode.NotFound, "/api/v1/conversations/move", new { ConversationIds = new[] { talk.Id }, FolderId = "" }).ConfigureAwait(false);
                await PostAsync(stranger, HttpStatusCode.NotFound, "/api/v1/conversations/enumerate", new { FolderId = folder.Id }).ConfigureAwait(false);
                await PostAsync(stranger, HttpStatusCode.NotFound, "/api/v1/conversation-folders", new { Name = "x", ParentFolderId = folder.Id }).ConfigureAwait(false);
                AssertFalse((await PostAsync(stranger, HttpStatusCode.OK, "/api/v1/conversation-folders/enumerate", new { }).ConfigureAwait(false)).Contains(folder.Id, StringComparison.Ordinal), "not listed");
            }

            AssertEqual("Mine/1", await TreeAsync(client).ConfigureAwait(false), "untouched");
            using HttpClient nobody = new HttpClient { BaseAddress = new Uri(fx.BaseUrl) };
            using HttpResponseMessage anonymous = await nobody.GetAsync(path).ConfigureAwait(false);
            AssertStatusCode(HttpStatusCode.Unauthorized, anonymous);
        }

        private static async Task McpAsync(E2EServerFixture fx)
        {
            E2ETenantUser user = await E2ETenantUser.CreateAsync(fx.AuthClient, "fold-mcp").ConfigureAwait(false);
            using McpToolClient mcp = user.CreateMcpClient(fx);
            await mcp.InitializeAsync().ConfigureAwait(false);
            ConversationFolder outer = JsonHelper.Deserialize<ConversationFolder>(await CallAsync(mcp, "create_conversation_folder", new { name = "Outer" }).ConfigureAwait(false));
            ConversationFolder inner = JsonHelper.Deserialize<ConversationFolder>(await CallAsync(mcp, "create_conversation_folder", new { name = "Inner", parentFolderId = outer.Id }).ConfigureAwait(false));
            Conversation talk = JsonHelper.Deserialize<Conversation>(await CallAsync(mcp, "create_conversation", new { title = "Talk", folderId = inner.Id }).ConfigureAwait(false));
            AssertEqual(inner.Id, talk.FolderId);
            AssertContains(talk.Id, await CallAsync(mcp, "enumerate", new { entityType = "conversations", folderId = inner.Id }).ConfigureAwait(false));
            AssertFalse((await CallAsync(mcp, "enumerate", new { entityType = "conversations", unfiled = true }).ConfigureAwait(false)).Contains(talk.Id, StringComparison.Ordinal), "not outside folders");
            AssertContains("folderId", await CallAsync(mcp, "move_conversations", new { conversationIds = new[] { talk.Id } }).ConfigureAwait(false));
            await CallAsync(mcp, "move_conversations", new { conversationIds = new[] { talk.Id }, folderId = outer.Id }).ConfigureAwait(false);
            AssertContains("FolderCycle", await CallAsync(mcp, "update_conversation_folder", new { folderId = outer.Id, parentFolderId = inner.Id }).ConfigureAwait(false));
            AssertContains("Renamed", await CallAsync(mcp, "update_conversation_folder", new { folderId = inner.Id, name = "Renamed", parentFolderId = "" }).ConfigureAwait(false));
            EnumerationResult<ConversationFolder> folders = JsonHelper.Deserialize<EnumerationResult<ConversationFolder>>(await CallAsync(mcp, "enumerate", new { entityType = "conversation_folders" }).ConfigureAwait(false));
            AssertEqual("Renamed Outer", String.Join(" ", folders.Objects.Select(f => f.Name)));
            ConversationFolderDeleteResult deleted = JsonHelper.Deserialize<ConversationFolderDeleteResult>(await CallAsync(mcp, "delete_conversation_folder", new { folderId = outer.Id }).ConfigureAwait(false));
            AssertTrue(deleted.Complete && deleted.DeletedConversations == 1, "the folder and its conversation");
            AssertContains("NotFound", await CallAsync(mcp, "delete_conversation_folder", new { folderId = outer.Id }).ConfigureAwait(false));
        }

        private static async Task EventAsync(E2EServerFixture fx)
        {
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(fx.AuthClient, "fold-ev").ConfigureAwait(false);
            E2ETenantUser colleague = await E2ETenantUser.CreateAsync(fx.AuthClient, "fold-evc", true, owner.TenantId).ConfigureAwait(false);
            using WebSocketTestClient mine = await WebSocketTestClient.ConnectAsync(fx.RestPort, owner.BearerToken).ConfigureAwait(false);
            using WebSocketTestClient theirs = await WebSocketTestClient.ConnectAsync(fx.RestPort, colleague.BearerToken).ConfigureAwait(false);
            foreach (WebSocketTestClient socket in new[] { mine, theirs })
            {
                await socket.SendAsync(new Dictionary<string, object> { ["Route"] = "subscribe" }).ConfigureAwait(false);
                AssertNotNull(await socket.WaitForAsync(m => E2eWebSocketFrame.IsType(m, "status.snapshot")).ConfigureAwait(false), "subscribed");
            }

            using ArmadaClient client = Client(fx, owner);
            using ArmadaClient other = Client(fx, colleague);
            ConversationFolder folder = await FolderAsync(client, "Mine").ConfigureAwait(false);
            string? told = await mine.WaitForAsync(m => E2eWebSocketFrame.IsType(m, "conversation.folders.changed")).ConfigureAwait(false);
            AssertNotNull(told, "the owner is told");
            AssertContains(folder.EmployeeId!, told!);

            // The colleague's own event is the marker: whatever came before it has arrived.
            await FolderAsync(other, "Theirs").ConfigureAwait(false);
            AssertNotNull(await theirs.WaitForAsync(m => E2eWebSocketFrame.IsType(m, "conversation.folders.changed")).ConfigureAwait(false), "their own");
            AssertEqual(1, theirs.Received().Count(m => E2eWebSocketFrame.IsType(m, "conversation.folders.changed")), "and only their own");
        }

        private static ArmadaClient Client(E2EServerFixture fx, E2ETenantUser user)
        {
            return new ArmadaClient(new ArmadaClientOptions(fx.BaseUrl) { BearerToken = user.BearerToken });
        }

        private static async Task<ConversationFolder> FolderAsync(ArmadaClient client, string name, string? parentId = null)
        {
            return (await client.ConversationFolders.CreateAsync(new ConversationFolderCreateRequest { Name = name, ParentFolderId = parentId }).ConfigureAwait(false))!;
        }

        private static async Task<string> TreeAsync(ArmadaClient client)
        {
            return String.Join(" ", (await client.ConversationFolders.EnumerateAsync().ConfigureAwait(false))!.Objects.Select(f => f.Name + "/" + f.Depth));
        }

        private static async Task<string> IdsAsync(ArmadaClient client, ConversationEnumerateQuery query)
        {
            return String.Join(" ", (await client.Conversations.EnumerateAsync(query).ConfigureAwait(false))!.Objects.Select(c => c.Id));
        }

        private static async Task<string> PostAsync(HttpClient client, HttpStatusCode expected, string path, object body)
        {
            using HttpResponseMessage response = await client.PostAsync(path, new StringContent(JsonHelper.Serialize(body), Encoding.UTF8, "application/json")).ConfigureAwait(false);
            AssertStatusCode(expected, response, path);
            return await response.Content.ReadAsStringAsync().ConfigureAwait(false);
        }

        private static Task<string> CallAsync(McpToolClient mcp, string tool, object arguments)
        {
            return mcp.CallToolAsync(tool, JsonHelper.Serialize(arguments));
        }

        private TestCaseDescriptor Case(string id, string name, string tag, Func<E2EServerFixture, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct => await body(await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false)).ConfigureAwait(false),
                tags: new List<string> { TestTags.EndToEnd, tag });
        }
    }
}
