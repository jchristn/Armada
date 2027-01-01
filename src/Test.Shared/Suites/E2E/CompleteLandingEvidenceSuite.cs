namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using Armada.Core.Services;
    using Armada.Runtimes;
    using Armada.Runtimes.Mcp;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// REST and MCP enqueue guards distinguish landing evidence from a false Complete status.
    /// </summary>
    public sealed class CompleteLandingEvidenceSuite : IArmadaTestSuite
    {
        /// <summary>
        /// Build the landing-evidence regressions against a real local server.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            const string suite = "E2E.CompleteLandingEvidence";
            return new TestSuiteDescriptor(suite, "Complete landing evidence", new List<TestCaseDescriptor>
            {
                ReviewTransitionCase("rest_review_without_gate_preserves_lifecycle", false, false),
                ReviewTransitionCase("rest_explicit_review_gate_preserved", false, true),
                ReviewTransitionCase("mcp_explicit_review_gate_preserved", true, true),
                PendingLandingCase("rest_queue_in_progress", false, false),
                PendingLandingCase("mcp_queue_in_progress", true, false),
                PendingLandingCase("rest_pr_in_progress", false, true),
                PendingLandingCase("mcp_pr_in_progress", true, true),
                CompletionCase("rest_manual_integrated", false, LandingModeEnum.None, true, null),
                CompletionCase("mcp_manual_integrated", true, LandingModeEnum.None, true, null),
                CompletionCase("rest_manual_feature_target", false, LandingModeEnum.None, true, "feature/v2.0.0"),
                CompletionCase("mcp_manual_feature_target", true, LandingModeEnum.None, true, "feature/v2.0.0"),
                CompletionCase("rest_manual_unmerged", false, LandingModeEnum.None, false, null),
                CompletionCase("mcp_manual_unmerged", true, LandingModeEnum.None, false, null),
                CompletionCase("rest_missing_commit", false, LandingModeEnum.None, true, "feature/v2.0.0", "missing_commit"),
                CompletionCase("mcp_missing_commit", true, LandingModeEnum.None, true, "feature/v2.0.0", "missing_commit"),
                CompletionCase("rest_unknown_commit", false, LandingModeEnum.None, true, "feature/v2.0.0", "unknown_commit"),
                CompletionCase("mcp_unknown_commit", true, LandingModeEnum.None, true, "feature/v2.0.0", "unknown_commit"),
                CompletionCase("rest_missing_target", false, LandingModeEnum.None, true, "feature/v2.0.0", "missing_target"),
                CompletionCase("mcp_missing_target", true, LandingModeEnum.None, true, "feature/v2.0.0", "missing_target"),
                CompletionCase("rest_stale_target", false, LandingModeEnum.None, true, "feature/v2.0.0", "stale_target"),
                CompletionCase("mcp_stale_target", true, LandingModeEnum.None, true, "feature/v2.0.0", "stale_target"),
                CompletionCase("rest_fetch_failure", false, LandingModeEnum.None, true, "feature/v2.0.0", "fetch_failure"),
                CompletionCase("mcp_fetch_failure", true, LandingModeEnum.None, true, "feature/v2.0.0", "fetch_failure"),
                CompletionCase("rest_branch_moved", false, LandingModeEnum.None, true, "feature/v2.0.0", "branch_moved"),
                CompletionCase("mcp_branch_moved", true, LandingModeEnum.None, true, "feature/v2.0.0", "branch_moved"),
                CompletionCase("rest_dirty", false, LandingModeEnum.None, true, "feature/v2.0.0", "dirty"),
                CompletionCase("mcp_dirty", true, LandingModeEnum.None, true, "feature/v2.0.0", "dirty"),
                CompletionCase("rest_held", false, LandingModeEnum.None, true, "feature/v2.0.0", "held"),
                CompletionCase("mcp_held", true, LandingModeEnum.None, true, "feature/v2.0.0", "held"),
                CompletionCase("rest_review", false, LandingModeEnum.None, true, "feature/v2.0.0", "review"),
                CompletionCase("mcp_review", true, LandingModeEnum.None, true, "feature/v2.0.0", "review"),
                CompletionCase("rest_harbor", false, LandingModeEnum.None, true, "feature/v2.0.0", "harbor"),
                CompletionCase("mcp_harbor", true, LandingModeEnum.None, true, "feature/v2.0.0", "harbor"),
                CompletionCase("rest_disconnected_harbor", false, LandingModeEnum.None, true, "feature/v2.0.0", "disconnected_harbor"),
                CompletionCase("mcp_disconnected_harbor", true, LandingModeEnum.None, true, "feature/v2.0.0", "disconnected_harbor"),
                CompletionCase("rest_harbor_config_change", false, LandingModeEnum.None, true, "feature/v2.0.0", "harbor_config_change"),
                CompletionCase("mcp_harbor_config_change", true, LandingModeEnum.None, true, "feature/v2.0.0", "harbor_config_change"),
                CompletionCase("rest_harbor_mission_change", false, LandingModeEnum.None, true, "feature/v2.0.0", "harbor_mission_change"),
                CompletionCase("mcp_harbor_mission_change", true, LandingModeEnum.None, true, "feature/v2.0.0", "harbor_mission_change"),
                CompletionCase("rest_mission_target", false, LandingModeEnum.None, true, "feature/v2.0.0", "mission_target"),
                CompletionCase("mcp_mission_target", true, LandingModeEnum.None, true, "feature/v2.0.0", "mission_target"),
                CompletionCase("rest_automatic", false, LandingModeEnum.LocalMerge, false, null),
                CompletionCase("mcp_automatic", true, LandingModeEnum.LocalMerge, false, null),
                new TestCaseDescriptor(suiteId: suite, caseId: "enqueue_complete_without_evidence_reports_mismatch", displayName: "REST and MCP require landing evidence", tags: new List<string> { TestTags.Negative }, executeAsync: async _ =>
                {
                    E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                    LoggingModule logging = LocalLogging.Create();
                    using DatabaseDriver db = DatabaseDriverFactory.Create(new DatabaseSettings { Type = DatabaseTypeEnum.Sqlite, Filename = Path.Combine(fx.TempDir, "armada.db") }, logging);
                    await db.InitializeAsync().ConfigureAwait(false);
                    Vessel vessel = await db.Vessels.CreateAsync(new Vessel("landing-evidence", "https://example.invalid/repo.git") { TenantId = Constants.DefaultTenantId }).ConfigureAwait(false);
                    Mission mission = await db.Missions.CreateAsync(new Mission("false complete") { TenantId = Constants.DefaultTenantId, VesselId = vessel.Id, Status = MissionStatusEnum.Complete }).ConfigureAwait(false);
                    using McpToolClient mcp = new McpToolClient("http://127.0.0.1:" + fx.McpPort + "/mcp", null, new Dictionary<string, string> { ["Authorization"] = "Bearer " + fx.AdminToken });
                    await mcp.InitializeAsync().ConfigureAwait(false);
                    foreach (string? commit in new string?[] { null, "", "landed-commit" })
                    {
                        mission.CommitHash = commit;
                        await db.Missions.UpdateAsync(mission).ConfigureAwait(false);
                        MergeEntry entry = new MergeEntry("armada/unlanded", "main") { MissionId = mission.Id, VesselId = vessel.Id };
                        using HttpResponseMessage response = await fx.AuthClient.PostAsync("/api/v1/merge-queue", JsonHelper.ToJsonContent(entry)).ConfigureAwait(false);
                        AssertEqual(HttpStatusCode.Conflict, response.StatusCode, "Complete cannot silently enqueue");
                        string body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                        Armada.Runtimes.Mcp.McpToolCallResult result = await mcp.CallToolResultAsync("enqueue_merge", JsonHelper.Serialize(new { missionId = mission.Id, vesselId = vessel.Id, branchName = entry.BranchName })).ConfigureAwait(false);
                        McpToolError error = JsonHelper.Deserialize<McpToolError>(result.Text);
                        AssertEqual(McpToolErrorCodeEnum.Conflict, error.ErrorCode, result.Text);
                        if (String.IsNullOrEmpty(commit))
                        {
                            AssertContains("status mismatch", body);
                            AssertContains("status mismatch", result.Text);
                            AssertFalse(body.Contains("already landed", StringComparison.Ordinal), body);
                            AssertFalse(result.Text.Contains("already landed", StringComparison.Ordinal), result.Text);
                        }
                        else
                        {
                            AssertContains("already landed", body);
                            AssertContains(commit!, result.Text);
                        }
                    }
                    AssertFalse((await db.MergeEntries.EnumerateAsync().ConfigureAwait(false)).Any(e => e.MissionId == mission.Id), "refusals never create queue entries");
                    AssertEqual(MissionStatusEnum.Complete, (await db.Missions.ReadAsync(mission.Id).ConfigureAwait(false))!.Status, "guard does not silently rewrite status");
                })
            });
        }
        private TestCaseDescriptor ReviewTransitionCase(string id, bool useMcp, bool requiresReview)
        {
            return new TestCaseDescriptor("E2E.CompleteLandingEvidence", id, id, async token =>
            {
                E2EServerFixture server = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                DatabaseDriver db = server.Server.Database;
                using McpToolClient mcp = new McpToolClient("http://127.0.0.1:" + server.McpPort + "/mcp", null, new Dictionary<string, string> { ["Authorization"] = "Bearer " + server.AdminToken });
                await mcp.InitializeAsync().ConfigureAwait(false);
                foreach (MissionModeEnum mode in new[] { MissionModeEnum.Implementation, MissionModeEnum.Audit, MissionModeEnum.Research })
                {
                    foreach (MissionStatusEnum target in new[] { MissionStatusEnum.InProgress, MissionStatusEnum.Failed, MissionStatusEnum.Complete, MissionStatusEnum.Cancelled })
                    {
                        Mission mission = await db.Missions.CreateAsync(new Mission(id)
                        {
                            Status = MissionStatusEnum.Review, Mode = mode, RequiresReview = requiresReview,
                            StartedUtc = DateTime.UtcNow.AddSeconds(-1)
                        }, token).ConfigureAwait(false);
                        AssertEqual(requiresReview, (await db.Missions.ReadAsync(mission.Id, token).ConfigureAwait(false))!.RequiresReview, "persisted review policy");
                        bool refused = target == MissionStatusEnum.Cancelled || requiresReview
                            || (mode == MissionModeEnum.Implementation && target == MissionStatusEnum.Complete);
                        string body;
                        if (useMcp)
                        {
                            Armada.Runtimes.Mcp.McpToolCallResult response = await mcp.CallToolResultAsync("transition_mission_status", JsonHelper.Serialize(new { missionId = mission.Id, status = target.ToString() })).ConfigureAwait(false);
                            body = response.Text;
                            AssertEqual(refused, response.IsError, body);
                            if (refused) AssertEqual(McpToolErrorCodeEnum.Conflict, JsonHelper.Deserialize<McpToolError>(body).ErrorCode, body);
                        }
                        else
                        {
                            using HttpResponseMessage response = await server.AuthClient.PutAsync("/api/v1/missions/" + mission.Id + "/status", JsonHelper.ToJsonContent(new { Status = target.ToString() })).ConfigureAwait(false);
                            body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                            HttpStatusCode expected = target == MissionStatusEnum.Cancelled ? HttpStatusCode.BadRequest
                                : refused ? HttpStatusCode.Conflict : HttpStatusCode.OK;
                            AssertEqual(expected, response.StatusCode, mode + " -> " + target + ": " + body);
                        }
                        Mission stored = (await db.Missions.ReadAsync(mission.Id, token).ConfigureAwait(false))!;
                        AssertEqual(refused ? MissionStatusEnum.Review : target, stored.Status);
                        if (refused)
                        {
                            AssertContains(target == MissionStatusEnum.Cancelled ? "Invalid transition" : requiresReview ? "review gate" : "active dock", body);
                            AssertNull(stored.CompletedUtc);
                            AssertEqual(mission.LastUpdateUtc, stored.LastUpdateUtc, "refusal preserves the mission version");
                        }
                        else if (target != MissionStatusEnum.InProgress)
                        {
                            AssertNotNull(stored.CompletedUtc);
                            AssertNotNull(stored.TotalRuntimeMs);
                        }
                    }
                }
            }, tags: new List<string> { TestTags.Reliability });
        }

        private TestCaseDescriptor PendingLandingCase(string id, bool useMcp, bool pullRequest)
        {
            return new TestCaseDescriptor("E2E.CompleteLandingEvidence", id, id, async token =>
            {
                E2EServerFixture server = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                DatabaseDriver db = server.Server.Database;
                RealLandingFixture fx = await RealLandingFixture.CreateAsync(db, pullRequest ? LandingModeEnum.PullRequest : LandingModeEnum.MergeQueue).ConfigureAwait(false);
                Armada.Core.Services.Interfaces.IMissionService missions = server.Server.Admiral.Missions;
                Func<Mission, Dock, Task>? original = missions.OnMissionComplete;
                // Hold the external landing at its asynchronous boundary so response assertions cannot race a merge worker.
                missions.OnMissionComplete = async (mission, dock) =>
                {
                    if (mission.Id != fx.Mission.Id) { if (original != null) await original(mission, dock).ConfigureAwait(false); return; }
                    if (pullRequest)
                    {
                        mission.PrUrl = "https://example.invalid/pull/1";
                        AssertTrue(await server.Server.Admiral.Transitions.TryTransitionAsync(mission, new[] { MissionStatusEnum.WorkProduced }, MissionStatusEnum.PullRequestOpen).ConfigureAwait(false));
                    }
                    else
                        await db.MergeEntries.CreateAsync(new MergeEntry(mission.BranchName!, "main") { MissionId = mission.Id, VesselId = mission.VesselId, Status = MergeStatusEnum.Queued }).ConfigureAwait(false);
                };
                try
                {
                    Armada.Server.Responses.MissionLandingResult result;
                    if (useMcp)
                    {
                        using McpToolClient mcp = new McpToolClient("http://127.0.0.1:" + server.McpPort + "/mcp", null, new Dictionary<string, string> { ["Authorization"] = "Bearer " + server.AdminToken });
                        await mcp.InitializeAsync().ConfigureAwait(false);
                        Armada.Runtimes.Mcp.McpToolCallResult response = await mcp.CallToolResultAsync("transition_mission_status", JsonHelper.Serialize(new { missionId = fx.Mission.Id, status = "Complete" })).ConfigureAwait(false);
                        AssertFalse(response.IsError, response.Text);
                        result = JsonHelper.Deserialize<Armada.Server.Responses.MissionLandingResult>(response.Text);
                    }
                    else
                    {
                        using HttpResponseMessage response = await server.AuthClient.PutAsync("/api/v1/missions/" + fx.Mission.Id + "/status", JsonHelper.ToJsonContent(new { Status = "Complete" })).ConfigureAwait(false);
                        AssertEqual(HttpStatusCode.Accepted, response.StatusCode);
                        result = JsonHelper.Deserialize<Armada.Server.Responses.MissionLandingResult>(await response.Content.ReadAsStringAsync().ConfigureAwait(false));
                    }
                    AssertEqual("in_progress", result.Status);
                    AssertEqual(fx.Mission.Id, result.MissionId);
                    AssertEqual<MissionStatusEnum?>(pullRequest ? MissionStatusEnum.PullRequestOpen : MissionStatusEnum.WorkProduced, result.MissionStatus);
                    AssertNull((await db.Missions.ReadAsync(fx.Mission.Id).ConfigureAwait(false))!.CompletedUtc);
                    AssertTrue((await db.Docks.ReadAsync(fx.Dock.Id).ConfigureAwait(false))!.Active);
                }
                finally { missions.OnMissionComplete = original; }
            }, tags: new List<string> { TestTags.Reliability });
        }

        private TestCaseDescriptor CompletionCase(string id, bool useMcp, LandingModeEnum mode, bool integrated, string? targetBranch, string? scenario = null)
        {
            return new TestCaseDescriptor("E2E.CompleteLandingEvidence", id, id, async token =>
            {
                E2EServerFixture server = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                LoggingModule logging = LocalLogging.Create();
                using DatabaseDriver db = DatabaseDriverFactory.Create(new DatabaseSettings { Type = DatabaseTypeEnum.Sqlite, Filename = Path.Combine(server.TempDir, "armada.db") }, logging);
                await db.InitializeAsync().ConfigureAwait(false);
                RealLandingFixture fx = await RealLandingFixture.CreateAsync(db, mode).ConfigureAwait(false);
                Voyage voyage = await db.Voyages.CreateAsync(new Voyage(id) { Status = VoyageStatusEnum.InProgress, LandingMode = mode }).ConfigureAwait(false);
                Captain captain = await db.Captains.CreateAsync(new Captain(id) { State = CaptainStateEnum.Idle }).ConfigureAwait(false);
                fx.Mission.Status = MissionStatusEnum.Pending;
                await db.Missions.UpdateAsync(fx.Mission).ConfigureAwait(false);
                AssertTrue(await db.Captains.TryClaimAsync(captain.Id, fx.Mission.Id, fx.Dock.Id).ConfigureAwait(false));
                fx.Dock.CaptainId = captain.Id;
                await db.Docks.UpdateAsync(fx.Dock).ConfigureAwait(false);
                fx.Mission.Status = MissionStatusEnum.WorkProduced;
                fx.Mission.CaptainId = captain.Id;
                fx.Mission.VoyageId = voyage.Id;
                await db.Missions.UpdateAsync(fx.Mission).ConfigureAwait(false);
                if (integrated)
                {
                    // Publish the integration ref after the dock's last fetch; the call must refresh it.
                    await HarborDockGitFixture.GitAsync(fx.Repos.Work, "push", "origin", fx.WorkCommit + ":refs/heads/" + (targetBranch ?? "main")).ConfigureAwait(false);
                }
                if (mode == LandingModeEnum.None)
                {
                    fx.Vessel.LandingMode = LandingModeEnum.MergeAndPush; // Voyage None must override the vessel.
                    await db.Vessels.UpdateAsync(fx.Vessel).ConfigureAwait(false);
                }
                RecordingHostCommandExecutor commands = new RecordingHostCommandExecutor();
                bool changedDuringVerification = false;
                HookedHostCommands hostCommands = new HookedHostCommands(async (request, cancellation) =>
                {
                    HostCommandResult response = await commands.RunAsync(request, cancellation).ConfigureAwait(false);
                    if (!changedDuringVerification && request.Arguments.Contains("--is-ancestor"))
                    {
                        if (scenario == "harbor_config_change")
                        {
                            voyage.LandingMode = LandingModeEnum.LocalMerge;
                            await db.Voyages.UpdateAsync(voyage, cancellation).ConfigureAwait(false);
                        }
                        if (scenario == "harbor_mission_change")
                        {
                            Mission edited = (await db.Missions.ReadAsync(fx.Mission.Id, cancellation).ConfigureAwait(false))!;
                            edited.Description = "Concurrent operator edit";
                            await db.Missions.UpdateAsync(edited, cancellation).ConfigureAwait(false);
                        }
                        changedDuringVerification = true;
                    }
                    return response;
                });
                // A dock is two levels down (docks/vessel/dock). The Harbor refuses to remove a direct child of its docks folder.
                using InProcessHarbor? harbor = scenario?.StartsWith("harbor", StringComparison.Ordinal) == true || scenario == "disconnected_harbor"
                    ? await InProcessHarbor.ConnectAsync(server.Server.HarborConnections, "hbr_" + Guid.NewGuid().ToString("N"), Constants.DefaultTenantId,
                        Constants.DefaultUserId, new AgentRuntimeFactory(logging), new[] { "git" }, logging, commands: hostCommands,
                        docks: new HarborDockManager(() => new HarborDockSettings { DocksDirectory = Path.GetDirectoryName(Path.GetDirectoryName(fx.Dock.WorktreePath))!, ReposDirectory = Path.GetDirectoryName(fx.Repos.VesselRepo)! }, logging)).ConfigureAwait(false)
                    : null;
                if (harbor != null)
                {
                    fx.Dock.HarborId = harbor.HarborId;
                    fx.Dock.RepositoryPath = fx.Repos.VesselRepo;
                    await db.Docks.UpdateAsync(fx.Dock).ConfigureAwait(false);
                    fx.Vessel.LocalPath = Path.Combine(server.TempDir, "not-on-admiral");
                    fx.Vessel.WorkingDirectory = null;
                    await db.Vessels.UpdateAsync(fx.Vessel).ConfigureAwait(false);
                    DockHost host = new DockHostResolver(fx.Git, logging, server.Server.HarborConnections).ForDock(fx.Dock);
                    AssertEqual(fx.WorkCommit, await host.Git.GetHeadCommitHashAsync(fx.Dock.WorktreePath!).ConfigureAwait(false), "capture sees a known request before completion");
                    AssertTrue(commands.Commands.Any(c => c.Contains("rev-parse", StringComparison.Ordinal)));
                    commands.Commands.Clear();
                    if (scenario == "disconnected_harbor") harbor.Dispose();
                }
                string errorText = "not verifiably integrated";
                if (scenario == "harbor_config_change" || scenario == "harbor_mission_change") errorText = "changed during verification";
                if (scenario == "mission_target") { targetBranch = fx.Mission.BranchName; errorText = "integration branch"; }
                if (scenario == "missing_commit") fx.Mission.CommitHash = null;
                if (scenario == "unknown_commit") fx.Mission.CommitHash = new string('0', 40);
                if (scenario == "missing_target") targetBranch = "does-not-exist";
                if (scenario == "stale_target")
                {
                    await fx.Git.FetchRemotesAsync(fx.Repos.VesselRepo).ConfigureAwait(false);
                    await HarborDockGitFixture.GitAsync(fx.Repos.Work, "push", "--force", "origin", "main:refs/heads/" + targetBranch).ConfigureAwait(false);
                }
                if (scenario == "fetch_failure") await HarborDockGitFixture.GitAsync(fx.Repos.VesselRepo, "remote", "set-url", "origin", Path.Combine(server.TempDir, "missing-origin")).ConfigureAwait(false);
                if (scenario == "branch_moved") await HarborDockGitFixture.CommitFileAsync(fx.Dock.WorktreePath!, "later.txt", "later", "Additional work").ConfigureAwait(false);
                if (scenario == "dirty") await File.WriteAllTextAsync(Path.Combine(fx.Dock.WorktreePath!, "uncommitted.txt"), "keep this").ConfigureAwait(false);
                if (scenario == "held")
                {
                    await db.DispatchTerms.ApplyToMissionAsync(fx.Mission.Id, new DispatchTerms { RequestedByEmployeeId = "emp_test", LandingHeld = true }).ConfigureAwait(false);
                    AssertTrue((await db.Missions.ReadAsync(fx.Mission.Id).ConfigureAwait(false))!.LandingHeld, "fixture hold is persisted");
                    errorText = "held";
                }
                if (scenario == "review") { fx.Mission.Status = MissionStatusEnum.Review; fx.Mission.RequiresReview = true; errorText = "review gate"; }
                await db.Missions.UpdateAsync(fx.Mission).ConfigureAwait(false);
                bool expectedComplete = (integrated || mode == LandingModeEnum.LocalMerge) && (scenario == null || scenario == "harbor");
                using McpToolClient mcp = new McpToolClient("http://127.0.0.1:" + server.McpPort + "/mcp", null, new Dictionary<string, string> { ["Authorization"] = "Bearer " + server.AdminToken });
                await mcp.InitializeAsync().ConfigureAwait(false);
                if (useMcp)
                {
                    object args = targetBranch == null
                        ? new { missionId = fx.Mission.Id, status = "Complete" }
                        : (object)new { missionId = fx.Mission.Id, status = "Complete", targetBranch };
                    Armada.Runtimes.Mcp.McpToolCallResult result = await mcp.CallToolResultAsync("transition_mission_status", JsonHelper.Serialize(args)).ConfigureAwait(false);
                    AssertEqual(!expectedComplete, result.IsError, result.Text);
                    if (!expectedComplete)
                    {
                        AssertEqual(McpToolErrorCodeEnum.Conflict, JsonHelper.Deserialize<McpToolError>(result.Text).ErrorCode);
                        AssertContains(errorText, result.Text);
                    }
                }
                else
                {
                    using HttpResponseMessage response = await server.AuthClient.PutAsync("/api/v1/missions/" + fx.Mission.Id + "/status", JsonHelper.ToJsonContent(new { Status = "Complete", TargetBranch = targetBranch })).ConfigureAwait(false);
                    string body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                    AssertEqual(expectedComplete ? HttpStatusCode.OK : HttpStatusCode.Conflict, response.StatusCode, body);
                    if (!expectedComplete) AssertContains(errorText, body);
                }
                Mission stored = (await db.Missions.ReadAsync(fx.Mission.Id).ConfigureAwait(false))!;
                AssertEqual(expectedComplete ? MissionStatusEnum.Complete : fx.Mission.Status, stored.Status, "requested status is actually stored");
                if (expectedComplete)
                {
                    AssertNotNull(stored.CompletedUtc);
                    AssertTrue((await db.Events.EnumerateAsync(new EnumerationQuery { MissionId = stored.Id, MaxResults = 100 }).ConfigureAwait(false)).Objects.Any(e => e.MissionId == stored.Id && e.EventType == "mission.completed"), "completion event");
                    if (harbor != null)
                    {
                        AssertTrue(commands.Commands.Any(c => c.Contains("fetch", StringComparison.Ordinal)), "fetch ran on the Harbor");
                        AssertTrue(commands.Commands.Any(c => c.Contains("merge-base --is-ancestor", StringComparison.Ordinal)), "ancestry ran on the Harbor");
                    }
                    AssertEqual(VoyageStatusEnum.Complete, (await db.Voyages.ReadAsync(voyage.Id).ConfigureAwait(false))!.Status);
                    // The manual path must release the dock's stale captain ownership before deletion.
                    if (mode == LandingModeEnum.None)
                    {
                        AssertFalse((await db.Docks.ReadAsync(fx.Dock.Id).ConfigureAwait(false))!.Active);
                        AssertEqual(CaptainStateEnum.Idle, (await db.Captains.ReadAsync(captain.Id).ConfigureAwait(false))!.State);
                        if (useMcp)
                        {
                            Armada.Runtimes.Mcp.McpToolCallResult deleted = await mcp.CallToolResultAsync("delete_dock", JsonHelper.Serialize(new { dockId = fx.Dock.Id })).ConfigureAwait(false);
                            AssertFalse(deleted.IsError, deleted.Text);
                        }
                        else
                        {
                            using HttpResponseMessage deleted = await server.AuthClient.DeleteAsync("/api/v1/docks/" + fx.Dock.Id).ConfigureAwait(false);
                            AssertEqual(HttpStatusCode.NoContent, deleted.StatusCode);
                        }
                        AssertNull(await db.Docks.ReadAsync(fx.Dock.Id).ConfigureAwait(false));
                    }
                }
                else
                {
                    AssertNull(stored.CompletedUtc);
                    if (scenario == "harbor_mission_change") AssertEqual("Concurrent operator edit", stored.Description, "newer metadata preserved");
                    if (scenario == "harbor_config_change") AssertEqual(LandingModeEnum.LocalMerge, (await db.Voyages.ReadAsync(voyage.Id).ConfigureAwait(false))!.LandingMode, "newer configuration preserved");
                    Dock retained = (await db.Docks.ReadAsync(fx.Dock.Id).ConfigureAwait(false))!;
                    AssertTrue(retained.Active);
                    AssertEqual(captain.Id, retained.CaptainId);
                    AssertTrue(Directory.Exists(retained.WorktreePath));
                }
            }, tags: new List<string> { TestTags.Reliability });
        }
    }
}
