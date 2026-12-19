namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Releases;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-8.20 in the pipeline: a release that a workflow publishes is claimed, verified and started once, and is never also
    /// pushed by Armada. GitHub is a stub and the registry runs on loopback.
    /// </summary>
    public sealed class ReleaseWorkflowStageSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.ReleaseWorkflowStage";
        private const string Dispatch = PublishingFixture.Repo + "/actions/workflows/release.yml/dispatches";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "The Publish stage of a workflow's release", new List<TestCaseDescriptor>
            {
                Case("started_once", "The workflow is started once, waited for, and the versions are marked as pushed when it ended well", TestTags.Positive, OnceAsync),
                Case("not_verified", "Neither the pipeline nor the tool starts the workflow before Verify passed, without Publish, or for a dry run", TestTags.Negative, NotVerifiedAsync),
                Case("already_there", "A version that is at the registry already stops the release before the workflow starts", TestTags.Negative, AlreadyThereAsync),
                Case("failed", "A workflow that failed is not started again: the registries say whether it published", TestTags.Negative, FailedAsync),
                Case("version", "A commit that says another version is not published", TestTags.Negative, VersionAsync)
            });
        }

        private static async Task OnceAsync(PublishingFixture fx, LocalRegistryHost host)
        {
            ReleaseServices services = Services(fx);
            ReleaseWorkflowStage stage = Stage(fx, services);
            PackageRegistry registry = await RegistryAsync(fx, host).ConfigureAwait(false);
            ReleaseRun run = await RunAsync(fx, stage, registry).ConfigureAwait(false);
            for (int i = 0; i < 3; i++) AssertNotNull(await stage.AdvanceAsync(run, fx.Vessel, new List<PackageRegistry> { registry }).ConfigureAwait(false), "it waits");
            AssertEqual(1, fx.GitHub.CountFor("POST", Dispatch), "started once");
            PublishIntent intent = (await fx.Db.PublishIntents.EnumerateByReleaseAsync(run.ReleaseId).ConfigureAwait(false)).Single();
            AssertTrue(intent.State == PublishIntentStateEnum.Intent && intent.PushStartedUtc.HasValue, "the push may have begun");

            await EndAsync(fx, run, ReleaseWorkflowStateEnum.Succeeded, 55).ConfigureAwait(false);
            AssertNull(await stage.AdvanceAsync(run, fx.Vessel, new List<PackageRegistry> { registry }).ConfigureAwait(false), "published");
            AssertEqual(PublishIntentStateEnum.Pushed, (await fx.Db.PublishIntents.ReadAsync(intent.Id).ConfigureAwait(false))!.State);
            AssertEqual("", String.Join(", ", host.Taken), "Armada pushed nothing itself");
            AssertEqual(1, fx.GitHub.CountFor("POST", Dispatch));
        }

        private static async Task NotVerifiedAsync(PublishingFixture fx, LocalRegistryHost host)
        {
            ReleaseServices services = Services(fx);
            ReleaseWorkflowStage stage = Stage(fx, services);
            PackageRegistry registry = await RegistryAsync(fx, host, authority: false).ConfigureAwait(false);
            ReleaseRun run = await RunAsync(fx, stage, registry).ConfigureAwait(false);
            AssertEqual(ReleaseConditionEnum.PublishAuthority, await BlockedAsync(stage, fx, run, registry).ConfigureAwait(false));
            await GrantAsync(fx, registry).ConfigureAwait(false);
            run.VerifiedCommit = null;
            await fx.Db.ReleaseRuns.UpdateAsync(run).ConfigureAwait(false);
            AssertEqual(ReleaseConditionEnum.VerifyPass, await BlockedAsync(stage, fx, run, registry).ConfigureAwait(false));
            AssertContains("Verify", (await fx.Workflows.StartAsync(fx.Authority.Admin, fx.Vessel.Id, run.ReleaseId).ConfigureAwait(false)).Message!, "the route does not go round it");
            run.VerifiedCommit = PublishingFixture.Commit;
            run.DryRun = true;
            AssertEqual(ReleaseConditionEnum.ApprovedVersion, await BlockedAsync(stage, fx, run, registry).ConfigureAwait(false));
            AssertEqual(0, fx.GitHub.CountFor("POST", Dispatch));
            AssertEqual(0, (await fx.Db.PublishIntents.EnumerateByReleaseAsync(run.ReleaseId).ConfigureAwait(false)).Count, "nothing is claimed");
        }

        private static async Task AlreadyThereAsync(PublishingFixture fx, LocalRegistryHost host)
        {
            ReleaseWorkflowStage stage = Stage(fx, Services(fx));
            PackageRegistry registry = await RegistryAsync(fx, host).ConfigureAwait(false);
            host.SeedNpm("widgets", "2.0.0", new byte[] { 1 });
            ReleaseRun run = await RunAsync(fx, stage, registry).ConfigureAwait(false);
            string stopped = await StoppedAsync(() => stage.AdvanceAsync(run, fx.Vessel, new List<PackageRegistry> { registry })).ConfigureAwait(false);
            AssertContains("already holds", stopped);
            AssertEqual(0, fx.GitHub.CountFor("POST", Dispatch));
        }

        private static async Task FailedAsync(PublishingFixture fx, LocalRegistryHost host)
        {
            ReleaseWorkflowStage stage = Stage(fx, Services(fx));
            PackageRegistry registry = await RegistryAsync(fx, host).ConfigureAwait(false);
            List<PackageRegistry> registries = new List<PackageRegistry> { registry };
            ReleaseRun run = await RunAsync(fx, stage, registry).ConfigureAwait(false);
            await stage.AdvanceAsync(run, fx.Vessel, registries).ConfigureAwait(false);
            await EndAsync(fx, run, ReleaseWorkflowStateEnum.Failed, 55).ConfigureAwait(false);
            AssertContains("Not published", await StoppedAsync(() => stage.AdvanceAsync(run, fx.Vessel, registries)).ConfigureAwait(false));
            AssertContains("Not published", await StoppedAsync(() => stage.AdvanceAsync(run, fx.Vessel, registries)).ConfigureAwait(false), "asked again");
            AssertEqual(1, fx.GitHub.CountFor("POST", Dispatch), "and not started again");
            host.SeedNpm("widgets", "2.0.0", new byte[] { 1 });
            AssertNull(await stage.AdvanceAsync(run, fx.Vessel, registries).ConfigureAwait(false), "it published before it failed");
            AssertEqual(1, fx.GitHub.CountFor("POST", Dispatch));
        }

        private static async Task VersionAsync(PublishingFixture fx, LocalRegistryHost host)
        {
            ReleaseWorkflowStage stage = Stage(fx, Services(fx));
            PackageRegistry registry = await RegistryAsync(fx, host).ConfigureAwait(false);
            string stopped = await StoppedAsync(async () => { await RunAsync(fx, stage, registry, "{\"version\":\"1.9.0\"}").ConfigureAwait(false); return null; }).ConfigureAwait(false);
            AssertContains("2.0.0", stopped);
            AssertContains("land it", stopped);
        }

        private static ReleaseServices Services(PublishingFixture fx)
        {
            fx.Settings.Publishing.LoopbackOnly = true;
            return new ReleaseServices(fx.Db, fx.Settings, fx.Logging, fx.Authority.Authority, new StandingReleaseKeys(), TimeProvider.System);
        }

        private static ReleaseWorkflowStage Stage(PublishingFixture fx, ReleaseServices services)
        {
            return new ReleaseWorkflowStage(fx.Db, fx.Workflows, services.Intents, services.Preconditions, services.Registries);
        }

        private static async Task<PackageRegistry> RegistryAsync(PublishingFixture fx, LocalRegistryHost host, bool authority = true)
        {
            PackageRegistry registry = await fx.Db.Registries.CreateAsync(new PackageRegistry
            {
                TenantId = EmployeeFixture.TenantA, Name = "npm", Kind = RegistryKindEnum.Npm, Url = host.NpmUrl,
                Packages = new List<RegistryPackage> { new RegistryPackage { VesselId = fx.Vessel.Id, TenantId = EmployeeFixture.TenantA, Package = "widgets" } }
            }).ConfigureAwait(false);
            if (authority) await GrantAsync(fx, registry).ConfigureAwait(false);
            return registry;
        }

        private static Task GrantAsync(PublishingFixture fx, PackageRegistry registry)
        {
            return fx.Authority.GrantAsync(fx.Authority.Builder, AuthorityKindEnum.Publish, null, new AuthorityScope(AuthorityScopeKindEnum.Registry, registry.Id), new AuthorityScope(AuthorityScopeKindEnum.Vessel, fx.Vessel.Id));
        }

        private static async Task<ReleaseRun> RunAsync(PublishingFixture fx, ReleaseWorkflowStage stage, PackageRegistry registry, string file = "{\"version\":\"2.0.0\"}")
        {
            Release release = await fx.ReleaseAsync(ReleasePublisherEnum.WorkflowDispatch).ConfigureAwait(false);
            fx.Remote(PublishingFixture.Commit, "[]", null);
            fx.GitHub.Json("POST", Dispatch, "", HttpStatusCode.NoContent);
            fx.Authority.Builder.Duties = new List<DutyEnum> { DutyEnum.Release };
            fx.Authority.Other.Duties = new List<DutyEnum> { DutyEnum.Judge };
            await fx.Db.Employees.UpdateAsync(fx.Authority.Builder).ConfigureAwait(false);
            await fx.Db.Employees.UpdateAsync(fx.Authority.Other).ConfigureAwait(false);
            ReleaseRun run = new ReleaseRun
            {
                ReleaseId = release.Id, TenantId = EmployeeFixture.TenantA, UserId = fx.Authority.Admin.UserId, VesselId = fx.Vessel.Id, EmployeeId = fx.Authority.Builder.Id, VerifierEmployeeId = fx.Authority.Other.Id,
                Stage = ReleaseStageEnum.Publish, BaseCommit = PublishingFixture.Commit, ApprovedVersion = "2.0.0", ApprovedByUserId = fx.Authority.Admin.UserId
            };
            VesselReleaseSettings settings = new VesselReleaseSettings { VesselId = fx.Vessel.Id, Locations = new List<VersionLocation> { new VersionLocation { Path = "package.json", Pattern = "\"version\":\\s*\"([^\"]+)\"" } } };
            await stage.AdoptAsync(run, fx.Vessel, settings, new List<PackageRegistry> { registry }, _ => Task.FromResult<string?>(file)).ConfigureAwait(false);
            run.VerifiedCommit = run.ReleaseCommit;
            await fx.Db.ReleaseRuns.CreateAsync(run).ConfigureAwait(false);
            AssertTrue(ReleaseWorkflowStage.Published(run) && run.ReleaseCommit == PublishingFixture.Commit, "the approved commit is released as it is");
            return run;
        }

        private static async Task EndAsync(PublishingFixture fx, ReleaseRun run, ReleaseWorkflowStateEnum state, long runId)
        {
            ReleaseWorkflow workflow = (await fx.Db.ReleaseWorkflows.ReadAsync(run.TenantId, run.ReleaseId).ConfigureAwait(false))!;
            workflow.State = state;
            workflow.RunId = runId;
            workflow.Message = "It ended.";
            await fx.Db.ReleaseWorkflows.UpdateAsync(workflow).ConfigureAwait(false);
        }

        private static async Task<ReleaseConditionEnum?> BlockedAsync(ReleaseWorkflowStage stage, PublishingFixture fx, ReleaseRun run, PackageRegistry registry)
        {
            try { await stage.AdvanceAsync(run, fx.Vessel, new List<PackageRegistry> { registry }).ConfigureAwait(false); }
            catch (ReleaseBlockedException e) { return e.Condition; }
            return null;
        }

        private static async Task<string> StoppedAsync(Func<Task<string?>> act)
        {
            try { return "went on: " + await act().ConfigureAwait(false); }
            catch (ReleaseStoppedException e) { return e.Message; }
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<PublishingFixture, LocalRegistryHost, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, SuiteId + "." + caseId, displayName, async token =>
            {
                using PublishingFixture fx = await PublishingFixture.CreateAsync().ConfigureAwait(false);
                using LocalRegistryHost host = new LocalRegistryHost();
                await body(fx, host).ConfigureAwait(false);
            }, tags: new List<string> { tag });
        }
    }
}
