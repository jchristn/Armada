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

            public LoggingModule Logging { get; } = new LoggingModule();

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
