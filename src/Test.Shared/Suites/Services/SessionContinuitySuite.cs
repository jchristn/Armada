namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Runtimes;
    using Armada.Server.Ask;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Session continuity (AG-5.13): the run_sessions store and the turn measurements, which turns may continue a session,
    /// the Claude Code flags, the short prompt of a continued turn, and the fresh turn that follows a session that cannot be
    /// continued. Stub runners only; no harness runs.
    /// </summary>
    public sealed class SessionContinuitySuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.SessionContinuity";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("store_and_marks", "A session is stored, replaced and forgotten per owner, and a turn records whether it resumed and its prompt length", TestTags.Positive, StoreAsync),
                Case("unseen_window", "Only messages after the last one the session saw are sent, and a gap in the window runs fresh", TestTags.Positive, UnseenAsync),
                Case("who_may_resume", "Only Claude Code on the Admiral's host, the same captain and the setting on continue a session", TestTags.Negative, RulesAsync),
                Case("claude_flags", "Claude Code starts a chosen session with --session-id and continues it with --resume", TestTags.Positive, FlagsAsync),
                Case("second_turn_resumes", "With the setting on, the second turn continues the first turn's session with a shorter prompt", TestTags.Positive, ResumesAsync),
                Case("turn_cost", "A turn that continues a session is charged what it added to the session's running cost", TestTags.Positive, CostAsync),
                Case("falls_back_fresh", "A session that cannot be continued runs the turn fresh with the whole prompt, in a new session", TestTags.Negative, FallsBackAsync),
                Case("missing_harbor_is_not_retried", "A turn that found no Harbor is not run again fresh, which would wait for the Harbor twice", TestTags.Negative, MissingHarborAsync),
                Case("timeout_is_not_retried", "A continued turn that ran past its deadline is not run again fresh, which could dispatch its work twice", TestTags.Negative, TimeoutAsync),
                Case("off_by_default", "With the setting off no session is chosen, and turns still record their prompt length", TestTags.Positive, OffAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Session continuity", cases);
        }

        private static async Task StoreAsync()
        {
            using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync();
            AssertNull(await db.Driver.RunSessions.ReadAsync(RunSessionOwnerEnum.Conversation, "cnv_none"));
            RunSession session = new RunSession { OwnerId = "cnv_a", TenantId = Constants.DefaultTenantId, CaptainId = "cpt_a", SessionId = Guid.NewGuid().ToString(), Turns = 1, LastSequence = 4 };
            await db.Driver.RunSessions.UpsertAsync(session);
            session.Turns = 2;
            session.LastSequence = 9;
            session.ReportedCostUsd = 0.0125;
            await db.Driver.RunSessions.UpsertAsync(session);
            RunSession stored = (await db.Driver.RunSessions.ReadAsync(RunSessionOwnerEnum.Conversation, "cnv_a"))!;
            AssertEqual(2, stored.Turns);
            AssertEqual(9L, stored.LastSequence);
            AssertEqual(0.0125, stored.ReportedCostUsd);
            AssertEqual(session.SessionId, stored.SessionId);
            AssertEqual(AgentRuntimeEnum.ClaudeCode, stored.Runtime);
            AssertNull(await db.Driver.RunSessions.ReadAsync(RunSessionOwnerEnum.StandingOrder, "cnv_a"), "owners are kept apart by kind");
            AssertTrue(await db.Driver.RunSessions.DeleteAsync(RunSessionOwnerEnum.Conversation, "cnv_a"));
            AssertFalse(await db.Driver.RunSessions.DeleteAsync(RunSessionOwnerEnum.Conversation, "cnv_a"));

            Turn turn = await db.Driver.Turns.CreateAsync(new Turn { TenantId = Constants.DefaultTenantId, UserId = "usr_session" });
            TurnSessionMark? none = await db.Driver.RunSessions.ReadTurnMarkAsync(turn.Id);
            AssertNotNull(none);
            AssertFalse(none!.Resumed);
            AssertNull(none.PromptChars);
            AssertTrue(await db.Driver.RunSessions.MarkTurnAsync(turn.Id, new TurnSessionMark { Resumed = true, PromptChars = 120 }));
            TurnSessionMark mark = (await db.Driver.RunSessions.ReadTurnMarkAsync(turn.Id))!;
            AssertTrue(mark.Resumed);
            AssertEqual(120, mark.PromptChars);
            AssertFalse(await db.Driver.RunSessions.MarkTurnAsync("trn_none", new TurnSessionMark()));
        }

        private static Task UnseenAsync()
        {
            RunSession session = new RunSession { LastSequence = 4 };
            List<ConversationMessage> window = new List<ConversationMessage> { Message(3), Message(4), Message(5), Message(6) };
            List<ConversationMessage>? unseen = AskSessionContinuity.Unseen(session, window);
            AssertEqual("5,6", String.Join(",", unseen!.Select(m => m.Sequence)));
            AssertNull(AskSessionContinuity.Unseen(session, new List<ConversationMessage> { Message(7), Message(8) }), "message 5 and 6 fell out of the window");
            AssertNull(AskSessionContinuity.Unseen(session, new List<ConversationMessage> { Message(3), Message(4) }), "nothing new");
            AssertNull(AskSessionContinuity.Unseen(new RunSession(), window), "a session that saw nothing");
            AssertEqual(1, AskSessionContinuity.Unseen(session, new List<ConversationMessage> { Message(5) })!.Count, "the next message is no gap");
            return Task.CompletedTask;
        }

        private static async Task RulesAsync()
        {
            using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync();
            LoggingModule logging = Logging();
            AskSessionContinuity sessions = new AskSessionContinuity(db.Driver, logging);
            Captain claude = new Captain("claude") { Runtime = AgentRuntimeEnum.ClaudeCode };
            Captain codex = new Captain("codex") { Runtime = AgentRuntimeEnum.Codex };
            Conversation local = new Conversation { TenantId = Constants.DefaultTenantId };
            Conversation harbor = new Conversation { TenantId = Constants.DefaultTenantId, HarborId = "hbr_x" };
            AssertTrue(AskSessionContinuity.Starts(true, local, claude));
            AssertFalse(AskSessionContinuity.Starts(false, local, claude), "setting off");
            AssertFalse(AskSessionContinuity.Starts(true, local, codex), "Codex needs its own id captured first");
            AssertFalse(AskSessionContinuity.Starts(true, harbor, claude), "a Harbor conversation");
            AssertFalse(AskSessionContinuity.Starts(true, local, new Captain("bound") { UsageCaptureHarborId = "hbr_y" }), "a captain that launches on a Harbor");

            await sessions.SaveAsync(local, claude, Guid.NewGuid().ToString(), 2, null);
            AssertNotNull(await sessions.ResumableAsync(true, local, claude));
            AssertNull(await sessions.ResumableAsync(false, local, claude), "setting off");
            Captain other = new Captain("other") { Runtime = AgentRuntimeEnum.ClaudeCode };
            AssertNull(await sessions.ResumableAsync(true, local, other), "another captain");
            AssertNull(await db.Driver.RunSessions.ReadAsync(RunSessionOwnerEnum.Conversation, local.Id), "and the session is forgotten");
        }

        private static Task FlagsAsync()
        {
            InspectableClaude runtime = new InspectableClaude(Logging());
            List<string> plain = runtime.Args();
            AssertFalse(plain.Contains("--session-id") || plain.Contains("--resume"), "no session unless Armada chose one");
            string id = Guid.NewGuid().ToString();
            runtime.SessionId = id;
            List<string> start = runtime.Args();
            AssertEqual(id, start[start.IndexOf("--session-id") + 1]);
            AssertFalse(start.Contains("--resume"));
            runtime.ResumeSession = true;
            List<string> resume = runtime.Args();
            AssertEqual(id, resume[resume.IndexOf("--resume") + 1]);
            AssertFalse(resume.Contains("--session-id"));
            AssertTrue(runtime.SupportsResume);
            return Task.CompletedTask;
        }

        private static async Task CostAsync()
        {
            RunSession known = new RunSession { ReportedCostUsd = 0.5 };
            AssertEqual(0.7, AskSessionContinuity.TurnCost(null, 0.7), "a fresh turn");
            AssertNull(AskSessionContinuity.TurnCost(known, null), "nothing reported");
            AssertNull(AskSessionContinuity.TurnCost(new RunSession(), 0.7), "the last total is not known");
            AssertEqual(0.2, AskSessionContinuity.TurnCost(known, 0.2), "a harness that counts again");

            using AskTestHarness h = await AskTestHarness.CreateAsync();
            h.Settings.Executives.ResumeSessions = true;
            AuthContext owner = AskTestHarness.User("usr_cost");
            Captain captain = await h.Db.Driver.Captains.CreateAsync(new Captain("captain-cost") { TenantId = Constants.DefaultTenantId });
            Conversation thread = await h.Threads.CreateConversationAsync(owner, new ConversationCreateRequest { CaptainId = captain.Id });
            foreach (double total in new[] { 0.25, 0.375, 0.5 })
            {
                h.Runner.CostUsd = total;
                await h.Turns.SendMessageAsync(owner, thread.Id, new ConversationMessageSendRequest { Content = "Question at " + total });
                await WaitAsync(h, thread.Id);
            }

            List<ConversationMessage> messages = (await h.Db.Driver.ConversationMessages.EnumerateAsync(thread.TenantId!, thread.Id, null, 20)).Messages;
            AssertEqual("0.25,0.125,0.125", String.Join(",", messages.Where(m => m.Metrics?.CostUsd != null).OrderBy(m => m.Sequence).Select(m => m.Metrics!.CostUsd!.Value.ToString(System.Globalization.CultureInfo.InvariantCulture))));
            AssertEqual(0.5, (await h.Db.Driver.RunSessions.ReadAsync(RunSessionOwnerEnum.Conversation, thread.Id))!.ReportedCostUsd);
        }

        private static async Task ResumesAsync()
        {
            using AskTestHarness h = await AskTestHarness.CreateAsync();
            h.Settings.Executives.ResumeSessions = true;
            List<Launch> launches = Record(h);
            AuthContext owner = AskTestHarness.User("usr_resume");
            Captain captain = await h.Db.Driver.Captains.CreateAsync(new Captain("captain-resume") { TenantId = Constants.DefaultTenantId });
            Conversation thread = await h.Threads.CreateConversationAsync(owner, new ConversationCreateRequest { CaptainId = captain.Id });

            AssertEqual(202, (await h.Turns.SendMessageAsync(owner, thread.Id, new ConversationMessageSendRequest { Content = "First question" })).StatusCode);
            await WaitAsync(h, thread.Id);
            AssertEqual(202, (await h.Turns.SendMessageAsync(owner, thread.Id, new ConversationMessageSendRequest { Content = "Second question" })).StatusCode);
            await WaitAsync(h, thread.Id);

            AssertEqual(2, launches.Count);
            AssertFalse(launches[0].Resume, "the first turn starts the session");
            AssertTrue(Guid.TryParse(launches[0].SessionId, out Guid _), "a session id Armada chose");
            AssertTrue(launches[1].Resume, "the second turn continues it");
            AssertEqual(launches[0].SessionId, launches[1].SessionId);
            AssertContains("Second question", launches[1].Prompt);
            AssertContains("read it again now", launches[1].Prompt, "what earlier turns read may be out of date");
            AssertFalse(launches[1].Prompt.Contains("First question", StringComparison.Ordinal), "the session holds the history");
            AssertTrue(launches[1].Prompt.Length < launches[0].Prompt.Length / 2, "shorter: " + launches[1].Prompt.Length + " of " + launches[0].Prompt.Length);

            RunSession session = (await h.Db.Driver.RunSessions.ReadAsync(RunSessionOwnerEnum.Conversation, thread.Id))!;
            AssertEqual(2, session.Turns);
            List<Turn> turns = await TurnsAsync(h, thread.Id);
            AssertEqual(2, turns.Count);
            TurnSessionMark first = (await h.Db.Driver.RunSessions.ReadTurnMarkAsync(turns[0].Id))!;
            TurnSessionMark second = (await h.Db.Driver.RunSessions.ReadTurnMarkAsync(turns[1].Id))!;
            AssertFalse(first.Resumed);
            AssertTrue(second.Resumed);
            AssertEqual(launches[1].Prompt.Length, second.PromptChars);
        }

        private static async Task FallsBackAsync()
        {
            using AskTestHarness h = await AskTestHarness.CreateAsync();
            h.Settings.Executives.ResumeSessions = true;
            List<Launch> launches = Record(h, resumeFails: true);
            AuthContext owner = AskTestHarness.User("usr_fallback");
            Captain captain = await h.Db.Driver.Captains.CreateAsync(new Captain("captain-fallback") { TenantId = Constants.DefaultTenantId });
            Conversation thread = await h.Threads.CreateConversationAsync(owner, new ConversationCreateRequest { CaptainId = captain.Id });

            await h.Turns.SendMessageAsync(owner, thread.Id, new ConversationMessageSendRequest { Content = "First question" });
            await WaitAsync(h, thread.Id);
            await h.Turns.SendMessageAsync(owner, thread.Id, new ConversationMessageSendRequest { Content = "Second question" });
            await WaitAsync(h, thread.Id);

            AssertEqual(3, launches.Count, "first, the failed resume, and the fresh run");
            AssertTrue(launches[1].Resume);
            AssertFalse(launches[2].Resume);
            AssertContains("First question", launches[2].Prompt, "the fresh run has the whole history");
            AssertTrue(launches[2].SessionId != launches[1].SessionId, "in a new session");
            ConversationMessagePage page = (await h.Threads.EnumerateMessagesAsync(owner, thread.Id, null))!;
            AssertEqual(ConversationMessageRoleEnum.Assistant, page.Messages.Last().Role, "the turn still answered");
            RunSession session = (await h.Db.Driver.RunSessions.ReadAsync(RunSessionOwnerEnum.Conversation, thread.Id))!;
            AssertEqual(launches[2].SessionId, session.SessionId);
            AssertEqual(1, session.Turns);
        }

        private static async Task MissingHarborAsync()
        {
            using AskTestHarness h = await AskTestHarness.CreateAsync();
            h.Settings.Executives.ResumeSessions = true;
            h.Runner.ErrorCode = CaptainChatErrorCodeEnum.HarborRequired;
            List<Launch> launches = Record(h, resumeFails: true);
            AuthContext owner = AskTestHarness.User("usr_no_harbor");
            Captain captain = await h.Db.Driver.Captains.CreateAsync(new Captain("captain-no-harbor") { TenantId = Constants.DefaultTenantId });
            Conversation thread = await h.Threads.CreateConversationAsync(owner, new ConversationCreateRequest { CaptainId = captain.Id });

            await h.Turns.SendMessageAsync(owner, thread.Id, new ConversationMessageSendRequest { Content = "First question" });
            await WaitAsync(h, thread.Id);
            await h.Turns.SendMessageAsync(owner, thread.Id, new ConversationMessageSendRequest { Content = "Second question" });
            await WaitAsync(h, thread.Id);

            AssertEqual(2, launches.Count, "the first turn and one try of the second");
            AssertTrue(launches[1].Resume, "the second turn tried to continue the session");
            ConversationMessagePage page = (await h.Threads.EnumerateMessagesAsync(owner, thread.Id, null))!;
            AssertEqual(ConversationMessageKindEnum.Error, page.Messages.Last().Kind, "the refusal is reported");
        }

        private static async Task TimeoutAsync()
        {
            using AskTestHarness h = await AskTestHarness.CreateAsync();
            h.Settings.Executives.ResumeSessions = true;
            h.Runner.TimesOut = true;
            List<Launch> launches = Record(h, resumeFails: true);
            AuthContext owner = AskTestHarness.User("usr_timeout_resume");
            Captain captain = await h.Db.Driver.Captains.CreateAsync(new Captain("captain-timeout") { TenantId = Constants.DefaultTenantId });
            Conversation thread = await h.Threads.CreateConversationAsync(owner, new ConversationCreateRequest { CaptainId = captain.Id });

            await h.Turns.SendMessageAsync(owner, thread.Id, new ConversationMessageSendRequest { Content = "First question" });
            await WaitAsync(h, thread.Id);
            await h.Turns.SendMessageAsync(owner, thread.Id, new ConversationMessageSendRequest { Content = "Dispatch the batch" });
            await WaitAsync(h, thread.Id);

            AssertEqual(2, launches.Count, "the first turn and one try of the second, even with no tool calls reported");
            AssertTrue(launches[1].Resume, "the second turn tried to continue the session");
            ConversationMessagePage page = (await h.Threads.EnumerateMessagesAsync(owner, thread.Id, null))!;
            AssertEqual(ConversationMessageKindEnum.Error, page.Messages.Last().Kind, "the timeout is reported");
        }

        private static async Task OffAsync()
        {
            using AskTestHarness h = await AskTestHarness.CreateAsync();
            List<Launch> launches = Record(h);
            AuthContext owner = AskTestHarness.User("usr_off");
            Captain captain = await h.Db.Driver.Captains.CreateAsync(new Captain("captain-off") { TenantId = Constants.DefaultTenantId });
            Conversation thread = await h.Threads.CreateConversationAsync(owner, new ConversationCreateRequest { CaptainId = captain.Id });
            await h.Turns.SendMessageAsync(owner, thread.Id, new ConversationMessageSendRequest { Content = "Question" });
            await WaitAsync(h, thread.Id);
            AssertNull(launches.Single().SessionId);
            AssertNull(await h.Db.Driver.RunSessions.ReadAsync(RunSessionOwnerEnum.Conversation, thread.Id));
            Turn turn = (await TurnsAsync(h, thread.Id)).Single();
            AssertEqual(launches[0].Prompt.Length, (await h.Db.Driver.RunSessions.ReadTurnMarkAsync(turn.Id))!.PromptChars);
        }

        private static List<Launch> Record(AskTestHarness h, bool resumeFails = false)
        {
            List<Launch> launches = new List<Launch>();
            h.Runner.BeforeGate = options =>
            {
                lock (launches) launches.Add(new Launch { Prompt = options.Prompt, SessionId = options.SessionId, Resume = options.ResumeSession });
                h.Runner.Error = resumeFails && options.ResumeSession ? "No conversation found with session ID: " + options.SessionId : null;
            };
            return launches;
        }

        private static async Task<List<Turn>> TurnsAsync(AskTestHarness h, string conversationId)
        {
            List<Turn> all = await h.Db.Driver.Turns.EnumerateByStateAsync(TurnStateEnum.Finished, 1000);
            return all.Where(t => t.ConversationId == conversationId).OrderBy(t => t.CreatedUtc).ThenBy(t => t.Id, StringComparer.Ordinal).ToList();
        }

        private static async Task WaitAsync(AskTestHarness h, string conversationId)
        {
            AssertTrue(await AskTestHarness.WaitUntilAsync(() => Task.FromResult(h.Turns.ActiveTurnId(conversationId) == null), 10000), "turn finished");
            await Task.Delay(50);
        }

        private static ConversationMessage Message(int sequence)
        {
            return new ConversationMessage { Sequence = sequence, Role = ConversationMessageRoleEnum.User, ContentText = "m" + sequence };
        }

        private static LoggingModule Logging()
        {
            LoggingModule logging = LocalLogging.Create();
            return logging;
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, ct => body(), new List<string> { tag });
        }

        private sealed class Launch
        {
            internal string Prompt { get; set; } = "";

            internal string? SessionId { get; set; }

            internal bool Resume { get; set; }
        }

        private sealed class InspectableClaude : ClaudeCodeRuntime
        {
            internal InspectableClaude(LoggingModule logging) : base(logging)
            {
            }

            internal List<string> Args() => BuildArguments(Path.GetTempPath(), "p", null, null, null);
        }
    }
}
