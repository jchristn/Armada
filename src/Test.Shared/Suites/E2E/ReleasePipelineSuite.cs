namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Push;
    using Armada.Core.Services.Secrets;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-8.10 to AG-8.15: a release from the version card to the tag against a NuGet folder feed, an npm registry, a Python index
    /// and a container registry on loopback. The Admiral is stopped at every point where a push could be repeated.
    /// </summary>
    public sealed class ReleasePipelineSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.ReleasePipeline";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("four_registries", "One approval publishes a NuGet package, an npm package, two Python files and an image once each, then the tag", TestTags.Positive, FourRegistriesAsync),
                Case("dry_run", "A dry run builds and verifies, and pushes no package, no tag and claims no version", TestTags.Positive, DryRunAsync),
                Case("nothing_to_release", "A release with nothing new ends as done, publishes nothing and leaves the vessel free for the next", TestTags.Positive, NothingAsync),
                Case("built_in_pipeline", "The built-in Release pipeline is seeded, its stages set who verifies and the time limits of a release, and a dispatch with it is refused", TestTags.Positive, BuiltInPipelineAsync),
                Case("hosted", "A hosted Admiral refuses a release before it begins, says why, and starts no build", TestTags.Negative, HostedAsync),
                Case("workflow_dispatch_starts", "A vessel that a named workflow publishes starts a release, and one that names no workflow is refused and told to name it", TestTags.Positive, WorkflowStartsAsync),
                Case("landed_during_prepare", "Changes that land while the release is prepared are in the notes of the version that is asked for", TestTags.Negative, LandedDuringPrepareAsync),
                Case("another_number", "A person who approves another number than the proposed one gets notes that name the approved number", TestTags.Negative, AnotherNumberAsync),
                Case("verify_conflict_approved", "A person who approves the review of a Verify that found a conflict finishes Verify without landing, and the release goes on to publish", TestTags.Negative, VerifyConflictApprovedAsync),
                Case("verify_fail_advice", "A Verify that fails tells a person what to do about a release, not how to dispatch a voyage", TestTags.Negative, VerifyFailAdviceAsync),
                Case("stale", "An approval goes stale when more lands before it is answered, and a new one is asked", TestTags.Negative, StaleAsync),
                Case("lost_answer", "A registry that takes a package and breaks the connection is asked, and not pushed to again", TestTags.Negative, LostAnswerAsync),
                Case("taken", "A version that somebody else published stops the release before a push", TestTags.Negative, TakenAsync),
                Case("withdraw", "A withdrawal happens after a person approves it and not before, and the version stays burned", TestTags.Negative, WithdrawAsync),
                Case("propagates_back", "A person's release of a dependent carries the update that landed in it, and so leaves the repository that began the chain for a person", TestTags.Negative, PropagatesBackAsync)
            };
            foreach (string point in new[] { CrashPointNames.PublishMissionRecorded, CrashPointNames.PublishPushStarted, CrashPointNames.PublishPushed, CrashPointNames.PublishPartPushed, CrashPointNames.ReleaseTagPushed, CrashPointNames.ReleaseMergeQueued })
                cases.Add(Case("crash_" + point.Replace('.', '_').Replace('-', '_'), "An Admiral that stops at " + point + " publishes every version once after it starts again", TestTags.Negative, rig => CrashAsync(rig, point)));
            cases.Add(Case("crash_agent", "An Admiral that stops while the agent may run its command, and one that stops after the push, publish once", TestTags.Negative, AgentCrashAsync));
            return new TestSuiteDescriptor(SuiteId, "The release pipeline", cases);
        }

        private static async Task FourRegistriesAsync(ReleaseRig rig)
        {
            AssertTrue(rig.Server.Server!.Components!.Publishing!.Posts.Redactor is SecretTextRedactor, "posts are redacted by value on a real Admiral");
            foreach (RegistryKindEnum kind in new[] { RegistryKindEnum.NuGet, RegistryKindEnum.Npm, RegistryKindEnum.PyPi, RegistryKindEnum.Oci }) await rig.RegistryAsync(kind, kind == RegistryKindEnum.Oci).ConfigureAwait(false);
            ReleasePreview preview = (await rig.Admin.Releases.PreviewAsync(new ReleaseStartRequest { VesselId = rig.Repository.Vessel.Id, EmployeeId = rig.Publisher.Id }).ConfigureAwait(false))!;
            AssertEqual(4, preview.Packages.Count);
            AssertFalse(JsonHelper.Serialize(preview).Contains(ReleaseRig.Canary, StringComparison.Ordinal), "a preview shows no key");
            string release = await rig.ReleaseAsync().ConfigureAwait(false);
            ReleaseRun ended = await rig.RestAsync(release).ConfigureAwait(false);
            AssertEqual("Completed 1.1.0", ended.State + " " + ended.ApprovedVersion, Story(rig, ended));
            AssertOnce(rig);
            AssertEqual(1, Directory.GetFiles(rig.Feed, "*.nupkg", SearchOption.AllDirectories).Length);
            AssertEqual(ended.ReleaseCommit, rig.GitAtRemote("rev-parse", "v1.1.0^{commit}"));
            AssertTrue((await rig.IntentsAsync(release).ConfigureAwait(false)).All(i => i.State == PublishIntentStateEnum.Confirmed), "all confirmed");
            Release stored = (await rig.Admin.Releases.GetAsync(release).ConfigureAwait(false))!;
            AssertEqual("Shipped 1.1.0 v1.1.0", stored.Status + " " + stored.Version + " " + stored.TagName);
            ReleaseAudit audit = (await rig.Admin.Releases.GetAuditAsync(release).ConfigureAwait(false))!;
            AssertFalse(JsonHelper.Serialize(audit).Contains(ReleaseRig.Canary, StringComparison.Ordinal), "the audit shows no key");
            AssertEqual("", String.Join(" ", audit.Missing), "the record of a whole release lacks nothing, the build that Armada ran itself included");
            AssertEqual(3, audit.Acts.Count(x => x.Kind == ReleaseAuditActKindEnum.RegistryPush && x.GrantId != null && x.SecretName == "registry-key"), "each push that needed a key names its grant");
            List<ArmadaEvent> events = await rig.Server.Server.Database.Events.EnumerateRecentAsync(500).ConfigureAwait(false);
            AssertFalse(JsonHelper.Serialize(events).Contains(ReleaseRig.Canary, StringComparison.Ordinal), "and no event does");

            PackageRegistry files = new PackageRegistry { Name = "files", Kind = RegistryKindEnum.GitHubReleases, Url = "http://127.0.0.1:9/" };
            files.Packages.Add(new RegistryPackage { VesselId = rig.Repository.Vessel.Id, Package = "acme/files", ArtifactPattern = "*.zip" });
            await rig.Admin.Registries.CreateAsync(files).ConfigureAwait(false);
            preview = (await rig.Admin.Releases.PreviewAsync(new ReleaseStartRequest { VesselId = rig.Repository.Vessel.Id, EmployeeId = rig.Publisher.Id }).ConfigureAwait(false))!;
            AssertEqual(5, preview.Packages.Count, "files of a GitHub release, which no vessel depends on, are shown as well");
        }

        private static async Task DryRunAsync(ReleaseRig rig)
        {
            foreach (RegistryKindEnum kind in new[] { RegistryKindEnum.NuGet, RegistryKindEnum.Npm, RegistryKindEnum.PyPi, RegistryKindEnum.Oci }) await rig.RegistryAsync(kind).ConfigureAwait(false);
            string release = await rig.ReleaseAsync(true).ConfigureAwait(false);
            ReleaseRun ended = await rig.RestAsync(release).ConfigureAwait(false);
            AssertEqual("Completed", ended.State.ToString(), Story(rig, ended));
            AssertEqual("", String.Join(", ", rig.Host.Taken));
            AssertEqual(0, Directory.GetFiles(rig.Feed, "*", SearchOption.AllDirectories).Length);
            AssertEqual("v1.0.0", rig.GitAtRemote("tag"));
            AssertEqual(0, (await rig.IntentsAsync(release).ConfigureAwait(false)).Count);
            AssertEqual("0", rig.GitAtRemote("rev-list", "--count", "main", "--grep", "1.1.0"), "the branch is as it was");
        }

        internal static async Task PropagatesBackAsync(ReleaseRig rig)
        {
            await rig.RegistryAsync(RegistryKindEnum.Npm).ConfigureAwait(false);
            DatabaseDriver db = rig.Server.Server!.Database;
            VesselSetup core = await LiveServerSetup.CreateVesselAsync(rig.Admin, "core").ConfigureAwait(false);
            File.WriteAllText(Path.Combine(core.WorkingDirectory, "package.json"), "{\n  \"name\": \"core-lib\",\n  \"version\": \"1.0.0\",\n  \"dependencies\": { \"release-rig\": \"^1.0.0\" }\n}\n");
            foreach (string[] args in new[]
            {
                new[] { "add", "-A" }, new[] { "-c", "user.name=rig", "-c", "user.email=rig@armada.test", "-c", "commit.gpgsign=false", "commit", "-m", "Use it" }, new[] { "push", "origin", "HEAD:main" }
            })
                AssertEqual(0, LiveServerSetup.Git(core.WorkingDirectory, out string output, args), output);

            // Core was released, and the commit that landed here last is its update.
            Vessel own = rig.Repository.Vessel;
            string tenant = own.TenantId!;
            Release began = await db.Releases.CreateAsync(new Release { TenantId = tenant, VesselId = core.Vessel.Id, Title = "Core 2.0.0", Version = "2.0.0", Status = ReleaseStatusEnum.Shipped }).ConfigureAwait(false);
            Lineage root = new Lineage { TenantId = tenant, RootReference = began.Id };
            root.RootLineageId = root.Id;
            Lineage update = new Lineage { TenantId = tenant, RootLineageId = root.Id, CausedByLineageId = root.Id, OriginHop = 1, HighestHop = 1 };
            await db.Lineages.CreateAsync(root).ConfigureAwait(false);
            await db.Lineages.CreateAsync(update).ConfigureAwait(false);
            Propagation first = new Propagation { TenantId = tenant, ReleaseId = began.Id, SourceVesselId = core.Vessel.Id, SourceVesselName = core.Vessel.Name, CauseLineageId = root.Id, RootLineageId = root.Id, State = PropagationStateEnum.Completed, TargetCount = 1 };
            first.Targets.Add(new PropagationTarget { PropagationId = first.Id, TenantId = tenant, VesselId = own.Id, VesselName = own.Name, State = PropagationTargetStateEnum.Updated, LineageId = update.Id });
            AssertTrue(await db.Propagations.TryCreateAsync(first).ConfigureAwait(false));
            Mission landed = await db.Missions.CreateAsync(new Mission { TenantId = tenant, UserId = own.UserId, VesselId = own.Id, Title = "Update", Status = MissionStatusEnum.Complete, CommitHash = rig.GitAtRemote("rev-parse", "main"), LineageId = update.Id }).ConfigureAwait(false);
            Mission earlier = await db.Missions.CreateAsync(new Mission { TenantId = tenant, UserId = own.UserId, VesselId = own.Id, Title = "Earlier", Status = MissionStatusEnum.Complete, CommitHash = rig.GitAtRemote("rev-parse", "v1.0.0^{commit}") }).ConfigureAwait(false);

            string release = await rig.ReleaseAsync().ConfigureAwait(false);
            ReleaseRun ended = await rig.RestAsync(release).ConfigureAwait(false);
            AssertEqual("Completed", ended.State.ToString(), Story(rig, ended));
            Propagation second = (await db.Propagations.ReadByReleaseAsync(tenant, release).ConfigureAwait(false))!;
            PropagationTarget back = second.Targets.Single();
            AssertEqual(core.Vessel.Id, back.VesselId);
            AssertEqual("LeftForPerson PropagatesBack", back.State + " " + back.HoldReason, back.Message);
            AssertEqual(root.Id, second.RootLineageId);
            AssertEqual(0, (await db.Missions.EnumerateByVesselAsync(core.Vessel.Id).ConfigureAwait(false)).Count, "the first repository gets no work");
            List<string> linked = (await rig.Admin.Releases.GetAsync(release).ConfigureAwait(false))!.MissionIds;
            AssertTrue(linked.Contains(landed.Id), "the release carries what landed since the last one");
            AssertFalse(linked.Contains(earlier.Id), "and nothing from before it");
        }

        private static async Task NothingAsync(ReleaseRig rig)
        {
            await rig.RegistryAsync(RegistryKindEnum.Npm).ConfigureAwait(false);
            rig.GitAtRemote("tag", "v1.0.1", "main");
            foreach (string round in new[] { "once", "and again, so the first did not block it" })
            {
                ReleaseRun run = (await rig.Admin.Releases.StartAsync(new ReleaseStartRequest { VesselId = rig.Repository.Vessel.Id, EmployeeId = rig.Publisher.Id }).ConfigureAwait(false))!;
                run = await rig.RestAsync(run.ReleaseId).ConfigureAwait(false);
                AssertEqual("Completed Prepare", run.State + " " + run.Stage, round + ": " + run.Message);
                AssertContains("nothing was released", run.Message ?? "");
                AssertEqual(ReleaseStatusEnum.NothingToRelease, (await rig.Admin.Releases.GetAsync(run.ReleaseId).ConfigureAwait(false))!.Status, "it is no draft that waits for somebody");
                AssertNull(PushNotificationService.FromReleaseRun(run, "rig"), "and nobody is told that something was published");
            }
        }

        private static async Task BuiltInPipelineAsync(ReleaseRig rig)
        {
            Pipeline pipeline = (await rig.Admin.Pipelines.GetAsync("Release").ConfigureAwait(false))!;
            AssertTrue(pipeline.IsBuiltIn);
            AssertEqual("Release, Judge, Release", String.Join(", ", pipeline.Stages.OrderBy(s => s.Order).Select(s => s.Duty)));
            Armada.Client.Models.VoyageCreateRequest voyage = new Armada.Client.Models.VoyageCreateRequest { Title = "Ship", VesselId = rig.Repository.Vessel.Id, Pipeline = "Release" };
            voyage.Missions.Add(new Armada.Client.Models.DispatchRequest { Title = "Ship", Description = "Ship it" });
            string refused = "";
            try { await rig.Admin.Voyages.CreateAsync(voyage).ConfigureAwait(false); }
            catch (ArmadaApiException e) { refused = e.StatusCode + " " + e.Message; }
            AssertContains("armada release start", refused);

            ReleasePreview unedited = (await rig.Admin.Releases.PreviewAsync(new ReleaseStartRequest { VesselId = rig.Repository.Vessel.Id, EmployeeId = rig.Publisher.Id }).ConfigureAwait(false))!;
            AssertEqual(rig.Judge.Id, unedited.VerifierEmployeeId, "the Judge of the same organization verifies before the built-in one the pipeline came with");

            Employee auditor = (await rig.Admin.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Release auditor", Duties = new List<DutyEnum> { DutyEnum.Judge } }).ConfigureAwait(false))!;
            foreach (PipelineStage stage in pipeline.Stages)
            {
                stage.StageBudgetMinutes = 40 + stage.Order;
                if (stage.Duty == DutyEnum.Judge) { stage.EmployeeName = auditor.Name; stage.EmployeeId = auditor.Id; }
            }

            await rig.Admin.Pipelines.UpdateAsync("Release", pipeline).ConfigureAwait(false);
            await rig.RegistryAsync(RegistryKindEnum.Npm).ConfigureAwait(false);
            ReleaseRun ended = await rig.RestAsync(await rig.ReleaseAsync().ConfigureAwait(false)).ConfigureAwait(false);
            AssertEqual("Completed", ended.State.ToString(), Story(rig, ended));
            List<Mission> missions = (await rig.Server.Server!.Database.Missions.EnumerateAsync().ConfigureAwait(false)).Where(m => m.LineageId == ended.LineageId).ToList();
            AssertEqual(41, missions.Single(m => m.Id == ended.PrepareMissionId).StageBudgetMinutes);
            AssertEqual(42, missions.Single(m => m.Id == ended.VerifyMissionId).StageBudgetMinutes);
            AssertEqual(43, missions.Single(m => m.Title.StartsWith("Publish", StringComparison.Ordinal)).StageBudgetMinutes);
            AssertEqual(auditor.Id, missions.Single(m => m.Id == ended.VerifyMissionId).EmployeeId, "the stage names who verifies");
            string brief = missions.Single(m => m.Id == ended.VerifyMissionId).Description ?? "";
            string notes = (await rig.Server.Server!.Database.Releases.ReadAsync(ended.ReleaseId, null).ConfigureAwait(false))!.Notes ?? "";
            AssertTrue(notes.Length > 0);
            AssertContains(notes.Trim(), brief, "whoever must judge the notes is given them");
            AssertContains("get_artifact", brief, "and is told how to read the files");
            AssertContains("`package/package.json`, ", brief, "and what is in them, so that it need not unpack them");
        }

        private static async Task HostedAsync(ReleaseRig rig)
        {
            await rig.RegistryAsync(RegistryKindEnum.Npm).ConfigureAwait(false);
            rig.Server.Settings.HostedMode = true;
            try
            {
                foreach (bool preview in new[] { true, false })
                {
                    string refused = "";
                    ReleaseStartRequest request = new ReleaseStartRequest { VesselId = rig.Repository.Vessel.Id, EmployeeId = rig.Publisher.Id, DryRun = true };
                    try
                    {
                        if (preview) await rig.Admin.Releases.PreviewAsync(request).ConfigureAwait(false);
                        else await rig.Admin.Releases.StartAsync(request).ConfigureAwait(false);
                    }
                    catch (Exception ex) { refused = ex.Message; }

                    AssertContains("This Admiral is hosted", refused, preview ? "preview" : "start");
                }
            }
            finally
            {
                rig.Server.Settings.HostedMode = false;
            }

            AssertEqual(0, (await rig.Server.Server!.Database.ReleaseRuns.EnumerateOpenForVesselAsync(rig.Repository.Vessel.Id).ConfigureAwait(false)).Count, "no release was begun");
        }

        private static async Task WorkflowStartsAsync(ReleaseRig rig)
        {
            await rig.RegistryAsync(RegistryKindEnum.Npm).ConfigureAwait(false);
            DatabaseDriver db = rig.Server.Server!.Database;
            Vessel vessel = (await db.Vessels.ReadAsync(rig.Repository.Vessel.Id).ConfigureAwait(false))!;
            vessel.ReleasePublisher = ReleasePublisherEnum.WorkflowDispatch;
            vessel.ReleaseWorkflow = "release.yml";
            await db.Vessels.UpdateAsync(vessel).ConfigureAwait(false);
            ReleaseStartRequest request = new ReleaseStartRequest { VesselId = vessel.Id, EmployeeId = rig.Publisher.Id };
            ReleaseRun run = (await rig.Admin.Releases.StartAsync(request).ConfigureAwait(false))!;
            run = await rig.RestAsync(run.ReleaseId).ConfigureAwait(false);
            AssertEqual("WaitingForPerson ApproveVersion", run.State + " " + run.Stage, Story(rig, run));
            AssertEqual("", String.Join(", ", rig.Host.Taken), "nothing is pushed before a person approves");

            vessel.ReleaseWorkflow = " ";
            await db.Vessels.UpdateAsync(vessel).ConfigureAwait(false);
            string refused = "";
            try { await rig.Admin.Releases.StartAsync(request).ConfigureAwait(false); }
            catch (ArmadaApiException e) { refused = e.Message; }
            AssertContains("ReleaseWorkflow", refused, "a workflow release without a workflow is refused before anything else, and the field is named");
        }

        private static async Task LandedDuringPrepareAsync(ReleaseRig rig)
        {
            await rig.RegistryAsync(RegistryKindEnum.Npm).ConfigureAwait(false);
            rig.BeforePrepare = _ =>
            {
                rig.BeforePrepare = null;
                rig.Commit(new Dictionary<string, string> { ["late.txt"] = "late" }, "fix: mend what landed late");
                return Task.CompletedTask;
            };
            ReleaseRun run = (await rig.Admin.Releases.StartAsync(new ReleaseStartRequest { VesselId = rig.Repository.Vessel.Id, EmployeeId = rig.Publisher.Id }).ConfigureAwait(false))!;
            run = await rig.RestAsync(run.ReleaseId).ConfigureAwait(false);
            AssertEqual("WaitingForPerson ApproveVersion", run.State + " " + run.Stage, Story(rig, run));
            AssertEqual(rig.GitAtRemote("rev-parse", "main"), run.BaseCommit, "the change set that is asked for holds the late commit");
            string notes = (await rig.Server.Server!.Database.Releases.ReadAsync(run.ReleaseId, null).ConfigureAwait(false))!.Notes ?? "";
            AssertContains("mend what landed late", notes, "the notes are of the change set that is asked for");
            AssertContains("add a feature", notes);
        }

        private static async Task AnotherNumberAsync(ReleaseRig rig)
        {
            await rig.RegistryAsync(RegistryKindEnum.Npm).ConfigureAwait(false);
            rig.PrepareNotes = version => "# release-rig " + version + "\n\nAdds a feature. Tag v" + version + ". Needs node 22.1.0 or later.";
            ReleaseRun run = (await rig.Admin.Releases.StartAsync(new ReleaseStartRequest { VesselId = rig.Repository.Vessel.Id, EmployeeId = rig.Publisher.Id }).ConfigureAwait(false))!;
            run = await rig.UntilAsync(run.ReleaseId, r => r.State == ReleaseRunStateEnum.WaitingForPerson && r.ApprovalId != null).ConfigureAwait(false);
            string proposed = run.ProposedVersion!;
            AssertNotEqual("1.2.0-rc.1", proposed);
            await rig.Admin.ReleaseApprovals.ApproveAsync(run.ApprovalId!, new ReleaseAnswerRequest { Approve = true, Version = "1.2.0-rc.1" }).ConfigureAwait(false);
            ReleaseRun ended = await rig.RestAsync(run.ReleaseId).ConfigureAwait(false);
            AssertEqual("Completed", ended.State.ToString(), Story(rig, ended));
            Release release = (await rig.Admin.Releases.GetAsync(run.ReleaseId).ConfigureAwait(false))!;
            AssertEqual("# release-rig 1.2.0-rc.1\n\nAdds a feature. Tag v1.2.0-rc.1. Needs node 22.1.0 or later.", release.Notes, "the notes name the number the person approved, and leave other numbers alone");
        }

        private static async Task VerifyConflictApprovedAsync(ReleaseRig rig)
        {
            await rig.RegistryAsync(RegistryKindEnum.Npm).ConfigureAwait(false);
            rig.Verdict = "SPEC_CONFLICT";
            string release = await rig.ReleaseAsync().ConfigureAwait(false);
            DatabaseDriver db = rig.Server.Server!.Database;
            ReleaseRun run = await rig.UntilAsync(release, r => r.VerifyMissionId != null && db.Missions.ReadAsync(r.VerifyMissionId).GetAwaiter().GetResult()?.Status == MissionStatusEnum.Review).ConfigureAwait(false);
            Mission review = (await db.Missions.ReadAsync(run.VerifyMissionId!).ConfigureAwait(false))!;
            AssertFalse((review.ReviewComment ?? "").Contains("land the work", StringComparison.Ordinal), "a release review says what approving does to a release: " + review.ReviewComment);
            AssertContains("Publish", review.ReviewComment ?? "", "approving goes on to publish");

            await rig.Admin.Missions.ApproveReviewAsync(review.Id).ConfigureAwait(false);
            Mission approved = (await db.Missions.ReadAsync(review.Id).ConfigureAwait(false))!;
            AssertEqual(MissionStatusEnum.Complete, approved.Status, "a Judge has no diff, so the approval finishes it without landing: " + approved.FailureReason);
            ReleaseRun ended = await rig.RestAsync(release).ConfigureAwait(false);
            AssertEqual("Completed", ended.State.ToString(), Story(rig, ended));
            AssertEqual(ended.ReleaseCommit, rig.GitAtRemote("rev-parse", "v1.1.0^{commit}"));
            AssertOnce(rig);
        }

        private static async Task VerifyFailAdviceAsync(ReleaseRig rig)
        {
            await rig.RegistryAsync(RegistryKindEnum.Npm).ConfigureAwait(false);
            rig.Verdict = "FAIL";
            string release = await rig.ReleaseAsync().ConfigureAwait(false);
            ReleaseRun ended = await rig.RestAsync(release).ConfigureAwait(false);
            AssertEqual("Verify", ended.Stage.ToString(), Story(rig, ended));
            Mission verify = (await rig.Server.Server!.Database.Missions.ReadAsync(ended.VerifyMissionId!).ConfigureAwait(false))!;
            foreach (string text in new[] { verify.FailureReason ?? "", ended.Message ?? "" })
            {
                AssertFalse(text.Contains("parentKey", StringComparison.Ordinal) || text.Contains("voyage", StringComparison.OrdinalIgnoreCase) || text.Contains("Dispatch", StringComparison.Ordinal), "no voyage advice for a release: " + text);
                AssertContains("retry the release", text, "a wrong finding is answered with a retry");
                AssertContains("release notes", text, "a right one names what to fix");
            }
            AssertEqual("", String.Join(", ", rig.Host.Taken), "nothing was pushed");
        }

        private static async Task StaleAsync(ReleaseRig rig)
        {
            await rig.RegistryAsync(RegistryKindEnum.Npm).ConfigureAwait(false);
            ReleaseRun run = (await rig.Admin.Releases.StartAsync(new ReleaseStartRequest { VesselId = rig.Repository.Vessel.Id, EmployeeId = rig.Publisher.Id }).ConfigureAwait(false))!;
            run = await rig.UntilAsync(run.ReleaseId, r => r.State == ReleaseRunStateEnum.WaitingForPerson).ConfigureAwait(false);
            string first = run.ApprovalId!;
            rig.Commit(new Dictionary<string, string> { ["breaking.txt"] = "x" }, "feat!: remove an option");
            string? refused = null;
            try { await rig.Admin.ReleaseApprovals.ApproveAsync(first).ConfigureAwait(false); }
            catch (ArmadaApiException e) { refused = e.Message; }
            run = await rig.UntilAsync(run.ReleaseId, r => r.State == ReleaseRunStateEnum.WaitingForPerson && r.ApprovalId != null && r.ApprovalId != first).ConfigureAwait(false);
            AssertEqual("Stale", (await rig.Admin.ReleaseApprovals.GetAsync(first).ConfigureAwait(false))!.State.ToString(), refused);
            AssertEqual("2.0.0", run.ProposedVersion, "the new change breaks callers");
            AssertContains("Asked again, because more changes landed", (await rig.Admin.ReleaseApprovals.GetAsync(run.ApprovalId!).ConfigureAwait(false))!.Reason ?? "", "the new card says why it is there");
            string gone = "";
            try { await rig.Admin.Inbox.GetItemAsync(first).ConfigureAwait(false); }
            catch (ArmadaApiException e) { gone = e.StatusCode + " " + e.Message; }
            AssertContains("More changes landed since it was asked. Nothing was applied.", gone, "who reads the old card hears what moved");
            AssertEqual("", String.Join(", ", rig.Host.Taken));
        }

        private static async Task LostAnswerAsync(ReleaseRig rig)
        {
            await rig.RegistryAsync(RegistryKindEnum.Npm).ConfigureAwait(false);
            await rig.RegistryAsync(RegistryKindEnum.Oci, brokered: true).ConfigureAwait(false);
            rig.Host.OnPush = what => what.EndsWith(" 1.1.0", StringComparison.Ordinal) ? RegistryPushReactionEnum.TakeAndHangUp : RegistryPushReactionEnum.Take;
            string release = await rig.ReleaseAsync().ConfigureAwait(false);
            ReleaseRun ended = await rig.RestAsync(release).ConfigureAwait(false);
            if (ended.State != ReleaseRunStateEnum.Completed)
            {
                rig.Host.OnPush = null;
                await rig.Admin.Releases.RetryAsync(release).ConfigureAwait(false);
                ended = await rig.RestAsync(release).ConfigureAwait(false);
            }

            AssertEqual("Completed", ended.State.ToString(), Story(rig, ended));
            AssertOnce(rig);
        }

        private static async Task TakenAsync(ReleaseRig rig)
        {
            await rig.RegistryAsync(RegistryKindEnum.Npm).ConfigureAwait(false);
            rig.Host.SeedNpm("release-rig", "1.1.0", new byte[] { 1, 2, 3 });
            string release = await rig.ReleaseAsync().ConfigureAwait(false);
            ReleaseRun ended = await rig.RestAsync(release).ConfigureAwait(false);
            AssertTrue(ended.State != ReleaseRunStateEnum.Completed && ended.State != ReleaseRunStateEnum.Running, Story(rig, ended));
            AssertEqual("", String.Join(", ", rig.Host.Taken), "nothing is pushed over it");
            AssertEqual("v1.0.0", rig.GitAtRemote("tag"));
        }

        private static async Task WithdrawAsync(ReleaseRig rig)
        {
            PackageRegistry registry = await rig.RegistryAsync(RegistryKindEnum.Npm).ConfigureAwait(false);
            string release = await rig.ReleaseAsync().ConfigureAwait(false);
            ReleaseRun ended = await rig.RestAsync(release).ConfigureAwait(false);
            AssertEqual("Completed", ended.State.ToString(), Story(rig, ended));
            RegistryProbeRequest published = new RegistryProbeRequest { Package = "release-rig", Version = "1.1.0" };
            ReleaseApproval card = (await rig.Admin.Releases.WithdrawAsync(release, new ReleaseWithdrawRequest { Reason = "It does not start." }).ConfigureAwait(false))!;
            AssertEqual("Withdrawal Open", card.Kind + " " + card.State);
            for (int i = 0; i < 3; i++) await rig.Server.Server!.Components.Releases!.SweepAsync().ConfigureAwait(false);
            AssertEqual("Present", (await rig.Admin.Registries.ProbeAsync(registry.Id, published).ConfigureAwait(false))!.State.ToString(), "nothing is withdrawn before a person said so");
            card = (await rig.Admin.ReleaseApprovals.ApproveAsync(card.Id).ConfigureAwait(false))!;
            AssertEqual("Approved", card.State.ToString());
            AssertEqual("Withdrawn", (await rig.Admin.Registries.ProbeAsync(registry.Id, published).ConfigureAwait(false))!.State.ToString(), (await rig.ReadAsync(release).ConfigureAwait(false)).Message);
            AssertEqual(1, rig.Host.Count("npm release-rig"));
        }

        private static async Task CrashAsync(ReleaseRig rig, string point)
        {
            bool brokered = point == CrashPointNames.PublishPushed || point == CrashPointNames.PublishPartPushed || point == CrashPointNames.PublishPushStarted;
            await rig.RegistryAsync(RegistryKindEnum.Npm, brokered).ConfigureAwait(false);
            await rig.RegistryAsync(RegistryKindEnum.Oci, true).ConfigureAwait(false);
            // Whoever wakes the release, the test or the Admiral, can be the one that stops.
            using IDisposable crashes = CrashPoints.Install(rig.Crash);
            string release = await rig.ReleaseAsync().ConfigureAwait(false);
            // The mission of the Verify stage is recorded the same way, and this is about the one that publishes.
            if (point == CrashPointNames.PublishMissionRecorded) await rig.UntilAsync(release, r => r.VerifyMissionId != null && r.PublishMissionId == null).ConfigureAwait(false);
            rig.Crash.Point = point;
            await WaitForCrashAsync(rig, release).ConfigureAwait(false);
            await rig.RestartAsync().ConfigureAwait(false);
            await FinishAsync(rig, release).ConfigureAwait(false);
        }

        private static async Task AgentCrashAsync(ReleaseRig rig)
        {
            await rig.RegistryAsync(RegistryKindEnum.Npm).ConfigureAwait(false);
            await rig.RegistryAsync(RegistryKindEnum.PyPi).ConfigureAwait(false);
            bool stop = true;
            TaskCompletionSource stopped = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            rig.BeforePublish = async run =>
            {
                if (!stop) return;
                stop = false;
                // Every push of this registry is done, and nobody hears of it.
                foreach (string script in System.Text.RegularExpressions.Regex.Matches(await rig.BriefAsync(run).ConfigureAwait(false), @"\./publish-\d+\.sh").Select(m => m.Value).Distinct())
                    if ((await rig.AskAsync(run, script).ConfigureAwait(false)).Allowed) await ReleaseRig.ShellAsync(run, script).ConfigureAwait(false);
                stopped.TrySetResult();
                await Task.Delay(System.Threading.Timeout.Infinite, run.Token).ConfigureAwait(false);
            };
            string release = await rig.ReleaseAsync().ConfigureAwait(false);
            Task sweeping = rig.UntilAsync(release, r => stopped.Task.IsCompleted);
            await stopped.Task.WaitAsync(TimeSpan.FromSeconds(150)).ConfigureAwait(false);
            await sweeping.ConfigureAwait(false);
            await rig.RestartAsync().ConfigureAwait(false);
            await FinishAsync(rig, release).ConfigureAwait(false);
        }

        private static async Task WaitForCrashAsync(ReleaseRig rig, string release)
        {
            DateTime until = DateTime.UtcNow.AddSeconds(150);
            while (rig.Crash.Fired == 0)
            {
                ReleaseRun run = await rig.ReadAsync(release).ConfigureAwait(false);
                AssertTrue(run.State == ReleaseRunStateEnum.Running, "the point was not reached: " + Story(rig, run));
                AssertTrue(DateTime.UtcNow < until, "the point was not reached in time: " + Story(rig, run));
                _ = Task.Run(() => rig.Server.Server!.Components.Releases!.SweepAsync());
                await Task.Delay(300).ConfigureAwait(false);
            }
        }

        // The registries get the time to show what they took, and a person looks when Armada asks for one.
        private static async Task FinishAsync(ReleaseRig rig, string release)
        {
            ReleaseRun ended = await rig.ReadAsync(release).ConfigureAwait(false);
            for (int attempt = 0; attempt < 4; attempt++)
            {
                await rig.LaterAsync(release).ConfigureAwait(false);
                ended = await rig.RestAsync(release).ConfigureAwait(false);
                if (ended.State == ReleaseRunStateEnum.Completed) break;
                await rig.Admin.Releases.RetryAsync(release).ConfigureAwait(false);
            }

            AssertEqual("Completed", ended.State.ToString(), Story(rig, ended));
            AssertOnce(rig);
            AssertEqual(ended.ReleaseCommit, rig.GitAtRemote("rev-parse", "v1.1.0^{commit}"));
            int queued = (await rig.Server.Server!.Database.MergeEntries.EnumerateAsync(ended.TenantId).ConfigureAwait(false)).Count(e => e.BranchName == ended.BranchName);
            AssertEqual(ended.ReleaseCommit == ended.BaseCommit ? 0 : 1, queued, "the branch of the release joins the merge queue once");
        }

        private static void AssertOnce(ReleaseRig rig)
        {
            // A layer or a manifest named by its digest is the same content each time. What names the version is taken once.
            List<string> twice = rig.Host.Taken.Where(t => !t.Contains("sha256:", StringComparison.Ordinal)).GroupBy(t => t).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
            AssertEqual("", String.Join(", ", twice), "taken twice");
            AssertEqual("", String.Join(", ", rig.Host.Doubled), "pushed again");
            AssertTrue(rig.Host.Taken.Count > 0, "something was pushed");
        }

        private static string Story(ReleaseRig rig, ReleaseRun run)
        {
            return run.Stage + " " + run.State + " " + run.BlockedCondition + ": " + run.Message + " | asked: " + String.Join("; ", rig.Asked) + " | taken: " + String.Join("; ", rig.Host.Taken) + " | errors: " + String.Join("; ", rig.Captains.Errors);
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<ReleaseRig, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, SuiteId + "." + caseId, displayName, async token =>
            {
                if (OperatingSystem.IsWindows()) return;
                using ReleaseRig rig = await ReleaseRig.StartAsync().ConfigureAwait(false);
                await body(rig).ConfigureAwait(false);
            }, tags: new List<string> { tag, TestTags.EndToEnd });
        }
    }
}
