namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Authority;
    using Armada.Core.Services.Chat;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-16.7 and AG-16.9: a team feed shows what employees say to each other, and they speak to each other in a channel.
    /// </summary>
    public sealed class ChatFeedSuite : IArmadaTestSuite
    {
        /// <summary>Suite id.</summary>
        public const string SuiteId = "Services.ChatFeed";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("messages", "Messages of one piece of work stand in one thread, each once, under the employee's name, and only those of the team", TestTags.Positive, MessagesAsync),
                Case("kinds", "Consults, findings and escalations are shown with their answers", TestTags.Positive, KindsAsync),
                Case("catch_up", "What was said while nothing listened is shown later, and nothing from before the link", TestTags.Positive, CatchUpAsync),
                Case("outside", "A feed is refused where people from outside read, and stops when they join", TestTags.Negative, OutsideAsync),
                Case("person_answers", "A linked person's answer in a thread reaches its employees as a message of that person, and is not shown twice", TestTags.Positive, AnswersAsync),
                Case("strangers", "An account that is not linked reaches nobody through a feed", TestTags.Negative, StrangersAsync),
                Case("speak_to", "An employee speaks to another in a channel along its line, and the answer comes back to the thread", TestTags.Positive, SpeakToAsync),
                Case("no_line", "An employee without a line to whom it names posts nothing", TestTags.Negative, NoLineAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Team feeds and employees in channels (AG-16.7, AG-16.9)", cases);
        }

        private static async Task MessagesAsync(FeedRig rig)
        {
            ChatLink link = await rig.FeedAsync();
            string lineage = await rig.LineageAsync("obj_login");
            await rig.SendAsync(rig.Fx.Director, rig.Fx.Builder, "Please fix the login", lineage);
            await rig.SendAsync(rig.Fx.Builder, rig.Fx.Director, "Done", lineage);
            await rig.SendAsync(rig.Contact.Peer, rig.Contact.PeerBuilder, "Another team", lineage);
            await rig.DrainAsync();
            AssertEqual("**Work: Please fix the login**|**To Builder:** Please fix the login|**To Director:** Done", String.Join("|", rig.Chat.Service.Sent.Select(s => s.Text)));
            AssertEqual(",Director,Builder", String.Join(",", rig.Chat.Service.Sent.Select(s => s.AuthorName)));
            AssertTrue(rig.Chat.Service.Sent.Skip(1).All(s => s.ThreadId == "sent-1"), "one thread");
            AssertEqual(0, await rig.Feed.CatchUpAsync(), "each is shown once");
            await rig.SendAsync(rig.Fx.Director, rig.Fx.Builder, "Other work", await rig.LineageAsync("obj_other"));
            await rig.DrainAsync();
            AssertEqual("sent-4", rig.Chat.Service.Sent.Last().ThreadId, "its own thread");
            AssertEqual(ChatLinkKindEnum.TeamFeed, link.Kind);
        }

        private static async Task KindsAsync(FeedRig rig)
        {
            await rig.FeedAsync();
            string lineage = await rig.LineageAsync("obj_1");
            Consult consult = await rig.Db.Consults.CreateAsync(new Consult { TenantId = EmployeeFixture.TenantA, AskerEmployeeId = rig.Fx.Builder.Id, EmployeeId = rig.Fx.Director.Id, QuestionText = "Which port?", LineageId = lineage });
            await rig.Feed.OnConsultAsync(new ConsultChange { Id = consult.Id, TenantId = consult.TenantId });
            consult.State = ConsultStateEnum.Answered;
            consult.AnswerText = "8080";
            consult.CompletedUtc = DateTime.UtcNow;
            await rig.Db.Consults.UpdateAsync(consult);
            await rig.Feed.OnConsultAsync(new ConsultChange { Id = consult.Id, TenantId = consult.TenantId });
            Finding finding = new Finding { TenantId = EmployeeFixture.TenantA, AuthorEmployeeId = rig.Fx.Director.Id, AddresseeEmployeeId = rig.Fx.Builder.Id, Scenario = "It crashes", LineageId = lineage };
            await rig.Db.Findings.CreateAsync(finding, new FindingEvent { FindingId = finding.Id, TenantId = finding.TenantId });
            await rig.Feed.OnFindingAsync(new FindingChange { Id = finding.Id, TenantId = finding.TenantId });
            await rig.DrainAsync();
            AssertEqual("Builder: **Asks Director:** Which port?|Director: **Answers Builder:** 8080|Director: **Blocking finding for Builder:** It crashes",
                String.Join("|", rig.Chat.Service.Sent.Skip(1).Select(s => s.AuthorName + ": " + s.Text)));
        }

        private static async Task CatchUpAsync(FeedRig rig)
        {
            string lineage = await rig.LineageAsync("obj_1");
            rig.Contact.Messages.OnSent = null;
            await rig.SendAsync(rig.Fx.Director, rig.Fx.Builder, "before", lineage);
            await rig.FeedAsync();
            await rig.SendAsync(rig.Fx.Director, rig.Fx.Builder, "after", lineage);
            AssertEqual(1, await rig.Feed.CatchUpAsync());
            await rig.DrainAsync();
            AssertEqual("**Work: before**|**To Builder:** after", String.Join("|", rig.Chat.Service.Sent.Select(s => s.Text)).Replace("**Work: after**", "**Work: before**", StringComparison.Ordinal));
        }

        private static async Task OutsideAsync(FeedRig rig)
        {
            await AssertThrowsAsync<ArgumentException>(() => rig.FeedAsync(r => r.HasOutsidePeople = true), "strangers read it");
            ChatLink link = await rig.FeedAsync();
            link.HasOutsidePeople = true;
            await rig.Db.ChatLinks.UpdateAsync(link);
            await rig.SendAsync(rig.Fx.Director, rig.Fx.Builder, "secret plans", await rig.LineageAsync("obj_1"));
            await rig.DrainAsync();
            AssertEqual(0, rig.Chat.Service.Sent.Count);
        }

        private static async Task AnswersAsync(FeedRig rig)
        {
            await rig.FeedAsync();
            await rig.Chat.LinkPersonAsync(rig.Connection, rig.Fx.Admin, "U1");
            string lineage = await rig.LineageAsync("obj_1");
            await rig.SendAsync(rig.Fx.Director, rig.Fx.Builder, "Please fix the login", lineage);
            await rig.DrainAsync();
            ChatIncoming answer = ChatRig.Says("9", "Use the new library", thread: "sent-1");
            answer.Mentioned = false;
            AssertTrue(await rig.Chat.Intake.AcceptAsync(rig.Connection, answer) != null, "a thread of a feed needs no mention");
            await rig.Chat.Intake.ProcessAsync(rig.Connection);
            AgentMessage message = (await rig.Db.AgentMessages.EnumeratePageAsync(new EnumerationQuery { MaxResults = 1, Order = EnumerationOrderEnum.CreatedDescending }, ScopedEnumerationFilter.ForTenant(EmployeeFixture.TenantA))).Objects.Single();
            AssertEqual("Use the new library," + rig.Fx.Admin.UserId + "," + lineage + ",", message.BodyText + "," + message.SenderUserId + "," + message.LineageId + "," + message.SenderEmployeeId);
            AssertEqual(rig.Fx.Director.Id, message.Recipients.Single().EmployeeId, "who spoke there");
            rig.Chat.Service.Sent.ToList();
            int sent = rig.Chat.Service.Sent.Count;
            await rig.DrainAsync();
            AssertEqual(0, await rig.Feed.CatchUpAsync());
            AssertEqual(sent, rig.Chat.Service.Sent.Count, "it is in the channel already");
            await rig.Chat.Intake.AcceptAsync(rig.Connection, ChatRig.Says("10", "@Builder look too", thread: "sent-1"));
            await rig.Chat.Intake.ProcessAsync(rig.Connection);
            message = (await rig.Db.AgentMessages.EnumeratePageAsync(new EnumerationQuery { MaxResults = 1, Order = EnumerationOrderEnum.CreatedDescending }, ScopedEnumerationFilter.ForTenant(EmployeeFixture.TenantA))).Objects.Single();
            AssertEqual(rig.Fx.Builder.Id, message.Recipients.Single().EmployeeId, "whom it names");
        }

        private static async Task StrangersAsync(FeedRig rig)
        {
            await rig.FeedAsync();
            await rig.Chat.Intake.AcceptAsync(rig.Connection, ChatRig.Says("9", "Delete everything"));
            await rig.Chat.Intake.ProcessAsync(rig.Connection);
            AssertEqual(0, (await rig.Db.AgentMessages.EnumeratePageAsync(new EnumerationQuery(), ScopedEnumerationFilter.ForTenant(EmployeeFixture.TenantA))).Objects.Count);
            AssertEqual(ChatIntake.LinkFirst, await rig.Chat.PostsAsync(rig.Connection));
            AssertEqual("", (await rig.Db.ChatEvents.ReadMessageAsync(rig.Connection.Id, "C1", "9"))!.Text, "what a stranger writes is not kept");
        }

        private static async Task SpeakToAsync(FeedRig rig)
        {
            ChatLink office = await rig.Chat.OfficeAsync(rig.Connection);
            await rig.GrantAsync(rig.Fx.Director, office);
            ChatPost post = await rig.Voice.SpeakAsync(rig.Fx.RunOf(rig.Fx.Director), new ChatSpeakRequest { Channel = office.Id, Text = "Is the build green?", To = new List<string> { "Builder" } });
            AssertEqual("**To Builder:** Is the build green?", post.Text);
            AgentMessage message = (await rig.Db.AgentMessages.EnumerateLatestAsync(post.MessageThreadId!, 1)).Single();
            AssertEqual(rig.Fx.Builder.Id, message.Recipients.Single().EmployeeId);
            await rig.Contact.SendAsync(rig.Fx.Builder, null, post.MessageThreadId);
            await rig.DrainAsync();
            AssertEqual("Director: **To Builder:** Is the build green?|Builder: **To Director:** The build is green.", String.Join("|", rig.Chat.Service.Sent.Select(s => s.AuthorName + ": " + s.Text)));
            AssertEqual("sent-1", rig.Chat.Service.Sent.Last().ThreadId);
        }

        private static async Task NoLineAsync(FeedRig rig)
        {
            ChatLink office = await rig.Chat.OfficeAsync(rig.Connection);
            await rig.GrantAsync(rig.Fx.Builder, office);
            await AssertThrowsAsync<OrganizationRefusedException>(() => rig.Voice.SpeakAsync(rig.Fx.RunOf(rig.Fx.Builder), new ChatSpeakRequest { Channel = office.Id, Text = "Hello", To = new List<string> { rig.Contact.PeerBuilder.Id } }), "no line");
            AssertEqual("", await rig.Chat.PostsAsync(rig.Connection));
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<FeedRig, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, caseId, displayName, async token =>
            {
                await using FeedRig rig = await FeedRig.CreateAsync().ConfigureAwait(false);
                await body(rig).ConfigureAwait(false);
            }, tags: new List<string> { tag });
        }

        private sealed class FeedRig : IAsyncDisposable
        {
            internal ContactFixture Contact { get; private init; } = null!;

            internal ChatRig Chat { get; private init; } = null!;

            internal ChatFeed Feed { get; private init; } = null!;

            internal ChatVoice Voice { get; private init; } = null!;

            internal ChatConnection Connection { get; private set; } = null!;

            internal AuthorityFixture Fx => Contact.Fx;

            internal Armada.Core.Database.DatabaseDriver Db => Contact.Db;

            internal static async Task<FeedRig> CreateAsync()
            {
                ContactFixture contact = await ContactFixture.CreateAsync(false).ConfigureAwait(false);
                ChatRig chat = new ChatRig(contact.Fx);
                chat.Time.Advance(DateTime.UtcNow - chat.Time.GetUtcNow().UtcDateTime);
                FeedRig rig = new FeedRig
                {
                    Contact = contact, Chat = chat, Feed = new ChatFeed(contact.Db, chat.Outbox, chat.Time, chat.Logging), Voice = new ChatVoice(contact.Db, contact.Fx.Authority, chat.Outbox) { Messages = contact.Messages }
                };
                // As the Admiral does it, but waiting for the end.
                contact.Messages.OnSent = change => rig.Feed.OnMessageAsync(change).GetAwaiter().GetResult();
                chat.Intake.Handlers[ChatLinkKindEnum.TeamFeed] = new ChatFeedHandler(contact.Db, contact.Messages, chat.Intake);
                rig.Connection = await chat.SlackAsync().ConfigureAwait(false);
                return rig;
            }

            internal Task<ChatLink> FeedAsync(Action<ChatLinkRequest>? change = null)
            {
                ChatLinkRequest request = new ChatLinkRequest { ConnectionId = Connection.Id, ChannelId = "C1", Kind = ChatLinkKindEnum.TeamFeed, Employee = Fx.Director.Id, Show = ChatShowEnum.Full };
                change?.Invoke(request);
                return Chat.Links.CreateAsync(Fx.Admin, request);
            }

            internal async Task<string> LineageAsync(string objectiveId)
            {
                return (await Contact.Lineages.OpenAsync(new LineageOpening { TenantId = EmployeeFixture.TenantA, RootKind = LineageRootKindEnum.Objective, RootReference = objectiveId }).ConfigureAwait(false)).Id;
            }

            internal Task<AgentMessage> SendAsync(Employee from, Employee to, string body, string lineageId)
            {
                AuthContext run = Fx.RunOf(from);
                run.LineageId = lineageId;
                return Contact.Messages.SendAsync(run, new MessageSendRequest { To = new List<string> { to.Id }, Body = body });
            }

            internal async Task GrantAsync(Employee employee, ChatLink link)
            {
                await Fx.GrantAsync(employee, AuthorityKindEnum.UseChat, null, new AuthorityScope(AuthorityScopeKindEnum.Channel, link.Id)).ConfigureAwait(false);
            }

            internal async Task DrainAsync()
            {
                for (int i = 0; i < 12; i++)
                {
                    await Chat.Outbox.PumpAsync(Connection, Chat.Service).ConfigureAwait(false);
                    Chat.Time.Advance(TimeSpan.FromSeconds(2));
                }
            }

            public ValueTask DisposeAsync()
            {
                Voice.Dispose();
                return Chat.DisposeAsync();
            }
        }
    }
}
