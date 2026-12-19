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
    using Armada.Core.Services.Releases;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Dependent updates (AG-8.16): order, batches, circles, one root for all of it, a release that would go round, and the
    /// approval that a dependent's own release needs.
    /// </summary>
    public sealed class PropagationsSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.Propagations";
        private static readonly string Tenant = Constants.DefaultTenantId;

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Propagations", new List<TestCaseDescriptor>
            {
                Case("order_and_batches", "Dependents go in order, in batches no wider than the fan-out width, and a batch waits for the one before", TestTags.Positive, OrderAsync),
                Case("own_employee", "The updates are done by the Build employee of the organization that released, else by the built-in one", TestTags.Positive, OwnEmployeeAsync),
                Case("one_root", "Every update is a lineage caused by the release and counts on the release's root", TestTags.Positive, OneRootAsync),
                Case("one_per_release", "A release that did not ship opens nothing, and a second request returns the first propagation", TestTags.Negative, OncePerReleaseAsync),
                Case("cycle", "Repositories in a circle are named and left for a person, and the others go on", TestTags.Negative, CycleAsync),
                Case("propagates_back", "A dependent's release never updates a repository that was released earlier in its chain", TestTags.Negative, PropagatesBackAsync),
                Case("own_approval", "A dependent ships only with an approval of its own: by a person, for it, for that version, after the update and for this work", TestTags.Negative, OwnApprovalAsync),
                Case("run_cannot_ship", "A run of an update cannot mark a release shipped, by creating, updating or linking it", TestTags.Negative, RunCannotShipAsync),
                Case("pipeline_publishes", "A repository whose default pipeline has a Release stage is left for a person", TestTags.Negative, PipelinePublishesAsync),
                Case("freeze_holds", "A freeze on the release's lineage holds the updates that have not started", TestTags.Negative, FreezeAsync),
                Case("failure_and_restart", "A failed update does not stop the next batch, and a restart starts no second update", TestTags.Negative, RestartAsync)
            });
        }

        private static async Task OrderAsync(CancellationToken ct)
        {
            using PropagationFixture fx = await PropagationFixture.CreateAsync().ConfigureAwait(false);
            fx.Harness.Settings.Guards.FanOutWidth.Limit = 2;
            await fx.VesselAsync("Core").ConfigureAwait(false);
            foreach (string name in new[] { "Ant", "Bee", "Cat" }) await fx.VesselAsync(name, "Core").ConfigureAwait(false);
            await fx.VesselAsync("Dog", "Core", "Cat").ConfigureAwait(false);
            await fx.VesselAsync("Eel", "Cat").ConfigureAwait(false);
            Release release = await fx.ReleaseAsync("Core").ConfigureAwait(false);

            List<PropagationTarget> preview = await fx.Propagations.PreviewAsync(Tenant, fx.Vessels["Core"].Id, null, null, ct).ConfigureAwait(false);
            AssertEqual("Ant:0,Bee:0,Cat:1,Dog:2", Layout(preview), "Eel does not use what was released");
            AssertEqual(0L, (await fx.Db.Propagations.EnumerateAsync(new EnumerationQuery(), Tenant, null, ct).ConfigureAwait(false)).TotalRecords, "a preview stores nothing");

            Propagation propagation = await fx.OpenAsync(release).ConfigureAwait(false);
            AssertEqual("Ant:0,Bee:0,Cat:1,Dog:2", Layout(propagation.Targets));
            AssertEqual("Core", propagation.Packages.Single());
            AssertEqual(2, propagation.BatchWidth);
            propagation = await fx.TickAsync(propagation.Id).ConfigureAwait(false);
            AssertEqual("Running,Running,Waiting,Waiting", States(propagation));
            AssertEqual(2, fx.Harness.Dispatcher.ActiveCount);
            propagation = await fx.TickAsync(propagation.Id).ConfigureAwait(false);
            AssertEqual("Running,Running,Waiting,Waiting", States(propagation), "the second batch waits");

            fx.Finish();
            await fx.TickAsync(propagation.Id).ConfigureAwait(false);
            propagation = await fx.TickAsync(propagation.Id).ConfigureAwait(false);
            AssertEqual("Updated,Updated,Running,Waiting", States(propagation));
            fx.Finish();
            await fx.TickAsync(propagation.Id).ConfigureAwait(false);
            await fx.TickAsync(propagation.Id).ConfigureAwait(false);
            fx.Finish();
            propagation = await fx.TickAsync(propagation.Id).ConfigureAwait(false);
            AssertEqual(PropagationStateEnum.Completed, propagation.State, propagation.Message);
            AssertNotNull(propagation.CompletedUtc);
            AssertEqual(2, fx.Harness.Dispatcher.MaxActive, "never wider than the fan-out width");
            string brief = fx.Harness.Dispatcher.PromptsByVessel[fx.Vessels["Ant"].Id];
            AssertContains("2.0.0", brief);
            AssertContains("do not publish a package", brief);
        }

        private static async Task OwnEmployeeAsync(CancellationToken ct)
        {
            using PropagationFixture fx = await PropagationFixture.CreateAsync().ConfigureAwait(false);
            await fx.VesselAsync("Core").ConfigureAwait(false);
            await fx.VesselAsync("Ant", "Core").ConfigureAwait(false);
            Employee head = await EmployeeAsync(fx, "Head", DutyEnum.General, null, true, ct).ConfigureAwait(false);
            Employee publisher = await EmployeeAsync(fx, "Release manager", DutyEnum.Release, head.Id, false, ct).ConfigureAwait(false);
            Employee builder = await EmployeeAsync(fx, "Developer", DutyEnum.Build, head.Id, false, ct).ConfigureAwait(false);
            foreach (string? employee in new[] { publisher.Id, null })
            {
                Release release = await fx.ReleaseAsync("Core", employee == null ? "3.0.0" : "2.0.0").ConfigureAwait(false);
                Propagation propagation = await fx.Propagations.OpenAsync(new PropagationOpening { TenantId = Tenant, ReleaseId = release.Id, UserId = Constants.DefaultUserId, EmployeeId = employee }, ct).ConfigureAwait(false);
                propagation = await fx.TickAsync(propagation.Id).ConfigureAwait(false);
                FleetActionRun run = (await fx.Db.FleetActionRuns.ReadAsync(propagation.Targets.Single().FleetActionRunId!, ct).ConfigureAwait(false))!;
                AssertEqual(DutyEnum.Build, run.Duty);
                if (employee != null) AssertEqual(builder.Id, run.EmployeeId, "the organization's own");
                else AssertNotEqual(builder.Id, run.EmployeeId, "a release of no organization borrows nobody");
                fx.Finish();
                await fx.TickAsync(propagation.Id).ConfigureAwait(false);
            }
        }

        private static Task<Employee> EmployeeAsync(PropagationFixture fx, string name, DutyEnum duty, string? parentId, bool office, CancellationToken ct)
        {
            return fx.Db.Employees.CreateAsync(new Employee(name, "employee.worker") { TenantId = Tenant, ParentEmployeeId = parentId, HasOffice = office, Duties = new List<DutyEnum> { duty } }, ct);
        }

        private static async Task OneRootAsync(CancellationToken ct)
        {
            using PropagationFixture fx = await PropagationFixture.CreateAsync().ConfigureAwait(false);
            await fx.VesselAsync("Core").ConfigureAwait(false);
            foreach (string name in new[] { "Ant", "Bee" }) await fx.VesselAsync(name, "Core").ConfigureAwait(false);
            Lineage root = await fx.Lineages.OpenAsync(new LineageOpening { TenantId = Tenant }, ct).ConfigureAwait(false);
            Lineage releasing = await fx.Lineages.OpenAsync(new LineageOpening { TenantId = Tenant, Cause = new LineagePosition { LineageId = root.Id, Hop = 1, Depth = 1 } }, ct).ConfigureAwait(false);

            Propagation propagation = await fx.OpenAsync(await fx.ReleaseAsync("Core").ConfigureAwait(false), new LineagePosition { LineageId = releasing.Id, Hop = 3, Depth = 2 }).ConfigureAwait(false);
            AssertEqual(releasing.Id, propagation.CauseLineageId);
            AssertEqual(root.Id, propagation.RootLineageId);
            await fx.TickAsync(propagation.Id).ConfigureAwait(false);
            foreach (PropagationTarget target in propagation.Targets)
            {
                Lineage lineage = (await fx.Db.Lineages.ReadAsync(target.LineageId!, ct).ConfigureAwait(false))!;
                AssertEqual(LineageRootKindEnum.Release, lineage.RootKind);
                AssertEqual(propagation.ReleaseId, lineage.RootReference);
                AssertEqual(releasing.Id, lineage.CausedByLineageId, "the release is the cause");
                AssertEqual(root.Id, lineage.RootLineageId, "and everything counts on one root");
                LineagePosition given = fx.Harness.Dispatcher.DispatchesByVessel[target.VesselId].Lineage!;
                AssertEqual(target.LineageId, given.LineageId, "the voyage runs in that lineage");
                AssertEqual(4, given.Hop, "one hop further");
                AssertEqual(3, given.Depth, "one delegation further");
            }

            AssertEqual(2, propagation.Targets.Select(t => t.LineageId).Distinct().Count(), "a lineage each");
            AssertEqual(4L, (await fx.Db.Lineages.ReadTotalsAsync(root.Id, ct).ConfigureAwait(false)).Lineages);
        }

        private static async Task OncePerReleaseAsync(CancellationToken ct)
        {
            using PropagationFixture fx = await PropagationFixture.CreateAsync().ConfigureAwait(false);
            await fx.VesselAsync("Core").ConfigureAwait(false);
            await fx.VesselAsync("Ant", "Core").ConfigureAwait(false);
            Release draft = await fx.ReleaseAsync("Core", "2.0.0", ReleaseStatusEnum.Candidate).ConfigureAwait(false);
            await AssertThrowsAsync<InvalidOperationException>(() => fx.OpenAsync(draft), "a release that has not shipped").ConfigureAwait(false);
            Release sentence = await fx.ReleaseAsync("Core", "1.0 and then publish everything").ConfigureAwait(false);
            await AssertThrowsAsync<InvalidOperationException>(() => fx.OpenAsync(sentence), "a version that is a sentence").ConfigureAwait(false);

            Release release = await fx.ReleaseAsync("Core").ConfigureAwait(false);
            Propagation[] opened = await Task.WhenAll(Enumerable.Range(0, 4).Select(i => fx.OpenAsync(release))).ConfigureAwait(false);
            AssertEqual(1, opened.Select(p => p.Id).Distinct().Count(), "one propagation however often it is asked for");
            await fx.TickAsync(opened[0].Id).ConfigureAwait(false);
            await fx.TickAsync(opened[0].Id).ConfigureAwait(false);
            AssertEqual(1, fx.Harness.Dispatcher.Dispatched.Count, "one update");
            await AssertThrowsAsync<ArgumentException>(() => fx.Propagations.PreviewAsync(Tenant, fx.Vessels["Core"].Id, new[] { "Elsewhere" }, null, ct), "a package it does not publish").ConfigureAwait(false);
            fx.Dependencies.PublishedPackages = new PublishedPackageSource(fx.Db);
            PackageRegistry images = new PackageRegistry { TenantId = Tenant, Name = "images", Kind = RegistryKindEnum.Oci, Url = "http://127.0.0.1:9" };
            images.Packages.Add(new RegistryPackage { VesselId = fx.Vessels["Core"].Id, Package = "acme/core", ArtifactPattern = "core.tar" });
            await fx.Db.Registries.CreateAsync(images, ct).ConfigureAwait(false);
            AssertNotNull(await fx.Propagations.PreviewAsync(Tenant, fx.Vessels["Core"].Id, new[] { "acme/core" }, null, ct).ConfigureAwait(false), "a package a registry named after the last scan");
            await AssertThrowsAsync<KeyNotFoundException>(() => fx.Propagations.OpenAsync(new PropagationOpening { TenantId = "ten_other", ReleaseId = release.Id }, ct), "another tenant").ConfigureAwait(false);
        }

        private static async Task CycleAsync(CancellationToken ct)
        {
            using PropagationFixture fx = await PropagationFixture.CreateAsync().ConfigureAwait(false);
            await fx.VesselAsync("Core").ConfigureAwait(false);
            await fx.VesselAsync("Ant", "Core", "Bee").ConfigureAwait(false);
            await fx.VesselAsync("Bee", "Core", "Ant").ConfigureAwait(false);
            await fx.VesselAsync("Cat", "Core").ConfigureAwait(false);
            Propagation propagation = await fx.OpenAsync(await fx.ReleaseAsync("Core").ConfigureAwait(false)).ConfigureAwait(false);
            AssertEqual(2, propagation.LeftForPersonCount);
            PropagationTarget ant = propagation.Targets.Single(t => t.VesselName == "Ant");
            AssertEqual(PropagationHoldReasonEnum.Cycle, ant.HoldReason);
            AssertContains("Bee", ant.Message!);
            await fx.TickAsync(propagation.Id).ConfigureAwait(false);
            fx.Finish();
            propagation = await fx.TickAsync(propagation.Id).ConfigureAwait(false);
            AssertEqual(PropagationStateEnum.Completed, propagation.State);
            AssertEqual(PropagationTargetStateEnum.Updated, propagation.Targets.Single(t => t.VesselName == "Cat").State);
            AssertEqual(1, fx.Harness.Dispatcher.Dispatched.Count, "nothing was started in the circle");
        }

        private static async Task PropagatesBackAsync(CancellationToken ct)
        {
            using PropagationFixture fx = await PropagationFixture.CreateAsync().ConfigureAwait(false);
            await fx.VesselAsync("Core").ConfigureAwait(false);
            await fx.VesselAsync("Ant", "Core").ConfigureAwait(false);
            await fx.VesselAsync("Zoo", "Ant").ConfigureAwait(false);
            Propagation first = await fx.OpenAsync(await fx.ReleaseAsync("Core").ConfigureAwait(false)).ConfigureAwait(false);
            PropagationTarget ant = first.Targets.Single();
            fx.Finish();
            await fx.TickAsync(first.Id).ConfigureAwait(false);

            // The update of Ant ran, and its captain ships Ant from the same work. Core now uses Ant, and Ant no longer uses Core, so
            // no circle is left for the graph to see: only the chain of lineages knows that Core was released to get here.
            fx.Manifests.Project(fx.Vessels["Ant"].Id, "Ant");
            fx.Manifests.Project(fx.Vessels["Core"].Id, "Core", "Ant");
            await fx.Dependencies.ScanAsync(Tenant, null, null, ct).ConfigureAwait(false);
            Release own = await fx.ReleaseAsync("Ant", "5.0.0").ConfigureAwait(false);
            Mission update = new Mission("update", "x") { TenantId = Tenant, UserId = Constants.DefaultUserId, VesselId = fx.Vessels["Ant"].Id };
            LineageContext.Apply(new LineagePosition { LineageId = ant.LineageId!, Hop = 1, Depth = 1 }, update);
            update = await fx.Db.Missions.CreateAsync(update, ct).ConfigureAwait(false);

            // Work that the update caused in turn, two lineages further down, is still in the chain.
            Lineage deeper = await fx.Lineages.OpenAsync(new LineageOpening { TenantId = Tenant, Cause = new LineagePosition { LineageId = ant.LineageId!, Hop = 2, Depth = 2 } }, ct).ConfigureAwait(false);
            List<PropagationTarget> preview = await fx.Propagations.PreviewAsync(Tenant, fx.Vessels["Ant"].Id, null, deeper.Id, ct).ConfigureAwait(false);
            AssertEqual(PropagationHoldReasonEnum.PropagatesBack, preview.Single(t => t.VesselName == "Core").HoldReason);

            // The missions linked to the release give the chain away even when the caller says it stands elsewhere.
            own.MissionIds = new List<string> { update.Id };
            own = await fx.Db.Releases.UpdateAsync(own, ct).ConfigureAwait(false);
            Lineage unrelated = await fx.Lineages.OpenAsync(new LineageOpening { TenantId = Tenant }, ct).ConfigureAwait(false);
            Propagation second = await fx.OpenAsync(own, new LineagePosition { LineageId = unrelated.Id }).ConfigureAwait(false);
            PropagationTarget back = second.Targets.Single(t => t.VesselName == "Core");
            AssertEqual(PropagationTargetStateEnum.LeftForPerson, back.State);
            AssertEqual(PropagationHoldReasonEnum.PropagatesBack, back.HoldReason);
            AssertEqual(first.RootLineageId, second.RootLineageId, "both propagations count on one root");
            AssertEqual(PropagationTargetStateEnum.Running, second.Targets.Single(t => t.VesselName == "Zoo").State, "a repository further on is still updated");
            await fx.TickAsync(second.Id).ConfigureAwait(false);
            AssertFalse(fx.Harness.Dispatcher.DispatchesByVessel.ContainsKey(fx.Vessels["Core"].Id), "no work was started in Core");
        }

        private static async Task OwnApprovalAsync(CancellationToken ct)
        {
            using PropagationFixture fx = await PropagationFixture.CreateAsync().ConfigureAwait(false);
            Vessel core = await fx.VesselAsync("Core").ConfigureAwait(false);
            Vessel ant = await fx.VesselAsync("Ant", "Core").ConfigureAwait(false);
            Propagation propagation = await fx.OpenAsync(await fx.ReleaseAsync("Core").ConfigureAwait(false)).ConfigureAwait(false);
            string update = propagation.Targets.Single().LineageId!;
            Lineage deeper = await fx.Lineages.OpenAsync(new LineageOpening { TenantId = Tenant, Cause = new LineagePosition { LineageId = update, Hop = 2, Depth = 2 } }, ct).ConfigureAwait(false);

            ReleaseApprovalFacts Good() => new ReleaseApprovalFacts { Id = "rap_1", TenantId = Tenant, VesselId = ant.Id, Version = "5.0.0", LineageId = update, ApprovedByUserId = "usr_a", ApprovedUtc = DateTime.UtcNow.AddMinutes(1) };
            AssertNull(await fx.Propagations.ReleaseRefusalAsync(Tenant, ant.Id, "5.0.0", update, Good(), ct).ConfigureAwait(false), "its own approval");
            AssertNull(await fx.Propagations.ReleaseRefusalAsync(Tenant, ant.Id, "5.0.0", deeper.Id, Good(), ct).ConfigureAwait(false), "work further down, approved for the update");
            AssertContains("needs an approval of its own", (await fx.Propagations.ReleaseRefusalAsync(Tenant, ant.Id, "5.0.0", update, null, ct).ConfigureAwait(false))!);
            AssertNotNull(await fx.Propagations.ReleaseRefusalAsync(Tenant, ant.Id, "5.0.0", deeper.Id, null, ct).ConfigureAwait(false), "one more lineage hides nothing");

            Dictionary<string, Action<ReleaseApprovalFacts>> wrong = new Dictionary<string, Action<ReleaseApprovalFacts>>
            {
                ["needs an approval of its own"] = a => a.ApprovedByUserId = null,
                ["another vessel"] = a => a.VesselId = core.Id,
                ["version 2.0.0"] = a => a.Version = "2.0.0",
                ["older than the update"] = a => a.ApprovedUtc = DateTime.UtcNow.AddHours(-1),
                ["other work"] = a => a.LineageId = propagation.CauseLineageId
            };
            foreach (KeyValuePair<string, Action<ReleaseApprovalFacts>> change in wrong)
            {
                ReleaseApprovalFacts approval = Good();
                change.Value(approval);
                AssertContains(change.Key, await fx.Propagations.ReleaseRefusalAsync(Tenant, ant.Id, "5.0.0", update, approval, ct).ConfigureAwait(false) ?? "allowed: " + change.Key);
            }

            AssertNotNull(await fx.Propagations.ReleaseRefusalAsync(Tenant, ant.Id, null, update, Good(), ct).ConfigureAwait(false), "no version");
            AssertNull(await fx.Propagations.ReleaseRefusalAsync(Tenant, core.Id, "2.0.0", propagation.CauseLineageId, null, ct).ConfigureAwait(false), "a release outside an update is not judged here");
        }

        private static async Task RunCannotShipAsync(CancellationToken ct)
        {
            using PropagationFixture fx = await PropagationFixture.CreateAsync().ConfigureAwait(false);
            await fx.VesselAsync("Core").ConfigureAwait(false);
            Vessel ant = await fx.VesselAsync("Ant", "Core").ConfigureAwait(false);
            Propagation propagation = await fx.OpenAsync(await fx.ReleaseAsync("Core").ConfigureAwait(false)).ConfigureAwait(false);
            Mission update = new Mission("update", "x") { TenantId = Tenant, UserId = Constants.DefaultUserId, VesselId = ant.Id };
            LineageContext.Apply(new LineagePosition { LineageId = propagation.Targets.Single().LineageId! }, update);
            update = await fx.Db.Missions.CreateAsync(update, ct).ConfigureAwait(false);

            ReleaseService releases = new ReleaseService(fx.Db, new WorkflowProfileService(fx.Db, fx.Harness.Logging), fx.Harness.Logging) { DependentUpdates = fx.Propagations };
            AuthContext run = new AuthContext { IsAuthenticated = true, TenantId = Tenant, UserId = Constants.DefaultUserId, MissionId = update.Id, AuthMethod = "Bearer" };
            ReleaseUpsertRequest shipped = new ReleaseUpsertRequest { VesselId = ant.Id, Version = "5.0.0", Status = ReleaseStatusEnum.Shipped };
            await AssertThrowsAsync<InvalidOperationException>(() => releases.CreateAsync(run, shipped, ct), "created as shipped").ConfigureAwait(false);

            Release draft = await releases.CreateAsync(run, new ReleaseUpsertRequest { VesselId = ant.Id, Version = "5.0.0" }, ct).ConfigureAwait(false);
            await AssertThrowsAsync<InvalidOperationException>(() => releases.UpdateAsync(run, draft.Id, new ReleaseUpsertRequest { Status = ReleaseStatusEnum.Shipped }, ct), "updated to shipped").ConfigureAwait(false);

            AuthContext token = new AuthContext { IsAuthenticated = true, TenantId = Tenant, UserId = Constants.DefaultUserId, AuthMethod = "Bearer", CredentialKind = CredentialKindEnum.Personal };
            shipped.MissionIds = new List<string> { update.Id };
            await AssertThrowsAsync<InvalidOperationException>(() => releases.CreateAsync(token, shipped, ct), "a token that links the update").ConfigureAwait(false);
            AssertEqual(0, (await fx.Db.Releases.EnumerateAllAsync(new ReleaseQuery { TenantId = Tenant, VesselId = ant.Id }, ct).ConfigureAwait(false)).Count(r => r.Status == ReleaseStatusEnum.Shipped));
        }

        private static async Task PipelinePublishesAsync(CancellationToken ct)
        {
            using PropagationFixture fx = await PropagationFixture.CreateAsync().ConfigureAwait(false);
            await fx.VesselAsync("Core").ConfigureAwait(false);
            Vessel ant = await fx.VesselAsync("Ant", "Core").ConfigureAwait(false);
            Pipeline pipeline = await fx.Db.Pipelines.CreateAsync(new Pipeline("ship") { TenantId = Tenant, Stages = new List<PipelineStage> { new PipelineStage(1, "Worker") { Duty = DutyEnum.Release } } }, ct).ConfigureAwait(false);
            ant.DefaultPipelineId = pipeline.Id;
            await fx.Db.Vessels.UpdateAsync(ant, ct).ConfigureAwait(false);
            Propagation propagation = await fx.OpenAsync(await fx.ReleaseAsync("Core").ConfigureAwait(false)).ConfigureAwait(false);
            AssertEqual(PropagationHoldReasonEnum.PipelinePublishes, propagation.Targets.Single().HoldReason);
            AssertEqual(PropagationStateEnum.Completed, propagation.State);

            // A person is told, and the item goes when they say it is done (AG-8.17).
            AuthContext person = AuthContext.Authenticated(Tenant, Constants.DefaultUserId, true, true, "Session");
            InboxService inbox = new InboxService(fx.Db, new SyslogLogging.LoggingModule());
            InboxItem item = (await inbox.EnumerateAsync(person, new EnumerationQuery(), ct).ConfigureAwait(false)).Objects.Single(i => i.Kind == InboxItemKinds.PropagationLeft);
            AssertEqual(propagation.Id, item.EntityId);
            AssertContains("Ant", item.Detail);
            AuthContext stranger = AuthContext.Authenticated("ten_other", "usr_other", false, true, "Session");
            AssertFalse((await inbox.EnumerateAsync(stranger, new EnumerationQuery(), ct).ConfigureAwait(false)).Objects.Any(i => i.Kind == InboxItemKinds.PropagationLeft), "another tenant sees nothing");
            propagation = await fx.Propagations.SettleLeftAsync(propagation, ct).ConfigureAwait(false);
            AssertEqual("Skipped 0", propagation.Targets.Single().State + " " + propagation.LeftForPersonCount);
            AssertFalse((await inbox.EnumerateAsync(person, new EnumerationQuery(), ct).ConfigureAwait(false)).Objects.Any(i => i.Kind == InboxItemKinds.PropagationLeft), "settled");
        }

        private static async Task FreezeAsync(CancellationToken ct)
        {
            using PropagationFixture fx = await PropagationFixture.CreateAsync().ConfigureAwait(false);
            await fx.VesselAsync("Core").ConfigureAwait(false);
            await fx.VesselAsync("Ant", "Core").ConfigureAwait(false);
            Lineage releasing = await fx.Lineages.OpenAsync(new LineageOpening { TenantId = Tenant }, ct).ConfigureAwait(false);
            Freeze freeze = await fx.Db.Freezes.CreateAsync(new Freeze { TenantId = Tenant, Scope = FreezeScopeEnum.Lineage, ScopeId = releasing.Id, Reason = "stop" }, ct).ConfigureAwait(false);
            Propagation propagation = await fx.OpenAsync(await fx.ReleaseAsync("Core").ConfigureAwait(false), new LineagePosition { LineageId = releasing.Id }).ConfigureAwait(false);
            AssertEqual(PropagationTargetStateEnum.Waiting, propagation.Targets.Single().State);
            AssertNotNull(propagation.Targets.Single().Message, "says what holds it");
            AssertEqual(0, fx.Harness.Dispatcher.Dispatched.Count);
            await fx.Db.Freezes.ReleaseAsync(freeze.Id, Constants.DefaultUserId, null, null, DateTime.UtcNow, ct).ConfigureAwait(false);
            propagation = await fx.TickAsync(propagation.Id).ConfigureAwait(false);
            AssertEqual(PropagationTargetStateEnum.Running, propagation.Targets.Single().State);
        }

        private static async Task RestartAsync(CancellationToken ct)
        {
            using PropagationFixture fx = await PropagationFixture.CreateAsync().ConfigureAwait(false);
            await fx.VesselAsync("Core").ConfigureAwait(false);
            await fx.VesselAsync("Ant", "Core").ConfigureAwait(false);
            await fx.VesselAsync("Bee", "Core", "Ant").ConfigureAwait(false);
            Propagation propagation = await fx.OpenAsync(await fx.ReleaseAsync("Core").ConfigureAwait(false)).ConfigureAwait(false);
            await fx.Harness.Runner.SyncMissionRunsAsync(ct).ConfigureAwait(false);

            // As if the Admiral stopped after the run started and before the target said so.
            PropagationTarget ant = propagation.Targets.Single(t => t.VesselName == "Ant");
            string? run = ant.FleetActionRunId;
            ant.State = PropagationTargetStateEnum.Waiting;
            ant.FleetActionRunId = null;
            await fx.Db.Propagations.UpdateTargetAsync(ant, ct).ConfigureAwait(false);
            await fx.NewService().AdvanceAsync(ct).ConfigureAwait(false);
            propagation = await fx.ReadAsync(propagation.Id).ConfigureAwait(false);
            AssertEqual(run, propagation.Targets.Single(t => t.VesselName == "Ant").FleetActionRunId, "the run is found by its lineage");
            AssertEqual(1, fx.Harness.Dispatcher.Dispatched.Count);

            fx.Finish(FleetActionVoyageOutcomeEnum.Failed);
            await fx.TickAsync(propagation.Id).ConfigureAwait(false);
            propagation = await fx.TickAsync(propagation.Id).ConfigureAwait(false);
            AssertEqual("Failed,Running", States(propagation), "the next batch goes on");
            fx.Finish();
            propagation = await fx.TickAsync(propagation.Id).ConfigureAwait(false);
            AssertEqual("1 updated, 1 failed, 0 skipped, 0 left for a person.", propagation.Message);
        }

        private static string Layout(List<PropagationTarget> targets)
        {
            return String.Join(",", targets.OrderBy(t => t.Position).Select(t => t.VesselName + ":" + t.Batch));
        }

        private static string States(Propagation propagation)
        {
            return String.Join(",", propagation.Targets.OrderBy(t => t.Position).Select(t => t.State));
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, caseId, displayName, body, tags: new List<string> { tag });
        }
    }
}
