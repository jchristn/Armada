namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;
    using Test.Shared.Suites.Client;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// A vessel's branch settings are enforced where work lands (AG-2.18), not only shown by the landing preview: local
    /// merge, merge and push, pull request and merge queue with real git, a retried landing, a voyage that asks for
    /// another mode than its vessel, and the branch merge and push routes, for a global admin too.
    /// </summary>
    public sealed class LandingEnforcementSuite : IArmadaTestSuite
    {
        private const string Suite = "Services.LandingEnforcement";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            foreach (LandingModeEnum landingMode in new[] { LandingModeEnum.LocalMerge, LandingModeEnum.MergeAndPush })
            {
                LandingModeEnum mode = landingMode;
                cases.Add(Case("protected_refuses_" + mode, mode + " does not land on a protected branch; nothing is published and the work is kept", async ct =>
                {
                    using LandingScenario s = await LandingScenario.CreateAsync(mode, token: ct).ConfigureAwait(false);
                    Vessel vessel = s.VesselList[0];
                    vessel.ProtectedBranchPatterns = new List<string> { "release/*", "ma*" };
                    vessel.RequirePullRequestForProtectedBranches = true;
                    await s.Database.Vessels.UpdateAsync(vessel, ct).ConfigureAwait(false);
                    string before = await HeadAsync(s.Git.OriginPath, "main", ct).ConfigureAwait(false);
                    string? checkoutBefore = s.WorkingDirectory == null ? null : await HeadAsync(s.WorkingDirectory, "main", ct).ConfigureAwait(false);
                    string work = (await SharedCloneGitFixture.RunGitAsync(s.Git.DockPaths[0], ct, "rev-parse", "HEAD").ConfigureAwait(false)).Trim();

                    Mission landed = await LandAsync(s, ct).ConfigureAwait(false);
                    AssertRefused(landed, "ma*", mode);
                    AssertEqual(before, await HeadAsync(s.Git.OriginPath, "main", ct).ConfigureAwait(false), "origin is unchanged");
                    if (checkoutBefore != null) AssertEqual(checkoutBefore, await HeadAsync(s.WorkingDirectory!, "main", ct).ConfigureAwait(false), "the checkout is unchanged");
                    AssertEqual(work, await HeadAsync(s.Git.ClonePath, s.Docks[0].BranchName!, ct).ConfigureAwait(false), "the work is still on its branch");

                    // A person's retry meets the same rule, and lands once the policy or the mode allows it.
                    LandingService retry = new LandingService(BlackBoxTestKit.Logging(), s.Database, s.Settings, s.GitService) { OnPerformLanding = s.Landing.HandleMissionCompleteAsync };
                    AssertFalse(await retry.RetryLandingAsync(landed.Id, null, ct).ConfigureAwait(false), "a retry is refused too");
                    AssertRefused((await s.Database.Missions.ReadAsync(landed.Id, ct).ConfigureAwait(false))!, "ma*", mode);
                    vessel.RequirePullRequestForProtectedBranches = false;
                    await s.Database.Vessels.UpdateAsync(vessel, ct).ConfigureAwait(false);
                    AssertTrue(await retry.RetryLandingAsync(landed.Id, null, ct).ConfigureAwait(false), "it lands when the vessel allows it");
                }));

                cases.Add(Case("unprotected_target_lands_" + mode, mode + " lands on a branch no pattern matches", async ct =>
                {
                    using LandingScenario s = await LandingScenario.CreateAsync(mode, token: ct).ConfigureAwait(false);
                    s.VesselList[0].ProtectedBranchPatterns = new List<string> { "release/*" };
                    s.VesselList[0].RequirePullRequestForProtectedBranches = true;
                    await s.Database.Vessels.UpdateAsync(s.VesselList[0], ct).ConfigureAwait(false);
                    AssertEqual(MissionStatusEnum.Complete, (await LandAsync(s, ct).ConfigureAwait(false)).Status, "landed");
                }));
            }

            cases.Add(Case("protected_allows_pull_request", "PullRequest opens a pull request for a protected branch", async ct =>
            {
                using LandingScenario s = await LandingScenario.CreateAsync(LandingModeEnum.PullRequest, token: ct).ConfigureAwait(false);
                await ProtectDefaultAsync(s, ct).ConfigureAwait(false);
                AssertEqual(MissionStatusEnum.PullRequestOpen, (await LandAsync(s, ct).ConfigureAwait(false)).Status, "pull request open");
            }));

            cases.Add(Case("protected_allows_merge_queue", "MergeQueue lands on a protected branch", async ct =>
            {
                using LandingScenario s = await LandingScenario.CreateAsync(LandingModeEnum.MergeQueue, token: ct).ConfigureAwait(false);
                await ProtectDefaultAsync(s, ct).ConfigureAwait(false);
                Mission queued = await LandAsync(s, ct).ConfigureAwait(false);
                AssertEqual(MissionStatusEnum.WorkProduced, queued.Status, "queued");
                await s.MergeQueue.ProcessQueueAsync(ct).ConfigureAwait(false);
                Mission landed = (await s.Database.Missions.ReadAsync(queued.Id, ct).ConfigureAwait(false))!;
                AssertEqual(MissionStatusEnum.Complete, landed.Status, landed.FailureReason ?? "landed");
            }));

            cases.Add(Case("voyage_mode_cannot_go_around", "A voyage that asks for MergeAndPush does not go around a vessel that requires pull requests", async ct =>
            {
                using LandingScenario s = await LandingScenario.CreateAsync(LandingModeEnum.PullRequest, token: ct).ConfigureAwait(false);
                await ProtectDefaultAsync(s, ct).ConfigureAwait(false);
                Voyage voyage = await s.Database.Voyages.CreateAsync(new Voyage("around") { LandingMode = LandingModeEnum.MergeAndPush }, ct).ConfigureAwait(false);
                s.Missions[0].VoyageId = voyage.Id;
                await s.Database.Missions.UpdateAsync(s.Missions[0], ct).ConfigureAwait(false);
                AssertRefused(await LandAsync(s, ct).ConfigureAwait(false), "main", LandingModeEnum.MergeAndPush);
            }));

            foreach (LandingModeEnum landingMode in new[] { LandingModeEnum.LocalMerge, LandingModeEnum.MergeAndPush, LandingModeEnum.PullRequest, LandingModeEnum.MergeQueue })
            {
                LandingModeEnum mode = landingMode;
                cases.Add(Case("release_branch_" + mode, "A release branch that needs the merge queue is " + (mode == LandingModeEnum.MergeQueue ? "queued" : "refused") + " in mode " + mode, async ct =>
                {
                    using LandingScenario s = await LandingScenario.CreateAsync(mode, token: ct).ConfigureAwait(false);
                    s.VesselList[0].ReleaseBranchPrefix = s.Docks[0].BranchName!.Substring(0, 4);
                    s.VesselList[0].RequireMergeQueueForReleaseBranches = true;
                    await s.Database.Vessels.UpdateAsync(s.VesselList[0], ct).ConfigureAwait(false);
                    Mission after = await LandAsync(s, ct).ConfigureAwait(false);
                    List<MergeEntry> entries = await s.MergeQueue.ListAsync(null, ct).ConfigureAwait(false);
                    if (mode == LandingModeEnum.MergeQueue)
                    {
                        AssertEqual(MissionStatusEnum.WorkProduced, after.Status, "waits in the queue");
                        AssertEqual(1, entries.Count, "one entry");
                        return;
                    }
                    AssertEqual(MissionStatusEnum.LandingFailed, after.Status, "refused");
                    AssertContains("release branch", after.FailureReason ?? "", "the reason names the rule");
                    AssertEqual(0, entries.Count, "nothing queued");
                }));
            }

            cases.Add(Case("policy_rules", "Patterns, the default branch without patterns, refs/heads names, mode None and switched-off settings", ct =>
            {
                Vessel vessel = new Vessel("policy", "https://example.invalid/x.git") { DefaultBranch = "main" };
                AssertNull(ProtectedBranchPolicy.RefusalReason(vessel, "f", "main", LandingModeEnum.MergeAndPush), "nothing set refuses nothing");
                vessel.RequirePullRequestForProtectedBranches = true;
                AssertNotNull(ProtectedBranchPolicy.RefusalReason(vessel, "f", "MAIN", LandingModeEnum.LocalMerge), "without patterns the default branch is protected");
                AssertNotNull(ProtectedBranchPolicy.RefusalReason(vessel, "f", "refs/heads/main", LandingModeEnum.MergeAndPush), "a full ref name is the same branch");
                AssertNull(ProtectedBranchPolicy.RefusalReason(vessel, "f", "topic", LandingModeEnum.MergeAndPush), "another branch is free");
                AssertNull(ProtectedBranchPolicy.RefusalReason(vessel, "f", "main", LandingModeEnum.None), "None lands nothing");
                vessel.ProtectedBranchPatterns = new List<string> { "release/?.*" };
                AssertNull(ProtectedBranchPolicy.RefusalReason(vessel, "f", "main", LandingModeEnum.MergeAndPush), "patterns replace the default");
                AssertNotNull(ProtectedBranchPolicy.RefusalReason(vessel, "f", "release/2.0", LandingModeEnum.MergeAndPush), "a glob matches");
                return Task.CompletedTask;
            }));

            cases.Add(ClientContract.Case(Suite, this, "branch_routes_refuse_for_admin", "The branch merge and push routes refuse a protected branch for a global admin, and work on a free one", async (c, fx) =>
            {
                VesselSetup setup = await LiveServerSetup.CreateVesselAsync(c, "enforce", LandingModeEnum.PullRequest).ConfigureAwait(false);
                Vessel vessel = setup.Vessel;
                vessel.RequirePullRequestForProtectedBranches = true;
                vessel.ProtectedBranchPatterns = new List<string> { vessel.DefaultBranch };
                await c.Vessels.UpdateAsync(vessel.Id, vessel).ConfigureAwait(false);
                string before = LiveServerSetup.Git(setup.BarePath, out string head, "rev-parse", vessel.DefaultBranch) == 0 ? head.Trim() : "";

                foreach (bool push in new[] { false, true })
                {
                    using HttpResponseMessage merge = await fx.AuthClient.PostAsync("/api/v1/vessels/" + vessel.Id + "/branches/merge",
                        JsonHelper.ToJsonContent(new { Source = "topic", Target = vessel.DefaultBranch, Push = push })).ConfigureAwait(false);
                    string body = await merge.Content.ReadAsStringAsync().ConfigureAwait(false);
                    AssertEqual(HttpStatusCode.Conflict, merge.StatusCode, body);
                    AssertContains("protected", body, "the reason is in the answer");
                }
                using HttpResponseMessage pushed = await fx.AuthClient.PostAsync("/api/v1/vessels/" + vessel.Id + "/branches/push",
                    JsonHelper.ToJsonContent(new { Branch = vessel.DefaultBranch })).ConfigureAwait(false);
                AssertEqual(HttpStatusCode.Conflict, pushed.StatusCode, await pushed.Content.ReadAsStringAsync().ConfigureAwait(false));
                LiveServerSetup.Git(setup.BarePath, out string after, "rev-parse", vessel.DefaultBranch);
                AssertEqual(before, after.Trim(), "the remote is unchanged");

                using HttpResponseMessage free = await fx.AuthClient.PostAsync("/api/v1/vessels/" + vessel.Id + "/branches/push",
                    JsonHelper.ToJsonContent(new { Branch = "topic" })).ConfigureAwait(false);
                AssertNotEqual(HttpStatusCode.Conflict, free.StatusCode, "a free branch is not refused by the policy");
            }));

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "Landing Enforcement", cases: cases);
        }

        private static async Task ProtectDefaultAsync(LandingScenario s, CancellationToken token)
        {
            s.VesselList[0].ProtectedBranchPatterns = new List<string> { "main" };
            s.VesselList[0].RequirePullRequestForProtectedBranches = true;
            await s.Database.Vessels.UpdateAsync(s.VesselList[0], token).ConfigureAwait(false);
        }

        private static async Task<Mission> LandAsync(LandingScenario s, CancellationToken token)
        {
            Mission mission = (await s.Database.Missions.ReadAsync(s.Missions[0].Id, token).ConfigureAwait(false))!;
            await s.Landing.HandleMissionCompleteAsync(mission, s.Docks[0]).ConfigureAwait(false);
            return (await s.Database.Missions.ReadAsync(mission.Id, token).ConfigureAwait(false))!;
        }

        private static void AssertRefused(Mission mission, string pattern, LandingModeEnum mode)
        {
            AssertEqual(MissionStatusEnum.LandingFailed, mission.Status, "refused: " + mission.FailureReason);
            AssertEqual(MissionFailureKindEnum.Infra, mission.FailureKind, "a person decides; no rescue mission");
            AssertContains("branch policy", mission.FailureReason ?? "", "names the cause");
            AssertContains("pattern " + pattern, mission.FailureReason ?? "", "names the pattern");
            AssertContains("landing mode here: " + mode, mission.FailureReason ?? "", "names the mode");
        }

        private static async Task<string> HeadAsync(string repo, string branch, CancellationToken token)
        {
            return (await SharedCloneGitFixture.RunGitAsync(repo, token, "rev-parse", "refs/heads/" + branch).ConfigureAwait(false)).Trim();
        }

        private static TestCaseDescriptor Case(string id, string name, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(suiteId: Suite, caseId: id, displayName: name, executeAsync: body, tags: new List<string> { TestTags.Positive });
        }
    }
}
