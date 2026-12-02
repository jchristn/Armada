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
