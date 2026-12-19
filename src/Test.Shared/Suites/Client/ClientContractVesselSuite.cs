namespace Test.Shared.Suites.Client
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Models;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Armada.Client contract against a live server with a scripted stub captain (<see cref="StubCaptainRuntime"/>):
    /// vessels (get, update, context patch, git status, branches, landing preview, push and merge, build context), fleet actions and
    /// their runs, vessel health with overrides, vessel import through fleet recommendations, and the workspace.
    /// </summary>
    public sealed class ClientContractVesselSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string Suite = "Client.Contract.Vessels";
        private const int LiveTimeoutMs = 60000;
        private readonly StubCaptainBehavior _Behavior = new StubCaptainBehavior();

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("vessel_cleanup", "Vessel cleanup inventory is read-only and cleanup revalidates selected keys", async (c, fx) =>
            {
                VesselSetup setup = await LiveServerSetup.CreateVesselAsync(c, "cleanup");
                string id = setup.Vessel.Id;
                VesselCleanupInventory? inventory = await c.Vessels.GetCleanupInventoryAsync(id);
                AssertEqual(id, inventory?.VesselId, "inventory vessel");
                AssertEqual(inventory!.ResourceCount, inventory.SafeCount + inventory.InUseCount + inventory.UnknownCount, "every resource is classified");
                EnumerationResult<VesselCleanupResource>? resources = await c.Vessels.ListCleanupResourcesAsync(id, new EnumerationQuery { MaxResults = 1000 });
                AssertEqual((long)inventory.ResourceCount, resources?.TotalRecords, "resource page total matches the summary");

                ArmadaApiException? tooMany = null;
                try { await c.Vessels.RunCleanupAsync(id, Enumerable.Range(0, 1001).Select(i => "dock:dck_x" + i).ToList()); }
                catch (ArmadaApiException ex) { tooMany = ex; }
                AssertNotNull(tooMany, "more than 1000 keys is rejected");
                AssertEqual(400, tooMany!.StatusCode, "over the key limit is a 400");

                VesselCleanupResult? result = await c.Vessels.RunCleanupAsync(id, new List<string> { "dock:dck_does_not_exist" });
                AssertNotNull(result, "cleanup result");
                AssertEqual(1, result.Skipped, "a missing key is skipped, not deleted");
                AssertEqual(0, result.Deleted, "nothing deleted");
                AssertEqual(id, result.Inventory.VesselId, "refreshed inventory");

                ArmadaApiException? empty = null;
                try { await c.Vessels.RunCleanupAsync(id, new List<string>()); }
                catch (ArmadaApiException ex) { empty = ex; }
                AssertNotNull(empty, "empty selection is rejected");
                AssertEqual(400, empty.StatusCode, "empty selection is a 400");
            }));

            cases.Add(Case("scaffold", "A new repository is previewed, created and registered, and a refusal carries its problems", async (c, fx) =>
            {
                fx.Settings.Scaffolding.LocalRepositoryRoot = Path.Combine(fx.TempDir, "contract-remotes");
                Fleet fleet = (await c.Fleets.CreateAsync(new Fleet("scaffold " + ClientContract.Suffix())))!;
                VesselScaffoldRequest request = new VesselScaffoldRequest { Name = "contract-" + ClientContract.Suffix(), Account = "acme", FleetId = fleet.Id };
                VesselScaffoldPreview preview = (await c.Vessels.PreviewScaffoldAsync(request))!;
                AssertEqual(VesselScaffoldOutcomeEnum.Registered, preview.Outcome, preview.Message);
                VesselScaffoldResult created = (await c.Vessels.ScaffoldAsync(request))!;
                AssertEqual(preview.RemoteUrl, created.Vessel!.RepoUrl);
                ArmadaApiException? again = null;
                try { await c.Vessels.ScaffoldAsync(request); }
                catch (ArmadaApiException ex) { again = ex; }
                AssertEqual(400, again?.StatusCode ?? 0);
                AssertContains("exists already", again!.Message);
            }));

            cases.Add(Case("tree_waits_and_concurrency", "Voyage tree, mission waits, vessel concurrency and concurrency metrics", async (c, fx) =>
            {
                VesselSetup setup = await LiveServerSetup.CreateVesselAsync(c, "tree");
                string id = setup.Vessel.Id;
                Voyage? voyage = await c.Voyages.CreateAsync(new VoyageCreateRequest
                {
                    Title = "tree " + ClientContract.Suffix(), VesselId = id,
                    Missions = new List<DispatchRequest>
                    {
                        new DispatchRequest { Title = "parent", Description = "p", Key = "p" },
                        new DispatchRequest { Title = "child", Description = "c", ParentKey = "p", BranchStrategy = MissionBranchStrategyEnum.ForkFromParent }
                    }
                });
                AssertNotNull(voyage, "voyage created");
                VoyageTree? tree = await c.Concurrency.GetVoyageTreeAsync(voyage!.Id);
                AssertEqual(2, tree?.TotalMissions, "tree mission count");
                AssertFalse(tree!.Truncated, "a small tree is whole");
                MissionTreeNode parent = tree.Roots.Single(n => n.Mission.Title == "parent");
                string childId = parent.Children.Single().Mission.Id;
                EnumerationResult<MissionWaitInterval>? waits = await c.Concurrency.GetMissionWaitsAsync(childId, new PagedQuery { MaxResults = 10 });
                AssertNotNull(waits, "waits page");
                AssertEqual(10, waits!.MaxResults, "page size honored");
                EnumerationResult<MissionWaitInterval>? newest = await c.Concurrency.EnumerateMissionWaitsAsync(childId, new EnumerationQuery { MaxResults = 5, Order = EnumerationOrderEnum.CreatedDescending });
                AssertEqual(5, newest?.MaxResults, "enumerate page size honored");
                AssertEqual(waits.TotalRecords, newest!.TotalRecords, "both forms count the same waits");
                VesselConcurrency? concurrency = await c.Concurrency.GetVesselAsync(id);
                AssertEqual(id, concurrency?.VesselId, "vessel concurrency");
                ConcurrencyMetrics? metrics = await c.Concurrency.GetMetricsAsync(DateTime.UtcNow.AddHours(-1), DateTime.UtcNow, id);
                AssertEqual(id, metrics?.VesselId, "metrics vessel filter");
                AssertEqual(300, metrics!.BucketSeconds, "a 1 hour window uses 5 minute buckets");
            }));

            cases.Add(Case("vessels_and_branches", "Vessel get, list, update, context patch, git status, branches, landing preview, push and merge a branch, build context", async (c, fx) =>
            {
                VesselSetup setup = await LiveServerSetup.CreateVesselAsync(c, "vessel");
                string id = setup.Vessel.Id;
                AssertEqual(setup.Vessel.Name, (await c.Vessels.GetAsync(id))?.Name, "get vessel");
                AssertTrue((await c.Vessels.ListAsync(new ArmadaPageQuery(100)))!.Objects.Any(v => v.Id == id), "list vessels");
                Vessel edit = (await c.Vessels.GetAsync(id))!;
                edit.ProjectContext = "Contract context";
                AssertEqual("Contract context", (await c.Vessels.UpdateAsync(id, edit))?.ProjectContext, "update vessel");
                Vessel contextPatch = new Vessel();
                contextPatch.StyleGuide = "Contract style";
                Vessel? patched = await c.Vessels.UpdateContextAsync(id, contextPatch);
                AssertEqual("Contract style", patched?.StyleGuide, "update vessel context");
                AssertEqual("Contract context", patched?.ProjectContext, "the context patch keeps the project context");
                AssertEqual(id, (await c.Vessels.GetGitStatusAsync(id))?.VesselId, "git status");

                string branch = "contract/branch-" + ClientContract.Suffix();
                string work = setup.Vessel.WorkingDirectory!;
                LiveServerSetup.Git(work, out _, "checkout", "-b", branch);
                File.WriteAllText(Path.Combine(work, "branch.txt"), "branch\n");
                LiveServerSetup.Git(work, out _, "add", "-A");
                LiveServerSetup.Git(work, out _, "-c", "user.name=Contract", "-c", "user.email=contract@armada.test", "commit", "-m", "Branch change");
                LiveServerSetup.Git(work, out _, "checkout", "main");
                AssertTrue((await c.Vessels.GetBranchesAsync(id))!.Branches.Any(b => b.Name == branch), "branches list the new branch");
                AssertTrue(await c.Vessels.GetBranchCountAsync(id) >= 2, "branch count includes the new branch");
                AssertEqual(branch, (await c.Vessels.GetLandingPreviewAsync(id, branch))?.SourceBranch, "landing preview");
                AssertTrue((await c.Vessels.PushBranchAsync(id, branch))?.Pushed == true, "push");
                // The target must not be the branch checked out in the working directory (the server merges in a
                // temporary worktree of it), so merge into a separate release branch.
                string target = "contract/target-" + ClientContract.Suffix();
                LiveServerSetup.Git(work, out _, "branch", target, "main");
                AssertTrue((await c.Vessels.MergeBranchAsync(id, branch, target, true))?.Merged == true, "merge");
                AssertEqual(0, LiveServerSetup.Git(null, out string catFile, "--git-dir", setup.BarePath, "cat-file", "-e", target + ":branch.txt"), "merged and pushed to the origin (branch.txt exists on the target): " + catFile);

                Captain captain = await LiveServerSetup.CreateCaptainAsync(c, "contract-context");
                _Behavior.OnPrompt = prompt => "## Project context\nA test repository with one README.";
                Vessel? built = await c.Vessels.BuildContextAsync(id, new BuildVesselContextRequest { CaptainId = captain.Id });
                AssertEqual(id, built?.Id, "build context");
            }));

            cases.Add(Case("fleet_actions", "Fleet action CRUD; run on a vessel, run detail, targets, target; ad hoc run; cancel; delete", async (c, fx) =>
            {
                VesselSetup setup = await LiveServerSetup.CreateVesselAsync(c, "actions");
                FleetActionUpsertRequest action = new FleetActionUpsertRequest();
                action.Name = "Contract status " + ClientContract.Suffix();
                action.Kind = FleetActionKindEnum.Command;
                action.CommandText = "git status --short";
                action.TimeoutSeconds = 60;
                action.CommandWindows = "git status --short";
                action.RequiredTools = new() { "git" };
                action.ScanSourceActionKey = "sdk-source";
                action.Inputs = new() { new() { Name = "version", Type = "semver", Required = true } };
                FleetAction created = (await c.FleetActions.CreateAsync(action))!;
                FleetAction? fetchedAction = await c.FleetActions.GetAsync(created.Id);
                AssertEqual(action.Name, fetchedAction?.Name, "get action");
                AssertEqual("git", fetchedAction!.RequiredTools.Single(), "SDK required tools");
                AssertEqual("version", fetchedAction.Inputs.Single().Name, "SDK input definitions");
                AssertEqual("git status --short", fetchedAction.CommandWindows, "SDK Windows command");
                AssertEqual("sdk-source", fetchedAction.ScanSourceActionKey, "SDK scan source");
                action.Description = "updated";
                AssertEqual("updated", (await c.FleetActions.UpdateAsync(created.Id, action))?.Description, "update action");

                await ClientContract.ExpectErrorAsync(() => c.FleetActions.RunAsync(created.Id, new FleetActionRunRequest { VesselIds = new() { setup.Vessel.Id } }), "required version is rejected before dispatch", 400);
                FleetActionRunStartResult run = (await c.FleetActions.RunAsync(created.Id, new FleetActionRunRequest { VesselIds = new List<string> { setup.Vessel.Id }, InputValues = new() { ["version"] = "1.2.3" } }))!;
                AssertTrue(await LiveServerSetup.WaitUntilAsync(async () => (await c.FleetActions.GetRunAsync(run.RunId))?.Run.Status == FleetActionRunStatusEnum.Completed, LiveTimeoutMs), "run completed");
                AssertEqual("1.2.3", (await c.FleetActions.GetRunAsync(run.RunId))!.Run.InputValues["version"], "SDK runtime input snapshot");
                FleetActionRunTargetSummary target = (await c.FleetActions.EnumerateRunTargetsAsync(run.RunId))!.Objects.Single();
                AssertEqual(setup.Vessel.Id, target.VesselId, "target vessel");
                AssertEqual(0, (await c.FleetActions.GetRunTargetAsync(run.RunId, target.Id))?.ExitCode ?? -1, "target exit code");
                await ClientContract.ExpectErrorAsync(() => c.FleetActions.CancelRunAsync(run.RunId), "a finished run cannot be cancelled", 400, 409);

                FleetActionRunRequest adHoc = new FleetActionRunRequest();
                adHoc.VesselIds = new List<string> { setup.Vessel.Id };
                adHoc.Definition = new FleetActionUpsertRequest { Name = "Contract ad hoc", Kind = FleetActionKindEnum.Command, CommandText = "git log -1 --format=%s" };
                FleetActionRunStartResult adHocRun = (await c.FleetActions.RunAdHocAsync(adHoc))!;
                AssertNull(adHocRun.ActionId, "ad hoc run has no saved action");
                AssertTrue(await LiveServerSetup.WaitUntilAsync(async () => (await c.FleetActions.GetRunAsync(adHocRun.RunId))?.Run.Status == FleetActionRunStatusEnum.Completed, LiveTimeoutMs), "ad hoc run completed");
                await c.FleetActions.DeleteAsync(created.Id);
            }));

            cases.Add(Case("vessel_health", "Vessel health evaluate, detail, set and delete an override", async (c, fx) =>
            {
                VesselSetup setup = await LiveServerSetup.CreateVesselAsync(c, "health");
                VesselHealthEvaluationStart? start = await c.VesselHealth.EvaluateAsync(new VesselHealthEvaluateRequest { VesselIds = new List<string> { setup.Vessel.Id } });
                AssertTrue(await LiveServerSetup.WaitUntilAsync(async () => (await c.Jobs.GetAsync(start!.JobId))?.Status == JobStatusEnum.Succeeded, LiveTimeoutMs), "evaluation job completed");
                VesselHealthDetail? detail = await c.VesselHealth.GetAsync(setup.Vessel.Id);
                AssertEqual(setup.Vessel.Id, detail?.Health.VesselId, "health detail");
                VesselHealthDetail? overridden = await c.VesselHealth.SetOverrideAsync(setup.Vessel.Id, VesselHealthCriterionEnum.WorkingTree, VesselHealthStatusEnum.Pass, "contract");
                AssertTrue(overridden!.Overrides.Any(o => o.Criterion == VesselHealthCriterionEnum.WorkingTree), "override set");
                VesselHealthDetail? cleared = await c.VesselHealth.DeleteOverrideAsync(setup.Vessel.Id, VesselHealthCriterionEnum.WorkingTree);
                AssertFalse(cleared!.Overrides.Any(o => o.Criterion == VesselHealthCriterionEnum.WorkingTree), "override removed");
            }));

            cases.Add(Case("vessel_import", "Import: discover, import, batch detail, categorize with the captain, apply fleet recommendations", async (c, fx) =>
            {
                string root = TestTemp.NewDirectory("contract-import");
                foreach (string name in new[] { "contract-alpha", "contract-beta" })
                {
                    string repo = Path.Combine(root, name);
                    Directory.CreateDirectory(repo);
                    LiveServerSetup.Git(repo, out _, "init", "-b", "main");
                    File.WriteAllText(Path.Combine(repo, "README.md"), name + "\n");
                    LiveServerSetup.Git(repo, out _, "add", "-A");
                    LiveServerSetup.Git(repo, out _, "-c", "user.name=Contract", "-c", "user.email=contract@armada.test", "commit", "-m", "Initial");
                }

                VesselDiscoveryRequest discover = new VesselDiscoveryRequest();
                discover.Roots = new List<string> { root };
                VesselImportDiscoverResponse found = (await c.VesselImport.DiscoverAsync(discover))!;
                AssertEqual(2, found.Candidates.Count, "two repositories found");
                VesselImportRequest import = new VesselImportRequest();
                import.BatchId = found.BatchId;
                import.Paths = found.Candidates.Select(i => i.Path).ToList();
                VesselImportResponse imported = (await c.VesselImport.ImportAsync(import))!;
                List<string> vesselIds = new List<string>();
                AssertTrue(await LiveServerSetup.WaitUntilAsync(async () =>
                {
                    VesselImportBatchDetail? detail = await c.VesselImport.GetBatchAsync(imported.BatchId);
                    vesselIds = detail?.Items.Where(i => !String.IsNullOrEmpty(i.VesselId)).Select(i => i.VesselId!).ToList() ?? new List<string>();
                    return vesselIds.Count == 2;
                }, LiveTimeoutMs), "both vessels created");

                Captain captain = await LiveServerSetup.CreateCaptainAsync(c, "contract-categorizer");
                _Behavior.OnPrompt = prompt =>
                {
                    return "{\"fleets\":[{\"name\":\"Contract Imported\",\"description\":\"From the stub captain\",\"vesselIds\":[\"" + String.Join("\",\"", vesselIds) + "\"]}]}";
                };
                await c.VesselImport.CategorizeAsync(imported.BatchId, new VesselImportCategorizationRequest { Enabled = true, CaptainId = captain.Id });
                List<VesselImportFleetRecommendation> recommendations = new List<VesselImportFleetRecommendation>();
                AssertTrue(await LiveServerSetup.WaitUntilAsync(async () =>
                {
                    recommendations = (await c.VesselImport.GetBatchAsync(imported.BatchId))?.FleetRecommendations ?? new List<VesselImportFleetRecommendation>();
                    return recommendations.Count > 0;
                }, LiveTimeoutMs), "captain recommended a fleet: " + String.Join("; ", _Behavior.Errors));

                FleetRecommendationApplyRequest apply = new FleetRecommendationApplyRequest();
                string appliedFleetName = "Contract Imported " + ClientContract.Suffix();
                apply.Fleets.Add(new FleetRecommendationApplyFleet { Name = appliedFleetName, VesselIds = vesselIds });
                FleetRecommendationApplyResult? applied = await c.VesselImport.ApplyFleetRecommendationsAsync(imported.BatchId, apply);
                AssertNotNull(applied, "applied");
                Vessel? moved = await c.Vessels.GetAsync(vesselIds[0]);
                AssertEqual(appliedFleetName, (await c.Fleets.GetAsync(moved!.FleetId!))?.Fleet?.Name, "vessel moved to the new fleet");
            }));

            cases.Add(Case("workspace", "Workspace status, tree, file read and save, directory, rename, delete, search, changes, exec, diff", async (c, fx) =>
            {
                VesselSetup setup = await LiveServerSetup.CreateVesselAsync(c, "workspace");
                string id = setup.Vessel.Id;
                AssertTrue((await c.Workspace.GetStatusAsync(id))?.HasWorkingDirectory == true, "status");
                AssertTrue((await c.Workspace.ListDirectoryAsync(id)).Any(e => e.Name == "README.md"), "tree");
                WorkspaceTreeResult? treePage = await c.Workspace.GetTreeAsync(id, null, new EnumerationQuery { MaxResults = 1 });
                AssertEqual(1, treePage!.Entries.Count, "one entry per page of one");
                AssertTrue(treePage.TotalRecords >= 1 && PageCount.Of(treePage) == treePage.TotalRecords, "tree totals describe the whole directory");
                AssertEqual(0, (await c.Workspace.ListActiveMissionsAsync(id))!.TotalRecords, "no active missions");
                AssertEqual(0, (await c.Workspace.ListAllActiveMissionsAsync(id)).Count, "no active missions across pages");
                EnumerationResult<VesselDependency>? dependencies = await c.VesselHealth.ListDependenciesAsync(id, new EnumerationQuery { MaxResults = 5 });
                AssertEqual(5, dependencies!.MaxResults, "dependency page size");
                AssertEqual((await c.VesselHealth.GetAsync(id))!.DependencyCount, dependencies.TotalRecords, "dependency total matches the health count");
                WorkspaceFileResponse readme = (await c.Workspace.GetFileAsync(id, "README.md"))!;
                AssertEqual("hello\n", readme.Content, "file content");
                AssertTrue((await c.Workspace.SaveFileAsync(id, new WorkspaceSaveRequest { Path = "README.md", Content = "hello contract\n", ExpectedHash = readme.ContentHash }))?.SizeBytes > 0, "save");
                await c.Workspace.CreateDirectoryAsync(id, new WorkspaceCreateDirectoryRequest { Path = "contract-dir" });
                await c.Workspace.SaveFileAsync(id, new WorkspaceSaveRequest { Path = "contract-dir/a.txt", Content = "needle\n" });
                AssertEqual("contract-dir/b.txt", (await c.Workspace.RenameEntryAsync(id, new WorkspaceRenameRequest { Path = "contract-dir/a.txt", NewPath = "contract-dir/b.txt" }))?.NewPath, "rename");
                AssertTrue((await c.Workspace.SearchAsync(id, "needle"))!.TotalMatches >= 1, "search");
                AssertTrue((await c.Workspace.GetChangesAsync(id))!.IsDirty, "changes");
                WorkspaceChangesResult allChanges = (await c.Workspace.ListAllChangesAsync(id))!;
                AssertEqual((int)allChanges.TotalRecords, allChanges.Changes.Count, "every changed file across pages");
                AssertContains("hello contract", (await c.Workspace.GetDiffAsync(id, "README.md"))?.Diff ?? "", "diff");
                AssertNotNull(await c.Workspace.DeleteEntryAsync(id, "contract-dir"), "delete entry");
                WorkspaceExecResult? exec = await c.Workspace.ExecCommandAsync(id, "git status --short", 30);
                AssertEqual(0, exec?.ExitCode ?? -1, "exec: " + exec?.Stderr);
            }));

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "Armada.Client contract: vessels, fleet actions, health, import, workspace (live server, stub captain)", cases: cases);
        }

        #endregion

        #region Private-Methods

        private TestCaseDescriptor Case(string id, string name, Func<ArmadaClient, E2EServerFixture, Task> body)
        {
            return ClientContract.Case(Suite, this, id, name, body, fx => StubCaptainRuntime.Install(fx.Server, _Behavior));
        }

        #endregion
    }
}
