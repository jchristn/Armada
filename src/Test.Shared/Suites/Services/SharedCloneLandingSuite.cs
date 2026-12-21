namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Armada.Server;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// R17-3.6: landings on real git, through the real <see cref="GitService"/> and <see cref="MissionLandingHandler"/>,
    /// with three vessels sharing one clone (the shape the 1.6.x stability matrix found "cannot lock ref" in). The
    /// landing handler serializes landings per vessel, so these three land at the same moment on one clone.
    /// </summary>
    public sealed class SharedCloneLandingSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.SharedCloneLanding";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the suite descriptor.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("three_vessels_merge_and_push_concurrently", "Three vessels on one clone land with MergeAndPush at once; every mission completes and origin has every commit", async () =>
            {
                using LandingScenario scenario = await LandingScenario.CreateAsync(LandingModeEnum.MergeAndPush).ConfigureAwait(false);
                List<Mission> landed = await scenario.LandAllAsync().ConfigureAwait(false);
                foreach (Mission mission in landed)
                    AssertEqual(MissionStatusEnum.Complete, mission.Status, mission.Title + ": " + mission.FailureReason);
                string log = await SharedCloneGitFixture.RunGitAsync(scenario.Git.OriginPath, CancellationToken.None, "log", "--format=%s", "main").ConfigureAwait(false);
                for (int i = 0; i < LandingScenario.Vessels; i++)
                    AssertContains("work of vessel " + i.ToString(CultureInfo.InvariantCulture), log, "origin main has vessel " + i + "'s commit");
            }));

            cases.Add(CaseAsync("three_vessels_local_merge_concurrently", "Three vessels on one clone land with LocalMerge at once into one checkout; every mission completes", async () =>
            {
                using LandingScenario scenario = await LandingScenario.CreateAsync(LandingModeEnum.LocalMerge).ConfigureAwait(false);
                List<Mission> landed = await scenario.LandAllAsync().ConfigureAwait(false);
                foreach (Mission mission in landed)
                    AssertEqual(MissionStatusEnum.Complete, mission.Status, mission.Title + ": " + mission.FailureReason);
                string log = await SharedCloneGitFixture.RunGitAsync(scenario.WorkingDirectory!, CancellationToken.None, "log", "--format=%s", "main").ConfigureAwait(false);
                for (int i = 0; i < LandingScenario.Vessels; i++)
                    AssertContains("work of vessel " + i.ToString(CultureInfo.InvariantCulture), log, "the checkout's main has vessel " + i + "'s commit");
            }));

            cases.Add(CaseAsync("three_vessels_pull_request_concurrently", "Three vessels on one clone land with PullRequest at once; each pushes its branch and opens its own pull request", async () =>
            {
                using LandingScenario scenario = await LandingScenario.CreateAsync(LandingModeEnum.PullRequest).ConfigureAwait(false);
                List<Mission> landed = await scenario.LandAllAsync().ConfigureAwait(false);
                for (int i = 0; i < LandingScenario.Vessels; i++)
                {
                    AssertEqual(MissionStatusEnum.PullRequestOpen, landed[i].Status, landed[i].Title + ": " + landed[i].FailureReason);
                    AssertEqual(LandingScenario.PullRequestUrl(scenario.Git.DockBranches[i]), landed[i].PrUrl, "each mission has its own pull request");
                    string remote = await SharedCloneGitFixture.RunGitAsync(scenario.Git.OriginPath, CancellationToken.None, "rev-parse", "refs/heads/" + scenario.Git.DockBranches[i]).ConfigureAwait(false);
                    AssertFalse(String.IsNullOrWhiteSpace(remote), "origin has the pushed branch " + scenario.Git.DockBranches[i]);
                }
            }));

            cases.Add(CaseAsync("three_vessels_merge_queue_concurrently", "Three vessels on one clone enqueue at once; one queue pass lands all three on origin", async () =>
            {
                using LandingScenario scenario = await LandingScenario.CreateAsync(LandingModeEnum.MergeQueue).ConfigureAwait(false);
                List<Mission> enqueued = await scenario.LandAllAsync().ConfigureAwait(false);
                foreach (Mission mission in enqueued)
                    AssertEqual(MissionStatusEnum.WorkProduced, mission.Status, "a queued mission waits for the queue: " + mission.FailureReason);
                List<MergeEntry> entries = await scenario.MergeQueue.ListAsync().ConfigureAwait(false);
                AssertEqual(LandingScenario.Vessels, entries.Count, "one queue entry per mission");

                await scenario.MergeQueue.ProcessQueueAsync().ConfigureAwait(false);
                List<MergeEntry> processed = await scenario.MergeQueue.ListAsync().ConfigureAwait(false);
                foreach (MergeEntry entry in processed)
                    AssertEqual(MergeStatusEnum.Landed, entry.Status, entry.BranchName + ": " + entry.TestOutput);
                string log = await SharedCloneGitFixture.RunGitAsync(scenario.Git.OriginPath, CancellationToken.None, "log", "--format=%s", "main").ConfigureAwait(false);
                for (int i = 0; i < LandingScenario.Vessels; i++)
                    AssertContains("work of vessel " + i.ToString(CultureInfo.InvariantCulture), log, "origin main has vessel " + i + "'s commit");
            }));

            cases.Add(CaseAsync("three_vessels_none_leave_work_unpublished", "Three vessels on one clone with landing None leave every branch in place and origin main untouched", async () =>
            {
                using LandingScenario scenario = await LandingScenario.CreateAsync(LandingModeEnum.None).ConfigureAwait(false);
                string before = await SharedCloneGitFixture.RunGitAsync(scenario.Git.OriginPath, CancellationToken.None, "rev-parse", "main").ConfigureAwait(false);
                List<Mission> landed = await scenario.LandAllAsync().ConfigureAwait(false);
                foreach (Mission mission in landed)
                    AssertEqual(MissionStatusEnum.WorkProduced, mission.Status, mission.Title + ": " + mission.FailureReason);
                string after = await SharedCloneGitFixture.RunGitAsync(scenario.Git.OriginPath, CancellationToken.None, "rev-parse", "main").ConfigureAwait(false);
                AssertEqual(before, after, "origin main did not move");
            }));

            foreach (LandingModeEnum requestedMode in new[] { LandingModeEnum.MergeAndPush, LandingModeEnum.MergeQueue })
            {
                LandingModeEnum mode = requestedMode;
                cases.Add(CaseAsync("explicit_land_parked_" + mode, "Explicit Land publishes parked WorkProduced work using " + mode + " and preserves a hold", async () =>
                {
                    using LandingScenario scenario = await LandingScenario.CreateAsync(LandingModeEnum.None).ConfigureAwait(false);
                    Mission parked = scenario.Missions[0];
                    // The handler records the decision of mode None, also when the mode became None after the work was produced.
                    await scenario.Landing.HandleMissionCompleteAsync(parked, scenario.Docks[0]).ConfigureAwait(false);
                    AssertTrue(await ParkedWork.IsParkedAsync(scenario.Database, (await scenario.Database.Missions.ReadAsync(parked.Id).ConfigureAwait(false))!).ConfigureAwait(false), "None parks the work");
                    Vessel vessel = scenario.VesselList[0];
                    vessel.LandingMode = mode;
                    await scenario.Database.Vessels.UpdateAsync(vessel).ConfigureAwait(false);
                    LoggingModule logging = new LoggingModule();
                    logging.Settings.EnableConsole = false;
                    LandingService explicitLand = new LandingService(logging, scenario.Database, scenario.Settings, scenario.GitService);
                    List<string> requests = new List<string>();
                    explicitLand.OnPerformLanding = async (mission, dock) =>
                    {
                        requests.Add(mission.Id);
                        await scenario.Landing.HandleMissionCompleteAsync(mission, dock).ConfigureAwait(false);
                    };
                    // Exercise the same WorkProduced entry point as POST missions/{id}/retry-landing.
                    AssertEqual(MissionStatusEnum.WorkProduced, (await scenario.Database.Missions.ReadAsync(parked.Id).ConfigureAwait(false))!.Status);
                    await explicitLand.RetryLandingAsync(parked.Id).ConfigureAwait(false);
                    AssertEqual(1, requests.Count, "capture sees exactly one explicit request");
                    AssertEqual(parked.Id, requests[0]);
                    AssertNull(await scenario.Database.RecoveryState.ReadAsync(RecoveryStateKinds.ParkedWork, parked.Id).ConfigureAwait(false), "a landing that was asked for is recovered like any other");
                    if (mode == LandingModeEnum.MergeQueue)
                    {
                        AssertEqual(1, (await scenario.Database.MergeEntries.EnumerateAsync(new EnumerationQuery { MissionId = parked.Id }).ConfigureAwait(false)).Objects.Count);
                        await scenario.MergeQueue.ProcessQueueAsync().ConfigureAwait(false);
                    }
                    AssertEqual(MissionStatusEnum.Complete, (await scenario.Database.Missions.ReadAsync(parked.Id).ConfigureAwait(false))!.Status);
                    AssertContains("work of vessel 0", await SharedCloneGitFixture.RunGitAsync(scenario.Git.OriginPath, CancellationToken.None, "log", "--format=%s", "main").ConfigureAwait(false));
                    Mission held = scenario.Missions[1];
                    await scenario.Database.DispatchTerms.ApplyToMissionAsync(held.Id, new DispatchTerms { LandingHeld = true }).ConfigureAwait(false);
                    Vessel heldVessel = scenario.VesselList[1];
                    heldVessel.LandingMode = mode;
                    await scenario.Database.Vessels.UpdateAsync(heldVessel).ConfigureAwait(false);
                    AssertTrue(EffectiveLanding.IsHeld((await scenario.Database.Missions.ReadAsync(held.Id).ConfigureAwait(false))!));
                    AssertFalse(await explicitLand.RetryLandingAsync(held.Id).ConfigureAwait(false), "Land refuses a hold");
                    AssertEqual(1, requests.Count, "held work never reaches landing");
                    AssertEqual(MissionStatusEnum.WorkProduced, (await scenario.Database.Missions.ReadAsync(held.Id).ConfigureAwait(false))!.Status);
                }));
            }

            foreach (LandingModeEnum landingMode in new[] { LandingModeEnum.MergeAndPush, LandingModeEnum.LocalMerge, LandingModeEnum.PullRequest, LandingModeEnum.MergeQueue, LandingModeEnum.None })
            {
                LandingModeEnum mode = landingMode;
                cases.Add(CaseAsync("restart_mid_landing_resumed_" + mode, "An Admiral restart cuts off a " + mode + " landing on a shared clone; after the restart the recovery owner resumes it with the real landing handler", async () =>
                {
                    using LandingScenario scenario = await LandingScenario.CreateAsync(mode).ConfigureAwait(false);
                    // Before the restart: two vessels land; the third vessel's landing is cut off and stays WorkProduced.
                    for (int i = 0; i < 2; i++)
                    {
                        Mission landed = (await scenario.Database.Missions.ReadAsync(scenario.Missions[i].Id).ConfigureAwait(false))!;
                        await scenario.Landing.HandleMissionCompleteAsync(landed, scenario.Docks[i]).ConfigureAwait(false);
                    }
                    Mission cut = scenario.Missions[2];
                    await scenario.Database.Events.CreateAsync(StageCheckEvents.Build(cut, new Captain("check", AgentRuntimeEnum.Mux),
                        new StageCheckResult { Status = StageCheckStatusEnum.Passed, CheckedUtc = DateTime.UtcNow })).ConfigureAwait(false);
                    string originBefore = await SharedCloneGitFixture.RunGitAsync(scenario.Git.OriginPath, CancellationToken.None, "rev-parse", "main").ConfigureAwait(false);

                    // After the restart: a fresh Admiral whose landing host runs the real handler for the lost landing.
                    LoggingModule logging = new LoggingModule();
                    logging.Settings.EnableConsole = false;
                    StubGitService stub = new StubGitService();
                    DockService docks = new DockService(logging, scenario.Database, scenario.Settings, stub);
                    CaptainService captains = new CaptainService(logging, scenario.Database, scenario.Settings, stub, docks);
                    int resumes = 0;
                    TestLandingHost host = new TestLandingHost
                    {
                        ResumeLanding = async (id, ct) =>
                        {
                            resumes++;
                            Mission lost = (await scenario.Database.Missions.ReadAsync(id, ct).ConfigureAwait(false))!;
                            await scenario.Landing.HandleMissionCompleteAsync(lost, scenario.Docks[2]).ConfigureAwait(false);
                            return (await scenario.Database.Missions.ReadAsync(id, ct).ConfigureAwait(false))!.Status == MissionStatusEnum.Complete;
                        }
                    };
                    AdmiralService admiral = new AdmiralService(logging, scenario.Database, scenario.Settings, captains,
                        new MissionService(logging, scenario.Database, scenario.Settings, docks, captains), new VoyageService(logging, scenario.Database), docks,
                        hosts: new Armada.Core.Services.Hosting.AdmiralHosts { Landing = host });
                    await admiral.Recovery.FlagMissingLandingHandoffsAsync(DateTime.UtcNow.AddMinutes(10), CancellationToken.None).ConfigureAwait(false);
                    if (mode == LandingModeEnum.MergeQueue) await scenario.MergeQueue.ProcessQueueAsync().ConfigureAwait(false);

                    Mission after = (await scenario.Database.Missions.ReadAsync(cut.Id).ConfigureAwait(false))!;
                    string log = await SharedCloneGitFixture.RunGitAsync(scenario.Git.OriginPath, CancellationToken.None, "log", "--format=%s", "main").ConfigureAwait(false);
                    if (mode == LandingModeEnum.None)
                    {
                        AssertEqual(MissionStatusEnum.WorkProduced, after.Status, "None waits for a person");
                        AssertEqual(0, resumes, "nothing is run");
                        AssertEqual(0, after.AdmiralRestartRecoveries, "nothing spent");
                        AssertEqual(originBefore, await SharedCloneGitFixture.RunGitAsync(scenario.Git.OriginPath, CancellationToken.None, "rev-parse", "main").ConfigureAwait(false), "origin untouched");
                        return;
                    }

                    AssertEqual(1, after.AdmiralRestartRecoveries, "one Admiral restart spent");
                    AssertTrue(after.Status != MissionStatusEnum.LandingFailed, "the lost landing is not failed: " + after.FailureReason);
                    if (mode == LandingModeEnum.PullRequest)
                    {
                        AssertEqual(MissionStatusEnum.PullRequestOpen, after.Status, after.FailureReason ?? "");
                        string remote = await SharedCloneGitFixture.RunGitAsync(scenario.Git.OriginPath, CancellationToken.None, "rev-parse", "refs/heads/" + scenario.Git.DockBranches[2]).ConfigureAwait(false);
                        AssertFalse(String.IsNullOrWhiteSpace(remote), "the branch is pushed for its pull request");
                        return;
                    }

                    if (mode == LandingModeEnum.MergeQueue)
                    {
                        List<MergeEntry> entries = (await scenario.MergeQueue.ListAsync().ConfigureAwait(false)).Where(e => e.MissionId == cut.Id).ToList();
                        AssertEqual(1, entries.Count, "the lost handoff is enqueued once");
                        AssertEqual(MergeStatusEnum.Landed, entries[0].Status, entries[0].TestOutput ?? "");
                    }
                    else
                    {
                        AssertEqual(MissionStatusEnum.Complete, after.Status, after.FailureReason ?? "");
                        AssertEqual(1, resumes, "the landing ran once");
                    }

                    // LocalMerge merges into the vessels' checkout; the other modes publish to origin.
                    string landedLog = mode == LandingModeEnum.LocalMerge
                        ? await SharedCloneGitFixture.RunGitAsync(scenario.WorkingDirectory!, CancellationToken.None, "log", "--format=%s", "HEAD").ConfigureAwait(false)
                        : log;
                    AssertContains("work of vessel 2", landedLog, "the resumed landing's commit is on the target");
                }));
            }

            cases.Add(CaseAsync("post_merge_checkout_sync_during_landing", "The post-merge checkout sync fetches into the vessels' checkout while three MergeAndPush landings validate in it; all land and the checkout follows origin", async () =>
            {
                using LandingScenario scenario = await LandingScenario.CreateAsync(LandingModeEnum.MergeAndPush, withCheckout: true).ConfigureAwait(false);
                scenario.Git.SlowRemoteRefTransactions(TimeSpan.FromMilliseconds(150));
                List<Task> work = scenario.StartLandings();
                for (int i = 0; i < 4; i++)
                    work.Add(Task.Run(() => scenario.Landing.SyncCheckoutAfterPrMergeAsync(scenario.GitService, scenario.WorkingDirectory!, "main")));
                await Task.WhenAll(work).ConfigureAwait(false);

                foreach (Mission mission in scenario.Missions)
                {
                    Mission stored = (await scenario.Database.Missions.ReadAsync(mission.Id).ConfigureAwait(false))!;
                    AssertEqual(MissionStatusEnum.Complete, stored.Status, stored.Title + ": " + stored.FailureReason);
                }

                await scenario.Landing.SyncCheckoutAfterPrMergeAsync(scenario.GitService, scenario.WorkingDirectory!, "main").ConfigureAwait(false);
                string origin = await SharedCloneGitFixture.RunGitAsync(scenario.Git.OriginPath, CancellationToken.None, "rev-parse", "main").ConfigureAwait(false);
                string checkout = await SharedCloneGitFixture.RunGitAsync(scenario.WorkingDirectory!, CancellationToken.None, "rev-parse", "main").ConfigureAwait(false);
                AssertEqual(origin.Trim(), checkout.Trim(), "the checkout's main follows origin after the sync");
            }));

            return new TestSuiteDescriptor(
                suiteId: SuiteId,
                displayName: "Shared clone landing (real git)",
                cases: cases);
        }

        #endregion

        #region Private-Methods

        private static TestCaseDescriptor CaseAsync(string caseId, string displayName, Func<Task> body)
        {
            return new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: caseId,
                displayName: displayName,
                executeAsync: (CancellationToken ct) => body(),
                tags: new List<string> { TestTags.Reliability });
        }

        #endregion
    }
}
