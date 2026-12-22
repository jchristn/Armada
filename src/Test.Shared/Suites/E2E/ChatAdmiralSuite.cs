namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Chat;
    using Armada.Server;
    using Test.Shared.Infrastructure;
    using Test.Shared.Suites.A2A;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// E2E.ChatAdmiral (AG-16.20): a whole Admiral, its captains scripted, against a scripted chat service. A person talks to an
    /// executive in its office channel, the executive wakes once for a burst in a channel it listens to and answers there under
    /// UseChat, and a decision posted to a NeedsYou channel is denied with a click in the chat.
    /// </summary>
    public sealed class ChatAdmiralSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.ChatAdmiral";
        private const string Account = "U1";
        private const string Asks = "What is the state of the nightly build?";
        private const string Answers = "The nightly build is green.";
        private const string Reply = "I read all three. The deploy waits for the green build.";
        private const string Announcement = "Release 4 ships on Friday.";
        private static readonly string[] _Burst = { "Has anyone seen the deploy?", "It was due at noon.", "Still nothing here." };
        private static readonly Regex _MessageId = new Regex("^- (" + Constants.ChatEventIdPrefix + "[^,\\s]+),", RegexOptions.Multiline);
        private static readonly Regex _WakeId = new Regex("^Wake (\\S+):", RegexOptions.Multiline);

        /// <summary>
        /// Build the suite descriptor.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Chat against a whole Admiral", new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(SuiteId, "office", "A person writes to an executive in its office channel and the answer comes back to the thread under the executive's name", OfficeAsync, tags: new[] { TestTags.EndToEnd, TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "listening_wake", "A burst in a channel the executive listens to wakes it once, and it answers there under UseChat", ListeningAsync, tags: new[] { TestTags.EndToEnd, TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "needs_you_denied", "What an employee may not post waits as a decision, its card goes to the NeedsYou channel, and a click there denies it", DeniedAsync, tags: new[] { TestTags.EndToEnd, TestTags.Negative }),
                new TestCaseDescriptor(SuiteId, "stale_arguments_refused", "A click on a card whose proposal changed only in its arguments, with the same summary, is refused, and a click on the card drawn again counts", StaleArgumentsAsync, tags: new[] { TestTags.EndToEnd, TestTags.Negative }),
                new TestCaseDescriptor(SuiteId, "stale_card_refused", "A click on a card whose proposal changed after the card was posted is refused and the card shows the change; a click on the new card counts", StaleAsync, tags: new[] { TestTags.EndToEnd, TestTags.Negative })
            });
        }

        private static async Task OfficeAsync(CancellationToken token)
        {
            using A2AWorld world = await A2AWorld.StartAsync("chat-admiral-office").ConfigureAwait(false);
            Story story = await Story.StartAsync(world, token).ConfigureAwait(false);
            await story.LinkAsync("C1", "builds", new ChatLinkRequest { Kind = ChatLinkKindEnum.Office, Employee = world.Executive.Id }).ConfigureAwait(false);
            world.Organization.Play(world.Captain.Name, run => new ScriptedCaptainScript().Say(run.Prompt.Contains(Asks, StringComparison.Ordinal) ? Answers : "Noted."));

            story.Service.Deliver(new ChatIncoming { MessageId = "m-1", ChannelId = "C1", AccountId = Account, Text = "<@BOT> " + Asks, Mentioned = true });
            ChatOutgoing answer = await story.PostedAsync(p => p.ChannelId == "C1" && p.Text.Contains(Answers, StringComparison.Ordinal), "the answer").ConfigureAwait(false);
            AssertEqual("m-1", answer.ThreadId, "in the thread of the message");
            AssertEqual(world.Executive.Name, answer.AuthorName, "under the executive's name");

            AssertEqual(1, world.Organization.Runs.Count(r => r.Prompt.Contains(Asks, StringComparison.Ordinal)), "one turn of the executive");
        }

        private static async Task ListeningAsync(CancellationToken token)
        {
            using A2AWorld world = await A2AWorld.StartAsync("chat-admiral-listening").ConfigureAwait(false);
            Story story = await Story.StartAsync(world, token).ConfigureAwait(false);
            ChatLink channel = await story.LinkAsync("C2", "ops", new ChatLinkRequest { Kind = ChatLinkKindEnum.Office, Employee = world.Executive.Id, Listen = ChatListenEnum.Everything }).ConfigureAwait(false);
            await world.Person.Authority.GrantAsync(world.Executive.Id, new AuthorityGrantRequest { Kind = AuthorityKindEnum.UseChat, Scopes = new List<AuthorityScope> { new AuthorityScope(AuthorityScopeKindEnum.Channel, channel.Id) }, RatePerHour = 3 }).ConfigureAwait(false);
            world.Organization.Play(world.Captain.Name, run =>
            {
                if (!_Burst.All(line => run.Prompt.Contains(line, StringComparison.Ordinal))) return new ScriptedCaptainScript().Say("Noted.");
                string first = _MessageId.Match(run.Prompt).Groups[1].Value;
                string wake = _WakeId.Match(run.Prompt).Groups[1].Value;
                return new ScriptedCaptainScript().Call("post_to_chat", new { channel = channel.Id, text = Reply, replyTo = first })
                    .Call("armada_submit_wake_outcome", new { wakeId = wake, outcome = "Acted", summary = "Answered in the channel." }).Say("Answered in the channel.");
            });

            // Three messages that mention nobody: what the executive hears, not what is said to it.
            for (int i = 0; i < _Burst.Length; i++)
                story.Service.Deliver(new ChatIncoming { MessageId = "b-" + (i + 1), ChannelId = "C2", AccountId = Account, Text = _Burst[i], Mentioned = false });

            ChatOutgoing reply = await story.PostedAsync(p => p.ChannelId == "C2" && p.Text.Contains(Reply, StringComparison.Ordinal), "the executive's reply").ConfigureAwait(false);
            AssertEqual(world.Executive.Name, reply.AuthorName, "under the executive's name");
            AssertEqual("b-1", reply.ThreadId, "in the thread of the message it answers");

            List<Wake> wakes = (await world.Client.Wakes.EnumerateAsync(new WakeEnumerateRequest { Source = WakeSourceEnum.Chat, EmployeeId = world.Executive.Id }).ConfigureAwait(false))!.Objects;
            AssertEqual(1, wakes.Count, "one wake for the burst");
            AssertEqual(channel.Id, wakes[0].SourceReference, "for its channel");
            AssertTrue(await LiveServerSetup.WaitUntilAsync(async () => (await world.Client.Wakes.GetAsync(wakes[0].Id).ConfigureAwait(false))!.Outcome == WakeOutcomeEnum.Acted, A2AWorld.TimeoutMs).ConfigureAwait(false), "the wake says that it acted");
            AssertEqual(1, world.Organization.Runs.Count(r => _Burst.All(line => r.Prompt.Contains(line, StringComparison.Ordinal))), "one run read all three");
            AssertEqual(1, story.Service.Sent.Count(p => p.ChannelId == "C2"), "and nothing else was posted there");
        }

        private static async Task DeniedAsync(CancellationToken token)
        {
            using A2AWorld world = await A2AWorld.StartAsync("chat-admiral-denied").ConfigureAwait(false);
            Story story = await Story.StartAsync(world, token).ConfigureAwait(false);
            await story.LinkAsync("C1", "builds", new ChatLinkRequest { Kind = ChatLinkKindEnum.Office, Employee = world.Executive.Id }).ConfigureAwait(false);
            ChatLink announce = await story.LinkAsync("C2", "announce", new ChatLinkRequest { Kind = ChatLinkKindEnum.Office, Employee = world.Executive.Id }).ConfigureAwait(false);
            await story.LinkAsync("C3", "decisions", new ChatLinkRequest { Kind = ChatLinkKindEnum.NeedsYou, AnswerKinds = new List<string> { InboxItemKinds.Proposal } }).ConfigureAwait(false);
            world.Organization.Play(world.Captain.Name, run => run.Prompt.Contains(Announcement, StringComparison.Ordinal) && !run.Prompt.Contains("(consult", StringComparison.Ordinal)
                ? new ScriptedCaptainScript().Call("post_to_chat", new { channel = announce.Id, text = Announcement }).Say("I asked to post it.")
                : new ScriptedCaptainScript().Say("Noted."));

            // The executive may not write first in #announce, so its post waits for a person.
            story.Service.Deliver(new ChatIncoming { MessageId = "m-1", ChannelId = "C1", AccountId = Account, Text = "<@BOT> Tell #announce: " + Announcement, Mentioned = true });
            ChatOutgoing card = await story.PostedAsync(p => p.ChannelId == "C3" && p.Card != null, "the card of the decision").ConfigureAwait(false);
            AssertEqual("deny", String.Join(",", card.Card!.Options.Select(o => o.Name)), "chat can deny and never approve");

            InboxItem waiting = (await world.Person.Inbox.GetAsync().ConfigureAwait(false))!.Single(i => i.Kind == InboxItemKinds.Proposal);
            Proposal proposal = (await world.Db.Proposals.ReadAsync(Constants.DefaultTenantId, waiting.Id, token).ConfigureAwait(false))!;
            AssertEqual(ProposalStatusEnum.Pending, proposal.Status, "it waits");

            // Words are no answer; a click of the linked person is.
            story.Service.Deliver(new ChatIncoming { MessageId = "m-2", ChannelId = "C3", AccountId = Account, Text = "approve" });
            story.Service.Deliver(new ChatIncoming { Kind = ChatEventKindEnum.Action, ActionId = "click-1", ChannelId = "C3", MessageId = card.PostId, AccountId = Account, Text = ChatClick.Write(card.PostId, card.CardVersion, "deny") });
            AssertTrue(await LiveServerSetup.WaitUntilAsync(async () => (await world.Db.Proposals.ReadAsync(Constants.DefaultTenantId, proposal.Id, token).ConfigureAwait(false))!.Status == ProposalStatusEnum.Rejected, A2AWorld.TimeoutMs).ConfigureAwait(false), "denied from chat");
            AssertTrue(await LiveServerSetup.WaitUntilAsync(() => Task.FromResult(story.Service.Updated.Any(u => u.PostId == card.PostId && u.Card?.Outcome != null)), A2AWorld.TimeoutMs).ConfigureAwait(false), "the card says what became of it");
            AssertStartsWith("Deny", story.Service.Updated.Last(u => u.PostId == card.PostId).Card!.Outcome!, "who answered and how");
            AssertFalse(story.Service.Sent.Any(p => p.ChannelId == "C2"), "nothing was posted in #announce");
        }

        private static async Task StaleAsync(CancellationToken token)
        {
            using A2AWorld world = await A2AWorld.StartAsync("chat-admiral-stale").ConfigureAwait(false);
            Story story = await Story.StartAsync(world, token).ConfigureAwait(false);
            await story.LinkAsync("C1", "builds", new ChatLinkRequest { Kind = ChatLinkKindEnum.Office, Employee = world.Executive.Id }).ConfigureAwait(false);
            ChatLink announce = await story.LinkAsync("C2", "announce", new ChatLinkRequest { Kind = ChatLinkKindEnum.Office, Employee = world.Executive.Id }).ConfigureAwait(false);
            await story.LinkAsync("C3", "decisions", new ChatLinkRequest { Kind = ChatLinkKindEnum.NeedsYou, AnswerKinds = new List<string> { InboxItemKinds.Proposal } }).ConfigureAwait(false);
            world.Organization.Play(world.Captain.Name, run => run.Prompt.Contains(Announcement, StringComparison.Ordinal) && !run.Prompt.Contains("(consult", StringComparison.Ordinal)
                ? new ScriptedCaptainScript().Call("post_to_chat", new { channel = announce.Id, text = Announcement }).Say("I asked to post it.")
                : new ScriptedCaptainScript().Say("Noted."));

            story.Service.Deliver(new ChatIncoming { MessageId = "m-1", ChannelId = "C1", AccountId = Account, Text = "<@BOT> Tell #announce: " + Announcement, Mentioned = true });
            ChatOutgoing card = await story.PostedAsync(p => p.ChannelId == "C3" && p.Card != null, "the card of the decision").ConfigureAwait(false);
            InboxItem waiting = (await world.Person.Inbox.GetAsync().ConfigureAwait(false))!.Single(i => i.Kind == InboxItemKinds.Proposal);
            Proposal proposal = (await world.Db.Proposals.ReadAsync(Constants.DefaultTenantId, waiting.Id, token).ConfigureAwait(false))!;

            // The proposal changes after its card was posted, and the click comes before the card could show it.
            const string Changed = "Release 4 ships on Monday.";
            AssertTrue(await world.Db.Proposals.TryEditAsync(Constants.DefaultTenantId, proposal.Id, proposal.ArgumentsText.Replace(Announcement, Changed, StringComparison.Ordinal),
                proposal.SummaryText.Replace(Announcement, Changed, StringComparison.Ordinal) + " (changed)", token).ConfigureAwait(false), "the proposal changed");
            story.Service.Deliver(new ChatIncoming { Kind = ChatEventKindEnum.Action, ActionId = "click-stale", ChannelId = "C3", MessageId = card.PostId, AccountId = Account, Text = ChatClick.Write(card.PostId, card.CardVersion, "deny") });
            AssertTrue(await LiveServerSetup.WaitUntilAsync(() => Task.FromResult(story.Service.Sent.Any(p => p.ChannelId == "C3" && p.Card == null && p.Text.Contains("changed since you saw it", StringComparison.Ordinal))), A2AWorld.TimeoutMs).ConfigureAwait(false),
                "the click is refused (the proposal is " + (await world.Db.Proposals.ReadAsync(Constants.DefaultTenantId, proposal.Id, token).ConfigureAwait(false))!.Status + "): "
                + String.Join(" | ", story.Service.Sent.Where(p => p.ChannelId == "C3").Select(p => p.Text)) + " || updates: " + String.Join(" | ", story.Service.Updated.Where(u => u.PostId == card.PostId).Select(u => u.CardVersion + " " + u.Card?.Title + " " + u.Card?.Outcome)));
            AssertEqual(ProposalStatusEnum.Pending, (await world.Db.Proposals.ReadAsync(Constants.DefaultTenantId, proposal.Id, token).ConfigureAwait(false))!.Status, "nothing was applied");

            // The card shows the proposal as it is now, and a click on that one counts.
            AssertTrue(await LiveServerSetup.WaitUntilAsync(() => Task.FromResult(story.Service.Updated.Any(u => u.PostId == card.PostId && u.Card != null && u.Card.Outcome == null && u.Card.AnsweringUtc == null && u.Card.Title.Contains("(changed)", StringComparison.Ordinal))), A2AWorld.TimeoutMs).ConfigureAwait(false), "the card shows the change");
            ChatOutgoing shown = story.Service.Updated.Last(u => u.PostId == card.PostId && u.Card != null && u.Card.Title.Contains("(changed)", StringComparison.Ordinal));
            AssertTrue(shown.CardVersion > card.CardVersion, "as a new version of the card");
            story.Service.Deliver(new ChatIncoming { Kind = ChatEventKindEnum.Action, ActionId = "click-fresh", ChannelId = "C3", MessageId = card.PostId, AccountId = Account, Text = ChatClick.Write(card.PostId, shown.CardVersion, "deny") });
            AssertTrue(await LiveServerSetup.WaitUntilAsync(async () => (await world.Db.Proposals.ReadAsync(Constants.DefaultTenantId, proposal.Id, token).ConfigureAwait(false))!.Status == ProposalStatusEnum.Rejected, A2AWorld.TimeoutMs).ConfigureAwait(false), "the new card's click denies it");
            AssertFalse(story.Service.Sent.Any(p => p.ChannelId == "C2"), "nothing was posted in #announce");
        }

        private static async Task StaleArgumentsAsync(CancellationToken token)
        {
            using A2AWorld world = await A2AWorld.StartAsync("chat-admiral-stale-arguments").ConfigureAwait(false);
            Story story = await Story.StartAsync(world, token).ConfigureAwait(false);
            await story.LinkAsync("C1", "builds", new ChatLinkRequest { Kind = ChatLinkKindEnum.Office, Employee = world.Executive.Id }).ConfigureAwait(false);
            ChatLink announce = await story.LinkAsync("C2", "announce", new ChatLinkRequest { Kind = ChatLinkKindEnum.Office, Employee = world.Executive.Id }).ConfigureAwait(false);
            await story.LinkAsync("C3", "decisions", new ChatLinkRequest { Kind = ChatLinkKindEnum.NeedsYou, AnswerKinds = new List<string> { InboxItemKinds.Proposal } }).ConfigureAwait(false);
            world.Organization.Play(world.Captain.Name, run => run.Prompt.Contains(Announcement, StringComparison.Ordinal) && !run.Prompt.Contains("(consult", StringComparison.Ordinal)
                ? new ScriptedCaptainScript().Call("post_to_chat", new { channel = announce.Id, text = Announcement }).Say("I asked to post it.")
                : new ScriptedCaptainScript().Say("Noted."));

            story.Service.Deliver(new ChatIncoming { MessageId = "m-1", ChannelId = "C1", AccountId = Account, Text = "<@BOT> Tell #announce: " + Announcement, Mentioned = true });
            ChatOutgoing card = await story.PostedAsync(p => p.ChannelId == "C3" && p.Card != null, "the card of the decision").ConfigureAwait(false);
            InboxItem waiting = (await world.Person.Inbox.GetAsync().ConfigureAwait(false))!.Single(i => i.Kind == InboxItemKinds.Proposal);
            Proposal proposal = (await world.Db.Proposals.ReadAsync(Constants.DefaultTenantId, waiting.Id, token).ConfigureAwait(false))!;

            // Only what the proposal would do changes: the summary, and so everything the card shows, stays as it was.
            const string Changed = "Release 4 ships on Monday.";
            AssertTrue(await world.Db.Proposals.TryEditAsync(Constants.DefaultTenantId, proposal.Id, proposal.ArgumentsText.Replace(Announcement, Changed, StringComparison.Ordinal), proposal.SummaryText, token).ConfigureAwait(false), "the arguments changed");
            AssertNotEqual(proposal.ArgumentsText, (await world.Db.Proposals.ReadAsync(Constants.DefaultTenantId, proposal.Id, token).ConfigureAwait(false))!.ArgumentsText, "the arguments are not what the card was drawn from");
            story.Service.Deliver(new ChatIncoming { Kind = ChatEventKindEnum.Action, ActionId = "click-stale", ChannelId = "C3", MessageId = card.PostId, AccountId = Account, Text = ChatClick.Write(card.PostId, card.CardVersion, "deny") });
            AssertTrue(await LiveServerSetup.WaitUntilAsync(() => Task.FromResult(story.Service.Sent.Any(p => p.ChannelId == "C3" && p.Card == null && p.Text.Contains("changed since you saw it", StringComparison.Ordinal))), A2AWorld.TimeoutMs).ConfigureAwait(false),
                "the click is refused (the proposal is " + (await world.Db.Proposals.ReadAsync(Constants.DefaultTenantId, proposal.Id, token).ConfigureAwait(false))!.Status + "): "
                + String.Join(" | ", story.Service.Sent.Where(p => p.ChannelId == "C3").Select(p => p.Text)));
            AssertEqual(ProposalStatusEnum.Pending, (await world.Db.Proposals.ReadAsync(Constants.DefaultTenantId, proposal.Id, token).ConfigureAwait(false))!.Status, "nothing was applied");

            AssertTrue(await LiveServerSetup.WaitUntilAsync(() => Task.FromResult(story.Service.Updated.Any(u => u.PostId == card.PostId && u.Card != null && u.Card.Outcome == null && u.Card.AnsweringUtc == null && u.CardVersion > card.CardVersion)), A2AWorld.TimeoutMs).ConfigureAwait(false), "the card is drawn again");
            ChatOutgoing shown = story.Service.Updated.Last(u => u.PostId == card.PostId && u.Card != null && u.Card.Outcome == null && u.Card.AnsweringUtc == null);
            story.Service.Deliver(new ChatIncoming { Kind = ChatEventKindEnum.Action, ActionId = "click-fresh", ChannelId = "C3", MessageId = card.PostId, AccountId = Account, Text = ChatClick.Write(card.PostId, shown.CardVersion, "deny") });
            AssertTrue(await LiveServerSetup.WaitUntilAsync(async () => (await world.Db.Proposals.ReadAsync(Constants.DefaultTenantId, proposal.Id, token).ConfigureAwait(false))!.Status == ProposalStatusEnum.Rejected, A2AWorld.TimeoutMs).ConfigureAwait(false), "the new card's click denies it");
            AssertFalse(story.Service.Sent.Any(p => p.ChannelId == "C2"), "nothing was posted in #announce");
        }

        // One scripted service, one connection, and a linked account for the admin.
        private sealed class Story
        {
            internal ScriptedChatConnector Service { get; } = new ScriptedChatConnector();

            internal ChatConnection Connection { get; private set; } = null!;

            private A2AWorld _World = null!;

            internal static async Task<Story> StartAsync(A2AWorld world, CancellationToken token)
            {
                Story story = new Story { _World = world };
                ChatComponents chat = world.Server.Server!.Components.Chat;
                chat.Services.StandIn = story.Service;
                await world.Person.Captains.UpdateAsync(world.Captain.Id, new Captain(world.Captain.Name, AgentRuntimeEnum.ClaudeCode) { MaxConcurrency = 4 }).ConfigureAwait(false);
                story.Connection = (await world.Person.Chat.CreateConnectionAsync(new ChatConnectionRequest { Name = "acme", Provider = ChatProviderEnum.Slack, BotToken = "xoxb-scripted-admiral", AppToken = "xapp-scripted-admiral" }).ConfigureAwait(false))!;
                AssertTrue(await LiveServerSetup.WaitUntilAsync(async () => (await world.Person.Chat.GetConnectionAsync(story.Connection.Id).ConfigureAwait(false))!.State == ChatConnectionStateEnum.Connected, A2AWorld.TimeoutMs).ConfigureAwait(false), "connected");
                ChatLinkCodeResult code = (await world.Person.Chat.CreateLinkCodeAsync(story.Connection.Id).ConfigureAwait(false))!;
                await chat.People.ClaimAsync(story.Connection, Account, "dana", code.Code, null, token).ConfigureAwait(false);
                return story;
            }

            internal async Task<ChatLink> LinkAsync(string channelId, string name, ChatLinkRequest request)
            {
                Service.Channels[channelId] = new ChatChannel { Id = channelId, Name = name, AppIsIn = true };
                request.ConnectionId = Connection.Id;
                request.ChannelId = channelId;
                return (await _World.Person.Chat.CreateLinkAsync(request).ConfigureAwait(false))!;
            }

            internal async Task<ChatOutgoing> PostedAsync(Func<ChatOutgoing, bool> wanted, string what)
            {
                bool found = await LiveServerSetup.WaitUntilAsync(() => Task.FromResult(Service.Sent.Any(wanted)), A2AWorld.TimeoutMs).ConfigureAwait(false);
                string seen = String.Join(" | ", Service.Sent.Select(p => p.ChannelId + " " + p.AuthorName + ": " + p.Text)) + " || runs: " + String.Join(" | ", _World.Organization.Runs.SelectMany(r => r.Calls).Select(c => c.Tool + ": " + c.Text)) + String.Join("; ", _World.Organization.Errors);
                AssertTrue(found, what + ": " + seen);
                return Service.Sent.First(wanted);
            }
        }
    }
}
