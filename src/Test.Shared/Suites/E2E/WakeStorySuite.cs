namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net.Http;
    using System.Net.Http.Headers;
    using System.Text;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Untrusted;
    using Armada.Core.Services.Triggers;
    using Armada.Core.Settings;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The Phase 5 story on one Admiral, a scripted captain and a clock the test moves: a GitHub issue becomes an objective
    /// and wakes an executive's standing order; the wake reads its inbox and its notes, files a brief and reports; the brief
    /// reaches a notification endpoint. A second case follows a wake that needs a person to the answer. Nothing leaves the
    /// process.
    /// </summary>
    public sealed class WakeStorySuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.WakeStory";
        private const int TimeoutMs = 120000;

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "From a GitHub issue to a brief", new List<TestCaseDescriptor>
            {
                Case("issue_to_brief", "A GitHub issue becomes an objective, wakes the executive, which reads its inbox and notes and files a brief that reaches the endpoint", TestTags.Positive, StoryAsync),
                Case("attention_is_answered", "A wake that needs a person is one Needs You item and one notification, and answering it releases the order", TestTags.Positive, AttentionAsync)
            });
        }

        private static async Task StoryAsync(World world)
        {
            Memory note = (await world.Client.Memories.CreateEmployeeNoteAsync(world.Executive.Id, new MemoryNoteRequest { Key = "checkout-owner", Content = "Checkout problems go to the payments team first", Pinned = true }).ConfigureAwait(false))!;
            EmployeeInboxItem told = new EmployeeInboxItem
            {
                TenantId = Constants.DefaultTenantId, EmployeeId = world.Executive.Id, Kind = InboxItemKindEnum.Escalation, Body = "Payments cannot reproduce the checkout bug", CreatedUtc = world.Clock.GetUtcNow().UtcDateTime
            };
            AssertTrue(await world.Db.EmployeeInbox.TryCreateAsync(told).ConfigureAwait(false), "filed");
            StandingOrder order = (await world.Client.StandingOrders.CreateAsync(new StandingOrderRequest { EmployeeId = world.Executive.Id, Objective = "Keep the checkout working", MinIntervalMinutes = 240 }).ConfigureAwait(false))!;
            TriggerWriteResult trigger = (await world.Client.Triggers.CreateAsync(new TriggerWriteRequest
            {
                Name = "issues", Kind = TriggerKindEnum.GitHub, TargetKind = TriggerTargetKindEnum.IntakeRule, Employee = world.Executive.Id, Filter = "acme/web",
                LabelMappings = new List<TriggerLabelMapping> { new TriggerLabelMapping { Label = "bug", Kind = ObjectiveKindEnum.Bug } }
            }).ConfigureAwait(false))!;
            world.Organization.Play(world.Captain.Name, run => new ScriptedCaptainScript()
                .Call("read_incoming")
                .Call("search_memory", new { search = "Checkout" })
                .Call("file_report", new { kind = "Brief", health = "AtRisk", title = "Checkout breaks for customers", body = "Issue 7 reports it. The payments team looks first." })
                .Call("armada_submit_wake_outcome", new { outcome = "Acted", summary = "Briefed the owner on issue 7" })
                .Say("Done."));

            await world.PostIssueAsync(trigger).ConfigureAwait(false);
            Objective objective = (await world.Db.Objectives.EnumerateAsync(Constants.DefaultTenantId).ConfigureAwait(false)).Single(o => o.SourceId == "acme/web#7");
            AssertEqual(ObjectiveKindEnum.Bug, objective.Kind);
            AssertEqual(0L, (await world.Client.Wakes.EnumerateAsync(new WakeEnumerateRequest { StandingOrderId = order.Id }).ConfigureAwait(false))!.TotalRecords, "the delivery waits for its quiet time");

            // The trigger has been quiet long enough: its batch starts, and the wake with it.
            world.Clock.Advance(TimeSpan.FromSeconds(61));
            Wake wake = await world.EndedWakeAsync(order.Id).ConfigureAwait(false);
            AssertEqual(WakeSourceEnum.GitHub, wake.Source);
            AssertEqual(WakeOutcomeEnum.Acted, wake.Outcome, wake.Summary);
            TriggerFire fire = (await world.Client.Triggers.EnumerateFiresAsync("issues").ConfigureAwait(false))!.Objects.Single();
            AssertEqual(objective.Id, fire.StartedId, "the fire says what the issue became");
            AssertEqual(fire.LineageId, wake.LineageId, "the wake belongs to the trigger's lineage");
            Lineage lineage = (await world.Db.Lineages.ReadAsync(wake.LineageId!).ConfigureAwait(false))!;
            AssertEqual(LineageRootKindEnum.Trigger, lineage.RootKind);

            ScriptedCaptainRun turn = world.Organization.RunsOf(world.Captain.Name).Single();
            AssertContains("Keep the checkout working", turn.Prompt, "the order");
            AssertContains(objective.Id, turn.Prompt, "the objective the issue became");
            AssertContains("Payments cannot reproduce the checkout bug", turn.Prompt, "what arrived");
            AssertContains("Checkout problems go to the payments team first", turn.Prompt, "the pinned note");
            AssertEqual(turn.Prompt.IndexOf(EmployeeNotesSection.PromptHeading, StringComparison.Ordinal), turn.Prompt.LastIndexOf(EmployeeNotesSection.PromptHeading, StringComparison.Ordinal), "the notes are said once");
            ArmadaEvent untrusted = (await world.Db.Events.EnumerateByTypeAsync(UntrustedInputRecorder.TurnEventType, 10).ConfigureAwait(false)).First();
            AssertEqual(world.Executive.Id, untrusted.EmployeeId, "the wake is recorded as having read outside text");
            AssertEqual(wake.LineageId, untrusted.LineageId);
            AssertEqual("", String.Join("; ", turn.Calls.Where(c => c.IsError).Select(c => c.Tool + ": " + c.Text)), "every call was taken");
            AssertContains(told.Id, turn.Calls[0].Text, "its inbox");
            AssertContains(note.Id, turn.Calls[1].Text, "its notes");

            Report brief = (await world.Client.Reports.EnumerateAsync(new ReportEnumerateRequest { Kind = ReportKindEnum.Brief }).ConfigureAwait(false))!.Objects.Single();
            AssertEqual(wake.Id, brief.WakeId, "the brief answers the wake, though the call did not name it");
            AssertTrue(brief.Metrics.Any(m => m.Counted), "Armada's counted figures");
            NotificationRequest sent = await world.SentAsync(NotificationEventCatalog.BriefFiled).ConfigureAwait(false);
            AssertContains(brief.Id, sent.Body);
            AssertTrue(NotificationSigner.Verify(world.EndpointSecret, sent.Signature, sent.Body, world.Clock.GetUtcNow().ToUnixTimeSeconds()), "signed");

            Desk desk = (await world.Client.EmployeeInbox.GetDeskAsync(world.Executive.Id).ConfigureAwait(false))!;
            AssertEqual(brief.Id, desk.LastBrief?.Id, "on the desk");
            AssertTrue(desk.Wakes.Any(w => w.Id == wake.Id), "the wake too");
            // The wake ends with its report; the session is kept when the turn ends, a moment later.
            RunSession? session = null;
            await LiveServerSetup.WaitUntilAsync(async () => (session = await world.Db.RunSessions.ReadAsync(RunSessionOwnerEnum.StandingOrder, order.Id).ConfigureAwait(false)) != null, TimeoutMs).ConfigureAwait(false);
            AssertEqual(world.Captain.Id, session?.CaptainId, "the order keeps a session of its own");
            AssertTrue(world.Organization.Errors.IsEmpty, String.Join("; ", world.Organization.Errors));
            AssertTrue((await AttributionCheck.AssertAsync(world.Db).ConfigureAwait(false)).Contains("trigger_fires"), "every row says whose work it is (AG-9.1)");
        }

        private static async Task AttentionAsync(World world)
        {
            StandingOrder order = (await world.Client.StandingOrders.CreateAsync(new StandingOrderRequest { EmployeeId = world.Executive.Id, Objective = "Keep the main branch green", MinIntervalMinutes = 240 }).ConfigureAwait(false))!;
            world.Organization.Play(world.Captain.Name, run => new ScriptedCaptainScript()
                .Call("armada_submit_wake_outcome", new { outcome = "Attention", summary = "Build 41 failed", condition = "main is red" })
                .Say("Raised it."));
            await world.Client.StandingOrders.WakeAsync(order.Id).ConfigureAwait(false);
            Wake wake = await world.EndedWakeAsync(order.Id).ConfigureAwait(false);
            AssertContains("main is red", (await world.SentAsync(NotificationEventCatalog.WakeAttention).ConfigureAwait(false)).Body);

            InboxItem item = (await world.Client.Inbox.GetAsync().ConfigureAwait(false))!.Single(i => i.Kind == InboxItemKinds.WakeAttention);
            AssertEqual(wake.Id, item.EntityId, "the wake is the item");
            InboxItemDetail detail = (await world.Client.Inbox.GetItemAsync(wake.Id).ConfigureAwait(false))!;
            AssertEqual(InboxItemKinds.WakeAttention, detail.Kind);
            await world.Client.Inbox.AnswerAsync(wake.Id, new InboxAnswerRequest { Option = "resume", Reason = "the fix landed" }).ConfigureAwait(false);
            StandingOrder answered = (await world.Client.StandingOrders.GetAsync(order.Id).ConfigureAwait(false))!.Order;
            AssertFalse(answered.IsHeld, "released");
            AssertEqual(StandingOrderStateEnum.Active, answered.State);
            AssertFalse((await world.Client.Inbox.GetAsync().ConfigureAwait(false))!.Any(i => i.Kind == InboxItemKinds.WakeAttention), "answered once");
            await AssertThrowsAsync<ArmadaApiException>(() => world.Client.Inbox.AnswerAsync(wake.Id, new InboxAnswerRequest { Option = "resume" }), "a second answer").ConfigureAwait(false);
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<World, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, caseId, displayName, async (CancellationToken token) =>
            {
                string dataDirectory = TestTemp.NewDirectory("wake-story");
                DatabaseSettings database = new DatabaseSettings { Type = DatabaseTypeEnum.Sqlite, Filename = Path.Combine(dataDirectory, "armada.db") };
                SettableTimeProvider clock = new SettableTimeProvider();
                clock.Advance(DateTimeOffset.UtcNow - clock.GetUtcNow());
                using InProcessArmadaServer server = await InProcessArmadaServer.StartAsync(dataDirectory, database, s => s.Executives.ResumeSessions = true, clock).ConfigureAwait(false);
                using NotificationListener listener = new NotificationListener();
                string session = (await TestAdmin.SignInAsync(server.Server!).ConfigureAwait(false)).Session;
                using ArmadaClient client = new ArmadaClient(new ArmadaClientOptions(server.BaseUrl) { BearerToken = session });
                await body(await World.StartAsync(server, client, clock, listener).ConfigureAwait(false)).ConfigureAwait(false);
            }, tags: new[] { TestTags.EndToEnd, tag });
        }

        // One Admiral with a scripted captain, the built-in executive, a signed-in person and an endpoint for every event.
        private sealed class World
        {
            internal InProcessArmadaServer Server { get; private set; } = null!;

            internal ArmadaClient Client { get; private set; } = null!;

            internal DatabaseDriver Db { get; private set; } = null!;

            internal SettableTimeProvider Clock { get; private set; } = null!;

            internal NotificationListener Listener { get; private set; } = null!;

            internal string EndpointSecret { get; private set; } = "";

            internal ScriptedOrganization Organization { get; } = new ScriptedOrganization();

            internal Captain Captain { get; private set; } = null!;

            internal Employee Executive { get; private set; } = null!;

            internal static async Task<World> StartAsync(InProcessArmadaServer server, ArmadaClient client, SettableTimeProvider clock, NotificationListener listener)
            {
                World world = new World { Server = server, Client = client, Db = server.Server!.Components.Database, Clock = clock, Listener = listener };
                world.Organization.Install(server.Server!);
                world.Captain = await LiveServerSetup.CreateCaptainAsync(client, "story-" + Guid.NewGuid().ToString("N").Substring(0, 6)).ConfigureAwait(false);
                Conversation thread = (await client.Conversations.CreateAsync(new ConversationCreateRequest { Title = "story", CaptainId = world.Captain.Id }).ConfigureAwait(false))!;
                world.Executive = (await world.Db.Employees.ReadAsync(thread.EmployeeId!).ConfigureAwait(false))!;
                OutboundAllowedNetworksRequest allow = new OutboundAllowedNetworksRequest { Networks = new List<OutboundAllowedNetworkEntry>() };
                allow.Networks.Add(new OutboundAllowedNetworkEntry { Network = "127.0.0.1/32", Reason = "the test's listener" });
                await client.Secrets.SetAllowedNetworksAsync(allow).ConfigureAwait(false);
                NotificationEndpointWriteResult endpoint = (await client.NotificationEndpoints.CreateAsync(new NotificationEndpointRequest { Name = "story", Url = listener.Url, Events = new List<string> { "*" } }).ConfigureAwait(false))!;
                world.EndpointSecret = endpoint.SigningSecret!;
                return world;
            }

            internal async Task PostIssueAsync(TriggerWriteResult trigger)
            {
                byte[] bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new
                {
                    action = "opened",
                    repository = new { full_name = "acme/web" },
                    issue = new { number = 7, title = "Checkout breaks", body = "It breaks", html_url = "https://github.com/acme/web/issues/7", state = "open", labels = new[] { new { name = "bug" } } }
                }));
                using HttpClient sender = new HttpClient { BaseAddress = new Uri(Server.BaseUrl), Timeout = TimeSpan.FromSeconds(30) };
                using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, trigger.Trigger.WebhookPath) { Content = new ByteArrayContent(bytes) };
                request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
                request.Headers.Add(TriggerSignature.GitHubHeader, TriggerSignature.SignGitHub(trigger.SigningSecret!, bytes));
                request.Headers.Add(TriggerSignature.GitHubEventHeader, "issues");
                request.Headers.Add(TriggerSignature.GitHubDeliveryHeader, "story-1");
                using HttpResponseMessage response = await sender.SendAsync(request).ConfigureAwait(false);
                AssertEqual(202, (int)response.StatusCode, await response.Content.ReadAsStringAsync().ConfigureAwait(false));
            }

            internal async Task<Wake> EndedWakeAsync(string orderId)
            {
                Wake? wake = null;
                bool ended = await LiveServerSetup.WaitUntilAsync(async () =>
                {
                    wake = (await Client.Wakes.EnumerateAsync(new WakeEnumerateRequest { StandingOrderId = orderId }).ConfigureAwait(false))!.Objects.FirstOrDefault();
                    return wake != null && wake.State == WakeStateEnum.Ended;
                }, TimeoutMs).ConfigureAwait(false);
                AssertTrue(ended, "the wake ended: " + (wake == null ? "missing" : wake.State + " " + wake.Summary) + " " + String.Join("; ", Organization.Errors));
                return wake!;
            }

            internal async Task<NotificationRequest> SentAsync(string eventName)
            {
                NotificationRequest? request = null;
                bool sent = await LiveServerSetup.WaitUntilAsync(() =>
                {
                    request = Listener.Requests.FirstOrDefault(r => r.EventName == eventName);
                    return Task.FromResult(request != null);
                }, TimeoutMs).ConfigureAwait(false);
                AssertTrue(sent, eventName + " arrived; the listener got " + String.Join(", ", Listener.Requests.Select(r => r.EventName)));
                return request!;
            }
        }
    }
}
