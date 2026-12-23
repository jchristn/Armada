namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Armada.Runtimes;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// <see cref="ScratchWorkspaceService"/> (AG-6.8, AG-6.17) on both providers: where a workspace is made, what it starts
    /// with, who continues in it, when it goes, who may clean it, that nothing outside its root is touched, the Harbor's
    /// side over the real link, and what a hosted Admiral refuses.
    /// </summary>
    public sealed class ScratchWorkspacesSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.ScratchWorkspaces";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Scratch workspaces", new List<TestCaseDescriptor>
            {
                Case("seeds_from_template_and_artifacts", "A workspace starts with its template and seed artifacts, by plain file name", TestTags.Positive, SeedAsync),
                Case("refuses_a_bad_request", "A template with a path, a missing template or seed, and a persistent one without an employee are refused", TestTags.Negative, BadRequestAsync),
                Case("later_stage_continues", "A later Scratch stage works in the same directory; a None mission gets its own and it goes when the mission ends", TestTags.Positive, ContinueAsync),
                Case("expires_after_its_lineage_closes", "A workspace is kept while its lineage is open, and for the retention after it closes", TestTags.Positive, RetentionAsync),
                Case("persistent_is_kept_and_reused", "An employee's persistent workspace outlives its missions and the next one gets it back", TestTags.Positive, PersistentAsync),
                Case("cleaning", "Only the owner or an administrator cleans, never while the mission runs, and a path outside the root is never removed", TestTags.Negative, CleanAsync),
                Case("tenant_storage_limit", "A tenant over its scratch storage gets no new workspace and the refusal names the limit", TestTags.Negative, LimitAsync),
                Case("hosted_refuses_its_own_host", "A hosted Admiral makes no scratch directory of its own and waits for a Harbor", TestTags.Negative, HostedAsync),
                Case("on_a_harbor", "A hosted tenant's workspace is made, measured and removed on its Harbor", TestTags.Positive, HarborAsync),
                Case("harbor_refuses_other_paths", "A Harbor removes and measures only inside its scratch folder", TestTags.Negative, HarborPathsAsync)
            });
        }

        private static async Task SeedAsync()
        {
            using MeasurementLog measured = new MeasurementLog("armada.workspaces.");
            using Fixture f = await Fixture.CreateAsync().ConfigureAwait(false);
            string template = Path.Combine(f.Service.TemplatesRoot, "report");
            Directory.CreateDirectory(Path.Combine(template, "in"));
            await File.WriteAllTextAsync(Path.Combine(template, "in", "README.txt"), "start here").ConfigureAwait(false);
            Artifact seed = await f.Artifacts.PutAsync(Person("usr_a"), new ArtifactPutRequest { Name = "../../escape.csv", Text = "a,b" }).ConfigureAwait(false);
            Mission mission = await f.MissionAsync(m => m.Workspace = new ScratchWorkspaceRequest { Template = "report", SeedArtifactIds = new List<string> { seed.Id } }).ConfigureAwait(false);
            ScratchWorkspace recorded = (await f.Service.RecordRequestAsync(mission).ConfigureAwait(false))!;
            AssertEqual(ScratchWorkspaceStatusEnum.Pending, recorded.Status);
            AssertFalse(Directory.Exists(f.Service.Root), "nothing is made at dispatch");

            ScratchWorkspace ready = await f.Service.PrepareAsync(mission, null).ConfigureAwait(false);
            AssertEqual(recorded.Id, ready.Id);
            AssertEqual(Path.Combine(f.Service.Root, ready.Id), ready.Path);
            AssertEqual("start here", await File.ReadAllTextAsync(Path.Combine(ready.Path!, "in", "README.txt")).ConfigureAwait(false));
            AssertEqual("a,b", await File.ReadAllTextAsync(Path.Combine(ready.Path!, "escape.csv")).ConfigureAwait(false));
            AssertEqual(1, Directory.EnumerateFiles(f.Data, "escape.csv", SearchOption.AllDirectories).Count(), "only inside the workspace");
            await f.Service.FinishMissionAsync(mission).ConfigureAwait(false);
            AssertEqual(13L, (await f.Service.ReadForMissionAsync(mission.Id).ConfigureAwait(false))!.BytesUsed);
            AssertNull(mission.DockId, "no dock");
            AssertTrue(measured.Sum("armada.workspaces.created.total") >= 1, "the workspace is counted");
        }

        private static async Task BadRequestAsync()
        {
            using Fixture f = await Fixture.CreateAsync().ConfigureAwait(false);
            Directory.CreateDirectory(f.Service.TemplatesRoot);
            foreach (ScratchWorkspaceRequest bad in new[]
            {
                new ScratchWorkspaceRequest { Template = "../secrets" },
                new ScratchWorkspaceRequest { Template = ".." },
                new ScratchWorkspaceRequest { Template = "missing" },
                new ScratchWorkspaceRequest { Persistent = true },
                new ScratchWorkspaceRequest { SeedArtifactIds = new List<string> { "atf_none" } }
            })
            {
                Mission mission = await f.MissionAsync(m => m.Workspace = bad).ConfigureAwait(false);
                await AssertThrowsAsync<ArgumentException>(() => f.Service.RecordRequestAsync(mission)).ConfigureAwait(false);
            }

            Mission dock = await f.MissionAsync(m => { m.WorkspaceKind = WorkspaceKindEnum.Dock; m.Workspace = new ScratchWorkspaceRequest(); }).ConfigureAwait(false);
            await AssertThrowsAsync<ArgumentException>(() => f.Service.ValidateRequestAsync(dock)).ConfigureAwait(false);
            AssertEqual(0L, (await f.Service.EnumerateAsync(Person("usr_a"), new EnumerationQuery()).ConfigureAwait(false)).TotalRecords);
        }

        private static async Task ContinueAsync()
        {
            using Fixture f = await Fixture.CreateAsync().ConfigureAwait(false);
            Mission first = await f.MissionAsync().ConfigureAwait(false);
            ScratchWorkspace made = await f.Service.PrepareAsync(first, null).ConfigureAwait(false);
            await File.WriteAllTextAsync(Path.Combine(made.Path!, "draft.md"), "draft").ConfigureAwait(false);
            await f.EndAsync(first).ConfigureAwait(false);
            await f.Service.FinishMissionAsync(first).ConfigureAwait(false);

            Mission second = await f.MissionAsync(m => m.DependsOnMissionId = first.Id).ConfigureAwait(false);
            ScratchWorkspace same = await f.Service.PrepareAsync(second, null).ConfigureAwait(false);
            AssertEqual(made.Id, same.Id);
            AssertTrue(File.Exists(Path.Combine(same.Path!, "draft.md")));

            Mission none = await f.MissionAsync(m => { m.WorkspaceKind = WorkspaceKindEnum.None; m.DependsOnMissionId = first.Id; }).ConfigureAwait(false);
            ScratchWorkspace own = await f.Service.PrepareAsync(none, null).ConfigureAwait(false);
            AssertNotEqual(made.Id, own.Id);
            AssertEqual(ScratchWorkspaceKindEnum.Ephemeral, own.Kind);
            await f.Service.FinishMissionAsync(none).ConfigureAwait(false);
            AssertFalse(Directory.Exists(own.Path!), "removed when the mission ended");
            AssertTrue(Directory.Exists(same.Path!), "the other stays");

            Dock dock = ScratchWorkspaceService.AsDock(same, second, "cpt_1");
            AssertNull(dock.BranchName, "nothing to land");
            AssertEqual(same.Path, dock.WorktreePath);
        }

        private static async Task RetentionAsync()
        {
            using Fixture f = await Fixture.CreateAsync().ConfigureAwait(false);
            Lineage lineage = await f.Db.Driver.Lineages.CreateAsync(new Lineage { TenantId = Constants.DefaultTenantId }).ConfigureAwait(false);
            Mission mission = await f.MissionAsync(m => m.LineageId = lineage.Id).ConfigureAwait(false);
            ScratchWorkspace workspace = await f.Service.PrepareAsync(mission, null).ConfigureAwait(false);
            await f.EndAsync(mission).ConfigureAwait(false);
            f.Clock.Advance(TimeSpan.FromDays(30));
            AssertEqual(0, await f.Service.SweepAsync().ConfigureAwait(false), "kept while the lineage is open");
            AssertNull((await f.Service.ReadForMissionAsync(mission.Id).ConfigureAwait(false))!.ExpiresUtc);

            f.Clock.Advance(TimeSpan.FromDays(-30));
            AssertTrue(await f.Db.Driver.Lineages.CloseAsync(lineage.Id, null).ConfigureAwait(false));
            AssertEqual(0, await f.Service.SweepAsync().ConfigureAwait(false), "the retention starts now");
            f.Clock.Advance(TimeSpan.FromDays(6));
            AssertEqual(0, await f.Service.SweepAsync().ConfigureAwait(false));
            AssertTrue(Directory.Exists(workspace.Path!));
            f.Clock.Advance(TimeSpan.FromDays(2));
            AssertEqual(1, await f.Service.SweepAsync().ConfigureAwait(false));
            AssertFalse(Directory.Exists(workspace.Path!));
            AssertEqual(ScratchWorkspaceStatusEnum.Cleaned, (await f.Service.ReadForMissionAsync(mission.Id).ConfigureAwait(false))!.Status);
            AssertEqual(0, await f.Service.SweepAsync().ConfigureAwait(false), "once");
        }

        private static async Task PersistentAsync()
        {
            using Fixture f = await Fixture.CreateAsync().ConfigureAwait(false);
            Action<Mission> persistent = m => { m.EmployeeId = "emp_keeper"; m.Workspace = new ScratchWorkspaceRequest { Persistent = true }; };
            Mission first = await f.MissionAsync(persistent).ConfigureAwait(false);
            await f.Service.RecordRequestAsync(first).ConfigureAwait(false);
            ScratchWorkspace made = await f.Service.PrepareAsync(first, null).ConfigureAwait(false);
            await File.WriteAllTextAsync(Path.Combine(made.Path!, "state.txt"), "kept").ConfigureAwait(false);
            await f.EndAsync(first).ConfigureAwait(false);
            f.Clock.Advance(TimeSpan.FromDays(400));
            AssertEqual(0, await f.Service.SweepAsync().ConfigureAwait(false));

            Mission next = await f.MissionAsync(persistent).ConfigureAwait(false);
            await f.Service.RecordRequestAsync(next).ConfigureAwait(false);
            ScratchWorkspace again = await f.Service.PrepareAsync(next, null).ConfigureAwait(false);
            AssertEqual(made.Id, again.Id);
            AssertEqual("kept", await File.ReadAllTextAsync(Path.Combine(again.Path!, "state.txt")).ConfigureAwait(false));
        }

        private static async Task CleanAsync()
        {
            using Fixture f = await Fixture.CreateAsync().ConfigureAwait(false);
            Mission mission = await f.MissionAsync().ConfigureAwait(false);
            ScratchWorkspace workspace = await f.Service.PrepareAsync(mission, null).ConfigureAwait(false);
            mission.Status = MissionStatusEnum.InProgress;
            await f.Db.Driver.Missions.UpdateAsync(mission).ConfigureAwait(false);
            await AssertThrowsAsync<InvalidOperationException>(() => f.Service.CleanAsync(Person("usr_a"), workspace.Id)).ConfigureAwait(false);
            await f.EndAsync(mission).ConfigureAwait(false);
            await AssertThrowsAsync<UnauthorizedAccessException>(() => f.Service.CleanAsync(Person("usr_b"), workspace.Id)).ConfigureAwait(false);
            AuthContext stranger = Person("usr_a");
            stranger.TenantId = "ten_other";
            await AssertThrowsAsync<KeyNotFoundException>(() => f.Service.CleanAsync(stranger, workspace.Id)).ConfigureAwait(false);
            AssertTrue(Directory.Exists(workspace.Path!));
            AssertEqual(ScratchWorkspaceStatusEnum.Cleaned, (await f.Service.CleanAsync(Person("usr_a"), workspace.Id).ConfigureAwait(false)).Status);
            AssertFalse(Directory.Exists(workspace.Path!));

            string outside = Path.Combine(f.Data, "precious");
            Directory.CreateDirectory(outside);
            foreach (string path in new[] { outside, f.Service.Root, Path.Combine(f.Service.Root, "..", "precious") })
            {
                ScratchWorkspace forged = await f.Db.Driver.ScratchWorkspaces.CreateAsync(new ScratchWorkspace { TenantId = Constants.DefaultTenantId, UserId = "usr_a", Status = ScratchWorkspaceStatusEnum.Ready, Path = path }).ConfigureAwait(false);
                await AssertThrowsAsync<InvalidOperationException>(() => f.Service.CleanAsync(Person("usr_a"), forged.Id), path).ConfigureAwait(false);
            }

            AssertTrue(Directory.Exists(outside));
        }

        private static async Task LimitAsync()
        {
            using Fixture f = await Fixture.CreateAsync().ConfigureAwait(false);
            await f.Db.Driver.Tenants.UpsertEntitlementsAsync(new TenantEntitlements { TenantId = Constants.DefaultTenantId, MaxScratchStorageBytes = 100 }).ConfigureAwait(false);
            Mission first = await f.MissionAsync().ConfigureAwait(false);
            ScratchWorkspace workspace = await f.Service.PrepareAsync(first, null).ConfigureAwait(false);
            await File.WriteAllTextAsync(Path.Combine(workspace.Path!, "big.txt"), new string('x', 100)).ConfigureAwait(false);
            await f.Service.FinishMissionAsync(first).ConfigureAwait(false);
            Mission second = await f.MissionAsync().ConfigureAwait(false);
            try
            {
                await f.Service.PrepareAsync(second, null).ConfigureAwait(false);
                AssertTrue(false, "expected a refusal");
            }
            catch (StorageLimitExceededException refused)
            {
                AssertEqual("TenantScratch", refused.Limit);
                AssertEqual(100L, refused.UsedBytes);
            }

            await f.Db.Driver.Tenants.UpsertEntitlementsAsync(new TenantEntitlements { TenantId = Constants.DefaultTenantId }).ConfigureAwait(false);
            Mission later = await f.MissionAsync(m => m.DependsOnMissionId = first.Id).ConfigureAwait(false);
            workspace = (await f.Db.Driver.ScratchWorkspaces.ReadByMissionAsync(first.Id).ConfigureAwait(false))!;
            workspace.MaxBytes = 50;
            await f.Db.Driver.ScratchWorkspaces.UpdateAsync(workspace).ConfigureAwait(false);
            await AssertThrowsAsync<StorageLimitExceededException>(() => f.Service.PrepareAsync(later, null), "over its own cap").ConfigureAwait(false);
            File.Delete(Path.Combine(workspace.Path!, "big.txt"));
            AssertEqual(workspace.Id, (await f.Service.PrepareAsync(later, null).ConfigureAwait(false)).Id, "taken again once files are removed");
        }

        private static async Task HostedAsync()
        {
            using Fixture f = await Fixture.CreateAsync().ConfigureAwait(false);
            f.Settings.HostedMode = true;
            foreach (WorkspaceKindEnum kind in new[] { WorkspaceKindEnum.Scratch, WorkspaceKindEnum.None })
            {
                Mission mission = await f.MissionAsync(m => m.WorkspaceKind = kind).ConfigureAwait(false);
                DockPlacement placement = await f.Service.ResolvePlacementAsync(mission).ConfigureAwait(false);
                AssertTrue(placement.Wait, "it waits for a Harbor");
                AssertContains("hosted", placement.Reason);
                await AssertThrowsAsync<HostedModeRefusedException>(() => f.Service.PrepareAsync(mission, null)).ConfigureAwait(false);
            }

            AssertFalse(Directory.Exists(f.Service.Root));
        }

        private static async Task HarborAsync()
        {
            using Fixture f = await Fixture.CreateAsync().ConfigureAwait(false);
            f.Settings.HostedMode = true;
            HarborConnectionManager manager = new HarborConnectionManager(new HarborService(f.Db.Driver, f.Logging), f.Logging, "http://127.0.0.1:1/mcp");
            f.Service.Harbors = new HarborDockClient(manager);
            HarborDockSettings docks = new HarborDockSettings { DocksDirectory = Path.Combine(f.Data, "harbor", "docks"), ReposDirectory = Path.Combine(f.Data, "harbor", "repos") };
            using InProcessHarbor harbor = await InProcessHarbor.ConnectAsync(manager, "hbr_scratch", Constants.DefaultTenantId, "usr_a", new AgentRuntimeFactory(f.Logging), new[] { "ClaudeCode" }, f.Logging, docks: new HarborDockManager(() => docks, f.Logging)).ConfigureAwait(false);

            Mission mission = await f.MissionAsync().ConfigureAwait(false);
            DockPlacement placement = await f.Service.ResolvePlacementAsync(mission).ConfigureAwait(false);
            AssertEqual("hbr_scratch", placement.HarborId, placement.Reason);
            ScratchWorkspace workspace = await f.Service.PrepareAsync(mission, placement.HarborId).ConfigureAwait(false);
            AssertTrue(HarborDockSettings.IsSameOrUnder(workspace.Path!, docks.DocksDirectory), workspace.Path);
            AssertFalse(Directory.Exists(f.Service.Root), "nothing on the Admiral");
            await File.WriteAllTextAsync(Path.Combine(workspace.Path!, "out.txt"), "12345").ConfigureAwait(false);
            await f.EndAsync(mission).ConfigureAwait(false);
            await f.Service.FinishMissionAsync(mission).ConfigureAwait(false);
            AssertEqual(5L, (await f.Service.ReadForMissionAsync(mission.Id).ConfigureAwait(false))!.BytesUsed, "the Harbor reports its use");
            await f.Service.CleanAsync(Person("usr_a"), workspace.Id).ConfigureAwait(false);
            AssertFalse(Directory.Exists(workspace.Path!));

            List<string> links = await f.Service.Harbors.CheckLinksAsync(Constants.DefaultTenantId, new List<string> { "http://127.0.0.1:1/internal", "file:///etc/hosts" }).ConfigureAwait(false);
            AssertEqual(2, links.Count, "a hosted Admiral asks links on the Harbor, which refuses its own network: " + String.Join("; ", links));
            AssertContains("http://127.0.0.1:1/internal did not answer", links[0]);

            await harbor.DisconnectAsync().ConfigureAwait(false);
            AssertContains("no connected Harbor", String.Join("; ", await f.Service.Harbors.CheckLinksAsync(Constants.DefaultTenantId, new List<string> { "https://example.com" }).ConfigureAwait(false)));
            AssertTrue((await f.Service.ResolvePlacementAsync(await f.MissionAsync().ConfigureAwait(false)).ConfigureAwait(false)).Wait, "without the Harbor it waits");
        }

        private static async Task HarborPathsAsync()
        {
            using Fixture f = await Fixture.CreateAsync().ConfigureAwait(false);
            HarborDockSettings docks = new HarborDockSettings { DocksDirectory = Path.Combine(f.Data, "docks"), ReposDirectory = Path.Combine(f.Data, "repos") };
            string worktree = Path.Combine(docks.DocksDirectory, "app", "cpt");
            Directory.CreateDirectory(worktree);
            string root = HarborScratchDirectories.RootOf(docks);
            foreach (string path in new[] { worktree, root, Path.Combine(root, "..", "app"), "relative", "" })
            {
                foreach (HarborDockOperationEnum operation in new[] { HarborDockOperationEnum.ReclaimScratch, HarborDockOperationEnum.MeasureScratch })
                    AssertFalse(HarborScratchDirectories.Handle(docks, new HarborDockRequest { Operation = operation, WorktreePath = path }).Success, operation + " " + path);
            }

            AssertTrue(Directory.Exists(worktree));
            HarborDockResult made = HarborScratchDirectories.Handle(docks, new HarborDockRequest { Operation = HarborDockOperationEnum.ProvisionScratch, DockName = "../../out" });
            AssertTrue(HarborDockSettings.IsSameOrUnder(made.WorktreePath!, root), made.WorktreePath);
        }

        private static AuthContext Person(string userId)
        {
            return new AuthContext { IsAuthenticated = true, TenantId = Constants.DefaultTenantId, UserId = userId };
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<Task> body)
        {
            return new TestCaseDescriptor(SuiteId, SuiteId + "." + id, name, async token => await body().ConfigureAwait(false), tags: new List<string> { tag });
        }

        private sealed class Fixture : IDisposable
        {
            internal string Data { get; } = TestTemp.NewDirectory("scratch-workspaces");

            internal TestDatabase Db { get; private set; } = null!;

            internal ArmadaSettings Settings { get; } = new ArmadaSettings();

            internal LoggingModule Logging { get; } = LocalLogging.Create(true);

            internal SettableTimeProvider Clock { get; } = new SettableTimeProvider();

            internal ArtifactService Artifacts { get; private set; } = null!;

            internal ScratchWorkspaceService Service { get; private set; } = null!;

            internal static async Task<Fixture> CreateAsync()
            {
                Fixture f = new Fixture();
                f.Logging.Settings.EnableConsole = false;
                // The database stamps a closed lineage with the real time.
                f.Clock.Advance(DateTimeOffset.UtcNow - f.Clock.GetUtcNow());
                f.Settings.DataDirectory = f.Data;
                f.Db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                foreach (string user in new[] { "usr_a", "usr_b" }) await f.Db.Driver.Users.CreateAsync(new UserMaster { Id = user, TenantId = Constants.DefaultTenantId, Email = user + "@example.com" }).ConfigureAwait(false);
                f.Artifacts = new ArtifactService(f.Db.Driver, f.Settings, f.Logging);
                f.Service = new ScratchWorkspaceService(f.Db.Driver, f.Settings, f.Logging) { Artifacts = f.Artifacts, Time = f.Clock };
                return f;
            }

            internal async Task<Mission> MissionAsync(Action<Mission>? configure = null)
            {
                Mission mission = new Mission("Scratch work") { TenantId = Constants.DefaultTenantId, UserId = "usr_a", WorkspaceKind = WorkspaceKindEnum.Scratch };
                configure?.Invoke(mission);
                await Db.Driver.Missions.CreateAsync(mission).ConfigureAwait(false);
                return mission;
            }

            internal async Task EndAsync(Mission mission)
            {
                mission.Status = MissionStatusEnum.Complete;
                mission.CompletedUtc = Clock.GetUtcNow().UtcDateTime;
                await Db.Driver.Missions.UpdateAsync(mission).ConfigureAwait(false);
            }

            public void Dispose()
            {
                Db.Dispose();
                TestTemp.TryDelete(Data);
            }
        }
    }
}
