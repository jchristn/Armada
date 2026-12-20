namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Ask;
    using Armada.Core.Services.Authority;
    using Armada.Core.Services.Chat;
    using Armada.Core.Settings;
    using Armada.Server;
    using Armada.Server.Ask;
    using Armada.Server.Mcp.Tools;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-16.10: what waits in Needs You as cards in a chat, and answers with their buttons.
    /// </summary>
    public sealed class ChatCardsSuite : IArmadaTestSuite
    {
        /// <summary>Suite id.</summary>
        public const string SuiteId = "Services.ChatCards";

        private const string _Admin = "UADMIN";
        private const string _Member = "UMEMBER";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("off_by_default", "A new link shows what waits and lets nobody answer it, and an admin can name only kinds that chat may answer", TestTags.Positive, DefaultsAsync),
                Case("once", "A click of a linked person who may answer counts once, and the card says who answered", TestTags.Positive, OnceAsync),
                Case("who", "An account that is not linked, a person the link does not name and one without the right change nothing", TestTags.Negative, WhoAsync),
                Case("person_only", "A click for an option that stays with a signed-in person, or of a kind that was taken back, runs nothing", TestTags.Negative, PersonOnlyAsync),
                Case("words", "Words are no answer, whatever they say", TestTags.Negative, WordsAsync),
                Case("answered_elsewhere", "An item answered in Armada settles its card, one put aside keeps it, and one that waits again gets another", TestTags.Positive, ElsewhereAsync),
                Case("moved", "A click on an old version, or on an item that moved meanwhile, is told so and applies nothing", TestTags.Negative, MovedAsync),
                Case("direct", "In direct messages each person sees only what waits for them", TestTags.Positive, DirectAsync),
                Case("what_is_shown", "A card shows no secret, no detail in a channel of summaries, and nothing that waited before the link", TestTags.Negative, ShownAsync),
                Case("pace", "A channel gets at most five new cards in any 15 seconds, however often a pass runs (O-30)", TestTags.Negative, PaceAsync),
                Case("freeze", "A freeze holds cards, their changes and clicks", TestTags.Negative, FreezeAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Decisions in chat (AG-16.10)", cases);
        }

        private static async Task DefaultsAsync(Rig rig)
        {
            ChatLink link = await rig.LinkAsync();
            AssertEqual(0, link.AnswerKinds.Count);
            await rig.FailedAsync("broke");
            await rig.TickAsync();
            ChatCard card = rig.Chat.Service.Sent.Single().Card!;
            AssertEqual(0, card.Options.Count);
            AssertEqual("https://armada.example/dashboard", card.Url!.Substring(0, 32));
            AssertContains("Answer it in Armada.", String.Join("|", card.Facts));
            foreach (string kind in new[] { InboxItemKinds.ReleaseApproval, InboxItemKinds.ModelAlert, "none" })
                await AssertThrowsAsync<ArgumentException>(() => rig.Chat.Links.UpdateAsync(rig.Chat.Fx.Admin, link.Id, new ChatLinkRequest { AnswerKinds = new List<string> { kind } }));
            await AssertThrowsAsync<ArgumentException>(() => rig.Chat.OfficeAsync(rig.Connection, "C7", r => r.AnswerKinds = new List<string> { InboxItemKinds.Failed }));
            foreach (InboxKind kind in InboxKindCatalog.All)
                AssertTrue(InboxKindCatalog.ForChat(kind).All(o => !o.PersonOnly && !o.NeedsElevation), kind.Name);
            AssertEqual("cli_permission,deployment_approval,failed,landing_failed,proposal,review,wake_attention", String.Join(",", InboxKindCatalog.All.Where(k => InboxKindCatalog.ForChat(k).Count > 0).Select(k => k.Name).OrderBy(n => n, StringComparer.Ordinal)), "docs/CHAT.md and the clients list these");
            string models = File.ReadAllText(Path.Combine(DashboardSource.RepoRoot(), "sdk/typescript/src/types/models.ts"));
            string guide = File.ReadAllText(Path.Combine(DashboardSource.RepoRoot(), "docs/CHAT.md"));
            string listed = models.Split('\n').Single(l => l.StartsWith("export const CHAT_ANSWER_KINDS", StringComparison.Ordinal));
            foreach (InboxKind kind in InboxKindCatalog.All)
            {
                AssertEqual(InboxKindCatalog.ForChat(kind).Count > 0, listed.Contains("'" + kind.Name + "'", StringComparison.Ordinal), "CHAT_ANSWER_KINDS: " + kind.Name);
                AssertEqual(InboxKindCatalog.ForChat(kind).Count > 0, guide.Contains("\n| `" + kind.Name + "` | ", StringComparison.Ordinal), "docs/CHAT.md: " + kind.Name);
            }

            link = await rig.Chat.Links.UpdateAsync(rig.Chat.Fx.Admin, link.Id, new ChatLinkRequest { AnswerKinds = new List<string> { InboxItemKinds.Failed } });
            AssertEqual(InboxItemKinds.Failed, (await rig.Chat.Db.ChatLinks.ReadAsync(link.TenantId, link.Id))!.AnswerKinds.Single());
            await rig.TickAsync();
            AssertEqual("restart:Restart", String.Join(",", rig.Chat.Service.Updated.Single().Card!.Options.Select(o => o.Name + ":" + o.Label)), "the card gets its button");
            await AssertThrowsAsync<ArgumentException>(() => rig.Chat.Links.UpdateAsync(rig.Chat.Fx.Admin, link.Id, new ChatLinkRequest { HasOutsidePeople = true }));
        }

        private static async Task OnceAsync(Rig rig)
        {
            await rig.LinkAsync(InboxItemKinds.Failed);
            Mission mission = await rig.FailedAsync("broke");
            await rig.TickAsync();
            await rig.ClickAsync("1", _Admin, "restart");
            await rig.ClickAsync("1", _Admin, "restart");
            await rig.ClickAsync("2", _Admin, "restart");
            AssertEqual(mission.Id + " by " + rig.Chat.Fx.Admin.UserId, rig.Ran.Single());
            ChatCard card = rig.Chat.Service.Updated.Last().Card!;
            AssertEqual(0, card.Options.Count);
            AssertStartsWith("Restart: ", card.Outcome!);
            AssertContains(" in Slack, ", card.Outcome!);
            AssertFalse(rig.Post.CardOpen);
            AssertContains("Nothing is left to answer here.", rig.Chat.Service.Sent.Last().Text, "the second click is told");
            AssertEqual(0, await rig.Cards.PassAsync());
        }

        private static async Task WhoAsync(Rig rig)
        {
            ChatLink link = await rig.LinkAsync(InboxItemKinds.Failed);
            await rig.FailedAsync("broke");
            await rig.TickAsync();
            await rig.ClickAsync("1", "UNOBODY", "restart");
            AssertEqual(ChatIntake.LinkFirst, rig.Chat.Service.Sent.Last().Text);
            await rig.ClickAsync("2", _Member, "restart");
            AssertEqual(0, rig.Ran.Count, "a member does not see another's mission");
            AssertTrue(rig.Post.CardOpen && rig.Post.Card!.AnsweringUtc == null, "the card still asks");
            AssertEqual(ChatCards.NotYours, rig.Chat.Service.Sent.Last().Text);
            await rig.Chat.Links.UpdateAsync(rig.Chat.Fx.Admin, link.Id, new ChatLinkRequest { Posters = ChatPostersEnum.NamedPeople, UserIds = new List<string> { rig.Chat.Fx.Employees.UserA.UserId! } });
            await rig.ClickAsync("3", _Admin, "restart");
            AssertEqual(ChatIntake.NotNamed, rig.Chat.Service.Sent.Last().Text);
            AssertEqual(0, rig.Ran.Count);
        }

        private static async Task PersonOnlyAsync(Rig rig)
        {
            ChatLink link = await rig.LinkAsync(InboxItemKinds.Review);
            Mission mission = await rig.Chat.Db.Missions.CreateAsync(new Mission("Look") { TenantId = EmployeeFixture.TenantA, UserId = rig.Chat.Fx.Admin.UserId, Status = MissionStatusEnum.Review });
            await rig.TickAsync();
            AssertEqual("deny", String.Join(",", rig.Post.Card!.Options.Select(o => o.Name)), "an approval stays with a signed-in person");
            await rig.ClickAsync("1", _Admin, "approve");
            AssertEqual(0, rig.Ran.Count);
            AssertContains("This is decided in Armada, under Needs You. https://armada.example/", rig.Chat.Service.Sent.Last().Text);
            ChatPost shown = rig.Post;
            await rig.Chat.Links.UpdateAsync(rig.Chat.Fx.Admin, link.Id, new ChatLinkRequest { AnswerKinds = new List<string>() });
            await rig.ClickAsync("2", _Admin, "deny", shown.CardVersion);
            AssertEqual(0, rig.Ran.Count, "taken back before the card changed");
            AssertEqual(MissionStatusEnum.Review, (await rig.Chat.Db.Missions.ReadAsync(mission.Id))!.Status);
        }

        private static async Task WordsAsync(Rig rig)
        {
            await rig.LinkAsync(InboxItemKinds.Failed);
            await rig.FailedAsync("broke");
            await rig.TickAsync();
            foreach (string text in new[] { "restart", "yes, approve it", ChatClick.Write(rig.Post.Id, rig.Post.CardVersion, "restart") })
                await rig.Chat.Intake.AcceptAsync(rig.Connection, ChatRig.Says("m" + text.Length, text, _Admin, thread: rig.Post.ProviderMessageId));
            await rig.SettleAsync();
            AssertEqual(0, rig.Ran.Count);
            AssertEqual(1, rig.Chat.Service.Sent.Count(m => m.Text == ChatCards.OnlyButtons), "said once a day");
            AssertNull(await rig.Chat.Intake.AcceptAsync(rig.Connection, new ChatIncoming { Kind = ChatEventKindEnum.Action, ActionId = "x", ChannelId = "C2", AccountId = _Admin, Text = ChatClick.Write(rig.Post.Id, 1, "restart") }), "from another channel");
            AssertNull(await rig.Chat.Intake.AcceptAsync(rig.Connection, new ChatIncoming { Kind = ChatEventKindEnum.Action, ActionId = "y", ChannelId = "C1", AccountId = _Admin, Text = "armada|chp_none|1|restart" }), "no card of Armada");
        }

        private static async Task ElsewhereAsync(Rig rig)
        {
            await rig.LinkAsync(InboxItemKinds.Failed);
            Mission mission = await rig.FailedAsync("broke");
            await rig.TickAsync();
            await rig.Chat.Db.InboxSnoozes.SetAsync(new InboxSnooze { TenantId = mission.TenantId!, UserId = rig.Chat.Fx.Admin.UserId!, EntityId = mission.Id, Kind = InboxItemKinds.Failed, CreatedUtc = DateTime.UtcNow, UntilUtc = DateTime.UtcNow.AddHours(1) });
            await rig.TickAsync();
            AssertTrue(rig.Post.CardOpen, "put aside by one person only");
            await rig.Chat.Db.InboxSnoozes.DeleteAsync(rig.Chat.Fx.Admin.UserId!, mission.Id, InboxItemKinds.Failed);
            await rig.StatusAsync(mission.Id, MissionStatusEnum.Pending);
            await rig.TickAsync();
            AssertFalse(rig.Post.CardOpen);
            AssertTrue(rig.Chat.Service.Updated.Last().Card!.Outcome!.Length > 10, "the channel says what became of it");
            AssertEqual(0, rig.Chat.Service.Updated.Last().Card!.Options.Count);
            await rig.StatusAsync(mission.Id, MissionStatusEnum.Failed);
            await rig.TickAsync();
            AssertEqual(2, rig.Chat.Service.Sent.Count(m => m.Card != null), "it waits again");
            AssertEqual(0, await rig.Cards.PassAsync(), "and is not posted twice");
        }

        private static async Task MovedAsync(Rig rig)
        {
            await rig.LinkAsync(InboxItemKinds.Failed);
            Mission mission = await rig.FailedAsync("broke");
            await rig.TickAsync();
            int seen = rig.Post.CardVersion;
            Mission stored = (await rig.Chat.Db.Missions.ReadAsync(mission.Id))!;
            stored.Title = "Another title";
            await rig.Chat.Db.Missions.UpdateAsync(stored);
            await rig.TickAsync();
            AssertContains("Another title", rig.Chat.Service.Updated.Last().Card!.Title);
            await rig.ClickAsync("1", _Admin, "restart", seen);
            AssertContains("changed since you saw it", rig.Chat.Service.Sent.Last().Text);
            await rig.StatusAsync(mission.Id, MissionStatusEnum.Pending);
            await rig.ClickAsync("2", _Admin, "restart");
            AssertEqual(0, rig.Ran.Count);
            AssertTrue(rig.Chat.Service.Sent.Last().Text.Length > 0);
            await rig.TickAsync();
            AssertFalse(rig.Post.CardOpen);
        }

        private static async Task PaceAsync(Rig rig)
        {
            await rig.LinkAsync();
            for (int i = 0; i < 12; i++) await rig.FailedAsync("broke " + i);
            AssertEqual(ChatCards.MaxNewInWindow, await rig.Cards.PassAsync(), "the first pass");
            rig.Chat.Time.Advance(TimeSpan.FromSeconds(5));
            AssertEqual(0, await rig.Cards.PassAsync(), "a pass five seconds later");
            rig.Chat.Time.Advance(TimeSpan.FromSeconds(5));
            AssertEqual(0, await rig.Cards.PassAsync(), "a pass ten seconds later");
            rig.Chat.Time.Advance(TimeSpan.FromSeconds(5));
            AssertEqual(ChatCards.MaxNewInWindow, await rig.Cards.PassAsync(), "fifteen seconds later");
            rig.Chat.Time.Advance(TimeSpan.FromSeconds(15));
            AssertEqual(2, await rig.Cards.PassAsync(), "and the rest");
        }

        private static async Task DirectAsync(Rig rig)
        {
            await rig.Chat.Links.CreateAsync(rig.Chat.Fx.Admin, new ChatLinkRequest { ConnectionId = rig.Connection.Id, ChannelId = ChatLink.Direct, Kind = ChatLinkKindEnum.NeedsYou, AnswerKinds = new List<string> { InboxItemKinds.Failed } });
            await rig.FailedAsync("admins");
            Mission own = await rig.Chat.Db.Missions.CreateAsync(new Mission("members") { TenantId = EmployeeFixture.TenantA, UserId = rig.Chat.Fx.Employees.UserA.UserId, Status = MissionStatusEnum.Failed });
            await rig.TickAsync();
            AssertEqual(0, rig.Chat.Service.Sent.Count, "no direct conversation is known yet");
            await rig.SaysDirectAsync(_Member, "DM");
            await rig.TickAsync();
            AssertEqual("DM", String.Join(",", rig.Chat.Service.Sent.Where(m => m.Card != null).Select(m => m.ChannelId)));
            AssertEqual(own.Id, rig.Chat.Service.Sent.Last(m => m.Card != null).Card!.ItemId);
            await rig.SaysDirectAsync(_Admin, "DA");
            await rig.TickAsync();
            AssertTrue(rig.Chat.Service.Sent.Where(m => m.Card != null && m.ChannelId == "DM").All(m => m.Card!.ItemId == own.Id), "another's item stays with its person");
            AssertTrue(rig.Chat.Service.Sent.Any(m => m.Card != null && m.ChannelId == "DA"));
        }

        private static async Task ShownAsync(Rig rig)
        {
            await rig.FailedAsync("older");
            rig.Chat.Time.Advance(TimeSpan.FromHours(1));
            ChatLink link = await rig.LinkAsync();
            link.CreatedUtc = DateTime.UtcNow.AddSeconds(1);
            await Task.Delay(1500);
            Mission mission = new Mission("Key ghp_" + new string('a', 36)) { TenantId = EmployeeFixture.TenantA, UserId = rig.Chat.Fx.Admin.UserId, Status = MissionStatusEnum.Failed, FailureReason = "the detail" };
            await rig.Chat.Db.Missions.CreateAsync(mission);
            await rig.TickAsync();
            ChatOutgoing sent = rig.Chat.Service.Sent.Single(m => m.Card!.ItemId == mission.Id);
            AssertFalse(sent.Card!.Title.Contains("aaaaaa", StringComparison.Ordinal), sent.Card.Title);
            AssertNull(sent.Card.Detail);
            await rig.Chat.Links.UpdateAsync(rig.Chat.Fx.Admin, link.Id, new ChatLinkRequest { Show = ChatShowEnum.Full });
            await rig.TickAsync();
            AssertContains("the detail", rig.Chat.Service.Updated.Last(m => m.Card!.ItemId == mission.Id).Card!.Detail!);
        }

        private static async Task FreezeAsync(Rig rig)
        {
            await rig.LinkAsync(InboxItemKinds.Failed);
            Mission mission = await rig.FailedAsync("broke");
            await rig.TickAsync();
            rig.Chat.Freezes.Hold = new FreezeHold { Reason = "stop" };
            await rig.ClickAsync("1", _Admin, "restart");
            AssertEqual(0, rig.Ran.Count, "nothing is heard");
            await rig.StatusAsync(mission.Id, MissionStatusEnum.Pending);
            await rig.TickAsync();
            AssertEqual(0, rig.Chat.Service.Updated.Count, "and nothing is changed in the channel");
            rig.Chat.Freezes.Hold = null;
            rig.Chat.Time.Advance(TimeSpan.FromMinutes(10));
            await rig.TickAsync();
            AssertNotNull(rig.Chat.Service.Updated.Last().Card!.Outcome);
            AssertEqual(0, rig.Ran.Count);
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<Rig, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async _ =>
            {
                await using Rig rig = await Rig.CreateAsync().ConfigureAwait(false);
                await body(rig).ConfigureAwait(false);
            }, tags: new List<string> { tag });
        }

        private sealed class Rig : IAsyncDisposable
        {
            internal ChatRig Chat { get; private init; } = null!;

            internal ChatCards Cards { get; private set; } = null!;

            internal ChatConnection Connection { get; private set; } = null!;

            internal List<string> Ran { get; } = new List<string>();

            // The last card that was posted, as it is stored.
            internal ChatPost Post => Chat.Db.ChatPosts.EnumerateByStateAsync(Connection.Id, ChatPostStateEnum.Sent, 100).GetAwaiter().GetResult().Last(p => p.Card != null);

            internal static async Task<Rig> CreateAsync()
            {
                Rig rig = new Rig { Chat = new ChatRig(await AuthorityFixture.CreateAsync().ConfigureAwait(false)) };
                ChatRig chat = rig.Chat;
                ArmadaSettings settings = new ArmadaSettings();
                AskActionService actions = new AskActionService(chat.Db, new ConversationService(chat.Db, settings, chat.Logging), settings, chat.Logging);
                foreach (string tool in new[] { "restart_mission", "deny_mission_review", "approve_mission_review" })
                {
                    actions.WrapTool(tool, async arguments =>
                    {
                        ToolMission request = System.Text.Json.JsonSerializer.Deserialize<ToolMission>(arguments!.Value.GetRawText(), new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
                        rig.Ran.Add(request.MissionId + " by " + McpToolHelpers.ResolveCallerContext().UserId);
                        await rig.StatusAsync(request.MissionId, MissionStatusEnum.Pending).ConfigureAwait(false);
                        return (object)new { Done = true };
                    });
                }

                rig.Cards = new ChatCards(chat.Db, new InboxService(chat.Db, chat.Logging, settings), new InboxAnswers(chat.Db, actions, chat.Logging), chat.People, chat.Outbox, chat.Intake, () => "https://armada.example/", chat.Time, chat.Logging);
                chat.Intake.Handlers[ChatLinkKindEnum.NeedsYou] = rig.Cards;
                rig.Connection = await chat.SlackAsync().ConfigureAwait(false);
                await chat.LinkPersonAsync(rig.Connection, chat.Fx.Admin, _Admin).ConfigureAwait(false);
                await chat.LinkPersonAsync(rig.Connection, chat.Fx.Employees.UserA, _Member).ConfigureAwait(false);
                return rig;
            }

            internal Task<ChatLink> LinkAsync(params string[] answerKinds)
            {
                return Chat.Links.CreateAsync(Chat.Fx.Admin, new ChatLinkRequest { ConnectionId = Connection.Id, ChannelId = "C1", Kind = ChatLinkKindEnum.NeedsYou, AnswerKinds = answerKinds.Length == 0 ? null : answerKinds.ToList() });
            }

            internal Task<Mission> FailedAsync(string title)
            {
                return Chat.Db.Missions.CreateAsync(new Mission(title) { TenantId = EmployeeFixture.TenantA, UserId = Chat.Fx.Admin.UserId, Status = MissionStatusEnum.Failed });
            }

            internal async Task StatusAsync(string missionId, MissionStatusEnum status)
            {
                Mission mission = (await Chat.Db.Missions.ReadAsync(missionId).ConfigureAwait(false))!;
                mission.Status = status;
                await Chat.Db.Missions.UpdateAsync(mission).ConfigureAwait(false);
            }

            internal async Task TickAsync()
            {
                await Cards.PassAsync().ConfigureAwait(false);
                await SettleAsync().ConfigureAwait(false);
            }

            // Every post and every change of a card, each channel at its pace.
            internal async Task SettleAsync()
            {
                await Chat.Intake.ProcessAsync(Connection).ConfigureAwait(false);
                for (int i = 0; i < 8; i++)
                {
                    Chat.Time.Advance(TimeSpan.FromSeconds(2));
                    await Chat.Outbox.PumpAsync(Connection, Chat.Service).ConfigureAwait(false);
                }
            }

            internal async Task ClickAsync(string id, string account, string option, int? version = null)
            {
                ChatPost post = Post;
                await Chat.Intake.AcceptAsync(Connection, new ChatIncoming { Kind = ChatEventKindEnum.Action, ActionId = id, ChannelId = post.ChannelId, MessageId = post.ProviderMessageId!, AccountId = account, Text = ChatClick.Write(post.Id, version ?? post.CardVersion, option) }).ConfigureAwait(false);
                await SettleAsync().ConfigureAwait(false);
            }

            internal async Task SaysDirectAsync(string account, string channel)
            {
                await Chat.Intake.AcceptAsync(Connection, new ChatIncoming { MessageId = "d" + account, ChannelId = channel, AccountId = account, Text = "hello", IsDirect = true }).ConfigureAwait(false);
                await SettleAsync().ConfigureAwait(false);
            }

            public async ValueTask DisposeAsync()
            {
                Cards.Dispose();
                await Chat.DisposeAsync().ConfigureAwait(false);
            }

            private sealed class ToolMission
            {
                public string MissionId { get; set; } = String.Empty;
            }
        }
    }
}
