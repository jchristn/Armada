namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Turns are admitted by the dispatcher that admits missions, under the same limits, with the same typed wait reasons.
    /// Every case runs a real Admiral service with its dispatcher.
    /// </summary>
    public sealed class TurnAdmissionSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.TurnAdmission";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("second_turn_waits_for_the_first", "A captain with one slot takes one turn at a time; the second says why it waits and starts when the first ends", async s =>
            {
                Captain captain = await s.CaptainAsync(1, null).ConfigureAwait(false);
                Turn first = await s.TurnAsync(captain).ConfigureAwait(false);
                Turn second = await s.TurnAsync(captain).ConfigureAwait(false);
                AssertTrue((await s.AdmitAsync(first).ConfigureAwait(false)).Admitted, "the first");
                Task<TurnAdmission> waiting = s.AdmitAsync(second);
                await s.ExpectWaitAsync(second, MissionAssignmentBlockerReasonEnum.CaptainConcurrencyLimit).ConfigureAwait(false);
                AssertFalse(waiting.IsCompleted, "still waiting");

                await new TurnService(s.Db, s.Logging).EndAsync(first.Id, TurnStateEnum.Finished, null).ConfigureAwait(false);
                s.Admiral.Turns.SlotFreed();
                AssertTrue((await waiting.WaitAsync(TimeSpan.FromSeconds(30)).ConfigureAwait(false)).Admitted, "the second");
                Turn stored = (await s.Db.Turns.ReadAsync(second.Id).ConfigureAwait(false))!;
                AssertEqual(TurnStateEnum.Running, stored.State);
                AssertNull(stored.WaitReason, "a running turn waits for nothing");
            }));

            cases.Add(CaseAsync("turn_and_mission_share_slots", "A mission takes the captain's slot from a turn, and a turn from a mission", async s =>
            {
                Captain captain = await s.CaptainAsync(1, null).ConfigureAwait(false);
                Mission busy = await s.MissionAsync().ConfigureAwait(false);
                AssertTrue(await s.Db.Captains.TryClaimAsync(captain.Id, busy.Id, null).ConfigureAwait(false), "the mission holds the slot");
                Turn turn = await s.TurnAsync(captain).ConfigureAwait(false);
                Task<TurnAdmission> waiting = s.AdmitAsync(turn);
                await s.ExpectWaitAsync(turn, MissionAssignmentBlockerReasonEnum.CaptainConcurrencyLimit).ConfigureAwait(false);
                AssertTrue(await s.Db.Captains.TryReleaseFromMissionAsync(captain.Id, busy.Id).ConfigureAwait(false), "released");
                busy = (await s.Db.Missions.ReadAsync(busy.Id).ConfigureAwait(false))!;
                busy.Status = MissionStatusEnum.Complete;
                await s.Db.Missions.UpdateAsync(busy).ConfigureAwait(false);
                s.Admiral.RequestDispatch();
                AssertTrue((await waiting.WaitAsync(TimeSpan.FromSeconds(30)).ConfigureAwait(false)).Admitted, "admitted once the mission ended");

                Captain withTurn = (await s.Db.Captains.ReadAsync(captain.Id).ConfigureAwait(false))!;
                withTurn.ActiveTurnCount = (await s.Db.Turns.CountRunningByCaptainAsync().ConfigureAwait(false))[captain.Id];
                AssertFalse(withTurn.HasMissionCapacity, "a captain answering a turn has no room for a mission");
                Mission next = await s.MissionAsync().ConfigureAwait(false);
                AssertFalse(await s.Db.Captains.TryClaimAsync(captain.Id, next.Id, null).ConfigureAwait(false), "and the claim says so too");
            }));

            cases.Add(CaseAsync("login_limit_counts_turns", "A login's limit holds turns of all its captains", async s =>
            {
                RuntimeLogin login = await s.Db.RuntimeLogins.CreateAsync(new RuntimeLogin { TenantId = Constants.DefaultTenantId, Name = "turn-login", MaxConcurrentMissions = 1 }).ConfigureAwait(false);
                Captain one = await s.CaptainAsync(4, login.Id).ConfigureAwait(false);
                Captain two = await s.CaptainAsync(4, login.Id).ConfigureAwait(false);
                AssertTrue((await s.AdmitAsync(await s.TurnAsync(one).ConfigureAwait(false)).ConfigureAwait(false)).Admitted, "the first");
                Turn held = await s.TurnAsync(two).ConfigureAwait(false);
                using CancellationTokenSource stop = new CancellationTokenSource();
                Task<TurnAdmission> waiting = s.AdmitAsync(held, stop.Token);
                await s.ExpectWaitAsync(held, MissionAssignmentBlockerReasonEnum.LoginConcurrencyLimit).ConfigureAwait(false);
                stop.Cancel();
                await AssertThrowsAsync<OperationCanceledException>(() => waiting).ConfigureAwait(false);
            }));

            cases.Add(CaseAsync("oldest_turn_first", "Turns that wait for one captain start in the order they were queued", async s =>
            {
                Captain captain = await s.CaptainAsync(1, null).ConfigureAwait(false);
                Turn running = await s.TurnAsync(captain).ConfigureAwait(false);
                AssertTrue((await s.AdmitAsync(running).ConfigureAwait(false)).Admitted, "running");
                Turn older = await s.TurnAsync(captain).ConfigureAwait(false);
                await Task.Delay(20).ConfigureAwait(false);
                Turn newer = await s.TurnAsync(captain).ConfigureAwait(false);
                Task<TurnAdmission> newerWaits = s.AdmitAsync(newer);
                Task<TurnAdmission> olderWaits = s.AdmitAsync(older);
                await s.ExpectWaitAsync(older, MissionAssignmentBlockerReasonEnum.CaptainConcurrencyLimit).ConfigureAwait(false);
                await new TurnService(s.Db, s.Logging).EndAsync(running.Id, TurnStateEnum.Finished, null).ConfigureAwait(false);
                s.Admiral.Turns.SlotFreed();
                AssertTrue((await olderWaits.WaitAsync(TimeSpan.FromSeconds(30)).ConfigureAwait(false)).Admitted, "the older turn");
                AssertFalse(newerWaits.IsCompleted, "the newer one waits");
                await new TurnService(s.Db, s.Logging).EndAsync(older.Id, TurnStateEnum.Finished, null).ConfigureAwait(false);
                s.Admiral.Turns.SlotFreed();
                AssertTrue((await newerWaits.WaitAsync(TimeSpan.FromSeconds(30)).ConfigureAwait(false)).Admitted, "then the newer");
            }));

            cases.Add(CaseAsync("refusals", "An inactive captain, a missing captain and one that cannot hold a tool call are refused, not queued", async s =>
            {
                Captain captain = await s.CaptainAsync(1, null).ConfigureAwait(false);
                captain.Active = false;
                await s.Db.Captains.UpdateAsync(captain, default, true).ConfigureAwait(false);
                AssertContains("inactive", (await s.AdmitAsync(await s.TurnAsync(captain).ConfigureAwait(false)).ConfigureAwait(false)).Refusal!);
                captain.Active = true;
                captain.Runtime = AgentRuntimeEnum.Antigravity;
                await s.Db.Captains.UpdateAsync(captain, default, true).ConfigureAwait(false);
                AssertContains("cannot hold a tool call", (await s.AdmitAsync(await s.TurnAsync(captain).ConfigureAwait(false)).ConfigureAwait(false)).Refusal!);
                Turn orphan = await s.TurnAsync(captain).ConfigureAwait(false);
                await s.Db.Captains.DeleteAsync(captain.Id).ConfigureAwait(false);
                AssertContains("no longer exists", (await s.AdmitAsync(orphan).ConfigureAwait(false)).Refusal!);
            }));

            cases.Add(CaseAsync("waits_name_their_reason", "A freeze, a used up allowance, a signed-out login and no captain at all each hold a turn with their own reason, and the turn starts once they end", async s =>
            {
                Turn alone = await new TurnService(s.Db, s.Logging).CreateAsync(new Turn { TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId }).ConfigureAwait(false);
                Task<TurnAdmission> waiting = s.AdmitAsync(alone);
                await s.ExpectWaitAsync(alone, MissionAssignmentBlockerReasonEnum.NoEligibleCaptain).ConfigureAwait(false);

                StubFreezeGate gate = new StubFreezeGate { Hold = new FreezeHold { FreezeId = "frz_test", Reason = "end of month" } };
                s.Admiral.Turns.Freezes = gate;
                RuntimeLogin login = await s.Db.RuntimeLogins.CreateAsync(new RuntimeLogin { TenantId = Constants.DefaultTenantId, Name = "turn-waits", Status = RuntimeLoginStatusEnum.SignedOut }).ConfigureAwait(false);
                Captain captain = await s.CaptainAsync(1, login.Id).ConfigureAwait(false);
                s.Admiral.Turns.SlotFreed();
                await s.ExpectWaitAsync(alone, MissionAssignmentBlockerReasonEnum.Frozen).ConfigureAwait(false);
                AssertContains("end of month", (await s.Db.Turns.ReadAsync(alone.Id).ConfigureAwait(false))!.WaitDetail!);

                gate.Hold = null;
                s.Admiral.Turns.SlotFreed();
                await s.ExpectWaitAsync(alone, MissionAssignmentBlockerReasonEnum.LoginSignedOut).ConfigureAwait(false);

                login = (await s.Db.RuntimeLogins.ReadAsync(login.Id).ConfigureAwait(false))!;
                login.Status = RuntimeLoginStatusEnum.SignedIn;
                await s.Db.RuntimeLogins.UpdateAsync(login).ConfigureAwait(false);
                captain = (await s.Db.Captains.ReadAsync(captain.Id).ConfigureAwait(false))!;
                captain.QuarantineUntilUtc = DateTime.UtcNow.AddHours(1);
                captain.QuarantineReason = UsageQuotaHold.ReasonPrefix + "the weekly window is used up";
                await s.Db.Captains.UpdateAsync(captain, default, true).ConfigureAwait(false);
                s.Admiral.Turns.SlotFreed();
                await s.ExpectWaitAsync(alone, MissionAssignmentBlockerReasonEnum.AllowanceExhausted).ConfigureAwait(false);

                AssertFalse(waiting.IsCompleted, "none of them refuses the turn");
                captain.QuarantineUntilUtc = null;
                captain.QuarantineReason = null;
                await s.Db.Captains.UpdateAsync(captain, default, true).ConfigureAwait(false);
                s.Admiral.Turns.SlotFreed();
                AssertTrue((await waiting.ConfigureAwait(false)).Admitted, "started");
                AssertEqual(captain.Id, (await s.Db.Turns.ReadAsync(alone.Id).ConfigureAwait(false))!.CaptainId, "on the captain the routing found");
            }));

            cases.Add(CaseAsync("server_captains_keep_a_free_captain_out", "While the captains the server lists are busy, a dispute waits for them, says so, and never uses the self-hosted captain that is free", async s =>
            {
                Captain listed = await s.CaptainAsync(1, null).ConfigureAwait(false);
                Captain selfHosted = await s.CaptainAsync(1, null).ConfigureAwait(false);
                selfHosted.Runtime = AgentRuntimeEnum.Mux;
                await s.Db.Captains.UpdateAsync(selfHosted).ConfigureAwait(false);
                s.Settings.Executives.CaptainPriorities = new List<EmployeeCaptainPriority> { new EmployeeCaptainPriority { Runtime = listed.Runtime } };
                Turn running = await s.TurnAsync(listed).ConfigureAwait(false);
                AssertTrue((await s.AdmitAsync(running).ConfigureAwait(false)).Admitted, "the listed captain is busy");

                Turn turn = await new TurnService(s.Db, s.Logging).CreateAsync(new Turn { TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId }).ConfigureAwait(false);
                Task<TurnAdmission> waiting = s.AdmitAsync(turn);
                await s.ExpectWaitAsync(turn, MissionAssignmentBlockerReasonEnum.CaptainConcurrencyLimit).ConfigureAwait(false);
                string detail = (await s.Db.Turns.ReadAsync(turn.Id).ConfigureAwait(false))!.WaitDetail!;
                AssertContains(listed.Name, detail, "it waits for the listed captain");
                AssertContains("The server setting \"Captains for conversations and disputes\" limits the choice", detail, "and says what limits it");
                AssertFalse(waiting.IsCompleted, "the free captain is not used");

                await new TurnService(s.Db, s.Logging).EndAsync(running.Id, TurnStateEnum.Finished, null).ConfigureAwait(false);
                s.Admiral.Turns.SlotFreed();
                AssertTrue((await waiting.ConfigureAwait(false)).Admitted, "started");
                AssertEqual(listed.Id, turn.CaptainId, "on the listed captain");

                Turn next = await new TurnService(s.Db, s.Logging).CreateAsync(new Turn { TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId }).ConfigureAwait(false);
                Task<TurnAdmission> second = s.AdmitAsync(next);
                await s.ExpectWaitAsync(next, MissionAssignmentBlockerReasonEnum.CaptainConcurrencyLimit).ConfigureAwait(false);
                s.Settings.Executives.PriorityExhaustion = EmployeePriorityExhaustionEnum.UseEligibleCaptain;
                s.Admiral.Turns.SlotFreed();
                AssertTrue((await second.ConfigureAwait(false)).Admitted, "a change of the setting applies to a turn that waits");
                AssertEqual(selfHosted.Id, next.CaptainId, "now the other captain may answer");
            }));

            cases.Add(CaseAsync("server_captains_named_only_when_they_limit", "The waiting reason names the server setting for a turn it limits, and not for one whose conversation or employee names the captain, nor for one that is frozen", async s =>
            {
                const string limit = "The server setting";
                Captain captain = await s.CaptainAsync(1, null).ConfigureAwait(false);
                s.Settings.Executives.CaptainPriorities = new List<EmployeeCaptainPriority> { new EmployeeCaptainPriority { Runtime = captain.Runtime } };
                AssertTrue((await s.AdmitAsync(await s.TurnAsync(captain).ConfigureAwait(false)).ConfigureAwait(false)).Admitted, "the only captain is busy");
                Employee own = await s.Db.Employees.CreateAsync(new Employee("Own routing", EmployeeSeedService.ExecutiveTemplateName) { TenantId = Constants.DefaultTenantId, HasOffice = true, DefaultCaptainId = captain.Id }).ConfigureAwait(false);
                Employee none = await s.Db.Employees.CreateAsync(new Employee("No routing", EmployeeSeedService.ExecutiveTemplateName) { TenantId = Constants.DefaultTenantId, HasOffice = true }).ConfigureAwait(false);

                using CancellationTokenSource stop = new CancellationTokenSource();
                async Task<string> DetailAsync(Turn turn, MissionAssignmentBlockerReasonEnum reason)
                {
                    _ = s.Admiral.Turns.WaitForAdmissionAsync(turn, stop.Token).ContinueWith(t => t.Exception, TaskScheduler.Default);
                    await s.ExpectWaitAsync(turn, reason).ConfigureAwait(false);
                    return (await s.Db.Turns.ReadAsync(turn.Id).ConfigureAwait(false))!.WaitDetail!;
                }

                TurnService turns = new TurnService(s.Db, s.Logging);
                Task<Turn> For(Employee employee) => turns.CreateAsync(new Turn { TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId, EmployeeId = employee.Id });
                AssertContains(limit, await DetailAsync(await For(none).ConfigureAwait(false), MissionAssignmentBlockerReasonEnum.CaptainConcurrencyLimit).ConfigureAwait(false), "an employee without routing is limited");
                AssertFalse((await DetailAsync(await For(own).ConfigureAwait(false), MissionAssignmentBlockerReasonEnum.CaptainConcurrencyLimit).ConfigureAwait(false)).Contains(limit, StringComparison.Ordinal), "one with a default captain is not");
                AssertFalse((await DetailAsync(await s.TurnAsync(captain).ConfigureAwait(false), MissionAssignmentBlockerReasonEnum.CaptainConcurrencyLimit).ConfigureAwait(false)).Contains(limit, StringComparison.Ordinal), "nor a turn that names its captain");

                s.Settings.Executives.CaptainPriorities = new List<EmployeeCaptainPriority> { new EmployeeCaptainPriority { CaptainId = "cpt_deleted" } };
                AssertContains(limit, await DetailAsync(await For(none).ConfigureAwait(false), MissionAssignmentBlockerReasonEnum.NoEligibleCaptain).ConfigureAwait(false), "and nobody matches a captain that was deleted");

                s.Admiral.Turns.Freezes = new StubFreezeGate { Hold = new FreezeHold { FreezeId = "frz_test", Reason = "end of month" } };
                AssertFalse((await DetailAsync(await For(none).ConfigureAwait(false), MissionAssignmentBlockerReasonEnum.Frozen).ConfigureAwait(false)).Contains(limit, StringComparison.Ordinal), "a freeze holds a turn whatever captains are listed");
                stop.Cancel();
            }));

            cases.Add(CaseAsync("stopped_turn_is_never_claimed", "A turn stopped while it waits ends Cancelled and the dispatcher leaves it alone", async s =>
            {
                Captain captain = await s.CaptainAsync(1, null).ConfigureAwait(false);
                Turn turn = await s.TurnAsync(captain).ConfigureAwait(false);
                AssertTrue(await new TurnService(s.Db, s.Logging).EndAsync(turn.Id, TurnStateEnum.Cancelled, "Stopped.").ConfigureAwait(false), "queued to cancelled");
                AssertFalse(await s.Db.Turns.TryClaimAsync(turn.Id, captain.Id, 32, 64).ConfigureAwait(false), "not claimed");
                AssertEqual(TurnStateEnum.Cancelled, (await s.Db.Turns.ReadAsync(turn.Id).ConfigureAwait(false))!.State);
            }));

            cases.Add(CaseAsync("wakes_never_run_over_their_limit", "Wakes that waited for a captain start no more than the limit when many captains are free", async s =>
            {
                s.Settings.Wakes.MaxConcurrent = 2;
                List<Turn> turns = new List<Turn>();
                for (int i = 0; i < 5; i++)
                {
                    Wake wake = new Wake { TenantId = Constants.DefaultTenantId, StandingOrderId = "sto_" + i, EmployeeId = "emp_x", InboxItemId = "ibx_limit_" + i, DueUtc = DateTime.UtcNow };
                    AssertTrue(await s.Db.Wakes.TryClaimAsync(wake).ConfigureAwait(false), "wake " + i);
                    turns.Add(await new TurnService(s.Db, s.Logging).CreateAsync(new Turn { TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId, InboxItemId = wake.InboxItemId }).ConfigureAwait(false));
                }

                List<Task<TurnAdmission>> waiting = turns.Select(t => s.AdmitAsync(t)).ToList();
                foreach (Turn turn in turns) await s.ExpectWaitAsync(turn, MissionAssignmentBlockerReasonEnum.NoEligibleCaptain).ConfigureAwait(false);
                List<Captain> free = new List<Captain>();
                for (int i = 0; i < 5; i++) free.Add(await s.CaptainAsync(1, null).ConfigureAwait(false));
                foreach (int expected in new[] { 2, 2, 1 })
                {
                    s.Admiral.Turns.SlotFreed();
                    List<Turn> running = new List<Turn>();
                    for (int tries = 0; tries < 300 && running.Count < expected; tries++)
                    {
                        await Task.Delay(50).ConfigureAwait(false);
                        running = await s.Db.Turns.EnumerateByStateAsync(TurnStateEnum.Running, 10).ConfigureAwait(false);
                    }

                    s.Admiral.Turns.SlotFreed();
                    await Task.Delay(300).ConfigureAwait(false);
                    running = await s.Db.Turns.EnumerateByStateAsync(TurnStateEnum.Running, 10).ConfigureAwait(false);
                    AssertEqual(expected, running.Count, "as many as the limit allows, and no more");
                    foreach (Turn queued in await s.Db.Turns.EnumerateByStateAsync(TurnStateEnum.Queued, 10).ConfigureAwait(false))
                        AssertEqual(MissionAssignmentBlockerReasonEnum.TenantConcurrencyLimit, queued.WaitReason, "the rest say why they wait");
                    foreach (Turn turn in running) await new TurnService(s.Db, s.Logging).EndAsync(turn.Id, TurnStateEnum.Finished, null).ConfigureAwait(false);
                }

                AssertTrue((await Task.WhenAll(waiting).ConfigureAwait(false)).All(a => a.Admitted), "every wake ran");

                // The start itself holds the limit, also when several starts arrive at the same time.
                List<Turn> late = new List<Turn>();
                foreach (Turn turn in turns) late.Add(await new TurnService(s.Db, s.Logging).CreateAsync(new Turn { TenantId = turn.TenantId, UserId = turn.UserId, InboxItemId = turn.InboxItemId }).ConfigureAwait(false));
                bool[] claims = await Task.WhenAll(late.Select((t, i) => Task.Run(() => s.Db.Turns.TryClaimAsync(t.Id, free[i].Id, 32, 2)))).ConfigureAwait(false);
                AssertEqual(2, claims.Count(c => c), "two of five starts at once");
            }));

            cases.Add(CaseAsync("waiting_turn_moves_to_an_idle_captain", "A turn that waits for a busy captain is moved to an idle one, keeps its id and age, and starts at once; its conversation follows", async s =>
            {
                Captain busy = await s.CaptainAsync(1, null).ConfigureAwait(false);
                Captain idle = await s.CaptainAsync(1, null).ConfigureAwait(false);
                AssertTrue((await s.AdmitAsync(await s.TurnAsync(busy).ConfigureAwait(false)).ConfigureAwait(false)).Admitted, "the captain is busy");
                Turn turn = await s.ConversationTurnAsync(busy).ConfigureAwait(false);
                DateTime created = turn.CreatedUtc;
                Task<TurnAdmission> waiting = s.AdmitAsync(turn);
                await s.ExpectWaitAsync(turn, MissionAssignmentBlockerReasonEnum.CaptainConcurrencyLimit).ConfigureAwait(false);

                AssertTrue(await s.MoveAsync(turn, idle.Id).ConfigureAwait(false), "moved");
                AssertTrue((await waiting.WaitAsync(TimeSpan.FromSeconds(30)).ConfigureAwait(false)).Admitted, "it starts without another slot being freed");
                Turn stored = (await s.Db.Turns.ReadAsync(turn.Id).ConfigureAwait(false))!;
                AssertEqual(TurnStateEnum.Running, stored.State);
                AssertEqual(idle.Id, stored.CaptainId, "on the new captain");
                AssertEqual(idle.Id, turn.CaptainId, "and the runner launches that one");
                AssertTrue(Math.Abs((created - stored.CreatedUtc).TotalMilliseconds) < 1, "its place is kept");
                AssertNull(stored.WaitReason);
                AssertEqual(idle.Id, (await s.Db.Conversations.ReadByIdAsync(turn.ConversationId!).ConfigureAwait(false))!.CaptainId, "the conversation follows");
            }));

            cases.Add(CaseAsync("waiting_turn_moves_to_any_free_captain", "Moved to no captain in particular, a waiting turn takes one that is free", async s =>
            {
                Captain busy = await s.CaptainAsync(1, null).ConfigureAwait(false);
                AssertTrue((await s.AdmitAsync(await s.TurnAsync(busy).ConfigureAwait(false)).ConfigureAwait(false)).Admitted, "the captain is busy");
                Captain idle = await s.CaptainAsync(1, null).ConfigureAwait(false);
                Turn turn = await s.ConversationTurnAsync(busy).ConfigureAwait(false);
                Task<TurnAdmission> waiting = s.AdmitAsync(turn);
                await s.ExpectWaitAsync(turn, MissionAssignmentBlockerReasonEnum.CaptainConcurrencyLimit).ConfigureAwait(false);
                AssertTrue(await s.MoveAsync(turn, null).ConfigureAwait(false), "moved");
                AssertTrue((await waiting.WaitAsync(TimeSpan.FromSeconds(30)).ConfigureAwait(false)).Admitted, "started");
                AssertEqual(idle.Id, turn.CaptainId, "the free one");
                AssertNull((await s.Db.Conversations.ReadByIdAsync(turn.ConversationId!).ConfigureAwait(false))!.CaptainId, "the conversation takes any free captain from now on");
            }));

            cases.Add(CaseAsync("waiting_turn_moves_to_a_busy_captain", "Moved to another busy captain, a turn waits for that one", async s =>
            {
                Captain one = await s.CaptainAsync(1, null).ConfigureAwait(false);
                Captain two = await s.CaptainAsync(1, null).ConfigureAwait(false);
                AssertTrue((await s.AdmitAsync(await s.TurnAsync(one).ConfigureAwait(false)).ConfigureAwait(false)).Admitted, "one is busy");
                Turn blocking = await s.TurnAsync(two).ConfigureAwait(false);
                AssertTrue((await s.AdmitAsync(blocking).ConfigureAwait(false)).Admitted, "two is busy");
                Turn turn = await s.ConversationTurnAsync(one).ConfigureAwait(false);
                Task<TurnAdmission> waiting = s.AdmitAsync(turn);
                await s.ExpectWaitAsync(turn, MissionAssignmentBlockerReasonEnum.CaptainConcurrencyLimit).ConfigureAwait(false);
                AssertTrue(await s.MoveAsync(turn, two.Id).ConfigureAwait(false), "moved");
                AssertTrue(await AskTestHarness.WaitUntilAsync(async () => (await s.Db.Turns.ReadAsync(turn.Id).ConfigureAwait(false))!.WaitDetail?.Contains(two.Name) == true, 30000).ConfigureAwait(false), "it says that it waits for the new captain");
                AssertFalse(waiting.IsCompleted, "still waiting");
                await new TurnService(s.Db, s.Logging).EndAsync(blocking.Id, TurnStateEnum.Finished, null).ConfigureAwait(false);
                s.Admiral.Turns.SlotFreed();
                AssertTrue((await waiting.WaitAsync(TimeSpan.FromSeconds(30)).ConfigureAwait(false)).Admitted, "started when the new captain was free");
                AssertEqual(two.Id, turn.CaptainId);
            }));

            cases.Add(CaseAsync("started_or_ended_turn_is_not_moved", "A turn that runs or ended keeps its captain, and so does its conversation", async s =>
            {
                Captain first = await s.CaptainAsync(1, null).ConfigureAwait(false);
                Captain other = await s.CaptainAsync(1, null).ConfigureAwait(false);
                Turn turn = await s.ConversationTurnAsync(first).ConfigureAwait(false);
                AssertTrue((await s.AdmitAsync(turn).ConfigureAwait(false)).Admitted, "running");
                foreach (bool ended in new[] { false, true })
                {
                    if (ended) await new TurnService(s.Db, s.Logging).EndAsync(turn.Id, TurnStateEnum.Finished, null).ConfigureAwait(false);
                    AssertFalse(await s.MoveAsync(turn, other.Id).ConfigureAwait(false), "refused, ended: " + ended);
                    AssertFalse(await s.Db.Turns.TryReassignAsync(turn.Id, other.Id).ConfigureAwait(false), "and by the store itself");
                    AssertEqual(first.Id, turn.CaptainId);
                    AssertEqual(first.Id, (await s.Db.Turns.ReadAsync(turn.Id).ConfigureAwait(false))!.CaptainId);
                    AssertEqual(first.Id, (await s.Db.Conversations.ReadByIdAsync(turn.ConversationId!).ConfigureAwait(false))!.CaptainId);
                }
            }));

            cases.Add(CaseAsync("move_and_admission_race", "A turn that is moved while its captain comes free runs on exactly one captain, and no slot stays taken", async s =>
            {
                Captain one = await s.CaptainAsync(1, null).ConfigureAwait(false);
                Captain two = await s.CaptainAsync(1, null).ConfigureAwait(false);
                TurnService service = new TurnService(s.Db, s.Logging);
                for (int round = 0; round < 25; round++)
                {
                    Turn blocking = await s.TurnAsync(one).ConfigureAwait(false);
                    AssertTrue((await s.AdmitAsync(blocking).ConfigureAwait(false)).Admitted, "round " + round);
                    Turn turn = await s.ConversationTurnAsync(one).ConfigureAwait(false);
                    Task<TurnAdmission> waiting = s.AdmitAsync(turn);
                    await s.ExpectWaitAsync(turn, MissionAssignmentBlockerReasonEnum.CaptainConcurrencyLimit).ConfigureAwait(false);
                    await service.EndAsync(blocking.Id, TurnStateEnum.Finished, null).ConfigureAwait(false);
                    Task free = Task.Run(() => s.Admiral.Turns.SlotFreed());
                    if (round % 3 != 0) await Task.Delay(round % 5).ConfigureAwait(false);
                    bool moved = await s.MoveAsync(turn, two.Id).ConfigureAwait(false);
                    await free.ConfigureAwait(false);
                    AssertTrue((await waiting.ConfigureAwait(false)).Admitted, "admitted");
                    string expected = moved ? two.Id : one.Id;
                    AssertEqual(expected, turn.CaptainId, "the runner's captain");
                    AssertEqual(expected, (await s.Db.Turns.ReadAsync(turn.Id).ConfigureAwait(false))!.CaptainId, "the stored one");
                    AssertEqual(expected, (await s.Db.Conversations.ReadByIdAsync(turn.ConversationId!).ConfigureAwait(false))!.CaptainId, "the conversation's");
                    Dictionary<string, int> taken = await s.Db.Turns.CountRunningByCaptainAsync().ConfigureAwait(false);
                    AssertEqual(1, taken.Values.Sum(), "one slot is taken");
                    await service.EndAsync(turn.Id, TurnStateEnum.Finished, null).ConfigureAwait(false);
                    AssertEqual(0, (await s.Db.Turns.CountRunningByCaptainAsync().ConfigureAwait(false)).Count, "and given back");
                }
            }));

            cases.Add(CaseAsync("stale_claim_does_not_start_a_moved_turn", "A claim prepared for the old captain and a move that meet in the store: one of them wins, never both", async s =>
            {
                Captain one = await s.CaptainAsync(32, null).ConfigureAwait(false);
                Captain two = await s.CaptainAsync(32, null).ConfigureAwait(false);
                Turn moved = await s.ConversationTurnAsync(one).ConfigureAwait(false);
                AssertTrue(await s.Db.Turns.TryReassignAsync(moved.Id, two.Id).ConfigureAwait(false), "moved first");
                AssertFalse(await s.Db.Turns.TryClaimAsync(moved.Id, one.Id, 32, 64).ConfigureAwait(false), "the old captain is not claimed");
                AssertTrue(await s.Db.Turns.TryClaimAsync(moved.Id, two.Id, 32, 64).ConfigureAwait(false), "the new one is");
                for (int round = 0; round < 20; round++)
                {
                    Turn turn = await s.ConversationTurnAsync(one).ConfigureAwait(false);
                    bool[] won = await Task.WhenAll(
                        Task.Run(() => s.Db.Turns.TryClaimAsync(turn.Id, one.Id, 32, 64)),
                        Task.Run(() => s.Db.Turns.TryReassignAsync(turn.Id, two.Id))).ConfigureAwait(false);
                    AssertEqual(1, won.Count(w => w), "round " + round);
                    AssertEqual(won[0] ? one.Id : two.Id, (await s.Db.Turns.ReadAsync(turn.Id).ConfigureAwait(false))!.CaptainId);
                }
            }));

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "Turn admission", cases: cases);
        }

        #endregion

        #region Private-Methods

        private static TestCaseDescriptor CaseAsync(string caseId, string displayName, Func<Scenario, Task> body)
        {
            return new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: caseId,
                displayName: displayName,
                executeAsync: async (CancellationToken ct) =>
                {
                    using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                    using Scenario scenario = new Scenario(db.Driver);
                    await body(scenario).ConfigureAwait(false);
                },
                tags: new List<string> { TestTags.Reliability });
        }

        #endregion

        #region Nested-Types

        private sealed class Scenario : IDisposable
        {
            public DatabaseDriver Db { get; }

            public LoggingModule Logging { get; } = LocalLogging.Create(true);

            public AdmiralService Admiral { get; }

            public ArmadaSettings Settings { get; } = new ArmadaSettings();

            private readonly CancellationTokenSource _Stop = new CancellationTokenSource();

            public Scenario(DatabaseDriver db)
            {
                Db = db;
                Logging.Settings.EnableConsole = false;
                ArmadaSettings settings = Settings;
                settings.DocksDirectory = TestTemp.NewDirectory("turn_docks");
                settings.ReposDirectory = TestTemp.NewDirectory("turn_repos");
                StubGitService git = new StubGitService();
                IDockService docks = new DockService(Logging, db, settings, git);
                CaptainService captains = new CaptainService(Logging, db, settings, git, docks);
                MissionService missions = new MissionService(Logging, db, settings, docks, captains) { RuntimeLoginRoutingFacts = new DatabaseRuntimeLoginRoutingFacts(db) };
                Admiral = new AdmiralService(Logging, db, settings, captains, missions, new VoyageService(Logging, db), docks);
                Admiral.StartDispatcher(_Stop.Token);
            }

            public Task<Captain> CaptainAsync(int slots, string? loginId)
            {
                return Db.Captains.CreateAsync(new Captain("turn-" + Guid.NewGuid().ToString("N").Substring(0, 8))
                {
                    TenantId = Constants.DefaultTenantId,
                    UserId = Constants.DefaultUserId,
                    MaxConcurrency = slots,
                    LoginId = loginId
                });
            }

            public Task<Mission> MissionAsync()
            {
                return Db.Missions.CreateAsync(new Mission("turn-mission", "x") { TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId });
            }

            public Task<Turn> TurnAsync(Captain captain)
            {
                return new TurnService(Db, Logging).CreateAsync(new Turn { TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId, CaptainId = captain.Id });
            }

            // A turn of a conversation that has the same captain.
            public async Task<Turn> ConversationTurnAsync(Captain captain)
            {
                Conversation conversation = await Db.Conversations.CreateAsync(new Conversation { TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId, Title = "turn", CaptainId = captain.Id }).ConfigureAwait(false);
                return await new TurnService(Db, Logging).CreateAsync(new Turn { TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId, CaptainId = captain.Id, ConversationId = conversation.Id }).ConfigureAwait(false);
            }

            public Task<bool> MoveAsync(Turn turn, string? captainId)
            {
                return Admiral.Turns.TryReassignAsync(turn, captainId, token => Db.Turns.TryReassignAsync(turn.Id, captainId, token));
            }

            public Task<TurnAdmission> AdmitAsync(Turn turn, CancellationToken token = default)
            {
                return Admiral.Turns.WaitForAdmissionAsync(turn, token).WaitAsync(TimeSpan.FromSeconds(60));
            }

            public async Task ExpectWaitAsync(Turn turn, MissionAssignmentBlockerReasonEnum reason)
            {
                AssertTrue(await AskTestHarness.WaitUntilAsync(async () => (await Db.Turns.ReadAsync(turn.Id).ConfigureAwait(false))!.WaitReason == reason, 30000).ConfigureAwait(false),
                    "waits for " + reason + ", found " + (await Db.Turns.ReadAsync(turn.Id).ConfigureAwait(false))!.WaitReason);
                AssertFalse(String.IsNullOrEmpty((await Db.Turns.ReadAsync(turn.Id).ConfigureAwait(false))!.WaitDetail), "and says so");
            }

            public void Dispose()
            {
                _Stop.Cancel();
                _Stop.Dispose();
            }
        }

        #endregion
    }
}
