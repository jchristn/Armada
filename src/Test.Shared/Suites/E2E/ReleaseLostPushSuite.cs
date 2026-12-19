namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// A release whose Harbor went away in mid-push: a person can end it, nothing pushes the version again, and a Harbor that comes
    /// back corrects the record.
    /// </summary>
    public sealed class ReleaseLostPushSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.ReleaseLostPush";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("never_arrived", "A push that never left is declared lost, and the Harbor that comes back frees the version without a push", NeverArrivedAsync),
                Case("had_arrived", "A push that arrived while nobody could tell is declared lost, and the Harbor that comes back confirms it without a push", HadArrivedAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Lost pushes of a release", cases);
        }

        private static async Task NeverArrivedAsync(ReleaseRig rig)
        {
            using ReleaseHarbor harbor = await HarborAsync(rig).ConfigureAwait(false);
            string release = await rig.ReleaseAsync().ConfigureAwait(false);
            harbor.Crash.Point = CrashPointNames.HarborPushBegun;
            await rig.UntilAsync(release, r => harbor.Crash.Fired == 1).ConfigureAwait(false);
            await harbor.DropAsync().ConfigureAwait(false);
            ReleaseApproval card = await AskedAsync(rig, release).ConfigureAwait(false);

            AssertEqual(409, await StatusAsync(() => rig.Admin.Releases.CancelAsync(release)).ConfigureAwait(false), "a release with an unknown push is not cancelled");
            AssertEqual(400, await StatusAsync(() => rig.Admin.ReleaseApprovals.ApproveAsync(card.Id)).ConfigureAwait(false), "a reason is needed");
            AssertEqual(409, await StatusAsync(() => rig.Admin.ReleaseApprovals.RejectAsync(card.Id)).ConfigureAwait(false), "waiting is what it does anyway");
            AuthContext admin = AuthContext.Authenticated(Constants.DefaultTenantId, Constants.DefaultUserId, true, true, "Test");
            InboxItem item = (await new InboxService(rig.Server.Server!.Database, new SyslogLogging.LoggingModule()).EnumerateAsync(admin, new EnumerationQuery()).ConfigureAwait(false)).Objects.Single(i => i.EntityId == card.Id);
            AssertContains("Was the push lost?", item.Title);

            await DeclareAsync(rig, release, card).ConfigureAwait(false);
            ReleaseRun stopped = await rig.ReadAsync(release).ConfigureAwait(false);
            AssertEqual(ReleaseRunStateEnum.Cancelled, (await rig.Admin.Releases.CancelAsync(release).ConfigureAwait(false))!.State, stopped.Message);
            AssertTrue((await rig.IntentsAsync(release).ConfigureAwait(false)).Single().ClaimKey != null, "the version stays claimed");

            harbor.Clock.Advance(TimeSpan.FromHours(6));
            await harbor.ConnectAsync().ConfigureAwait(false);
            PublishIntent settled = await SettledAsync(rig, release).ConfigureAwait(false);
            AssertEqual(PublishIntentStateEnum.Abandoned, settled.State, settled.Reason);
            AssertEqual(0, rig.Host.Count("npm release-rig"), "nothing was pushed");
        }

        private static async Task HadArrivedAsync(ReleaseRig rig)
        {
            using ReleaseHarbor harbor = await HarborAsync(rig).ConfigureAwait(false);
            TaskCompletionSource pushed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            harbor.BeforeAnswer = async request =>
            {
                if (request.Operation != HarborReleaseOperationEnum.Push) return;
                rig.Host.Down = true;
                _ = Task.Run(harbor.DropAsync);
                pushed.TrySetResult();
                await Task.Delay(1000).ConfigureAwait(false);
            };
            string release = await rig.ReleaseAsync().ConfigureAwait(false);
            await rig.UntilAsync(release, r => pushed.Task.IsCompleted).ConfigureAwait(false);
            harbor.BeforeAnswer = null;
            ReleaseApproval card = await AskedAsync(rig, release).ConfigureAwait(false);
            await DeclareAsync(rig, release, card).ConfigureAwait(false);

            rig.Host.Down = false;
            await harbor.ConnectAsync().ConfigureAwait(false);
            PublishIntent settled = await SettledAsync(rig, release).ConfigureAwait(false);
            AssertEqual(PublishIntentStateEnum.Confirmed, settled.State, settled.Reason);
            AssertEqual(1, rig.Host.Count("npm release-rig"), "it was pushed once");
            AssertContains("the push had arrived", (await rig.ReadAsync(release).ConfigureAwait(false)).Message!);
        }

        private static async Task<ReleaseHarbor> HarborAsync(ReleaseRig rig)
        {
            ReleaseHarbor harbor = await ReleaseHarbor.StartAsync(rig).ConfigureAwait(false);
            rig.UseKey((await harbor.HoldKeyAsync().ConfigureAwait(false)).Id);
            await rig.RegistryAsync(RegistryKindEnum.Npm, true).ConfigureAwait(false);
            return harbor;
        }

        private static async Task<ReleaseApproval> AskedAsync(ReleaseRig rig, string release)
        {
            for (int i = 0; i < 120; i++)
            {
                await rig.LaterAsync(release).ConfigureAwait(false);
                await rig.Server.Server!.Components!.Releases!.SweepAsync().ConfigureAwait(false);
                await Task.Delay(300).ConfigureAwait(false);
                ReleaseApproval? card = (await rig.Server.Server.Database.ReleaseApprovals.EnumerateByReleaseAsync(release).ConfigureAwait(false)).SingleOrDefault(a => a.Kind == ReleaseApprovalKindEnum.LostPush);
                if (card != null) return card;
            }

            ReleaseRun run = await rig.ReadAsync(release).ConfigureAwait(false);
            throw new TimeoutException("nobody was asked: " + run.Stage + " " + run.State + ": " + run.Message);
        }

        private static async Task DeclareAsync(ReleaseRig rig, string release, ReleaseApproval card)
        {
            ReleaseApproval answered = (await rig.Admin.ReleaseApprovals.ApproveAsync(card.Id, new ReleaseAnswerRequest { Comment = "That computer is gone." }).ConfigureAwait(false))!;
            AssertEqual(ReleaseApprovalStateEnum.Approved, answered.State, answered.Comment);
            ReleaseRun run = await rig.ReadAsync(release).ConfigureAwait(false);
            AssertEqual(ReleaseRunStateEnum.Failed, run.State, run.Message);
            AssertContains("That computer is gone", run.Message!);
            PublishIntent intent = (await rig.IntentsAsync(release).ConfigureAwait(false)).Single();
            AssertTrue(intent.IsDeclaredLost, "the version counts as possibly published: " + intent.State);
            AssertFalse(await rig.Server.Server!.Database.PublishIntents.TryStartPushAsync(intent.Id, null).ConfigureAwait(false), "nothing can push it again");
        }

        private static async Task<int> StatusAsync(Func<Task> act)
        {
            try
            {
                await act().ConfigureAwait(false);
                return 200;
            }
            catch (ArmadaApiException ex)
            {
                return (int)ex.StatusCode!;
            }
        }

        private static async Task<PublishIntent> SettledAsync(ReleaseRig rig, string release)
        {
            for (int i = 0; i < 100; i++)
            {
                await rig.Server.Server!.Components!.Releases!.SweepAsync().ConfigureAwait(false);
                await Task.Delay(300).ConfigureAwait(false);
                PublishIntent intent = (await rig.IntentsAsync(release).ConfigureAwait(false)).Single();
                if (!intent.IsDeclaredLost) return intent;
            }

            throw new TimeoutException("the Harbor that came back settled nothing");
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, Func<ReleaseRig, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, SuiteId + "." + caseId, displayName, async token =>
            {
                if (OperatingSystem.IsWindows()) return;
                using ReleaseRig rig = await ReleaseRig.StartAsync().ConfigureAwait(false);
                await body(rig).ConfigureAwait(false);
            }, tags: new List<string> { TestTags.Negative, TestTags.EndToEnd });
        }
    }
}
