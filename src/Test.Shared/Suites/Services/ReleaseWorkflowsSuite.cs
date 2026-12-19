namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Publishing;
    using Armada.Core.Services.Untrusted;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-8.20: a workflow of the repository publishes an approved commit, and only that. GitHub is a stub.
    /// </summary>
    public sealed class ReleaseWorkflowsSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.ReleaseWorkflows";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Releases that a workflow publishes", new List<TestCaseDescriptor>
            {
                Case("dispatch", "A dispatch starts once for an approved release, and following it ends with the run", TestTags.Positive, DispatchAsync),
                Case("refusals", "No approval, another version, another vessel, a moved branch and an agent's vessel start nothing", TestTags.Negative, RefusalsAsync),
                Case("tag", "A tag that publishes is pushed only to a remote that protects it", TestTags.Negative, TagAsync),
                Case("other_commit", "A run on a commit nobody approved is a failure", TestTags.Negative, OtherCommitAsync),
                Case("propagates_back", "Work that a release started in a dependent cannot start that dependent's workflow on the release's approval", TestTags.Negative, PropagatedAsync),
                Case("delivery", "Word of a run makes Armada ask GitHub at once, only for that tenant, repository and run, and what GitHub answers decides", TestTags.Negative, DeliveryAsync),
                Case("no_answer", "A start without a clear answer is followed and never sent again", TestTags.Negative, NoAnswerAsync),
                Case("unread_runs", "A listing that GitHub refuses does not end a workflow whose run may exist, an empty one does, and a run GitHub deleted ends it", TestTags.Negative, UnreadRunsAsync)
            });
        }

        private static readonly string _Dispatch = PublishingFixture.Repo + "/actions/workflows/release.yml/dispatches";
        private static readonly string _Runs = PublishingFixture.Repo + "/actions/workflows/release.yml/runs";

        private static async Task DispatchAsync(CancellationToken ct)
        {
            using PublishingFixture fx = await PublishingFixture.CreateAsync();
            Release release = await fx.ReleaseAsync(ReleasePublisherEnum.WorkflowDispatch);
            fx.Remote(PublishingFixture.Commit, "[]", null);
            fx.GitHub.Json("POST", _Dispatch, "", HttpStatusCode.NoContent);
            ReleaseWorkflow started = await StartAsync(fx, release);
            AssertEqual(ReleaseWorkflowStateEnum.Started, started.State, started.Message);
            await StartAsync(fx, release);
            AssertEqual(1, fx.GitHub.CountFor("POST", _Dispatch), "asked twice, started once");
            Run(fx, PublishingFixture.Commit, "in_progress", "null");
            AssertEqual(ReleaseWorkflowStateEnum.Running, (await FollowAsync(fx, release)).State);
            fx.GitHub.Json("GET", PublishingFixture.Repo + "/actions/runs/55", RunJson(PublishingFixture.Commit, "completed", "\"success\""));
            ReleaseWorkflow ended = await FollowAsync(fx, release);
            AssertEqual("Succeeded 55", ended.State + " " + ended.RunId);
            AssertContains("registry", ended.Message!, "the version is confirmed there");
            AssertEqual(ReleaseStatusEnum.Draft, (await fx.Db.Releases.ReadAsync(release.Id))!.Status, "a workflow that ended well ships nothing by itself");
        }

        private static async Task RefusalsAsync(CancellationToken ct)
        {
            using PublishingFixture fx = await PublishingFixture.CreateAsync();
            Release release = await fx.ReleaseAsync(ReleasePublisherEnum.WorkflowDispatch);
            fx.Remote("2222222222222222222222222222222222222222", "[]", null);
            AssertContains("has moved", await RefusedAsync(fx, release));
            fx.Remote(PublishingFixture.Commit, "[]", null);
            ReleaseApprovalFacts good = fx.Approval!;
            fx.Approval = null;
            AssertContains("Nobody has approved", await RefusedAsync(fx, release));
            fx.Approval = Copy(good, a => a.ApprovedByUserId = null);
            AssertContains("Nobody has approved", await RefusedAsync(fx, release), "an approval nobody gave");
            fx.Approval = Copy(good, a => a.Version = "1.9.0");
            AssertContains("1.9.0", await RefusedAsync(fx, release));
            fx.Approval = Copy(good, a => a.VesselId = "vsl_other");
            AssertContains("another vessel", await RefusedAsync(fx, release));
            fx.Approval = Copy(good, a => a.Commit = null);
            AssertContains("no commit", await RefusedAsync(fx, release));
            fx.Approval = good;
            fx.Vessel.ReleasePublisher = ReleasePublisherEnum.Agent;
            await fx.Db.Vessels.UpdateAsync(fx.Vessel);
            AssertContains("by the agent", await RefusedAsync(fx, release));
            AssertEqual(0, fx.GitHub.Log.Count(r => r.Method != "GET"));
        }

        private static async Task TagAsync(CancellationToken ct)
        {
            using PublishingFixture fx = await PublishingFixture.CreateAsync();
            Release release = await fx.ReleaseAsync(ReleasePublisherEnum.WorkflowOnTag);
            fx.GitHub.Json("POST", PublishingFixture.Repo + "/git/refs", "{\"ref\":\"refs/tags/v2.0.0\"}", HttpStatusCode.Created);
            fx.Remote(PublishingFixture.Commit, "[]", "[{\"type\":\"update\"},{\"type\":\"deletion\"}]");
            AssertContains("does not protect", await RefusedAsync(fx, release));
            fx.Remote(PublishingFixture.Commit, "[]", "[{\"type\":\"update\"},{\"type\":\"deletion\"},{\"type\":\"creation\"}]");
            AssertEqual("Started v2.0.0", (await StartAsync(fx, release)).State + " " + (await StartAsync(fx, release)).TagName);
            string body = fx.GitHub.Last("POST", PublishingFixture.Repo + "/git/refs").Body;
            AssertContains("refs/tags/v2.0.0", body);
            AssertContains(PublishingFixture.Commit, body);
        }

        private static async Task OtherCommitAsync(CancellationToken ct)
        {
            using PublishingFixture fx = await PublishingFixture.CreateAsync();
            Release release = await fx.ReleaseAsync(ReleasePublisherEnum.WorkflowDispatch);
            fx.Remote(PublishingFixture.Commit, "[]", null);
            fx.GitHub.Json("POST", _Dispatch, "", HttpStatusCode.NoContent);
            await StartAsync(fx, release);
            Run(fx, "3333333333333333333333333333333333333333", "in_progress", "null");
            ReleaseWorkflow followed = await FollowAsync(fx, release);
            AssertEqual(ReleaseWorkflowStateEnum.Failed, followed.State);
            AssertContains("was approved", followed.Message!);
        }

        private static async Task PropagatedAsync(CancellationToken ct)
        {
            using PublishingFixture fx = await PublishingFixture.CreateAsync();
            Release release = await fx.ReleaseAsync(ReleasePublisherEnum.WorkflowDispatch);
            fx.Remote(PublishingFixture.Commit, "[]", null);
            fx.GitHub.Json("POST", _Dispatch, "", HttpStatusCode.NoContent);
            Lineage root = await fx.Db.Lineages.CreateAsync(new Lineage { TenantId = EmployeeFixture.TenantA, RootKind = LineageRootKindEnum.Person });
            Propagation upstream = new Propagation { TenantId = EmployeeFixture.TenantA, ReleaseId = "rel_upstream", SourceVesselId = "vsl_upstream", SourceVesselName = "upstream", Version = "5.0.0", CauseLineageId = root.Id, RootLineageId = root.Id, TargetCount = 1 };
            upstream.Targets.Add(new PropagationTarget { PropagationId = upstream.Id, TenantId = upstream.TenantId, VesselId = fx.Vessel.Id, VesselName = "widgets", LineageId = root.Id, State = PropagationTargetStateEnum.Running });
            AssertTrue(await fx.Db.Propagations.TryCreateAsync(upstream));
            AuthContext caller = AuthorityFixture.AsPerson(fx.Authority.Admin);
            caller.LineageId = root.Id;
            PublishingOutcome<ReleaseWorkflow> outcome = await fx.Workflows.StartAsync(caller, fx.Vessel.Id, release.Id);
            AssertFalse(outcome.Value != null, "an approval from before the update");
            AssertEqual(409, outcome.Status);
            AssertEqual(0, fx.GitHub.CountFor("POST", _Dispatch));
        }

        private static async Task DeliveryAsync(CancellationToken ct)
        {
            using PublishingFixture fx = await PublishingFixture.CreateAsync();
            Release release = await fx.ReleaseAsync(ReleasePublisherEnum.WorkflowDispatch);
            fx.Remote(PublishingFixture.Commit, "[]", null);
            fx.GitHub.Json("POST", _Dispatch, "", HttpStatusCode.NoContent);
            await StartAsync(fx, release);
            Run(fx, PublishingFixture.Commit, "in_progress", "null");
            AssertEqual(0, await fx.Workflows.FollowRunAsync(EmployeeFixture.TenantB, "Acme/Widgets", 55, ct), "another tenant");
            AssertEqual(0, await fx.Workflows.FollowRunAsync(EmployeeFixture.TenantA, "Acme/Other", 55, ct), "another repository");
            AssertEqual(0, fx.GitHub.CountFor("GET", _Runs), "GitHub was not asked");
            AssertEqual(1, await fx.Workflows.FollowRunAsync(EmployeeFixture.TenantA, "acme/widgets", 55, ct));
            AssertEqual("Running 55", await StateAsync(fx, release), "the run goes on, whatever the delivery said");
            AssertEqual(0, await fx.Workflows.FollowRunAsync(EmployeeFixture.TenantA, "Acme/Widgets", 56, ct), "another run of the repository");
            Run(fx, PublishingFixture.Commit, "completed", "\"success\"");
            int[] both = await Task.WhenAll(fx.Workflows.FollowRunAsync(EmployeeFixture.TenantA, "Acme/Widgets", 55, ct), fx.Workflows.FollowRunAsync(EmployeeFixture.TenantA, "Acme/Widgets", 55, ct));
            AssertEqual("Succeeded 55", await StateAsync(fx, release));
            AssertEqual(1, both.Sum(), "two deliveries at once end it once");
        }

        private static async Task<string> StateAsync(PublishingFixture fx, Release release)
        {
            ReleaseWorkflow workflow = (await fx.Db.ReleaseWorkflows.ReadAsync(EmployeeFixture.TenantA, release.Id))!;
            return workflow.State + " " + workflow.RunId;
        }

        private static async Task NoAnswerAsync(CancellationToken ct)
        {
            using PublishingFixture fx = await PublishingFixture.CreateAsync();
            Release release = await fx.ReleaseAsync(ReleasePublisherEnum.WorkflowDispatch);
            fx.Remote(PublishingFixture.Commit, "[]", null);
            fx.GitHub.On("POST", _Dispatch, b => throw new HttpRequestException("gone"));
            AssertEqual(ReleaseWorkflowStateEnum.Claimed, (await StartAsync(fx, release)).State);
            await StartAsync(fx, release);
            AssertEqual(1, fx.GitHub.CountFor("POST", _Dispatch));
            Run(fx, PublishingFixture.Commit, "completed", "\"failure\"");
            AssertEqual(ReleaseWorkflowStateEnum.Failed, (await FollowAsync(fx, release)).State);
        }

        private static async Task UnreadRunsAsync(CancellationToken ct)
        {
            using PublishingFixture fx = await PublishingFixture.CreateAsync();
            Release release = await fx.ReleaseAsync(ReleasePublisherEnum.WorkflowDispatch);
            fx.Remote(PublishingFixture.Commit, "[]", null);
            fx.GitHub.Json("POST", _Dispatch, "", HttpStatusCode.NoContent);
            await StartAsync(fx, release);
            fx.Workflows.AppearsWithin = TimeSpan.Zero;
            fx.GitHub.Json("GET", _Runs, "{\"message\":\"rate limited\"}", HttpStatusCode.Forbidden);
            ReleaseWorkflow unread = await FollowAsync(fx, release);
            AssertEqual(ReleaseWorkflowStateEnum.Started, unread.State, "not known is not none");
            AssertContains("could not be read", unread.Message!);
            Run(fx, PublishingFixture.Commit, "in_progress", "null");
            AssertEqual(ReleaseWorkflowStateEnum.Running, (await FollowAsync(fx, release)).State);
            fx.GitHub.Json("GET", PublishingFixture.Repo + "/actions/runs/55", "{\"message\":\"Not Found\"}", HttpStatusCode.NotFound);
            ReleaseWorkflow gone = await FollowAsync(fx, release);
            AssertEqual("Failed 55", gone.State + " " + gone.RunId);
            AssertContains("no longer has run", gone.Message!);

            using PublishingFixture none = await PublishingFixture.CreateAsync();
            Release silent = await none.ReleaseAsync(ReleasePublisherEnum.WorkflowDispatch);
            none.Remote(PublishingFixture.Commit, "[]", null);
            none.GitHub.Json("POST", _Dispatch, "", HttpStatusCode.NoContent);
            none.GitHub.Json("GET", _Runs, "{\"workflow_runs\":[]}");
            none.Workflows.AppearsWithin = TimeSpan.Zero;
            await StartAsync(none, silent);
            AssertEqual(ReleaseWorkflowStateEnum.Failed, (await FollowAsync(none, silent)).State, "no run appeared");
        }

        private static ReleaseApprovalFacts Copy(ReleaseApprovalFacts from, Action<ReleaseApprovalFacts> change)
        {
            ReleaseApprovalFacts copy = new ReleaseApprovalFacts { Id = from.Id, TenantId = from.TenantId, VesselId = from.VesselId, Version = from.Version, Commit = from.Commit, ApprovedByUserId = from.ApprovedByUserId };
            change(copy);
            return copy;
        }

        private static void Run(PublishingFixture fx, string sha, string status, string conclusion)
        {
            string run = RunJson(sha, status, conclusion);
            fx.GitHub.Json("GET", _Runs, "{\"total_count\":1,\"workflow_runs\":[" + run + "]}");
            fx.GitHub.Json("GET", PublishingFixture.Repo + "/actions/runs/55", run);
        }

        private static string RunJson(string sha, string status, string conclusion)
        {
            return "{\"id\":55,\"html_url\":\"https://github.example/runs/55\",\"head_sha\":\"" + sha + "\",\"head_branch\":\"main\",\"event\":\"workflow_dispatch\",\"status\":\"" + status + "\",\"conclusion\":" + conclusion + ",\"created_at\":\"" + DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ") + "\"}";
        }

        private static async Task<ReleaseWorkflow> StartAsync(PublishingFixture fx, Release release)
        {
            PublishingOutcome<ReleaseWorkflow> outcome = await fx.Workflows.StartAsync(fx.Authority.Admin, fx.Vessel.Id, release.Id);
            AssertTrue(outcome.Value != null, outcome.Message);
            return outcome.Value!;
        }

        private static async Task<string> RefusedAsync(PublishingFixture fx, Release release)
        {
            PublishingOutcome<ReleaseWorkflow> outcome = await fx.Workflows.StartAsync(fx.Authority.Admin, fx.Vessel.Id, release.Id);
            AssertFalse(outcome.Value != null);
            return outcome.Message!;
        }

        private static async Task<ReleaseWorkflow> FollowAsync(PublishingFixture fx, Release release)
        {
            await fx.Workflows.FollowAsync();
            return (await fx.Db.ReleaseWorkflows.ReadAsync(EmployeeFixture.TenantA, release.Id))!;
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, caseId, displayName, body, tags: new List<string> { tag });
        }
    }
}
