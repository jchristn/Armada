namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core;
    using Armada.Core.Client;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Ask;
    using Armada.Core.Settings;
    using Armada.Runtimes.Mcp;
    using Armada.Server.Ask;
    using Test.Shared.Infrastructure;
    using Test.Shared.Infrastructure.CrashPoints;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// ask_user on a running Admiral: an executive asks over MCP, a person answers over REST after a restart, and every other
    /// caller gets the right status.
    /// </summary>
    public sealed class ConversationQuestionsSurfaceSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.ConversationQuestions";
        private const string Asks = "{\"questions\":[{\"question\":\"Ship release 4?\",\"kind\":\"YesNo\",\"recommendation\":1},{\"question\":\"Where?\",\"kind\":\"MultiChoice\",\"options\":[{\"label\":\"Staging\"},{\"label\":\"Production\",\"detail\":\"All customers\"}]}]}";
        private const int TimeoutMs = 120000;

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "ask_user over MCP, REST and WebSocket", new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(SuiteId, "story", "An executive asks, the Admiral restarts, a person answers, and the next turn reads the answer", ct => StoryAsync(), tags: new List<string> { TestTags.EndToEnd, TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "typed_before_a_stop", "A reply typed just before the Admiral stopped closes the questions when it starts again, and is read once", ct => TypedBeforeStopAsync(), tags: new List<string> { TestTags.EndToEnd, TestTags.Reliability }),
                new TestCaseDescriptor(SuiteId, "statuses", "Wrong answers get 400, tokens 401 or 403, strangers and wrong ids 404, and a closed set 409", async ct => await StatusesAsync(await E2EServerFixture.AcquireAsync(this)), tags: new List<string> { TestTags.EndToEnd, TestTags.Negative }),
                new TestCaseDescriptor(SuiteId, "mission_refused", "A mission run is refused, with the way to escalate", async ct => await MissionAsync(await E2EServerFixture.AcquireAsync(this)), tags: new List<string> { TestTags.EndToEnd, TestTags.Negative })
            });
        }

        private static async Task StoryAsync()
        {
            string dataDirectory = TestTemp.NewDirectory("ask-user");
            DatabaseSettings database = new DatabaseSettings { Type = DatabaseTypeEnum.Sqlite, Filename = Path.Combine(dataDirectory, "armada.db") };
            using InProcessArmadaServer server = await InProcessArmadaServer.StartAsync(dataDirectory, database).ConfigureAwait(false);
            ScriptedOrganization organization = new ScriptedOrganization();
            organization.Install(server.Server!);
            string threadId;
            string setId;
            string captainName;
            using (WebSocketTestClient socket = await WebSocketTestClient.ConnectAsync(server.Settings.AdmiralPort, (await TestAdmin.SignInAsync(server.Server!).ConfigureAwait(false)).Session).ConfigureAwait(false))
            using (ArmadaClient client = await SignInAsync(server).ConfigureAwait(false))
            {
                await socket.SendAsync(new { Route = "subscribe" }).ConfigureAwait(false);
                Captain captain = await LiveServerSetup.CreateCaptainAsync(client, "asker-" + Guid.NewGuid().ToString("N").Substring(0, 6)).ConfigureAwait(false);
                captainName = captain.Name;
                List<string> listed = new List<string>();
                organization.Play(captainName, run => run.Prompt.Contains("> Ship release 4?", StringComparison.Ordinal) && !run.Prompt.Contains("And release 5?", StringComparison.Ordinal)
                    ? new ScriptedCaptainScript().Say("I ship it to production.")
                    : new ScriptedCaptainScript()
                        .Then(async r => listed.AddRange((await r.ListToolsAsync().ConfigureAwait(false)).Select(t => t.Name)))
                        .Call("ask_user", JsonHelper.Deserialize<object>(Asks))
                        .Call("ask_user", JsonHelper.Deserialize<object>(Asks))
                        .Say("I asked you."));
                Employee executive = (await client.Executives.CreateAsync(new ExecutiveCreateRequest { Name = "Asker", Template = "SiteReliability" }).ConfigureAwait(false))!;
                Conversation thread = (await client.Conversations.CreateAsync(new ConversationCreateRequest { Title = "Release 4", EmployeeId = executive.Id, CaptainId = captain.Id }).ConfigureAwait(false))!;
                threadId = thread.Id;
                await client.Conversations.SendMessageAsync(threadId, "What next?").ConfigureAwait(false);
                await SaidAsync(client, threadId, "I asked you.", organization).ConfigureAwait(false);

                ScriptedCaptainRun asked = organization.RunsOf(captainName).Single();
                AssertTrue(listed.Contains("ask_user"), "directly in the executive's list, not only behind find_tools");
                AssertContains("call ask_user", asked.Prompt);
                AssertFalse(asked.Calls[0].IsError, asked.Calls[0].Text);
                AssertContains("End your turn now", asked.Calls[0].Text);
                AssertTrue(asked.Calls[1].IsError, "one open set at a time");
                AssertContains(ConversationQuestionRefusedException.OpenCode, asked.Calls[1].Text);

                ConversationQuestionSet open = (await client.Conversations.GetAsync(threadId).ConfigureAwait(false))!.OpenQuestions!;
                setId = open.Id;
                AssertContains(setId, asked.Calls[0].Text);
                AssertEqual("All customers", open.Questions[1].Options[1].Detail);
                AssertNotNull(await socket.WaitForAsync(m => m.Contains("\"question.asked\"", StringComparison.Ordinal) && m.Contains(setId, StringComparison.Ordinal)).ConfigureAwait(false), "announced");
            }

            server.Stop();
            await server.StartAgainAsync().ConfigureAwait(false);
            organization.Install(server.Server!);

            using (WebSocketTestClient socket = await WebSocketTestClient.ConnectAsync(server.Settings.AdmiralPort, (await TestAdmin.SignInAsync(server.Server!).ConfigureAwait(false)).Session).ConfigureAwait(false))
            using (ArmadaClient client = await SignInAsync(server).ConfigureAwait(false))
            {
                await socket.SendAsync(new { Route = "subscribe" }).ConfigureAwait(false);
                AssertEqual(setId, (await client.Conversations.GetAsync(threadId).ConfigureAwait(false))!.OpenQuestions!.Id, "it waits across the restart");
                ConversationQuestionAnswerResponse answered = (await client.Conversations.AnswerQuestionsAsync(threadId, setId, new List<ConversationQuestionAnswer>
                {
                    new ConversationQuestionAnswer { Question = 1, Choices = new List<int> { 1 } },
                    new ConversationQuestionAnswer { Question = 2, Choices = new List<int> { 1, 2 }, Text = "staging first" }
                }).ConfigureAwait(false))!;
                AssertEqual(ConversationQuestionStateEnum.Answered, answered.QuestionSet.State);
                await SaidAsync(client, threadId, "I ship it to production.", organization).ConfigureAwait(false);
                List<ScriptedCaptainRun> runs = organization.RunsOf(captainName);
                AssertEqual(2, runs.Count);
                AssertContains("> Where?\n\n- Staging\n- Production\n\nstaging first", runs[1].Prompt);
                AssertNotNull(await socket.WaitForAsync(m => m.Contains("\"question.closed\"", StringComparison.Ordinal) && m.Contains(setId, StringComparison.Ordinal)).ConfigureAwait(false), "announced");
                AssertNull((await client.Conversations.GetAsync(threadId).ConfigureAwait(false))!.OpenQuestions);

                // The executive asks again, and this time the person closes the questions.
                await client.Conversations.SendMessageAsync(threadId, "And release 5?").ConfigureAwait(false);
                AssertTrue(await LiveServerSetup.WaitUntilAsync(async () => (await client.Conversations.GetAsync(threadId).ConfigureAwait(false))!.OpenQuestions != null, TimeoutMs).ConfigureAwait(false), "asked again");
                string second = (await client.Conversations.GetAsync(threadId).ConfigureAwait(false))!.OpenQuestions!.Id;
                AssertEqual(ConversationQuestionStateEnum.Dismissed, (await client.Conversations.DismissQuestionsAsync(threadId, second).ConfigureAwait(false))!.State);
                await LiveServerSetup.WaitUntilAsync(async () => (await client.Conversations.GetAsync(threadId).ConfigureAwait(false))!.ActiveTurn == null, TimeoutMs).ConfigureAwait(false);
                AssertEqual(3, organization.RunsOf(captainName).Count, "a dismissal starts no turn");
                AssertTrue(organization.Errors.IsEmpty, String.Join("; ", organization.Errors));
            }
        }

        private static async Task TypedBeforeStopAsync()
        {
            string dataDirectory = TestTemp.NewDirectory("ask-user-typed");
            DatabaseSettings database = new DatabaseSettings { Type = DatabaseTypeEnum.Sqlite, Filename = Path.Combine(dataDirectory, "armada.db") };
            using InProcessArmadaServer server = await InProcessArmadaServer.StartAsync(dataDirectory, database).ConfigureAwait(false);
            ScriptedOrganization organization = new ScriptedOrganization();
            organization.Install(server.Server!);
            Captain captain;
            string threadId;
            string setId;
            using (ArmadaClient client = await SignInAsync(server).ConfigureAwait(false))
            {
                captain = await LiveServerSetup.CreateCaptainAsync(client, "typed-" + Guid.NewGuid().ToString("N").Substring(0, 6)).ConfigureAwait(false);
                organization.Play(captain.Name, run => run.Prompt.Contains("No, wait for tomorrow.", StringComparison.Ordinal)
                    ? new ScriptedCaptainScript().Call("ask_user", JsonHelper.Deserialize<object>(Asks)).Say("I wait for tomorrow.")
                    : new ScriptedCaptainScript().Call("ask_user", JsonHelper.Deserialize<object>(Asks)).Say("I asked you."));
                Employee executive = (await client.Executives.CreateAsync(new ExecutiveCreateRequest { Name = "Typist", Template = "SiteReliability" }).ConfigureAwait(false))!;
                threadId = (await client.Conversations.CreateAsync(new ConversationCreateRequest { Title = "Release 4", EmployeeId = executive.Id, CaptainId = captain.Id }).ConfigureAwait(false))!.Id;
                await client.Conversations.SendMessageAsync(threadId, "What next?").ConfigureAwait(false);
                await SaidAsync(client, threadId, "I asked you.", organization).ConfigureAwait(false);
                AssertTrue(await LiveServerSetup.WaitUntilAsync(async () => (await client.Conversations.GetAsync(threadId).ConfigureAwait(false))!.ActiveTurn == null, TimeoutMs).ConfigureAwait(false), "the asking turn is over");
                setId = (await client.Conversations.GetAsync(threadId).ConfigureAwait(false))!.OpenQuestions!.Id;
                AssertContains(setId, await InboxAsync(client).ConfigureAwait(false));
            }

            server.Stop();
            using (DatabaseDriver db = DatabaseDriverFactory.Create(database, LocalLogging.Create()))
            {
                // The production send path, frozen right after the message is stored.
                await db.InitializeAsync().ConfigureAwait(false);
                Conversation thread = (await db.Conversations.ReadByIdAsync(threadId).ConfigureAwait(false))!;
                AuthContext person = AuthContext.Authenticated(thread.TenantId!, thread.UserId!, false, true, "Test");
                person.CredentialKind = CredentialKindEnum.Session;
                ConversationService threads = new ConversationService(db, server.Settings, LocalLogging.Create());
                AskTurnCoordinator turns = new AskTurnCoordinator(db, threads, new StubAskTurnRunner(), new StubTurnDispatcher(db), null, null, server.Settings, LocalLogging.Create());
                AssertEqual(CrashRunOutcomeEnum.Crashed, await CrashRun.RunAsync(CrashPointNames.InboxMessageStored, () => turns.SendMessageAsync(person, threadId, new ConversationMessageSendRequest { Content = "No, wait for tomorrow." })).ConfigureAwait(false));
                AssertEqual(setId, (await db.ConversationQuestions.ReadOpenAsync(thread.TenantId!, threadId).ConfigureAwait(false))!.Id, "still open when it stopped");
            }

            // The runtimes, and with them the scripts, are those of the server before: the start itself runs the reply.
            await server.StartAgainAsync().ConfigureAwait(false);
            using (ArmadaClient client = await SignInAsync(server).ConfigureAwait(false))
            {
                await SaidAsync(client, threadId, "I wait for tomorrow.", organization).ConfigureAwait(false);
                AssertTrue(await LiveServerSetup.WaitUntilAsync(async () => (await client.Conversations.GetAsync(threadId).ConfigureAwait(false))!.ActiveTurn == null, TimeoutMs).ConfigureAwait(false), "idle");
                List<ScriptedCaptainRun> runs = organization.RunsOf(captain.Name);
                AssertEqual(2, runs.Count, "the reply is read once");
                AssertContains("Your questions (" + setId + ") were open", runs[1].Prompt);
                AssertFalse(runs[1].Calls.Single().IsError, "the turn that reads the reply can ask again: " + runs[1].Calls.Single().Text);

                List<ConversationMessage> messages = (await client.Conversations.EnumerateMessagesAsync(threadId).ConfigureAwait(false))!.Messages;
                ConversationQuestionSet closed = messages.Single(m => m.QuestionSet?.Id == setId).QuestionSet!;
                AssertEqual(ConversationQuestionStateEnum.Superseded, closed.State);
                AssertEqual(messages.Single(m => m.ContentText == "No, wait for tomorrow.").Id, closed.AnswerMessageId);
                string next = (await client.Conversations.GetAsync(threadId).ConfigureAwait(false))!.OpenQuestions!.Id;
                AssertFalse(String.Equals(setId, next, StringComparison.Ordinal), "a new set");
                string waiting = await InboxAsync(client).ConfigureAwait(false);
                AssertFalse(waiting.Contains(setId, StringComparison.Ordinal), "gone from Needs You");
                AssertContains(next, waiting, "the new one waits there");
                AssertTrue(organization.Errors.IsEmpty, String.Join("; ", organization.Errors));
            }
        }

        private static async Task<string> InboxAsync(ArmadaClient client)
        {
            return JsonHelper.Serialize(await client.Inbox.GetAsync().ConfigureAwait(false));
        }

        private static async Task StatusesAsync(E2EServerFixture fx)
        {
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(fx.AuthClient, "askown");
            E2ETenantUser colleague = await E2ETenantUser.CreateAsync(fx.AuthClient, "askcol", false, owner.TenantId);
            E2ETenantUser stranger = await E2ETenantUser.CreateAsync(fx.AuthClient, "askother");
            using HttpClient person = owner.CreateSessionClient(fx);
            using HttpClient bearer = owner.CreateClient(fx.BaseUrl);
            using HttpClient beside = colleague.CreateSessionClient(fx);
            using HttpClient outside = stranger.CreateSessionClient(fx);
            using HttpClient nobody = new HttpClient { BaseAddress = new Uri(fx.BaseUrl) };
            using DatabaseDriver db = await OpenAsync(fx);
            Captain captain = await db.Captains.CreateAsync(new Captain("ask-" + Guid.NewGuid().ToString("N").Substring(0, 6)) { TenantId = owner.TenantId, UserId = owner.UserId });
            Conversation thread = await db.Conversations.CreateAsync(new Conversation { TenantId = owner.TenantId, UserId = owner.UserId, CaptainId = captain.Id });
            Conversation elsewhere = await db.Conversations.CreateAsync(new Conversation { TenantId = owner.TenantId, UserId = owner.UserId, CaptainId = captain.Id });
            string token = await RunTokenFixture.ForThreadAsync(fx, owner, thread.Id);
            using McpToolClient run = new McpToolClient("http://127.0.0.1:" + fx.McpPort + "/mcp", token);
            await run.InitializeAsync();
            AssertContains("at most 4", JsonHelper.Serialize(await run.CallToolResultAsync("ask_user", "{\"questions\":[" + String.Join(",", Enumerable.Repeat("{\"question\":\"Why?\",\"kind\":\"OpenText\"}", 5)) + "]}")));
            AssertContains("must be one of the allowed values", JsonHelper.Serialize(await run.CallToolResultAsync("ask_user", "{\"questions\":[{\"question\":\"Why?\",\"kind\":\"Slider\"}]}")));
            AskUserResult asked = JsonHelper.Deserialize<AskUserResult>(await run.CallToolAsync("ask_user", Asks));
            string set = "/questions/" + asked.QuestionSetId;
            string root = "/api/v1/conversations/" + thread.Id + set;
            object good = new { Answers = new[] { new { Question = 1, Choices = new[] { 1 } }, new { Question = 2, Choices = new[] { 2 } } } };

            string waiting = await InboxAsync(person);
            AssertContains(asked.QuestionSetId, waiting);
            AssertContains("/conversations/" + thread.Id, waiting);
            AssertFalse((await InboxAsync(beside)).Contains(asked.QuestionSetId, StringComparison.Ordinal), "not a colleague's");
            AssertFalse((await InboxAsync(outside)).Contains(asked.QuestionSetId, StringComparison.Ordinal), "not another tenant's");

            using HttpClient employee = new HttpClient { BaseAddress = new Uri(fx.BaseUrl) };
            employee.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            foreach (string act in new[] { "/answer", "/dismiss" })
            {
                AssertEqual(HttpStatusCode.Unauthorized, (await PostAsync(nobody, root + act, good)).StatusCode, act);
                AssertEqual(HttpStatusCode.Unauthorized, (await PostAsync(employee, root + act, good)).StatusCode, "a run's token is nobody's over REST");
                AssertEqual(HttpStatusCode.Forbidden, (await PostAsync(bearer, root + act, good)).StatusCode, "a personal token");
                AssertEqual(HttpStatusCode.NotFound, (await PostAsync(beside, root + act, good)).StatusCode, "a colleague");
                AssertEqual(HttpStatusCode.NotFound, (await PostAsync(outside, root + act, good)).StatusCode, "another tenant");
                AssertEqual(HttpStatusCode.NotFound, (await PostAsync(person, "/api/v1/conversations/" + elsewhere.Id + set + act, good)).StatusCode, "another conversation");
                AssertEqual(HttpStatusCode.NotFound, (await PostAsync(person, "/api/v1/conversations/" + thread.Id + "/questions/cqs_none" + act, good)).StatusCode);
            }

            foreach (object wrong in new object[]
            {
                new { },
                new { Answers = new[] { new { Question = 1, Choices = new[] { 1 } } } },
                new { Answers = new[] { new { Question = 1, Choices = new[] { 1, 2 } }, new { Question = 2, Choices = new[] { 1 } } } },
                new { Answers = new[] { new { Question = 1, Choices = new[] { 1 } }, new { Question = 2, Choices = new[] { 3 } } } }
            })
                AssertEqual(HttpStatusCode.BadRequest, (await PostAsync(person, root + "/answer", wrong)).StatusCode, JsonHelper.Serialize(wrong));

            AssertEqual(HttpStatusCode.OK, (await PostAsync(person, root + "/dismiss", new { })).StatusCode);
            HttpResponseMessage late = await PostAsync(person, root + "/answer", good);
            AssertEqual(HttpStatusCode.Conflict, late.StatusCode);
            AssertContains("dismissed", await late.Content.ReadAsStringAsync());
            AssertEqual(HttpStatusCode.Conflict, (await PostAsync(person, root + "/dismiss", new { })).StatusCode);
            AssertFalse((await InboxAsync(person)).Contains(asked.QuestionSetId, StringComparison.Ordinal), "gone");
        }

        private static async Task MissionAsync(E2EServerFixture fx)
        {
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(fx.AuthClient, "askmis");
            using DatabaseDriver db = await OpenAsync(fx);
            Employee employee = await db.Employees.CreateAsync(new Employee { TenantId = owner.TenantId, Name = "Ask worker", OwnerUserId = owner.UserId });
            Captain captain = await db.Captains.CreateAsync(new Captain("ask-" + Guid.NewGuid().ToString("N").Substring(0, 6)) { TenantId = owner.TenantId, UserId = owner.UserId, State = CaptainStateEnum.Working, Active = false });
            Mission mission = await db.Missions.CreateAsync(new Mission("Work") { TenantId = owner.TenantId, UserId = owner.UserId, EmployeeId = employee.Id, EmployeeName = employee.Name, CaptainId = captain.Id, Status = MissionStatusEnum.InProgress });
            using McpToolClient run = new McpToolClient("http://127.0.0.1:" + fx.McpPort + "/mcp", await RunTokenFixture.ForMissionAsync(db, mission.Id));
            await run.InitializeAsync();
            string refused = JsonHelper.Serialize(await run.CallToolResultAsync("ask_user", Asks));
            AssertContains(ConversationQuestionRefusedException.NoConversationCode, refused);
            AssertContains("Use escalate", refused);
            AssertFalse((await run.ListToolsAsync()).Any(t => t.Name == "ask_user"), "a mission is not offered it");
        }

        private static async Task<string> InboxAsync(HttpClient client)
        {
            HttpResponseMessage inbox = await PostAsync(client, "/api/v1/inbox/enumerate", new { MaxResults = 1000 });
            AssertEqual(HttpStatusCode.OK, inbox.StatusCode);
            return await inbox.Content.ReadAsStringAsync();
        }

        private static Task<HttpResponseMessage> PostAsync(HttpClient client, string path, object body)
        {
            return client.PostAsync(path, JsonHelper.ToJsonContent(body));
        }

        private static async Task<DatabaseDriver> OpenAsync(E2EServerFixture fx)
        {
            DatabaseDriver db = DatabaseDriverFactory.Create(fx.Settings.Database, LocalLogging.Create());
            await db.InitializeAsync();
            return db;
        }

        private static async Task<ArmadaClient> SignInAsync(InProcessArmadaServer server)
        {
            return new ArmadaClient(new ArmadaClientOptions(server.BaseUrl) { BearerToken = (await TestAdmin.SignInAsync(server.Server!).ConfigureAwait(false)).Session });
        }

        private static async Task SaidAsync(ArmadaClient client, string threadId, string text, ScriptedOrganization organization)
        {
            bool said = await LiveServerSetup.WaitUntilAsync(async () => (await client.Conversations.EnumerateMessagesAsync(threadId).ConfigureAwait(false))!.Messages.Any(m => m.ContentText.Contains(text, StringComparison.Ordinal)), TimeoutMs).ConfigureAwait(false);
            AssertTrue(said, "the executive said: " + text + " " + String.Join("; ", organization.Errors));
        }
    }
}
