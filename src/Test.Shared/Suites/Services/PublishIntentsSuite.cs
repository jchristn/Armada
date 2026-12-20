namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Releases;
    using Test.Shared.Infrastructure;
    using Test.Shared.Infrastructure.CrashPoints;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// A version is published once (AG-8.13). One release holds a version, one run pushes it, and whatever stops in the
    /// middle is settled by asking the registry: a crash before, during and after the push, an answer that is lost, an
    /// index that lags, and half an image or half a set of files. The counts come from the registries.
    /// </summary>
    public sealed class PublishIntentsSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.PublishIntents";
        private static readonly DateTime _Noon = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

        /// <summary>
        /// Build the suite.
        /// </summary>
        /// <returns>The suite.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("one_release_holds_a_version", "Of eight releases that claim one version at once, one holds it and the others are told which", OneClaimAsync),
                Case("spelling_makes_no_second_claim", "1.2.0 and 1.2 of one NuGet package are one claim", SpellingAsync),
                Case("one_run_may_push", "Of ten runs that start the push of one intent at once, one may", OnePushAsync),
                Case("the_table", "What every answer of a registry means for every state of an intent", TableAsync),
                Case("an_untouched_claim_can_be_given_up", "A claim is given up until a push began, and never after", AbandonAsync),
                Case("content_is_fixed_by_the_push", "What a claim stands for changes until a push began, and never after", ContentAsync),
                Case("crash_before_the_network", "Crash after the push was recorded and before it left: the registry is asked, nothing is pushed until it had time, then once", CrashBeforeAsync),
                Case("crash_after_the_push_npm", "Crash after npm took the version and before Armada knew: it is found by its digest and not pushed again", () => CrashAfterAsync(RegistryKindEnum.Npm)),
                Case("crash_after_the_push_nuget", "The same for a NuGet folder feed", () => CrashAfterAsync(RegistryKindEnum.NuGet)),
                Case("crash_after_the_push_python", "The same for a Python index", () => CrashAfterAsync(RegistryKindEnum.PyPi)),
                Case("crash_after_the_push_image", "The same for a container registry", () => CrashAfterAsync(RegistryKindEnum.Oci)),
                Case("the_answer_is_lost", "The registry took the version and the connection broke: the push reads as failed, the registry says otherwise, and nothing is pushed twice", LostAnswerAsync),
                Case("the_index_lags", "A version that was pushed and is not listed is waited for, however long, and never pushed again", LagAsync),
                Case("the_index_lags_after_a_crash", "Crash after the push with an index that lags past the settle time: the registry refuses the second push and still holds the first", LagAfterCrashAsync),
                Case("half_an_image", "Crash between two platforms: the tag does not exist, the rest is pushed, and the tag comes last and once", HalfImageAsync),
                Case("half_a_set_of_files", "One of two Python files was taken: only the other is uploaded", HalfFilesAsync),
                Case("somebody_elses_version", "A version with other content is never pushed over, and a person's word moves only what the registry lets move", WrongDigestAsync),
                Case("a_deleted_version_is_burned", "A published version that npm deleted is burned, and no release gets it again", BurnedAsync),
                Case("a_refused_key", "A refused key marks the key suspect, pushes nothing, and leaves the version free for the next try", RefusedKeyAsync),
                Case("a_number_is_no_refusal", "A version number or a finished mission that mentions 401 or 403 does not mark a good key suspect", NumberIsNoRefusalAsync),
                Case("a_version_published_before", "The very same file that is already there counts as published, without a push", AlreadyThereAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Publish intents", cases);
        }

        private static async Task OneClaimAsync()
        {
            using ReleaseWorld world = await ReleaseWorld.CreateAsync().ConfigureAwait(false);
            PackageRegistry registry = await world.RegistryAsync(RegistryKindEnum.Npm, "widgets").ConfigureAwait(false);
            List<ReleaseRun> runs = new List<ReleaseRun>();
            for (int i = 0; i < 8; i++) runs.Add(await world.ReleaseAsync(registry, File("widgets-1.2.0.tgz", ReleaseFiles.Npm("widgets", "1.2.0"))).ConfigureAwait(false));
            PublishClaim[] claims = await Task.WhenAll(runs.Select(r => Task.Run(() => world.ClaimAsync(r, registry)))).ConfigureAwait(false);
            AssertEqual(1, claims.Count(c => c.Held), "one holds it");
            string holder = claims.First(c => c.Held).Intent.ReleaseId;
            AssertTrue(claims.Where(c => !c.Held).All(c => c.Message.Contains(holder, StringComparison.Ordinal)), "the others are told who");
            ReleaseRun same = runs.First(r => r.ReleaseId == holder);
            PublishClaim again = await world.ClaimAsync(same, registry).ConfigureAwait(false);
            AssertTrue(again.Held && !again.Created, "the holder asks again and gets the same claim");
            AssertEqual(claims.First(c => c.Held).Intent.Id, again.Intent.Id);
        }

        private static async Task SpellingAsync()
        {
            using ReleaseWorld world = await ReleaseWorld.CreateAsync().ConfigureAwait(false);
            PackageRegistry registry = await world.RegistryAsync(RegistryKindEnum.NuGet, "Acme.Widgets").ConfigureAwait(false);
            ReleaseRun first = await world.ReleaseAsync(registry, File("a.nupkg", ReleaseFiles.NuGet("Acme.Widgets", "1.2.0"))).ConfigureAwait(false);
            ReleaseRun second = await world.ReleaseAsync(registry, File("b.nupkg", ReleaseFiles.NuGet("acme.widgets", "1.2"))).ConfigureAwait(false);
            second.ApprovedVersion = "1.2.0.0+build";
            second.Packages[0].Package = "ACME.widgets";
            AssertTrue((await world.ClaimAsync(first, registry).ConfigureAwait(false)).Held);
            AssertFalse((await world.ClaimAsync(second, registry).ConfigureAwait(false)).Held);
        }

        private static async Task OnePushAsync()
        {
            using ReleaseWorld world = await ReleaseWorld.CreateAsync().ConfigureAwait(false);
            PackageRegistry registry = await world.RegistryAsync(RegistryKindEnum.Npm, "widgets").ConfigureAwait(false);
            ReleaseRun run = await world.ReleaseAsync(registry, File("widgets-1.2.0.tgz", ReleaseFiles.Npm("widgets", "1.2.0"))).ConfigureAwait(false);
            PublishIntent intent = (await world.ClaimAsync(run, registry).ConfigureAwait(false)).Intent;
            bool[] may = await Task.WhenAll(Enumerable.Range(0, 10).Select(i => Task.Run(async () => await world.Now.Intents.TryStartPushAsync((await world.Db.PublishIntents.ReadAsync(intent.Id).ConfigureAwait(false))!, "msn_" + i).ConfigureAwait(false)))).ConfigureAwait(false);
            AssertEqual(1, may.Count(m => m));
            Exception? late = await CatchAsync(() => world.PushAsync(run.ReleaseId, registry, intent.Id)).ConfigureAwait(false);
            AssertTrue(late is ReleaseBlockedException blocked && blocked.Condition == ReleaseConditionEnum.PublishIntent, "a push while another may run is refused: " + late);
            AssertEqual(0, world.Host.Taken.Count);

            await world.Db.PublishIntents.TryClearPushAsync(intent.Id, 1).ConfigureAwait(false);
            string[] said = await Task.WhenAll(Enumerable.Range(0, 4).Select(i => Task.Run(async () =>
            {
                try { return await world.PushAsync(run.ReleaseId, registry, intent.Id).ConfigureAwait(false); }
                catch (ReleaseBlockedException ex) { return ex.Message; }
            }))).ConfigureAwait(false);
            AssertEqual(1, world.Host.Taken.Count, "four pushes at once reach the registry once: " + String.Join(" | ", said));
            AssertEqual(0, world.Host.Doubled.Count);
        }

        private static Task TableAsync()
        {
            PublishIntent fresh = Intent(PublishIntentStateEnum.Intent);
            PublishIntent begun = Intent(PublishIntentStateEnum.Intent, 1);
            PublishIntent old = Intent(PublishIntentStateEnum.Intent, 60);
            PublishIntent pushed = Intent(PublishIntentStateEnum.Pushed, 60);
            PublishIntent confirmed = Intent(PublishIntentStateEnum.Confirmed, 60);
            RegistryProbeResult absent = new RegistryProbeResult { State = RegistryVersionStateEnum.Absent };
            RegistryProbeResult mine = new RegistryProbeResult { State = RegistryVersionStateEnum.Present, Digest = "d" };
            RegistryProbeResult other = new RegistryProbeResult { State = RegistryVersionStateEnum.Present, Digest = "x" };
            RegistryProbeResult silent = new RegistryProbeResult { State = RegistryVersionStateEnum.Present };
            RegistryProbeResult removed = new RegistryProbeResult { State = RegistryVersionStateEnum.Absent, RemovedForever = true };

            foreach (RegistryKindEnum kind in Enum.GetValues<RegistryKindEnum>().Where(k => !RegistryKindRules.For(k).ManyFiles))
            {
                bool returns = RegistryKindRules.For(kind).DeletedVersionReturns;
                bool moves = RegistryKindRules.For(kind).VersionMoves;
                Says(PublishSettlementEnum.Publish, kind, fresh, absent);
                Says(PublishSettlementEnum.WaitForRegistry, kind, begun, absent);
                Says(PublishSettlementEnum.Publish, kind, old, absent);
                Says(PublishSettlementEnum.WaitForRegistry, kind, pushed, absent);
                Says(returns ? PublishSettlementEnum.Publish : PublishSettlementEnum.Burned, kind, confirmed, absent);
                Says(PublishSettlementEnum.Burned, kind, fresh, removed);
                foreach (PublishIntent each in new[] { fresh, begun, old, pushed, confirmed })
                {
                    Says(PublishSettlementEnum.AlreadyPublished, kind, each, mine);
                    Says(PublishSettlementEnum.WrongDigest, kind, each, other);
                    Says(moves ? PublishSettlementEnum.Publish : PublishSettlementEnum.WrongDigest, kind, each, other, true);
                }

                Says(PublishSettlementEnum.WrongDigest, kind, fresh, silent);
                Says(PublishSettlementEnum.WaitForRegistry, kind, begun, silent);
                foreach (RegistryVersionStateEnum state in new[] { RegistryVersionStateEnum.Unreachable, RegistryVersionStateEnum.NeedsCredential })
                    foreach (PublishIntent each in new[] { fresh, begun, old, pushed, confirmed }) Says(PublishSettlementEnum.Unanswered, kind, each, new RegistryProbeResult { State = state, Message = "no" });
                Says(PublishSettlementEnum.Burned, kind, Intent(PublishIntentStateEnum.Burned), absent);
            }

            return Task.CompletedTask;
        }

        private static async Task AbandonAsync()
        {
            using ReleaseWorld world = await ReleaseWorld.CreateAsync().ConfigureAwait(false);
            PackageRegistry registry = await world.RegistryAsync(RegistryKindEnum.Npm, "widgets").ConfigureAwait(false);
            ReleaseRun first = await world.ReleaseAsync(registry, File("widgets-1.2.0.tgz", ReleaseFiles.Npm("widgets", "1.2.0"))).ConfigureAwait(false);
            ReleaseRun second = await world.ReleaseAsync(registry, File("widgets-1.2.0.tgz", ReleaseFiles.Npm("widgets", "1.2.0"))).ConfigureAwait(false);
            PublishIntent intent = (await world.ClaimAsync(first, registry).ConfigureAwait(false)).Intent;
            AssertTrue(await world.Now.Intents.TryAbandonAsync(intent, registry, "Cancelled.").ConfigureAwait(false));
            PublishIntent mine = (await world.ClaimAsync(second, registry).ConfigureAwait(false)).Intent;
            AssertTrue(mine.Id != intent.Id, "the version is free for another release");
            AssertTrue(await world.Now.Intents.TryStartPushAsync(mine, "msn_a").ConfigureAwait(false));
            AssertFalse(await world.Now.Intents.TryAbandonAsync(mine, registry, "Cancelled.").ConfigureAwait(false), "a push began");
            AssertFalse((await world.ClaimAsync(first, registry).ConfigureAwait(false)).Held);
        }

        private static async Task ContentAsync()
        {
            using ReleaseWorld world = await ReleaseWorld.CreateAsync().ConfigureAwait(false);
            PackageRegistry registry = await world.RegistryAsync(RegistryKindEnum.Npm, "widgets").ConfigureAwait(false);
            ReleaseRun run = await world.ReleaseAsync(registry, File("widgets-1.2.0.tgz", ReleaseFiles.Npm("widgets", "1.2.0"))).ConfigureAwait(false);
            PublishIntent intent = (await world.ClaimAsync(run, registry).ConfigureAwait(false)).Intent;
            run.Packages[0].Digest = "sha512-second";
            AssertTrue((await world.ClaimAsync(run, registry).ConfigureAwait(false)).Held, "built again before a push");
            AssertEqual("sha512-second", (await world.Db.PublishIntents.ReadAsync(intent.Id).ConfigureAwait(false))!.ExpectedDigest);
            AssertTrue(await world.Now.Intents.TryStartPushAsync(intent, "msn_a").ConfigureAwait(false));
            run.Packages[0].Digest = "sha512-third";
            AssertFalse((await world.ClaimAsync(run, registry).ConfigureAwait(false)).Held, "a push of the other content began");
            AssertEqual("sha512-second", (await world.Db.PublishIntents.ReadAsync(intent.Id).ConfigureAwait(false))!.ExpectedDigest);
        }

        private static async Task CrashBeforeAsync()
        {
            using ReleaseWorld world = await ReleaseWorld.CreateAsync().ConfigureAwait(false);
            PackageRegistry registry = await world.RegistryAsync(RegistryKindEnum.Npm, "widgets").ConfigureAwait(false);
            ReleaseRun run = await world.ReleaseAsync(registry, File("widgets-1.2.0.tgz", ReleaseFiles.Npm("widgets", "1.2.0"))).ConfigureAwait(false);
            string intent = (await world.ClaimAsync(run, registry).ConfigureAwait(false)).Intent.Id;
            AssertEqual(CrashRunOutcomeEnum.Crashed, await CrashRun.RunAsync(CrashPointNames.PublishPushStarted, () => world.PushAsync(run.ReleaseId, registry, intent)).ConfigureAwait(false));
            AssertEqual(0, world.Host.Taken.Count);
            world.Restart();
            AssertEqual(PublishSettlementEnum.WaitForRegistry, (await world.SettleAsync(intent, registry).ConfigureAwait(false)).Settlement, "it may still arrive");
            AssertTrue(await CatchAsync(() => world.PushAsync(run.ReleaseId, registry, intent)).ConfigureAwait(false) is ReleaseBlockedException, "no push before the registry was asked");
            world.Later();
            AssertEqual(PublishSettlementEnum.Publish, (await world.SettleAsync(intent, registry).ConfigureAwait(false)).Settlement);
            await world.PushAsync(run.ReleaseId, registry, intent).ConfigureAwait(false);
            AssertEqual(1, world.Host.Count("npm widgets 1.2.0"));
            PublishIntent after = (await world.Db.PublishIntents.ReadAsync(intent).ConfigureAwait(false))!;
            AssertEqual(PublishIntentStateEnum.Pushed, after.State);
            AssertEqual(2, after.Attempts);
        }

        private static async Task CrashAfterAsync(RegistryKindEnum kind)
        {
            using ReleaseWorld world = await ReleaseWorld.CreateAsync().ConfigureAwait(false);
            PackageRegistry registry = await world.RegistryAsync(kind, "widgets").ConfigureAwait(false);
            Dictionary<string, byte[]> files = kind == RegistryKindEnum.Npm ? File("widgets-1.2.0.tgz", ReleaseFiles.Npm("widgets", "1.2.0")) : kind == RegistryKindEnum.NuGet ? File("widgets.1.2.0.nupkg", ReleaseFiles.NuGet("widgets", "1.2.0"))
                : kind == RegistryKindEnum.Oci ? File("widgets.tar", ReleaseFiles.Image("one", "amd64", "arm64")) : Python();
            ReleaseRun run = await world.ReleaseAsync(registry, files).ConfigureAwait(false);
            string intent = (await world.ClaimAsync(run, registry).ConfigureAwait(false)).Intent.Id;
            AssertEqual(CrashRunOutcomeEnum.Crashed, await CrashRun.RunAsync(CrashPointNames.PublishPushed, () => world.PushAsync(run.ReleaseId, registry, intent)).ConfigureAwait(false));
            int taken = world.Host.Taken.Count;
            AssertEqual(PublishIntentStateEnum.Intent, (await world.Db.PublishIntents.ReadAsync(intent).ConfigureAwait(false))!.State, "Armada did not get to write it down");
            world.Restart();
            AssertEqual(PublishSettlementEnum.AlreadyPublished, (await world.SettleAsync(intent, registry).ConfigureAwait(false)).Settlement);
            PublishIntent after = (await world.Db.PublishIntents.ReadAsync(intent).ConfigureAwait(false))!;
            AssertEqual(PublishIntentStateEnum.Pushed, after.State);
            AssertTrue(after.AlreadyPublished);
            world.Later();
            AssertEqual(PublishSettlementEnum.AlreadyPublished, (await world.SettleAsync(intent, registry).ConfigureAwait(false)).Settlement, "asking again changes nothing");
            AssertTrue(await CatchAsync(() => world.PushAsync(run.ReleaseId, registry, intent)).ConfigureAwait(false) is ReleaseBlockedException, "and a push is refused");
            AssertEqual(taken, world.Host.Taken.Count, "nothing reached the registry after the crash");
            AssertEqual(0, world.Host.Doubled.Count);
        }

        private static async Task LostAnswerAsync()
        {
            using ReleaseWorld world = await ReleaseWorld.CreateAsync().ConfigureAwait(false);
            PackageRegistry registry = await world.RegistryAsync(RegistryKindEnum.Oci, "widgets").ConfigureAwait(false);
            ReleaseRun run = await world.ReleaseAsync(registry, File("widgets.tar", ReleaseFiles.Image("one"))).ConfigureAwait(false);
            string intent = (await world.ClaimAsync(run, registry).ConfigureAwait(false)).Intent.Id;
            world.Host.OnPush = what => what == "manifest widgets 1.2.0" ? RegistryPushReactionEnum.TakeAndHangUp : RegistryPushReactionEnum.Take;
            AssertContains("did not finish", await world.PushAsync(run.ReleaseId, registry, intent).ConfigureAwait(false));
            AssertEqual(PublishIntentStateEnum.Intent, (await world.Db.PublishIntents.ReadAsync(intent).ConfigureAwait(false))!.State);
            AssertEqual(PublishSettlementEnum.AlreadyPublished, (await world.SettleAsync(intent, registry).ConfigureAwait(false)).Settlement);
            AssertEqual(1, world.Host.Count("manifest widgets 1.2.0"));
        }

        private static async Task LagAsync()
        {
            using ReleaseWorld world = await ReleaseWorld.CreateAsync().ConfigureAwait(false);
            PackageRegistry registry = await world.RegistryAsync(RegistryKindEnum.Npm, "widgets").ConfigureAwait(false);
            ReleaseRun run = await world.ReleaseAsync(registry, File("widgets-1.2.0.tgz", ReleaseFiles.Npm("widgets", "1.2.0"))).ConfigureAwait(false);
            string intent = (await world.ClaimAsync(run, registry).ConfigureAwait(false)).Intent.Id;
            await world.PushAsync(run.ReleaseId, registry, intent).ConfigureAwait(false);
            world.Host.Behind = true;
            for (int i = 0; i < 3; i++)
            {
                AssertEqual(PublishSettlementEnum.WaitForRegistry, (await world.SettleAsync(intent, registry).ConfigureAwait(false)).Settlement);
                world.Later();
            }

            world.Host.Down = true;
            AssertEqual(PublishSettlementEnum.Unanswered, (await world.SettleAsync(intent, registry).ConfigureAwait(false)).Settlement);
            world.Host.Down = false;
            world.Host.Behind = false;
            AssertEqual(PublishSettlementEnum.AlreadyPublished, (await world.SettleAsync(intent, registry).ConfigureAwait(false)).Settlement);
            AssertEqual(1, world.Host.Taken.Count);
            PublishIntent pushed = (await world.Db.PublishIntents.ReadAsync(intent).ConfigureAwait(false))!;
            AssertTrue(await world.Now.Intents.ConfirmAsync(pushed, registry).ConfigureAwait(false));
            AssertEqual(PublishIntentStateEnum.Confirmed, (await world.Db.PublishIntents.ReadAsync(intent).ConfigureAwait(false))!.State);
        }

        private static async Task LagAfterCrashAsync()
        {
            using ReleaseWorld world = await ReleaseWorld.CreateAsync().ConfigureAwait(false);
            PackageRegistry registry = await world.RegistryAsync(RegistryKindEnum.Npm, "widgets").ConfigureAwait(false);
            ReleaseRun run = await world.ReleaseAsync(registry, File("widgets-1.2.0.tgz", ReleaseFiles.Npm("widgets", "1.2.0"))).ConfigureAwait(false);
            string intent = (await world.ClaimAsync(run, registry).ConfigureAwait(false)).Intent.Id;
            AssertEqual(CrashRunOutcomeEnum.Crashed, await CrashRun.RunAsync(CrashPointNames.PublishPushed, () => world.PushAsync(run.ReleaseId, registry, intent)).ConfigureAwait(false));
            world.Restart();
            world.Host.Behind = true;
            AssertEqual(PublishSettlementEnum.WaitForRegistry, (await world.SettleAsync(intent, registry).ConfigureAwait(false)).Settlement);
            world.Later();
            AssertEqual(PublishSettlementEnum.Publish, (await world.SettleAsync(intent, registry).ConfigureAwait(false)).Settlement, "the registry denied it for the whole settle time");
            AssertContains("did not finish", await world.PushAsync(run.ReleaseId, registry, intent).ConfigureAwait(false));
            AssertEqual(1, world.Host.Count("npm widgets 1.2.0"), "the registry took it once");
            AssertEqual(1, world.Host.Doubled.Count, "and refused the second");
            world.Host.Behind = false;
            AssertEqual(PublishSettlementEnum.AlreadyPublished, (await world.SettleAsync(intent, registry).ConfigureAwait(false)).Settlement);
        }

        private static async Task HalfImageAsync()
        {
            using ReleaseWorld world = await ReleaseWorld.CreateAsync().ConfigureAwait(false);
            PackageRegistry registry = await world.RegistryAsync(RegistryKindEnum.Oci, "widgets").ConfigureAwait(false);
            byte[] image = ReleaseFiles.Image("one", "amd64", "arm64");
            ReleaseRun run = await world.ReleaseAsync(registry, File("widgets.tar", image)).ConfigureAwait(false);
            string intent = (await world.ClaimAsync(run, registry).ConfigureAwait(false)).Intent.Id;
            AssertEqual(CrashRunOutcomeEnum.Crashed, await CrashRun.RunAsync(CrashPointNames.PublishPartPushed, () => world.PushAsync(run.ReleaseId, registry, intent)).ConfigureAwait(false));
            AssertNull(world.Host.TagOf("widgets", "1.2.0"), "nobody can pull half an image");
            int blobs = world.Host.Count("blob ");
            world.Restart();
            AssertEqual(PublishSettlementEnum.WaitForRegistry, (await world.SettleAsync(intent, registry).ConfigureAwait(false)).Settlement);
            world.Later();
            AssertEqual(PublishSettlementEnum.Publish, (await world.SettleAsync(intent, registry).ConfigureAwait(false)).Settlement);
            PublishIntent half = (await world.Db.PublishIntents.ReadAsync(intent).ConfigureAwait(false))!;
            AssertEqual(PublishIntentStateEnum.Partial, half.State);
            AssertEqual("linux/amd64:Pushed,linux/arm64:Waiting", String.Join(",", half.Parts.Select(p => p.Name + ":" + p.State)));
            AssertFalse(await world.Now.Intents.TryAbandonAsync(half, registry, "Cancelled.").ConfigureAwait(false), "half of it is out");
            await world.PushAsync(run.ReleaseId, registry, intent).ConfigureAwait(false);
            AssertEqual(ReleaseArtifactDigests.Of(RegistryKindEnum.Oci, image), world.Host.TagOf("widgets", "1.2.0"));
            AssertEqual(1, world.Host.Count("manifest widgets 1.2.0"), "the tag is set once");
            AssertEqual(2 * blobs, world.Host.Count("blob "), "no content travels twice");
            AssertEqual(PublishIntentStateEnum.Pushed, (await world.Db.PublishIntents.ReadAsync(intent).ConfigureAwait(false))!.State);
        }

        private static async Task HalfFilesAsync()
        {
            using ReleaseWorld world = await ReleaseWorld.CreateAsync().ConfigureAwait(false);
            PackageRegistry registry = await world.RegistryAsync(RegistryKindEnum.PyPi, "widgets").ConfigureAwait(false);
            ReleaseRun run = await world.ReleaseAsync(registry, Python()).ConfigureAwait(false);
            string intent = (await world.ClaimAsync(run, registry).ConfigureAwait(false)).Intent.Id;
            world.Host.OnPush = what => what.EndsWith(".tar.gz", StringComparison.Ordinal) ? RegistryPushReactionEnum.Fail : RegistryPushReactionEnum.Take;
            AssertContains("did not finish", await world.PushAsync(run.ReleaseId, registry, intent).ConfigureAwait(false));
            world.Host.OnPush = null;
            AssertEqual(PublishSettlementEnum.WaitForRegistry, (await world.SettleAsync(intent, registry).ConfigureAwait(false)).Settlement);
            world.Later();
            AssertEqual(PublishSettlementEnum.Publish, (await world.SettleAsync(intent, registry).ConfigureAwait(false)).Settlement);
            AssertEqual(PublishIntentStateEnum.Partial, (await world.Db.PublishIntents.ReadAsync(intent).ConfigureAwait(false))!.State);
            await world.PushAsync(run.ReleaseId, registry, intent).ConfigureAwait(false);
            AssertEqual("pypi widgets-1.2.0-py3-none-any.whl,pypi widgets-1.2.0.tar.gz", String.Join(",", world.Host.Taken));
            AssertEqual(0, world.Host.Doubled.Count, "the file that is there is not uploaded again");
            AssertEqual(PublishSettlementEnum.AlreadyPublished, (await world.SettleAsync(intent, registry).ConfigureAwait(false)).Settlement);
        }

        private static async Task WrongDigestAsync()
        {
            using ReleaseWorld world = await ReleaseWorld.CreateAsync().ConfigureAwait(false);
            PackageRegistry npm = await world.RegistryAsync(RegistryKindEnum.Npm, "widgets").ConfigureAwait(false);
            world.Host.SeedNpm("widgets", "1.2.0", ReleaseFiles.Npm("widgets", "1.2.0", "somebody else"));
            ReleaseRun run = await world.ReleaseAsync(npm, File("widgets-1.2.0.tgz", ReleaseFiles.Npm("widgets", "1.2.0"))).ConfigureAwait(false);
            string intent = (await world.ClaimAsync(run, npm).ConfigureAwait(false)).Intent.Id;
            AssertEqual(PublishSettlementEnum.WrongDigest, (await world.SettleAsync(intent, npm).ConfigureAwait(false)).Settlement);
            AssertEqual(PublishSettlementEnum.WrongDigest, (await world.SettleAsync(intent, npm, true).ConfigureAwait(false)).Settlement, "npm moves nothing, whoever says so");

            PackageRegistry images = await world.RegistryAsync(RegistryKindEnum.Oci, "images").ConfigureAwait(false);
            using RegistryHttp http = new RegistryHttp(world.Settings);
            await new OciRegistryClient(http, images, "images", null).PushAsync(ReleaseArtifactDigests.ReadLayout(ReleaseFiles.Image("theirs")), "1.2.0").ConfigureAwait(false);
            ReleaseRun second = await world.ReleaseAsync(images, File("images.tar", ReleaseFiles.Image("mine"))).ConfigureAwait(false);
            string tag = (await world.ClaimAsync(second, images).ConfigureAwait(false)).Intent.Id;
            AssertEqual(PublishSettlementEnum.WrongDigest, (await world.SettleAsync(tag, images).ConfigureAwait(false)).Settlement, "a tag can move and does not by itself");
            AssertEqual(PublishSettlementEnum.Publish, (await world.SettleAsync(tag, images, true).ConfigureAwait(false)).Settlement);
        }

        private static async Task BurnedAsync()
        {
            using ReleaseWorld world = await ReleaseWorld.CreateAsync().ConfigureAwait(false);
            PackageRegistry registry = await world.RegistryAsync(RegistryKindEnum.Npm, "widgets").ConfigureAwait(false);
            ReleaseRun run = await world.ReleaseAsync(registry, File("widgets-1.2.0.tgz", ReleaseFiles.Npm("widgets", "1.2.0"))).ConfigureAwait(false);
            string intent = (await world.ClaimAsync(run, registry).ConfigureAwait(false)).Intent.Id;
            PackageRegistry elsewhere = (await world.Db.Registries.ReadAsync(EmployeeFixture.TenantA, registry.Id).ConfigureAwait(false))!;
            elsewhere.PublishUrl = "http://127.0.0.1:1/";
            Exception? moved = await CatchAsync(() => world.Now.Registries.UpdateAsync(world.Org.Admin, registry.Id, elsewhere)).ConfigureAwait(false);
            AssertTrue(moved is InvalidOperationException, "an approved release is not sent to another address: " + moved);
            await world.PushAsync(run.ReleaseId, registry, intent).ConfigureAwait(false);
            world.Host.RemoveNpm("widgets", "1.2.0");
            AssertEqual(PublishSettlementEnum.Burned, (await world.SettleAsync(intent, registry).ConfigureAwait(false)).Settlement);
            AssertEqual(PublishIntentStateEnum.Burned, (await world.Db.PublishIntents.ReadAsync(intent).ConfigureAwait(false))!.State);
            world.Later();
            AssertEqual(PublishSettlementEnum.Burned, (await world.SettleAsync(intent, registry).ConfigureAwait(false)).Settlement);
            ReleaseRun next = await world.ReleaseAsync(registry, File("widgets-1.2.0.tgz", ReleaseFiles.Npm("widgets", "1.2.0"))).ConfigureAwait(false);
            AssertFalse((await world.ClaimAsync(next, registry).ConfigureAwait(false)).Held);
            AssertTrue(await CatchAsync(() => world.PushAsync(run.ReleaseId, registry, intent)).ConfigureAwait(false) is ReleaseBlockedException);
            AssertEqual(1, world.Host.Taken.Count);
        }

        private static async Task RefusedKeyAsync()
        {
            using ReleaseWorld world = await ReleaseWorld.CreateAsync().ConfigureAwait(false);
            PackageRegistry registry = await world.RegistryAsync(RegistryKindEnum.Npm, "widgets").ConfigureAwait(false);
            Secret secret = await world.Db.VaultSecrets.CreateAsync(new Secret { TenantId = EmployeeFixture.TenantA, Name = "npm-key" }, null).ConfigureAwait(false);
            registry.SecretId = secret.Id;
            registry = await world.Db.Registries.UpdateAsync(registry).ConfigureAwait(false);
            world.Host.Key = "another-key";
            ReleaseRun run = await world.ReleaseAsync(registry, File("widgets-1.2.0.tgz", ReleaseFiles.Npm("widgets", "1.2.0"))).ConfigureAwait(false);
            string intent = (await world.ClaimAsync(run, registry).ConfigureAwait(false)).Intent.Id;
            string said = await world.PushAsync(run.ReleaseId, registry, intent).ConfigureAwait(false);
            AssertContains("did not finish", said);
            AssertFalse(said.Contains(StandingReleaseKeys.Canary, StringComparison.Ordinal), "the key is not repeated");
            PackageRegistry after = (await world.Db.Registries.ReadAsync(EmployeeFixture.TenantA, registry.Id).ConfigureAwait(false))!;
            AssertEqual(RegistryKeyStateEnum.Suspect, after.KeyState, said);
            world.Later();
            AssertEqual(PublishSettlementEnum.Publish, (await world.SettleAsync(intent, registry).ConfigureAwait(false)).Settlement);
            Exception? again = await CatchAsync(() => world.PushAsync(run.ReleaseId, after, intent)).ConfigureAwait(false);
            AssertTrue(again is ReleaseBlockedException blocked && blocked.Condition == ReleaseConditionEnum.RegistryUsable, "a suspect key is not tried again: " + again);
            world.Host.Key = StandingReleaseKeys.Canary;
            after.KeyState = RegistryKeyStateEnum.Unknown;
            after = await world.Db.Registries.UpdateAsync(after).ConfigureAwait(false);
            AssertContains("Pushed", await world.PushAsync(run.ReleaseId, after, intent).ConfigureAwait(false));
            AssertEqual(1, world.Host.Taken.Count);
            List<CheckRun> checks = (await world.Db.CheckRuns.EnumerateAsync(new CheckRunQuery { TenantId = EmployeeFixture.TenantA }).ConfigureAwait(false)).Objects;
            AssertTrue(checks.Count > 0 && checks.All(c => !(c.Output + c.Command).Contains(StandingReleaseKeys.Canary, StringComparison.Ordinal)), "no check holds the key");
        }

        private static async Task AlreadyThereAsync()
        {
            using ReleaseWorld world = await ReleaseWorld.CreateAsync().ConfigureAwait(false);
            PackageRegistry registry = await world.RegistryAsync(RegistryKindEnum.Npm, "widgets").ConfigureAwait(false);
            byte[] file = ReleaseFiles.Npm("widgets", "1.2.0");
            world.Host.SeedNpm("widgets", "1.2.0", file);
            ReleaseRun run = await world.ReleaseAsync(registry, File("widgets-1.2.0.tgz", file)).ConfigureAwait(false);
            string intent = (await world.ClaimAsync(run, registry).ConfigureAwait(false)).Intent.Id;
            AssertEqual(PublishSettlementEnum.AlreadyPublished, (await world.SettleAsync(intent, registry).ConfigureAwait(false)).Settlement);
            AssertTrue((await world.Db.PublishIntents.ReadAsync(intent).ConfigureAwait(false))!.AlreadyPublished);
            AssertEqual(0, world.Host.Taken.Count);
        }

        private static Dictionary<string, byte[]> File(string name, byte[] data)
        {
            return new Dictionary<string, byte[]> { [name] = data };
        }

        private static Dictionary<string, byte[]> Python()
        {
            return new Dictionary<string, byte[]> { ["widgets-1.2.0-py3-none-any.whl"] = new byte[] { 1, 2 }, ["widgets-1.2.0.tar.gz"] = new byte[] { 3, 4 } };
        }

        private static PublishIntent Intent(PublishIntentStateEnum state, int? minutesAgo = null)
        {
            return new PublishIntent { Package = "widgets", Version = "1.2.0", State = state, ExpectedDigest = "d", PushStartedUtc = minutesAgo.HasValue ? _Noon.AddMinutes(-minutesAgo.Value) : null };
        }

        private static void Says(PublishSettlementEnum expected, RegistryKindEnum kind, PublishIntent intent, RegistryProbeResult probe, bool consent = false)
        {
            PublishDecision decision = PublishIntentRules.Decide(kind, intent, probe, _Noon, TimeSpan.FromMinutes(10), consent);
            AssertEqual(expected, decision.Settlement, kind + ", " + intent.State + (intent.PushStartedUtc.HasValue ? " begun " + (_Noon - intent.PushStartedUtc.Value).TotalMinutes + " minutes ago" : "") + ", registry says " + probe.State + " " + probe.Digest + ", consent " + consent);
            AssertTrue(decision.Reason.Length > 0, "a reason");
        }

        private static Task NumberIsNoRefusalAsync()
        {
            AssertFalse(PackagePublisher.SaysRefused("Pushed Acme.Widgets 2.0.403 to nuget.org."), "a version number");
            AssertFalse(PackagePublisher.SaysRefused("+ widgets@1.401.0"), "an npm version");
            AssertTrue(PackagePublisher.SaysRefused("Response status code does not indicate success: 403 (Forbidden)."), "a status");
            AssertTrue(PackagePublisher.SaysRefused("npm ERR! code E401"), "an npm code");
            AssertTrue(PackagePublisher.SaysRefused("HTTP 401"), "a bare status");
            Mission done = new Mission("Publish") { Status = MissionStatusEnum.Complete, AgentOutput = "The registry answered 403 to the dry run; the push itself went through." };
            AssertFalse(PackagePublisher.MissionSaysRefused(done), "a mission that finished");
            Mission failed = new Mission("Publish") { Status = MissionStatusEnum.Failed, AgentOutput = "npm ERR! 403 Forbidden" };
            AssertTrue(PackagePublisher.MissionSaysRefused(failed), "a mission that failed");
            AssertFalse(PackagePublisher.MissionSaysRefused(null), "no mission");
            return Task.CompletedTask;
        }

        private static async Task<Exception?> CatchAsync(Func<Task> act)
        {
            try { await act().ConfigureAwait(false); return null; }
            catch (Exception ex) { return ex; }
        }

        private static TestCaseDescriptor Case(string id, string name, Func<Task> body)
        {
            return new TestCaseDescriptor(SuiteId, SuiteId + "." + id, name, _ => body(), tags: new List<string> { TestTags.Positive });
        }
    }
}
