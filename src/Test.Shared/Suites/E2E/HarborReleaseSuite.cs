namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Server;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// A release that is built and published on a Harbor (AG-8.22), on a real Admiral and the Harbor's own code, against registries
    /// on this machine: with the Admiral in split mode and hosted, with a link that closes and with either side stopped in mid-push.
    /// </summary>
    public sealed class HarborReleaseSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.HarborRelease";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("split", "A release is previewed, built, verified, published and tagged on the Harbor with the checkout and the key, which never leaves it", TestTags.Positive, rig => WholeAsync(rig, false)),
                Case("hosted", "A hosted Admiral releases through the Harbor of the tenant and runs nothing itself", TestTags.Positive, rig => WholeAsync(rig, true)),
                Case("dry_run", "A dry run on a Harbor pushes nothing and claims nothing", TestTags.Positive, DryRunAsync),
                Case("narrow", "A Publish stage on a Harbor has no source tree, a home of its own, one key, and runs its release command and nothing else", TestTags.Negative, NarrowAsync),
                Case("tampered", "A package that was changed on the Harbor is refused before anything is pushed", TestTags.Negative, TamperedAsync),
                Case("refused", "An old Harbor, a shared one, one of another tenant, one that is away and keys on two hosts are refused with the reason", TestTags.Negative, RefusedAsync),
                Case("no_value", "A Harbor that holds no value for the key pushes nothing, and the release says so", TestTags.Negative, NoValueAsync),
                Case("commit_holds_key", "The tag of a commit that holds the key is not pushed, which the Harbor that keeps the key finds, and Needs You says so", TestTags.Negative, CommitHoldsKeyAsync),
                Case("away", "A release waits while its Harbor is away and goes on when it is back", TestTags.Negative, AwayAsync),
                Case("withdraw", "An image is withdrawn by the Harbor with its own key", TestTags.Positive, WithdrawAsync),
                Case("propagates_back", "A release on a Harbor links what landed in it, read from the Harbor's repository, and leaves the repository that began the chain for a person", TestTags.Negative, PropagatesBackAsync)
            };
            foreach (RegistryKindEnum kind in new[] { RegistryKindEnum.Npm, RegistryKindEnum.Oci })
            {
                cases.Add(Case("lost_link_" + kind.ToString().ToLowerInvariant(), "A link that closes after " + kind + " was pushed and before the answer pushes nothing twice", TestTags.Negative, rig => LostLinkAsync(rig, kind)));
                foreach (string point in new[] { CrashPointNames.HarborPushBegun, CrashPointNames.HarborPushEnded })
                    cases.Add(Case("harbor_" + point.Replace('.', '_').Replace('-', '_') + "_" + kind.ToString().ToLowerInvariant(), "A Harbor that stops at " + point + " (" + kind + ") publishes once after it starts again", TestTags.Negative, rig => HarborCrashAsync(rig, kind, point)));
            }

            foreach (string point in new[] { CrashPointNames.PublishPushStarted, CrashPointNames.PublishPushed })
                cases.Add(Case("admiral_" + point.Replace('.', '_').Replace('-', '_'), "An Admiral that stops at " + point + " while a Harbor publishes lets it publish once", TestTags.Negative, rig => AdmiralCrashAsync(rig, point)));
            cases.Add(Case("agent_link", "A link that closes while the captain on the Harbor publishes lets it publish once", TestTags.Negative, AgentLinkAsync));
            return new TestSuiteDescriptor(SuiteId, "Releases on a Harbor", cases);
        }

        private static async Task WholeAsync(ReleaseRig rig, bool hosted)
        {
            using ReleaseHarbor harbor = await ReleaseHarbor.StartAsync(rig).ConfigureAwait(false);
            rig.UseKey((await harbor.HoldKeyAsync().ConfigureAwait(false)).Id);
            foreach (RegistryKindEnum kind in new[] { RegistryKindEnum.Npm, RegistryKindEnum.PyPi, RegistryKindEnum.Oci }) await rig.RegistryAsync(kind, kind == RegistryKindEnum.Oci).ConfigureAwait(false);
            string head = Git(rig, "rev-parse", "HEAD");
            string tags = Git(rig, "tag");
            if (hosted) rig.Server.Server!.Components!.Releases!.Parts.Http!.IsInternal = address => false;
            rig.Server.Settings.HostedMode = hosted;
            try
            {
                ReleasePreview preview = (await rig.Admin.Releases.PreviewAsync(new ReleaseStartRequest { VesselId = rig.Repository.Vessel.Id, EmployeeId = rig.Publisher.Id }).ConfigureAwait(false))!;
                AssertEqual(harbor.Id, preview.HarborId);
                AssertEqual("", String.Join("; ", preview.Conditions.Where(c => !c.Holds).Select(c => c.Message)), "the preview is ready");
                string release = await rig.ReleaseAsync().ConfigureAwait(false);
                ReleaseRun ended = await rig.RestAsync(release).ConfigureAwait(false);
                AssertEqual("Completed 1.1.0", ended.State + " " + ended.ApprovedVersion, Story(rig, ended));
                AssertEqual(harbor.Id, ended.HarborId);
                foreach (string what in new[] { "npm release-rig", "image release/rig" }) AssertEqual(1, Count(rig, what), what + ": " + String.Join(", ", rig.Host.Taken));
                AssertEqual(ended.ReleaseCommit, rig.GitAtRemote("rev-parse", "v1.1.0^{commit}"));
                AssertTrue((await rig.IntentsAsync(release).ConfigureAwait(false)).All(i => i.State == PublishIntentStateEnum.Confirmed), "all confirmed");

                Armada.Core.Database.DatabaseDriver database = rig.Server.Server!.Database;
                foreach (string? id in new[] { ended.PrepareMissionId, ended.VerifyMissionId }) AssertEqual(harbor.Id, (await database.Missions.ReadAsync(id!).ConfigureAwait(false))!.AssignedHarborId, "every mission of the release ran there");
                AssertFalse(Directory.Exists(Path.Combine(rig.DataDirectory, "releases")), "nothing was built on the Admiral");
                AssertTrue(harbor.Steps.Contains(HarborReleaseOperationEnum.Run) && harbor.Steps.Contains(HarborReleaseOperationEnum.Push) && harbor.Steps.Contains(HarborReleaseOperationEnum.Stage), "the Harbor did it");
                AssertEqual(tags, Git(rig, "tag"), "and so are its tags");
                await rig.Server.Server.Components!.MergeQueue.ProcessQueueAsync().ConfigureAwait(false);
                MergeEntry landed = (await database.MergeEntries.EnumerateAsync().ConfigureAwait(false)).Single();
                AssertEqual(MergeStatusEnum.Landed, landed.Status, landed.TestOutput);
                AssertContains("\"version\": \"1.1.0\"", rig.GitAtRemote("show", "main:package.json"), "the version landed from the Harbor's repository");
                AssertEqual(head, Git(rig, "rev-parse", "HEAD"), "the person's checkout is as it was");
                AssertEqual("", Git(rig, "status", "--porcelain"));
            }
            finally
            {
                rig.Server.Settings.HostedMode = false;
            }

            await NoKeyAsync(rig, harbor).ConfigureAwait(false);
        }

        private static async Task PropagatesBackAsync(ReleaseRig rig)
        {
            using ReleaseHarbor harbor = await ReleaseHarbor.StartAsync(rig).ConfigureAwait(false);
            rig.UseKey((await harbor.HoldKeyAsync().ConfigureAwait(false)).Id);
            // Commits can be read on the Harbor only: the Admiral has no clone of the repository.
            Vessel vessel = (await rig.Server.Server!.Database.Vessels.ReadAsync(rig.Repository.Vessel.Id).ConfigureAwait(false))!;
            string clone = vessel.LocalPath ?? Path.Combine(rig.Server.Settings.ReposDirectory, vessel.Name + ".git");
            if (Directory.Exists(clone)) Directory.Delete(clone, true);
            await ReleasePipelineSuite.PropagatesBackAsync(rig).ConfigureAwait(false);
            AssertFalse(Directory.Exists(clone), "and the release made none");
        }

        private static async Task CommitHoldsKeyAsync(ReleaseRig rig)
        {
            using ReleaseHarbor harbor = await StartAsync(rig, RegistryKindEnum.Npm, false).ConfigureAwait(false);
            string before = rig.GitAtRemote("rev-parse", "main");
            rig.Commit(new Dictionary<string, string> { ["settings.txt"] = "key=" + ReleaseRig.Canary + "\n" }, "fix: add settings");
            string bad = rig.GitAtRemote("rev-parse", "main");
            rig.Commit(new Dictionary<string, string> { ["settings.txt"] = "key=\n" }, "fix: take the key out");
            // Somebody takes both commits out of main after the version was approved. The tag would publish them again.
            rig.BeforePublish = run =>
            {
                rig.GitAtRemote("update-ref", "refs/heads/main", before);
                return Task.CompletedTask;
            };
            string release = await rig.ReleaseAsync().ConfigureAwait(false);
            ReleaseRun ended = await rig.RestAsync(release).ConfigureAwait(false);
            AssertEqual(ReleaseStageEnum.TagAndNotes, ended.Stage, Story(rig, ended));
            AssertContains("settings.txt, in commit " + bad.Substring(0, 12), ended.Message);
            AssertEqual("v1.0.0", rig.GitAtRemote("tag"), "no tag was pushed");

            Armada.Core.Database.DatabaseDriver database = rig.Server.Server!.Database;
            AuthContext admin = AuthContext.Authenticated(Constants.DefaultTenantId, Constants.DefaultUserId, true, true, "Test");
            InboxItem item = (await new InboxService(database, new SyslogLogging.LoggingModule()).EnumerateAsync(admin, new EnumerationQuery()).ConfigureAwait(false)).Objects.Single(i => i.EntityId == release);
            AssertContains("Release stopped", item.Title);
            AssertContains("harbor-key", item.Detail ?? "");

            // A branch that a person has Armada push, and the parts that land work, ask the same owner.
            LiveServerSetup.Git(rig.Repository.WorkingDirectory, out _, "branch", "holds-key", bad);
            string refused = "";
            try { await rig.Admin.Vessels.PushBranchAsync(rig.Repository.Vessel.Id, "holds-key").ConfigureAwait(false); }
            catch (ArmadaApiException ex) { refused = ex.StatusCode + " " + ex.Message; }
            AssertContains("409", refused);
            AssertContains("harbor-key is in settings.txt", refused);
            AssertFalse(rig.GitAtRemote("branch").Contains("holds-key", StringComparison.Ordinal), "and not pushed");
            // A person's merge with push: of a branch that holds the key, and into a target that holds it and was never pushed.
            LiveServerSetup.Git(rig.Repository.WorkingDirectory, out _, "branch", "merge-line", before);
            LiveServerSetup.Git(rig.Repository.WorkingDirectory, out _, "branch", "keyed-line", bad);
            LiveServerSetup.Git(rig.Repository.WorkingDirectory, out _, "branch", "clean-line", before);
            foreach (string[] merge in new[] { new[] { "holds-key", "merge-line", before }, new[] { "clean-line", "keyed-line", bad } })
            {
                refused = "";
                try { await rig.Admin.Vessels.MergeBranchAsync(rig.Repository.Vessel.Id, merge[0], merge[1], true).ConfigureAwait(false); }
                catch (ArmadaApiException ex) { refused = ex.StatusCode + " " + ex.Message; }
                AssertContains("409", refused, merge[0] + " into " + merge[1]);
                AssertContains("harbor-key is in settings.txt, in commit " + bad.Substring(0, 12), refused);
                AssertFalse(rig.GitAtRemote("branch").Contains(merge[1], StringComparison.Ordinal), "the target was not pushed");
                AssertEqual(merge[2], Git(rig, "rev-parse", merge[1]), "nor merged");
            }

            ArmadaServerComponents parts = rig.Server.Server.Components!;
            AssertTrue(ReferenceEquals(parts.CommitSecrets, parts.MissionLanding.CommitSecrets) && ReferenceEquals(parts.CommitSecrets, ((MergeQueueService)parts.MergeQueue).CommitSecrets)
                && ReferenceEquals(parts.CommitSecrets, ((CaptainService)parts.Admiral.Captains).CommitSecrets), "one owner");

            // A value that the Admiral keeps is looked for there, in changes that the Harbor sends.
            SecretUse use = (await database.SecretUses.ListOfWorkAsync(Constants.DefaultTenantId, rig.Repository.Vessel.Id, Array.Empty<string>(), Array.Empty<string>()).ConfigureAwait(false)).First();
            string own = "kept-by-the-admiral-" + Guid.NewGuid().ToString("N");
            Secret secret = await rig.Server.Server.Components!.SecretStore.CreateAsync(Constants.DefaultTenantId, "admiral-key", SecretKindEnum.Token, own, null, Constants.DefaultUserId).ConfigureAwait(false);
            await database.SecretUses.CreateAsync(new SecretUse { TenantId = Constants.DefaultTenantId, GrantId = use.GrantId, SecretId = secret.Id, SecretName = secret.Name, RunId = "msn_own", VesselId = "vsl_own" }).ConfigureAwait(false);
            string clean = Git(rig, "rev-parse", "HEAD");
            rig.Commit(new Dictionary<string, string> { ["other.txt"] = own }, "fix: other");
            Armada.Core.Services.Secrets.CommitSecretWork work = new Armada.Core.Services.Secrets.CommitSecretWork { TenantId = Constants.DefaultTenantId, VesselId = "vsl_own", EntityType = "vessel", EntityId = "vsl_own" };
            Armada.Core.Services.Secrets.CommitSecretCheck check = rig.Server.Server.Components.CommitSecrets;
            AssertNull(await check.FindAsync(work, harbor.Id, rig.Repository.WorkingDirectory, clean, new[] { before }).ConfigureAwait(false), "the key of other work is not looked for");
            AssertEqual("admiral-key other.txt", Short(await check.FindAsync(work, harbor.Id, rig.Repository.WorkingDirectory, Git(rig, "rev-parse", "HEAD"), new[] { clean }).ConfigureAwait(false)));
            AssertFalse(harbor.Crossed.Any(m => m.Contains(own, StringComparison.Ordinal)), "the value was not sent to the Harbor");
            AssertFalse(harbor.Crossed.Any(m => m.Contains(ReleaseRig.Canary, StringComparison.Ordinal)), "and the key did not leave it");
            await harbor.DropAsync().ConfigureAwait(false);
            AssertEqual("admiral-key ", Short(await check.FindAsync(work, harbor.Id, rig.Repository.WorkingDirectory, clean, new[] { before }).ConfigureAwait(false)), "a Harbor that is away holds it");
        }

        private static string Short(Armada.Core.Services.Secrets.CommitSecretHold? hold)
        {
            return hold == null ? "none" : hold.SecretName + " " + hold.File;
        }

        private static async Task DryRunAsync(ReleaseRig rig)
        {
            using ReleaseHarbor harbor = await StartAsync(rig, RegistryKindEnum.Npm, false).ConfigureAwait(false);
            string release = await rig.ReleaseAsync(true).ConfigureAwait(false);
            ReleaseRun ended = await rig.RestAsync(release).ConfigureAwait(false);
            AssertEqual("Completed", ended.State.ToString(), Story(rig, ended));
            AssertEqual("", String.Join(", ", rig.Host.Taken));
            AssertEqual(0, (await rig.IntentsAsync(release).ConfigureAwait(false)).Count);
            AssertEqual("v1.0.0", rig.GitAtRemote("tag"));
        }

        private static async Task NarrowAsync(ReleaseRig rig)
        {
            using ReleaseHarbor harbor = await StartAsync(rig, RegistryKindEnum.Npm, false).ConfigureAwait(false);
            List<string> wrong = new List<string>();
            bool ran = false;
            rig.BeforePublish = async run =>
            {
                ran = true;
                if (!run.AsksEveryTool) wrong.Add("the harness asks for every command");
                if (!run.WorkingDirectory.StartsWith(harbor.Root, StringComparison.Ordinal)) wrong.Add("on the Harbor: " + run.WorkingDirectory);
                if (run.Environment.Values.Count(v => v == ReleaseRig.Canary) != 1) wrong.Add("the key is there once");
                if (Directory.Exists(Path.Combine(run.WorkingDirectory, ".git")) || File.Exists(Path.Combine(run.WorkingDirectory, "build.py"))) wrong.Add("a source tree");
                string script = File.ReadAllText(Path.Combine(run.WorkingDirectory, "publish-1.sh"));
                if (!script.Contains("export HOME=\"$PWD/home\"", StringComparison.Ordinal) || TestTemp.FilesHolding(run.WorkingDirectory, ReleaseRig.Canary).Count > 0) wrong.Add("a home of its own, and no key in a file");
                foreach (string command in new[] { "env", "npm publish", "cat ./publish-1.sh", "./publish-1.sh && env", "sh -c ./publish-1.sh", "./publish-99.sh" })
                    if ((await rig.AskAsync(run, command).ConfigureAwait(false)).Allowed) wrong.Add("allowed: " + command);
                // A value that a command prints does not leave the Harbor.
                run.Say("key " + ReleaseRig.Canary);
            };
            string release = await rig.ReleaseAsync().ConfigureAwait(false);
            ReleaseRun ended = await rig.RestAsync(release).ConfigureAwait(false);
            AssertTrue(ran, "a Publish stage ran: " + Story(rig, ended));
            AssertEqual("", String.Join("; ", wrong));
            AssertEqual("Completed", ended.State.ToString(), Story(rig, ended));
            AssertEqual(1, rig.Host.Count("npm release-rig"));
            AssertEqual(0, Directory.GetFiles(Path.Combine(harbor.Root, "docks", "_scratch"), "publish-*", SearchOption.AllDirectories).Length, "its scripts are gone");
            await NoKeyAsync(rig, harbor).ConfigureAwait(false);
        }

        private static async Task TamperedAsync(ReleaseRig rig)
        {
            rig.Server.Settings.Publishing.SettleMinutes = 0;
            using ReleaseHarbor harbor = await StartAsync(rig, RegistryKindEnum.Npm, false).ConfigureAwait(false);
            rig.BeforePublish = run =>
            {
                foreach (string file in Directory.EnumerateFiles(run.WorkingDirectory, "*.tgz")) File.AppendAllText(file, "more");
                return Task.CompletedTask;
            };
            string release = await rig.ReleaseAsync().ConfigureAwait(false);
            ReleaseRun ended = await LaterAsync(rig, release).ConfigureAwait(false);
            AssertEqual("", String.Join(", ", rig.Host.Taken), "nothing was pushed");
            AssertTrue(ended.State != ReleaseRunStateEnum.Completed, Story(rig, ended));
            AssertTrue(rig.Asked.Count > 0 && rig.Asked.All(a => a.Contains("denied", StringComparison.Ordinal)), String.Join("; ", rig.Asked));
        }

        private static async Task RefusedAsync(ReleaseRig rig)
        {
            using ReleaseHarbor old = await ReleaseHarbor.StartAsync(rig, "hbr_old", Constants.DefaultTenantId, HarborCapabilityFlags.ReleasePublish).ConfigureAwait(false);
            rig.UseKey((await old.HoldKeyAsync("old-key").ConfigureAwait(false)).Id);
            PackageRegistry registry = await rig.RegistryAsync(RegistryKindEnum.Npm, brokered: true).ConfigureAwait(false);
            AssertContains("cannot build and publish a release. Update it.", await RefusalAsync(rig).ConfigureAwait(false));
            ReleasePreview shown = (await rig.Admin.Releases.PreviewAsync(new ReleaseStartRequest { VesselId = rig.Repository.Vessel.Id, EmployeeId = rig.Publisher.Id }).ConfigureAwait(false))!;
            AssertTrue(!shown.Ready && shown.Conditions.Any(c => c.Condition == ReleaseConditionEnum.PublishingHost && c.Message.Contains("Update it", StringComparison.Ordinal)), "the preview says it too");
            await old.DropAsync().ConfigureAwait(false);
            AssertContains("is not connected", await RefusalAsync(rig).ConfigureAwait(false));

            Armada.Core.Database.DatabaseDriver database = rig.Server.Server!.Database;
            // The second tenant exists before the shared Harbor links: with one tenant, whoever links an unowned Harbor owns it.
            await database.Tenants.CreateAsync(new TenantMetadata { Id = "ten_other", Name = "Other" }).ConfigureAwait(false);
            using ReleaseHarbor shared = await ReleaseHarbor.StartAsync(rig, "hbr_shared", null).ConfigureAwait(false);
            AssertTrue((await database.Harbors.ReadAsync("hbr_shared").ConfigureAwait(false))!.TenantId == null, "the shared Harbor stays shared");
            using ReleaseHarbor theirs = await ReleaseHarbor.StartAsync(rig, "hbr_theirs", "ten_other").ConfigureAwait(false);
            foreach (ReleaseHarbor other in new[] { shared, theirs })
            {
                registry = (await database.Registries.ReadAsync(registry.TenantId, registry.Id).ConfigureAwait(false))!;
                registry.SecretId = (await other.HoldKeyAsync("key-of-" + other.Id).ConfigureAwait(false)).Id;
                await database.Registries.UpdateAsync(registry).ConfigureAwait(false);
                AssertContains("does not belong to the tenant", await RefusalAsync(rig).ConfigureAwait(false));
            }

            // No key decides, and still only the tenant's own Harbors count on a hosted Admiral.
            registry.SecretId = null;
            await database.Registries.UpdateAsync(registry).ConfigureAwait(false);
            rig.Server.Settings.HostedMode = true;
            AssertContains("No Harbor of this tenant is connected", await RefusalAsync(rig).ConfigureAwait(false));
            rig.Server.Settings.HostedMode = false;

            using ReleaseHarbor own = await ReleaseHarbor.StartAsync(rig, "hbr_own", Constants.DefaultTenantId).ConfigureAwait(false);
            registry.SecretId = (await own.HoldKeyAsync("own-key").ConfigureAwait(false)).Id;
            await database.Registries.UpdateAsync(registry).ConfigureAwait(false);
            rig.UseKey(null);
            await rig.RegistryAsync(RegistryKindEnum.Oci, brokered: true).ConfigureAwait(false);
            AssertContains("A release runs on one computer", await RefusalAsync(rig).ConfigureAwait(false));
            AssertEqual("", String.Join(", ", shared.Steps.Concat(theirs.Steps).Concat(old.Steps)), "no refused Harbor was asked for anything");
            AssertEqual(0, (await database.ReleaseRuns.EnumerateOpenForVesselAsync(rig.Repository.Vessel.Id).ConfigureAwait(false)).Count, "no release was begun");
        }

        private static async Task NoValueAsync(ReleaseRig rig)
        {
            using ReleaseHarbor harbor = await ReleaseHarbor.StartAsync(rig).ConfigureAwait(false);
            Secret empty = await rig.Server.Server!.Components!.SecretStore.CreateAsync(new Secret { TenantId = Constants.DefaultTenantId, Name = "empty", Kind = SecretKindEnum.RegistryKey, HarborId = harbor.Id }, null, Constants.DefaultUserId).ConfigureAwait(false);
            rig.UseKey(empty.Id);
            await rig.RegistryAsync(RegistryKindEnum.Npm, brokered: true).ConfigureAwait(false);
            string release = await rig.ReleaseAsync().ConfigureAwait(false);
            ReleaseRun ended = await LaterAsync(rig, release).ConfigureAwait(false);
            AssertTrue(ended.State == ReleaseRunStateEnum.WaitingForPerson || ended.State == ReleaseRunStateEnum.Failed, Story(rig, ended));
            AssertEqual("", String.Join(", ", rig.Host.Taken));
            AssertTrue((await rig.IntentsAsync(release).ConfigureAwait(false)).All(i => !i.PushStartedUtc.HasValue), "no push counts as begun");
        }

        private static async Task AwayAsync(ReleaseRig rig)
        {
            using ReleaseHarbor harbor = await StartAsync(rig, RegistryKindEnum.Npm, true).ConfigureAwait(false);
            int builds = 0;
            harbor.BeforeAnswer = async request =>
            {
                // The link closes while the build runs. The build starts over, and nothing is asked of a person.
                if (request.Operation == HarborReleaseOperationEnum.Run && Interlocked.Increment(ref builds) == 1) _ = Task.Run(harbor.DropAsync);
                if (builds == 1) await Task.Delay(1000).ConfigureAwait(false);
            };
            string release = await rig.ReleaseAsync().ConfigureAwait(false);
            ReleaseRun waiting = await rig.UntilAsync(release, r => r.State != ReleaseRunStateEnum.Running || r.Message?.Contains("waits for Harbor", StringComparison.Ordinal) == true).ConfigureAwait(false);
            AssertEqual("BuildAndTest Running", waiting.Stage + " " + waiting.State, Story(rig, waiting));
            harbor.BeforeAnswer = null;
            await harbor.ConnectAsync().ConfigureAwait(false);
            ReleaseRun ended = await LaterAsync(rig, release).ConfigureAwait(false);
            AssertEqual("Completed", ended.State.ToString(), Story(rig, ended));
            AssertEqual(1, rig.Host.Count("npm release-rig"));
        }

        private static async Task WithdrawAsync(ReleaseRig rig)
        {
            using ReleaseHarbor harbor = await StartAsync(rig, RegistryKindEnum.Oci, true).ConfigureAwait(false);
            string release = await rig.ReleaseAsync().ConfigureAwait(false);
            ReleaseRun ended = await rig.RestAsync(release).ConfigureAwait(false);
            AssertEqual("Completed", ended.State.ToString(), Story(rig, ended));
            ReleaseApproval card = (await rig.Admin.Releases.WithdrawAsync(release, new ReleaseWithdrawRequest { Reason = "It does not start." }).ConfigureAwait(false))!;
            AssertFalse(harbor.Steps.Contains(HarborReleaseOperationEnum.DeleteTag), "not before a person says so");
            await rig.Admin.ReleaseApprovals.ApproveAsync(card.Id).ConfigureAwait(false);
            AssertTrue(harbor.Steps.Contains(HarborReleaseOperationEnum.DeleteTag), "the Harbor did it");
            await NoKeyAsync(rig, harbor).ConfigureAwait(false);
        }

        private static async Task LostLinkAsync(ReleaseRig rig, RegistryKindEnum kind)
        {
            using ReleaseHarbor harbor = await StartAsync(rig, kind, true).ConfigureAwait(false);
            TaskCompletionSource pushed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            harbor.BeforeAnswer = async request =>
            {
                if (request.Operation != HarborReleaseOperationEnum.Push) return;
                _ = Task.Run(harbor.DropAsync);
                pushed.TrySetResult();
                await Task.Delay(1000).ConfigureAwait(false);
            };
            string release = await rig.ReleaseAsync().ConfigureAwait(false);
            await rig.UntilAsync(release, r => pushed.Task.IsCompleted).ConfigureAwait(false);
            for (int i = 0; i < 4; i++)
            {
                await rig.LaterAsync(release).ConfigureAwait(false);
                await rig.Server.Server!.Components!.Releases!.SweepAsync().ConfigureAwait(false);
                await Task.Delay(300).ConfigureAwait(false);
            }

            PublishIntent unknown = (await rig.IntentsAsync(release).ConfigureAwait(false)).Single();
            AssertTrue(unknown.State != PublishIntentStateEnum.Confirmed, "nothing is called a success while the Harbor is away: " + unknown.State);
            harbor.BeforeAnswer = null;
            await harbor.ConnectAsync().ConfigureAwait(false);
            ReleaseRun ended = await LaterAsync(rig, release).ConfigureAwait(false);
            AssertEqual("Completed", ended.State.ToString(), Story(rig, ended));
            AssertOnce(rig, kind);
        }

        private static async Task HarborCrashAsync(ReleaseRig rig, RegistryKindEnum kind, string point)
        {
            using ReleaseHarbor harbor = await StartAsync(rig, kind, true).ConfigureAwait(false);
            string release = await rig.ReleaseAsync().ConfigureAwait(false);
            harbor.Crash.Point = point;
            await rig.UntilAsync(release, r => harbor.Crash.Fired == 1).ConfigureAwait(false);
            await harbor.DropAsync().ConfigureAwait(false);
            await harbor.ConnectAsync().ConfigureAwait(false);
            if (kind == RegistryKindEnum.Npm && point == CrashPointNames.HarborPushBegun)
            {
                // The registry holds nothing, and the command of the stopped Harbor may still run. So nothing is pushed yet.
                await rig.UntilAsync(release, r => r.PublishMissionId == null).ConfigureAwait(false);
                for (int i = 0; i < 6; i++)
                {
                    await rig.LaterAsync(release).ConfigureAwait(false);
                    await rig.Server.Server!.Components!.Releases!.SweepAsync().ConfigureAwait(false);
                    await Task.Delay(300).ConfigureAwait(false);
                }

                ReleaseRun held = await rig.ReadAsync(release).ConfigureAwait(false);
                AssertContains("may still run on its Harbor", held.Message!, Story(rig, held));
                AssertEqual("", String.Join(", ", rig.Host.Taken));
                harbor.Clock.Advance(TimeSpan.FromHours(6));
            }

            ReleaseRun ended = await LaterAsync(rig, release).ConfigureAwait(false);
            AssertEqual("Completed", ended.State.ToString(), Story(rig, ended));
            AssertOnce(rig, kind);
        }

        private static async Task AdmiralCrashAsync(ReleaseRig rig, string point)
        {
            using ReleaseHarbor harbor = await StartAsync(rig, RegistryKindEnum.Npm, true).ConfigureAwait(false);
            string release = await rig.ReleaseAsync().ConfigureAwait(false);
            rig.Crash.Point = point;
            await rig.UntilAsync(release, r => rig.Crash.Fired == 1).ConfigureAwait(false);
            await harbor.DropAsync().ConfigureAwait(false);
            await rig.RestartAsync().ConfigureAwait(false);
            await harbor.ConnectAsync().ConfigureAwait(false);
            ReleaseRun ended = await LaterAsync(rig, release).ConfigureAwait(false);
            AssertEqual("Completed", ended.State.ToString(), Story(rig, ended));
            AssertOnce(rig, RegistryKindEnum.Npm);
        }

        private static async Task AgentLinkAsync(ReleaseRig rig)
        {
            using ReleaseHarbor harbor = await StartAsync(rig, RegistryKindEnum.Npm, false).ConfigureAwait(false);
            int stages = 0;
            TaskCompletionSource published = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            rig.BeforePublish = async run =>
            {
                if (Interlocked.Increment(ref stages) > 1) return;
                if ((await rig.AskAsync(run, "./publish-1.sh").ConfigureAwait(false)).Allowed) await ReleaseRig.ShellAsync(run, "./publish-1.sh").ConfigureAwait(false);
                _ = Task.Run(harbor.DropAsync);
                published.TrySetResult();
                await Task.Delay(Timeout.Infinite, run.Token).ConfigureAwait(false);
            };
            string release = await rig.ReleaseAsync().ConfigureAwait(false);
            await rig.UntilAsync(release, r => published.Task.IsCompleted).ConfigureAwait(false);
            await Task.Delay(1500).ConfigureAwait(false);
            await harbor.ConnectAsync().ConfigureAwait(false);
            ReleaseRun ended = await LaterAsync(rig, release).ConfigureAwait(false);
            AssertEqual("Completed", ended.State.ToString(), Story(rig, ended));
            AssertOnce(rig, RegistryKindEnum.Npm);
        }

        private static async Task<ReleaseHarbor> StartAsync(ReleaseRig rig, RegistryKindEnum kind, bool brokered)
        {
            ReleaseHarbor harbor = await ReleaseHarbor.StartAsync(rig).ConfigureAwait(false);
            rig.UseKey((await harbor.HoldKeyAsync().ConfigureAwait(false)).Id);
            await rig.RegistryAsync(kind, brokered).ConfigureAwait(false);
            return harbor;
        }

        // Lets every wait of the release pass at once, until it ended or asks a person.
        private static async Task<ReleaseRun> LaterAsync(ReleaseRig rig, string release)
        {
            for (int i = 0; i < 240; i++)
            {
                ReleaseRun run = await rig.ReadAsync(release).ConfigureAwait(false);
                if (run.State != ReleaseRunStateEnum.Running) return run;
                await rig.LaterAsync(release).ConfigureAwait(false);
                await rig.Server.Server!.Components!.Releases!.SweepAsync().ConfigureAwait(false);
                await Task.Delay(400).ConfigureAwait(false);
            }

            return await rig.ReadAsync(release).ConfigureAwait(false);
        }

        private static async Task<string> RefusalAsync(ReleaseRig rig)
        {
            try
            {
                ReleaseRun begun = (await rig.Admin.Releases.StartAsync(new ReleaseStartRequest { VesselId = rig.Repository.Vessel.Id, EmployeeId = rig.Publisher.Id }).ConfigureAwait(false))!;
                return "(it began on " + (begun.HarborId ?? "the Admiral") + ")";
            }
            catch (ArmadaApiException ex)
            {
                return ex.Message;
            }
        }

        private static async Task NoKeyAsync(ReleaseRig rig, ReleaseHarbor harbor)
        {
            AssertFalse(harbor.Crossed.Any(m => m.Contains(ReleaseRig.Canary, StringComparison.Ordinal)), "no message about the release holds the key");
            AssertEqual("", String.Join(", ", TestTemp.FilesHolding(rig.DataDirectory, ReleaseRig.Canary)), "nothing the Admiral keeps holds it: database, logs and black box");
            List<ArmadaEvent> events = await rig.Server.Server!.Database.Events.EnumerateRecentAsync(1000).ConfigureAwait(false);
            AssertFalse(JsonHelper.Serialize(events).Contains(ReleaseRig.Canary, StringComparison.Ordinal), "no event does");
            AssertEqual("", String.Join(", ", TestTemp.FilesHolding(harbor.Root, ReleaseRig.Canary)), "and on the Harbor it is in its store only, encrypted");
        }

        private static int Count(ReleaseRig rig, string what)
        {
            return what.StartsWith("image", StringComparison.Ordinal) ? rig.Host.Taken.Count(t => t.EndsWith(" 1.1.0", StringComparison.Ordinal) && t.Contains("release/rig", StringComparison.Ordinal)) : rig.Host.Count(what);
        }

        private static void AssertOnce(ReleaseRig rig, RegistryKindEnum kind)
        {
            AssertEqual(1, Count(rig, kind == RegistryKindEnum.Oci ? "image release/rig" : "npm release-rig"), String.Join(", ", rig.Host.Taken));
        }

        private static string Git(ReleaseRig rig, params string[] args)
        {
            LiveServerSetup.Git(rig.Repository.WorkingDirectory, out string output, args);
            return output.Trim();
        }

        private static string Story(ReleaseRig rig, ReleaseRun run)
        {
            List<Mission> missions = rig.Server.Server!.Database.Missions.EnumerateAsync().GetAwaiter().GetResult();
            string work = String.Join("; ", missions.Select(m => m.Title + " " + m.Status + " on " + (m.AssignedHarborId ?? "no host") + " " + m.FailureReason));
            return work + " | " + run.Stage + " " + run.State + ": " + run.Message + " | " + String.Join("; ", rig.Asked) + " | " + String.Join("; ", rig.Captains.Errors) + " | " + String.Join(", ", rig.Host.Taken);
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
