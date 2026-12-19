namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Server.Ask;
    using Test.Shared.Infrastructure;
    using Test.Shared.Infrastructure.CrashPoints;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// What becomes of a turn when the Admiral stops under it. Each crash case freezes a turn at one of its transitions, as
    /// a dead process would, starts a second coordinator on the same database and checks what it finds.
    /// </summary>
    public sealed class TurnRecoverySuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.TurnRecovery";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("table_covers_every_state", "TurnRecoveryTable has one row for every state, and no row runs a turn again", () =>
            {
                foreach (TurnStateEnum state in Enum.GetValues<TurnStateEnum>())
                {
                    AssertEqual(1, TurnRecoveryTable.Rules.Count(r => r.State == state), "rows of " + state);
                    TurnRecoveryRule rule = TurnRecoveryTable.For(state);
                    if (TurnStateMachine.IsEnd(state)) AssertNull(rule.MoveTo, state + " is an end and stays");
                    else AssertEqual(TurnStateEnum.Interrupted, rule.MoveTo, state + " is interrupted");
                }

                return Task.CompletedTask;
            }));

            cases.Add(CaseAsync("transitions_are_checked", "An ended turn never moves, and only the dispatcher's claim makes a turn run", async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                AuthContext owner = AskTestHarness.User(Constants.DefaultUserId);
                Conversation thread = await NewThreadAsync(h, owner).ConfigureAwait(false);
                Turn turn = await RunTokenFixture.StartTurnAsync(h.Db.Driver, owner.TenantId!, owner.UserId!, thread.Id).ConfigureAwait(false);
                AssertEqual(TurnStateEnum.Running, turn.State);
                AssertNotNull(turn.StartedUtc, "start time");
                AssertFalse(await h.Db.Driver.Turns.TryClaimAsync(turn.Id, turn.CaptainId!, 32, 64).ConfigureAwait(false), "a running turn is not claimed twice");
                AssertFalse(await h.Db.Driver.Turns.TryTransitionAsync(turn.Id, TurnStateEnum.Queued, TurnStateEnum.Cancelled, null).ConfigureAwait(false), "the state it is expected in must be the state it is in");

                TurnService turns = new TurnService(h.Db.Driver, h.Logging);
                AssertTrue(await turns.EndAsync(turn.Id, TurnStateEnum.Finished, null).ConfigureAwait(false), "running to finished");
                AssertFalse(await turns.EndAsync(turn.Id, TurnStateEnum.Interrupted, "x").ConfigureAwait(false), "a finished turn stays finished");
                AssertEqual(TurnStateEnum.Finished, (await h.Db.Driver.Turns.ReadAsync(turn.Id).ConfigureAwait(false))!.State);
                await AssertThrowsAsync<InvalidOperationException>(() => h.Db.Driver.Turns.TryTransitionAsync(turn.Id, TurnStateEnum.Queued, TurnStateEnum.Running, null)).ConfigureAwait(false);
                await AssertThrowsAsync<InvalidOperationException>(() => h.Db.Driver.Turns.TryTransitionAsync(turn.Id, TurnStateEnum.Finished, TurnStateEnum.Queued, null)).ConfigureAwait(false);
            }));

            cases.Add(CaseAsync("crash_while_queued", "Stopped with the turn queued", () => CrashAsync(CrashPointNames.TurnQueued, TurnStateEnum.Queued, true)));
            cases.Add(CaseAsync("crash_once_admitted", "Stopped as the turn was admitted", () => CrashAsync(CrashPointNames.TurnAdmitted, TurnStateEnum.Running, true)));
            cases.Add(CaseAsync("crash_with_items_delivered", "Stopped with the messages handed to the turn and no place for the reply", () => CrashAsync(CrashPointNames.InboxItemsDelivered, TurnStateEnum.Running, false)));
            cases.Add(CaseAsync("crash_with_token_minted", "Stopped with the run token minted", () => CrashAsync(CrashPointNames.TurnTokenMinted, TurnStateEnum.Running, false)));
            cases.Add(CaseAsync("crash_with_reply_stored", "Stopped with the reply stored and the turn still running", () => CrashAsync(CrashPointNames.TurnReplyStored, TurnStateEnum.Running, false)));
            cases.Add(CaseAsync("crash_with_items_done", "Stopped with the messages disposed of and the turn still running", () => CrashAsync(CrashPointNames.InboxItemsDone, TurnStateEnum.Running, false)));

            cases.Add(CaseAsync("crash_before_the_message", "Stopped with the inbox item stored and its message not: the item is dropped, and the next message is answered", async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                AuthContext owner = AskTestHarness.User(Constants.DefaultUserId);
                Conversation thread = await CrashSendAsync(h, owner, CrashPointNames.InboxItemFiled).ConfigureAwait(false);
                AskTurnCoordinator after = Restart(h);
                AssertEqual(0, await after.RecoverAsync().ConfigureAwait(false), "no turn existed");
                AssertEqual(0, await after.ResumeAsync().ConfigureAwait(false), "nothing to answer");
                AssertEqual(0, await h.PendingAsync(thread.Id).ConfigureAwait(false));
                AssertContains("User: again", await AnswerAsync(h, after, owner, thread, "again").ConfigureAwait(false));
            }));

            cases.Add(CaseAsync("crash_before_the_turn", "Stopped with the message stored and no turn: the next start answers it once", async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                AuthContext owner = AskTestHarness.User(Constants.DefaultUserId);
                Conversation thread = await CrashSendAsync(h, owner, CrashPointNames.InboxMessageStored).ConfigureAwait(false);
                AskTurnCoordinator after = Restart(h);
                AssertEqual(0, await after.RecoverAsync().ConfigureAwait(false), "no turn existed");
                AssertContains("User: hello", await ResumeAsync(h, after, thread).ConfigureAwait(false));
                AssertEqual(0, await after.ResumeAsync().ConfigureAwait(false), "answered once");
            }));

            cases.Add(CaseAsync("crash_with_a_note_filed", "Stopped with a note stored and no turn: the next start tells the executive", async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                AuthContext owner = AskTestHarness.User(Constants.DefaultUserId);
                Conversation thread = await NewThreadAsync(h, owner).ConfigureAwait(false);
                await CrashWakeAsync(h, thread, CrashPointNames.InboxItemFiled).ConfigureAwait(false);
                AskTurnCoordinator after = Restart(h);
                AssertEqual(0, await after.RecoverAsync().ConfigureAwait(false), "no turn existed");
                AssertContains("Armada: the note", await ResumeAsync(h, after, thread).ConfigureAwait(false));
            }));

            cases.Add(CaseAsync("a_note_is_tried_three_times", "A turn that nobody's message started is written again after a restart, and given up after three deliveries", async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                AuthContext owner = AskTestHarness.User(Constants.DefaultUserId);
                Conversation thread = await NewThreadAsync(h, owner).ConfigureAwait(false);
                await CrashWakeAsync(h, thread, CrashPointNames.TurnTokenMinted).ConfigureAwait(false);
                for (int delivery = 2; delivery <= OfficeQueue.MaxDeliveries; delivery++)
                {
                    AskTurnCoordinator next = Restart(h);
                    AssertEqual(1, await next.RecoverAsync().ConfigureAwait(false));
                    AssertEqual(TurnRecoveryTable.RetriedExplanation, (await h.Threads.ReadRecentMessagesAsync(thread, 1).ConfigureAwait(false)).Single().ContentText);
                    CrashPointInjector injector = new CrashPointInjector(CrashPointNames.TurnTokenMinted);
                    using (CrashPoints.Install(injector))
                    {
                        AssertEqual(1, await next.ResumeAsync().ConfigureAwait(false), "delivery " + delivery);
                        await injector.FiredTask.WaitAsync(TimeSpan.FromSeconds(30)).ConfigureAwait(false);
                    }
                }

                AskTurnCoordinator last = Restart(h);
                AssertEqual(1, await last.RecoverAsync().ConfigureAwait(false));
                AssertEqual(0, await last.ResumeAsync().ConfigureAwait(false), "given up");
                AssertEqual(0, h.Runner.Calls.Count, "no model ran");
            }));

            cases.Add(CaseAsync("next_turn_is_told_the_acts", "The next turn is told which acts the interrupted one made, until a turn that was told has finished", async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                AuthContext owner = AskTestHarness.User(Constants.DefaultUserId);
                Conversation thread = await NewThreadAsync(h, owner).ConfigureAwait(false);
                h.Runner.BeforeGate = _ => h.CallAsync("dispatch", "{\"title\":\"cut off work\"}", owner, thread.Id).GetAwaiter().GetResult();
                string cut;
                CrashPointInjector injector = new CrashPointInjector(CrashPointNames.TurnReplyStored);
                using (CrashPoints.Install(injector))
                {
                    await h.Turns.SendMessageAsync(owner, thread.Id, new ConversationMessageSendRequest { Content = "dispatch it" }).ConfigureAwait(false);
                    await injector.FiredTask.WaitAsync(TimeSpan.FromSeconds(30)).ConfigureAwait(false);
                    cut = h.Turns.ActiveTurnId(thread.Id)!;
                }

                h.Runner.BeforeGate = null;
                AskTurnCoordinator after = Restart(h);
                AssertEqual(1, await after.RecoverAsync().ConfigureAwait(false), "one turn settled");
                h.Runner.Error = "the model failed";
                string failed = await AnswerAsync(h, after, owner, thread, "one").ConfigureAwait(false);
                AssertContains(cut, failed, "the next turn is told which turn was cut off");
                AssertContains("dispatch: ", failed, "and what it had done");
                h.Runner.Error = null;
                AssertContains(cut, await AnswerAsync(h, after, owner, thread, "two").ConfigureAwait(false), "told again, because the turn that was told failed");
                AssertFalse((await AnswerAsync(h, after, owner, thread, "three").ConfigureAwait(false)).Contains(cut, StringComparison.Ordinal), "told once");
            }));

            cases.Add(CaseAsync("another_conversation_is_not_told", "A turn in another conversation hears nothing of it", async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                AuthContext owner = AskTestHarness.User(Constants.DefaultUserId);
                Conversation thread = await NewThreadAsync(h, owner).ConfigureAwait(false);
                Conversation other = await NewThreadAsync(h, owner).ConfigureAwait(false);
                await RunTokenFixture.StartTurnAsync(h.Db.Driver, owner.TenantId!, owner.UserId!, thread.Id).ConfigureAwait(false);
                AssertEqual(1, await h.Turns.RecoverAsync().ConfigureAwait(false));
                AssertFalse((await AnswerAsync(h, h.Turns, owner, other, "hello").ConfigureAwait(false)).Contains("cut off", StringComparison.Ordinal), "not told");
                AssertContains("had made no changes", await AnswerAsync(h, h.Turns, owner, thread, "hello").ConfigureAwait(false), "its own conversation is told");
            }));

            cases.Add(CaseAsync("retention_removes_old_runs", "Expired run tokens and old ended turns are pruned; an open turn stays", async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                AuthContext owner = AskTestHarness.User(Constants.DefaultUserId);
                Conversation thread = await NewThreadAsync(h, owner).ConfigureAwait(false);
                Turn ended = await RunTokenFixture.StartTurnAsync(h.Db.Driver, owner.TenantId!, owner.UserId!, thread.Id).ConfigureAwait(false);
                await new RunTokenService(h.Db.Driver, h.Logging).MintForTurnAsync(ended, TimeSpan.FromMinutes(1)).ConfigureAwait(false);
                await new TurnService(h.Db.Driver, h.Logging).EndAsync(ended.Id, TurnStateEnum.Finished, null).ConfigureAwait(false);
                Turn open = await RunTokenFixture.StartTurnAsync(h.Db.Driver, owner.TenantId!, owner.UserId!, thread.Id).ConfigureAwait(false);
                DateTime later = DateTime.UtcNow.AddDays(h.Settings.DataRetentionDays + 2);
                await h.Db.Driver.EmployeeInbox.AddSpeakerAsync(ended.Id, owner.UserId!).ConfigureAwait(false);
                AssertEqual(0, await h.Db.Driver.Turns.DeleteEndedAsync(DateTime.UtcNow.AddDays(-1)).ConfigureAwait(false), "nothing is old yet");
                AssertEqual(1, await h.Db.Driver.RunTokens.DeleteExpiredAsync(later).ConfigureAwait(false), "the token");
                AssertEqual(1, await h.Db.Driver.Turns.DeleteEndedAsync(later).ConfigureAwait(false), "the ended turn");
                AssertNull(await h.Db.Driver.Turns.ReadAsync(ended.Id).ConfigureAwait(false));
                AssertEqual(0, (await h.Db.Driver.EmployeeInbox.EnumerateSpeakersAsync(ended.Id).ConfigureAwait(false)).Count, "its speakers go with it");
                AssertNotNull(await h.Db.Driver.Turns.ReadAsync(open.Id).ConfigureAwait(false));
            }));

            cases.Add(CaseAsync("end_is_stored_once_the_database_is_back", "A turn whose end could not be stored is ended when the database answers again, and its slot is given back", async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                AuthContext owner = AskTestHarness.User(Constants.DefaultUserId);
                Conversation thread = await NewThreadAsync(h, owner).ConfigureAwait(false);
                Turn turn = await RunTokenFixture.StartTurnAsync(h.Db.Driver, owner.TenantId!, owner.UserId!, thread.Id).ConfigureAwait(false);
                TurnService turns = new TurnService(h.Db.Driver, h.Logging) { EndRetryDelay = TimeSpan.FromMilliseconds(50) };
                TaskCompletionSource freed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                await RunSqlAsync(h.Db, "ALTER TABLE turns RENAME TO turns_away;").ConfigureAwait(false);
                turns.EndLater(turn.Id, TurnStateEnum.Failed, "the model failed", () => freed.TrySetResult());
                await Task.Delay(200).ConfigureAwait(false);
                AssertFalse(freed.Task.IsCompleted, "the slot is held while the row says that the turn runs");
                await RunSqlAsync(h.Db, "ALTER TABLE turns_away RENAME TO turns;").ConfigureAwait(false);
                await freed.Task.WaitAsync(TimeSpan.FromSeconds(20)).ConfigureAwait(false);
                AssertEqual(TurnStateEnum.Failed, (await h.Db.Driver.Turns.ReadAsync(turn.Id).ConfigureAwait(false))!.State);
            }));

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "Turn recovery", cases: cases);
        }

        #endregion

        #region Private-Methods

        private static async Task RunSqlAsync(TestDatabase database, string sql)
        {
            using System.Data.Common.DbConnection connection = database.Driver is Armada.Core.Database.Sqlite.SqliteDatabaseDriver ? new Microsoft.Data.Sqlite.SqliteConnection(database.ConnectionString) : new Npgsql.NpgsqlConnection(database.ConnectionString);
            await connection.OpenAsync().ConfigureAwait(false);
            using System.Data.Common.DbCommand command = connection.CreateCommand();
            command.CommandText = sql;
            await command.ExecuteNonQueryAsync().ConfigureAwait(false);
        }

        private static async Task<Conversation> CrashSendAsync(AskTestHarness h, AuthContext owner, string crashPoint)
        {
            Conversation thread = await NewThreadAsync(h, owner).ConfigureAwait(false);
            CrashPointInjector injector = new CrashPointInjector(crashPoint);
            using (CrashPoints.Install(injector))
            {
                _ = Task.Run(() => h.Turns.SendMessageAsync(owner, thread.Id, new ConversationMessageSendRequest { Content = "hello" }));
                await injector.FiredTask.WaitAsync(TimeSpan.FromSeconds(30)).ConfigureAwait(false);
            }

            return thread;
        }

        private static async Task CrashWakeAsync(AskTestHarness h, Conversation thread, string crashPoint)
        {
            CrashPointInjector injector = new CrashPointInjector(crashPoint);
            using (CrashPoints.Install(injector))
            {
                _ = Task.Run(() => new ExecutiveWaker(h.Turns).WakeAsync(thread.Id, "the note"));
                await injector.FiredTask.WaitAsync(TimeSpan.FromSeconds(30)).ConfigureAwait(false);
            }
        }

        // Start what waits and return the prompt of the one turn that ran for it.
        private static async Task<string> ResumeAsync(AskTestHarness h, AskTurnCoordinator after, Conversation thread)
        {
            int before = h.Runner.Calls.Count;
            AssertEqual(1, await after.ResumeAsync().ConfigureAwait(false), "one turn started");
            AssertTrue(await AskTestHarness.WaitUntilAsync(() => Task.FromResult(h.Runner.Calls.Count > before && after.ActiveTurnId(thread.Id) == null), 30000).ConfigureAwait(false), "the turn ended");
            AssertEqual(before + 1, h.Runner.Calls.Count);
            AssertEqual(0, await h.PendingAsync(thread.Id).ConfigureAwait(false), "nothing waits");
            return h.Runner.Calls.Last().Prompt;
        }

        private static async Task CrashAsync(string crashPoint, TurnStateEnum found, bool answeredAgain)
        {
            using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
            AuthContext owner = AskTestHarness.User(Constants.DefaultUserId);
            Conversation thread = await CrashSendAsync(h, owner, crashPoint).ConfigureAwait(false);

            string id = h.Turns.ActiveTurnId(thread.Id)!;
            Turn before = (await h.Db.Driver.Turns.ReadAsync(id).ConfigureAwait(false))!;
            AssertEqual(found, before.State, "the state it was left in");
            int runs = h.Runner.Calls.Count;
            string? runToken = h.Runner.Calls.LastOrDefault()?.McpSessionToken;

            AskTurnCoordinator after = Restart(h);
            AssertEqual(1, await after.RecoverAsync().ConfigureAwait(false), "one turn settled");
            Turn settled = (await h.Db.Driver.Turns.ReadAsync(id).ConfigureAwait(false))!;
            AssertEqual(TurnStateEnum.Interrupted, settled.State);
            AssertNotNull(settled.EndedUtc, "end time");
            AssertEqual(0, (await h.Db.Driver.Turns.CountRunningByCaptainAsync().ConfigureAwait(false)).Count, "its slot is free");
            if (runToken != null)
                AssertEqual(RunTokenResolution.RunEndedCode, (await new RunTokenService(h.Db.Driver, h.Logging).ResolveAsync(runToken).ConfigureAwait(false)).Code, "its token stopped");

            bool told = found == TurnStateEnum.Running;
            if (answeredAgain)
            {
                // The turn had seen nothing, so another one answers and nobody has to ask again.
                string answered = await ResumeAsync(h, after, thread).ConfigureAwait(false);
                AssertContains("User: hello", answered);
                AssertEqual(told, answered.Contains(id, StringComparison.Ordinal), "a turn that had started is told of");
                AssertEqual("Done.", (await h.Threads.ReadRecentMessagesAsync(thread, 10).ConfigureAwait(false)).Single(m => m.Role != ConversationMessageRoleEnum.User).ContentText);
                return;
            }

            List<ConversationMessage> messages = await h.Threads.ReadRecentMessagesAsync(thread, 10).ConfigureAwait(false);
            AssertEqual(2, messages.Count, "the question and one answer to it");
            ConversationMessage answer = messages.Single(m => m.Role != ConversationMessageRoleEnum.User);
            if (runs > 0) AssertEqual("Done.", answer.ContentText, "a reply that was stored stays");
            else AssertEqual(TurnRecoveryTable.For(found).Explanation, answer.ContentText, "the conversation says what happened");

            AssertEqual(0, await after.RecoverAsync().ConfigureAwait(false), "nothing left for a second restart");
            AssertEqual(0, await after.ResumeAsync().ConfigureAwait(false), "a message that a turn had begun to answer is not given to another");
            AssertEqual(2, (await h.Threads.ReadRecentMessagesAsync(thread, 10).ConfigureAwait(false)).Count, "and nothing said twice");
            await Task.Delay(200).ConfigureAwait(false);
            AssertEqual(runs, h.Runner.Calls.Count, "the turn is never run again");
            AssertTrue((await AnswerAsync(h, after, owner, thread, "and now?").ConfigureAwait(false)).Contains(id, StringComparison.Ordinal), "the next turn is told");
        }

        private static AskTurnCoordinator Restart(AskTestHarness h)
        {
            return new AskTurnCoordinator(h.Db.Driver, h.Threads, h.Runner, new StubTurnDispatcher(h.Db.Driver), new RunTokenService(h.Db.Driver, h.Logging), null, h.Settings, h.Logging);
        }

        // Send a message and return the prompt the captain got for it.
        private static async Task<string> AnswerAsync(AskTestHarness h, AskTurnCoordinator turns, AuthContext owner, Conversation thread, string text)
        {
            int before = h.Runner.Calls.Count;
            await turns.SendMessageAsync(owner, thread.Id, new ConversationMessageSendRequest { Content = text }).ConfigureAwait(false);
            AssertTrue(await AskTestHarness.WaitUntilAsync(() => Task.FromResult(h.Runner.Calls.Count > before && turns.ActiveTurnId(thread.Id) == null), 30000).ConfigureAwait(false), "the turn ended");
            return h.Runner.Calls.Last().Prompt;
        }

        private static async Task<Conversation> NewThreadAsync(AskTestHarness h, AuthContext owner)
        {
            Captain captain = await h.Db.Driver.Captains.CreateAsync(new Captain("turn-" + Guid.NewGuid().ToString("N").Substring(0, 8)) { TenantId = Constants.DefaultTenantId, UserId = owner.UserId }).ConfigureAwait(false);
            return await h.Threads.CreateConversationAsync(owner, new ConversationCreateRequest { CaptainId = captain.Id }).ConfigureAwait(false);
        }

        private static TestCaseDescriptor CaseAsync(string caseId, string displayName, Func<Task> body)
        {
            return new TestCaseDescriptor(suiteId: SuiteId, caseId: caseId, displayName: displayName, executeAsync: (CancellationToken ct) => body(), tags: new List<string> { TestTags.Reliability });
        }

        #endregion
    }
}
