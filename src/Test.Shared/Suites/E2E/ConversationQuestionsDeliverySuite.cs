namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Text;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Armada.Core;
    using Test.Shared.Infrastructure;
    using Armada.Runtimes.Mcp;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// How the questions of a conversation reach people on a running Admiral, and what their clients may send back: push and
    /// WebSocket, the inbox routes, request bodies as clients write them, and the tool list of every runtime that can chat.
    /// </summary>
    public sealed class ConversationQuestionsDeliverySuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.ConversationQuestionsDelivery";
        private const string Asks = "{\"questions\":[{\"question\":\"Ship release 4?\",\"kind\":\"YesNo\"}]}";
        private const int TimeoutMs = 120000;

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "ask_user: delivery and request bodies", new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(SuiteId, "bodies", "Empty, malformed, null and wrongly typed bodies get 400 and leave the set open; free text alone answers it", async ct => await BodiesAsync(await E2EServerFixture.AcquireAsync(this)), tags: new List<string> { TestTags.EndToEnd, TestTags.Negative }),
                new TestCaseDescriptor(SuiteId, "push_and_socket", "The person gets the push and the events and a colleague gets neither; a WebSocket command closes the set and the push is taken back", async ct => await DeliveryAsync(await E2EServerFixture.AcquireAsync(this)), tags: new List<string> { TestTags.EndToEnd, TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "chat_thread_is_told", "A chat thread that shows a question is told once when it is dismissed in Armada, and the push is still taken back", async ct => await ChatThreadAsync(await E2EServerFixture.AcquireAsync(this)), tags: new List<string> { TestTags.EndToEnd, TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "every_runtime", "An executive is offered ask_user directly on every runtime that can chat", ct => RuntimesAsync(), tags: new List<string> { TestTags.EndToEnd, TestTags.Positive })
            });
        }

        private static async Task BodiesAsync(E2EServerFixture fx)
        {
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(fx.AuthClient, "askbody");
            using HttpClient person = owner.CreateSessionClient(fx);
            using DatabaseDriver db = await OpenAsync(fx);
            Conversation thread = await ThreadAsync(db, owner);
            string setId = await AskAsync(fx, owner, thread);
            string root = "/api/v1/conversations/" + thread.Id + "/questions/" + setId;
            foreach (string body in new[]
            {
                "", "   ", "null", "{}", "{", "not json", "[]", "{\"Answers\":null}", "{\"Answers\":[]}", "{\"Answers\":[null]}", "{\"Answers\":\"yes\"}", "{\"Answers\":[{}]}",
                "{\"Answers\":[{\"Question\":1}]}", "{\"Answers\":[{\"Question\":1,\"Choices\":null,\"Text\":null}]}", "{\"Answers\":[{\"Question\":1,\"Choices\":[],\"Text\":\" \\n \"}]}",
                "{\"Answers\":[{\"Question\":1,\"Choices\":[\"Yes\"]}]}", "{\"Answers\":[{\"Question\":1,\"Choices\":[0]}]}", "{\"Answers\":[{\"Question\":1,\"Choices\":[99999999999]}]}",
                "{\"Answers\":[{\"Question\":1,\"Text\":\"" + new string('t', ConversationQuestionAnswer.MaxTextLength + 1) + "\"}]}"
            })
            {
                HttpResponseMessage refused = await person.PostAsync(root + "/answer", new StringContent(body, Encoding.UTF8, "application/json"));
                string said = await refused.Content.ReadAsStringAsync();
                AssertEqual(HttpStatusCode.BadRequest, refused.StatusCode, (body.Length > 80 ? body.Substring(0, 80) : body) + " gave " + said);
                AssertFalse(said.Contains("   at ", StringComparison.Ordinal), "no stack trace: " + said);
            }

            AssertEqual(ConversationQuestionStateEnum.Open, (await db.ConversationQuestions.ReadAsync(owner.TenantId, setId))!.State, "it still waits");
            HttpResponseMessage answered = await person.PostAsync(root + "/answer", new StringContent("{\"Answers\":[{\"Question\":1,\"Choices\":null,\"Text\":\"After lunch\"}]}", Encoding.UTF8, "application/json"));
            AssertEqual(HttpStatusCode.OK, answered.StatusCode, await answered.Content.ReadAsStringAsync());
            ConversationQuestionAnswerResponse response = await JsonHelper.DeserializeAsync<ConversationQuestionAnswerResponse>(answered);
            AssertEqual("> Ship release 4?\n\nAfter lunch", (await db.ConversationMessages.ReadAsync(owner.TenantId, response.MessageId))!.ContentText);
            HttpResponseMessage late = await person.PostAsync(root + "/answer", new StringContent("{\"Answers\":[{\"Question\":1,\"Choices\":[1]}]}", Encoding.UTF8, "application/json"));
            AssertEqual(HttpStatusCode.Conflict, late.StatusCode, "a second answer");
            AssertContains("QuestionClosed", await late.Content.ReadAsStringAsync());
        }

        private static async Task DeliveryAsync(E2EServerFixture fx)
        {
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(fx.AuthClient, "askpush");
            E2ETenantUser colleague = await E2ETenantUser.CreateAsync(fx.AuthClient, "askpushcol", false, owner.TenantId);
            using HttpClient person = owner.CreateSessionClient(fx);
            using HttpClient beside = colleague.CreateSessionClient(fx);
            using DatabaseDriver db = await OpenAsync(fx);
            string phone = await DeviceAsync(person);
            string othersPhone = await DeviceAsync(beside);
            using WebSocketTestClient socket = await WebSocketTestClient.ConnectAsync(fx.Settings.AdmiralPort, SessionOf(person));
            using WebSocketTestClient othersSocket = await WebSocketTestClient.ConnectAsync(fx.Settings.AdmiralPort, SessionOf(beside));
            using WebSocketTestClient tokenSocket = await WebSocketTestClient.ConnectAsync(fx.Settings.AdmiralPort, owner.BearerToken);
            await socket.SendAsync(new { Route = "subscribe" });
            await othersSocket.SendAsync(new { Route = "subscribe" });
            // Both captures are seen to work before anything is asked, so that hearing nothing later means something.
            AssertNotNull(await socket.WaitForAsync(m => m.Length > 0), "the socket is subscribed");
            AssertNotNull(await othersSocket.WaitForAsync(m => m.Length > 0), "the colleague's socket is subscribed");
            Conversation known = (await JsonHelper.DeserializeAsync<Conversation>(await beside.PostAsync("/api/v1/conversations", JsonHelper.ToJsonContent(new { Title = "mine", CaptainId = (await CaptainAsync(db, colleague)).Id }))));
            await beside.PutAsync("/api/v1/conversations/" + known.Id, JsonHelper.ToJsonContent(new { Title = "mine too" }));
            AssertNotNull(await othersSocket.WaitForAsync(m => m.Contains(known.Id, StringComparison.Ordinal)), "the colleague hears of their own conversation");

            Conversation thread = await ThreadAsync(db, owner);
            string setId = await AskAsync(fx, owner, thread);
            AssertNotNull(await socket.WaitForAsync(m => m.Contains("\"question.asked\"", StringComparison.Ordinal) && m.Contains(setId, StringComparison.Ordinal)), "announced to the person");
            AssertTrue(await AskTestHarness.WaitUntilAsync(() => Task.FromResult(fx.PushTransport.Messages.Any(m => m.To == phone && m.Data.EntityId == setId)), 30000), "pushed to the person");
            PushMessage push = fx.PushTransport.Messages.Single(m => m.To == phone && m.Data.EntityId == setId);
            AssertEqual("question", push.Data.Kind);
            AssertEqual("/conversations/" + thread.Id, push.Data.Url);
            AssertContains("Ship release 4?", push.Title + push.Body);
            AssertNull(push.CategoryId, "approve and deny do not answer a question");

            string item = "/api/v1/inbox/" + setId;
            HttpResponseMessage shown = await person.GetAsync(item);
            AssertEqual(HttpStatusCode.OK, shown.StatusCode);
            AssertContains("Ship release 4?", await shown.Content.ReadAsStringAsync());
            AssertEqual(HttpStatusCode.NotFound, (await beside.GetAsync(item)).StatusCode, "a colleague");
            AssertEqual(HttpStatusCode.BadRequest, (await person.PostAsync(item + "/answer", JsonHelper.ToJsonContent(new { Option = "Approve" }))).StatusCode, "the inbox answers no question");
            AssertEqual(ConversationQuestionStateEnum.Open, (await db.ConversationQuestions.ReadAsync(owner.TenantId, setId))!.State);

            object dismiss = new { Route = "command", Action = "dismiss_conversation_questions", RequestId = "ask-dismiss", Id = thread.Id, Path = new { questionSetId = setId } };
            await tokenSocket.SendAsync(dismiss);
            string? refused = await tokenSocket.WaitForAsync(m => m.Contains("ask-dismiss", StringComparison.Ordinal));
            AssertContains("PersonOnly", refused ?? "no reply", "a token closes nothing over WebSocket either");
            AssertEqual(ConversationQuestionStateEnum.Open, (await db.ConversationQuestions.ReadAsync(owner.TenantId, setId))!.State);
            await socket.SendAsync(dismiss);
            AssertNotNull(await socket.WaitForAsync(m => m.Contains("ask-dismiss", StringComparison.Ordinal)), "the command is answered");
            AssertEqual(ConversationQuestionStateEnum.Dismissed, (await db.ConversationQuestions.ReadAsync(owner.TenantId, setId))!.State);
            AssertNotNull(await socket.WaitForAsync(m => m.Contains("\"question.closed\"", StringComparison.Ordinal) && m.Contains(setId, StringComparison.Ordinal)), "announced");
            AssertTrue(await AskTestHarness.WaitUntilAsync(() => Task.FromResult(fx.PushTransport.Messages.Count(m => m.To == phone && m.Data.EntityId == setId) == 2), 30000), "the push is taken back");
            AssertEqual("withdrawn", fx.PushTransport.Messages.Last(m => m.To == phone && m.Data.EntityId == setId).Data.Kind);

            // A typed message closes a set outside the routes of questions, and its push goes as well.
            string typedOver = await AskAsync(fx, owner, thread);
            AssertTrue(await AskTestHarness.WaitUntilAsync(() => Task.FromResult(fx.PushTransport.Messages.Any(m => m.To == phone && m.Data.EntityId == typedOver)), 30000), "pushed again");
            AssertEqual(HttpStatusCode.Accepted, (await person.PostAsync("/api/v1/conversations/" + thread.Id + "/messages", JsonHelper.ToJsonContent(new { Content = "yes" }))).StatusCode);
            AssertEqual(ConversationQuestionStateEnum.Superseded, (await db.ConversationQuestions.ReadAsync(owner.TenantId, typedOver))!.State);
            AssertTrue(await AskTestHarness.WaitUntilAsync(() => Task.FromResult(fx.PushTransport.Messages.Any(m => m.To == phone && m.Data.EntityId == typedOver && m.Data.Kind == "withdrawn")), 30000), "taken back after a typed message");
            AssertEqual(0, fx.PushTransport.Messages.Count(m => m.To == othersPhone), "no push for a colleague");
            AssertFalse(othersSocket.Received().Any(m => m.Contains(setId, StringComparison.Ordinal)), "and no event");
        }

        private static async Task ChatThreadAsync(E2EServerFixture fx)
        {
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(fx.AuthClient, "askchat");
            using HttpClient person = owner.CreateSessionClient(fx);
            using DatabaseDriver db = await OpenAsync(fx);
            string phone = await DeviceAsync(person);
            Conversation thread = await ThreadAsync(db, owner);
            string setId = await AskAsync(fx, owner, thread);
            AssertTrue(await AskTestHarness.WaitUntilAsync(() => Task.FromResult(fx.PushTransport.Messages.Any(m => m.To == phone && m.Data.EntityId == setId)), 30000), "pushed");
            // The records of a thread in which question 1 was posted.
            ChatConnection connection = await db.ChatConnections.CreateAsync(new ChatConnection { TenantId = owner.TenantId, Name = "askchat", Provider = ChatProviderEnum.Slack, Enabled = false });
            ChatLink link = await db.ChatLinks.CreateAsync(new ChatLink { TenantId = owner.TenantId, ConnectionId = connection.Id, ChannelId = "C1", Kind = ChatLinkKindEnum.Office });
            ChatThread chat = await db.ChatThreads.CreateAsync(new ChatThread { TenantId = owner.TenantId, ConnectionId = connection.Id, LinkId = link.Id, ChannelId = "C1", ThreadId = "1", ConversationId = thread.Id });
            AssertTrue(await db.ChatPosts.TryCreateAsync(new ChatPost { TenantId = owner.TenantId, ConnectionId = connection.Id, LinkId = link.Id, ChannelId = "C1", ThreadId = "1", SourceKey = "question:" + setId + ":" + chat.Id, Text = "Ship release 4?" }), "posted");

            AssertEqual(HttpStatusCode.OK, (await person.PostAsync("/api/v1/conversations/" + thread.Id + "/questions/" + setId + "/dismiss", null)).StatusCode);
            string key = "question-closed:" + setId + ":" + chat.Id;
            AssertTrue(await AskTestHarness.WaitUntilAsync(async () => await db.ChatPosts.ReadBySourceAsync(connection.Id, key) != null, 30000), "the thread is told");
            AssertContains("dismissed in Armada", (await db.ChatPosts.ReadBySourceAsync(connection.Id, key))!.Text);
            AssertTrue(await AskTestHarness.WaitUntilAsync(() => Task.FromResult(fx.PushTransport.Messages.Any(m => m.To == phone && m.Data.EntityId == setId && m.Data.Kind == "withdrawn")), 30000), "the push is taken back too");
        }

        private static async Task RuntimesAsync()
        {
            AgentRuntimeEnum[] runtimes = Enum.GetValues<AgentRuntimeEnum>().Where(CaptainThreadMcpPlanner.SupportsApprovalGating).ToArray();
            AssertTrue(runtimes.Length > 1, "more than one runtime can chat");
            string dataDirectory = TestTemp.NewDirectory("ask-user-runtimes");
            using InProcessArmadaServer server = await InProcessArmadaServer.StartAsync(dataDirectory, new DatabaseSettings { Type = DatabaseTypeEnum.Sqlite, Filename = Path.Combine(dataDirectory, "armada.db") }).ConfigureAwait(false);
            ScriptedOrganization organization = new ScriptedOrganization();
            organization.Install(server.Server!, runtimes);
            using ArmadaClient client = new ArmadaClient(new ArmadaClientOptions(server.BaseUrl) { BearerToken = (await TestAdmin.SignInAsync(server.Server!).ConfigureAwait(false)).Session });
            Employee executive = (await client.Executives.CreateAsync(new ExecutiveCreateRequest { Name = "Asker", Template = "SiteReliability" }).ConfigureAwait(false))!;
            DatabaseDriver db = server.Server!.Components.Database;
            ModelEndpoint endpoint = await db.ModelEndpoints.CreateAsync(new ModelEndpoint { Name = "asks", Kind = ModelEndpointKindEnum.Inference, Provider = ModelProviderEnum.OpenAICompatible, BaseUrl = "http://127.0.0.1:9", Model = "asks", Enabled = true }).ConfigureAwait(false);
            List<string> missing = new List<string>();
            foreach (AgentRuntimeEnum runtime in runtimes)
            {
                // Its launch differs by runtime; its token, and with it the list, comes from the turn.
                Captain captain = await db.Captains.CreateAsync(new Captain("asks-" + runtime.ToString().ToLowerInvariant(), runtime)
                {
                    TenantId = executive.TenantId, UserId = executive.OwnerUserId, ModelEndpointId = runtime == AgentRuntimeEnum.ApiEndpoint ? endpoint.Id : null
                }).ConfigureAwait(false);
                TaskCompletionSource<List<string>> listed = new TaskCompletionSource<List<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
                organization.Play(captain.Name, new ScriptedCaptainScript().Then(async run =>
                {
                    listed.TrySetResult((await run.ListToolsAsync().ConfigureAwait(false)).Select(t => t.Name).ToList());
                    run.Say("Done.");
                }));
                Conversation thread = (await client.Conversations.CreateAsync(new ConversationCreateRequest { Title = runtime.ToString(), EmployeeId = executive.Id, CaptainId = captain.Id }).ConfigureAwait(false))!;
                await client.Conversations.SendMessageAsync(thread.Id, "What next?").ConfigureAwait(false);
                if (await Task.WhenAny(listed.Task, Task.Delay(TimeoutMs / 4)).ConfigureAwait(false) != listed.Task) missing.Add(runtime + " never listed its tools: " + String.Join(" / ", (await client.Conversations.EnumerateMessagesAsync(thread.Id).ConfigureAwait(false))!.Messages.Select(m => m.ContentText)));
                else if (!listed.Task.Result.Contains("ask_user")) missing.Add(runtime + " is not offered it");
            }

            AssertEqual("", String.Join("; ", missing.Concat(organization.Errors)));
        }

        private static string SessionOf(HttpClient client)
        {
            return client.DefaultRequestHeaders.Authorization?.Parameter ?? client.DefaultRequestHeaders.GetValues("X-Token").Single();
        }

        private static async Task<string> DeviceAsync(HttpClient client)
        {
            string token = "ExponentPushToken[" + Guid.NewGuid().ToString("N") + "]";
            HttpResponseMessage created = await client.PostAsync("/api/v1/push/devices", JsonHelper.ToJsonContent(new { Platform = "Ios", ExpoPushToken = token }));
            AssertEqual(HttpStatusCode.Created, created.StatusCode, "a device");
            return token;
        }

        private static Task<Captain> CaptainAsync(DatabaseDriver db, E2ETenantUser owner)
        {
            return db.Captains.CreateAsync(new Captain("ask-" + Guid.NewGuid().ToString("N").Substring(0, 6)) { TenantId = owner.TenantId, UserId = owner.UserId });
        }

        private static async Task<Conversation> ThreadAsync(DatabaseDriver db, E2ETenantUser owner)
        {
            return await db.Conversations.CreateAsync(new Conversation { TenantId = owner.TenantId, UserId = owner.UserId, CaptainId = (await CaptainAsync(db, owner)).Id });
        }

        private static async Task<string> AskAsync(E2EServerFixture fx, E2ETenantUser owner, Conversation thread)
        {
            using McpToolClient run = new McpToolClient("http://127.0.0.1:" + fx.McpPort + "/mcp", await RunTokenFixture.ForThreadAsync(fx, owner, thread.Id));
            await run.InitializeAsync();
            return JsonHelper.Deserialize<AskUserResult>(await run.CallToolAsync("ask_user", Asks)).QuestionSetId;
        }

        private static async Task<DatabaseDriver> OpenAsync(E2EServerFixture fx)
        {
            DatabaseDriver db = DatabaseDriverFactory.Create(fx.Settings.Database, LocalLogging.Create());
            await db.InitializeAsync();
            return db;
        }
    }
}
