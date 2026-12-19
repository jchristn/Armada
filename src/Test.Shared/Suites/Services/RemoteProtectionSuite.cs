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
    /// AG-8.19: what Armada reads about the protection of a release branch and its tags. GitHub is a stub.
    /// </summary>
    public sealed class RemoteProtectionSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.RemoteProtection";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Remote protection of releases", new List<TestCaseDescriptor>
            {
                Case("protected", "A branch that needs a pull request and tags nobody can move or delete are ready", TestTags.Positive, ProtectedAsync),
                Case("open", "An open branch and open tags are named, each with what to do on GitHub", TestTags.Negative, OpenAsync),
                Case("classic", "A branch that is only marked protected does not count unless pushing is restricted", TestTags.Negative, ClassicAsync),
                Case("unknown", "What the token may not read is unknown and never protected", TestTags.Negative, UnknownAsync),
                Case("excluded", "A ruleset that leaves tags out does not count, and creation matters when a tag publishes", TestTags.Negative, ExcludedAsync),
                Case("elsewhere", "A vessel that is not on GitHub is reported without a call", TestTags.Negative, ElsewhereAsync),
                Case("patterns", "A pattern stops at a slash unless it says otherwise", TestTags.Positive, PatternsAsync),
                Case("merge_queue", "A release branch lands through the merge queue before it is tagged", TestTags.Negative, MergeQueueAsync)
            });
        }

        private const string _Pull = "[{\"type\":\"pull_request\"}]";
        private const string _Fixed = "[{\"type\":\"update\"},{\"type\":\"deletion\"}]";

        private static async Task ProtectedAsync(CancellationToken ct)
        {
            using PublishingFixture fx = await PublishingFixture.CreateAsync();
            fx.Remote(PublishingFixture.Commit, _Pull, _Fixed);
            RemoteProtection read = await fx.Protection.ReadAsync(fx.Vessel);
            AssertTrue(read.ReadyToPublish, String.Join(" ", read.Findings));
            AssertEqual("main v* Protected Protected", read.Branch + " " + read.TagPattern + " " + read.BranchState + " " + read.TagState);
            AssertTrue(fx.GitHub.Log.All(r => r.Method == "GET"), "it only reads");
        }

        private static async Task OpenAsync(CancellationToken ct)
        {
            using PublishingFixture fx = await PublishingFixture.CreateAsync();
            fx.Remote(PublishingFixture.Commit, "[{\"type\":\"deletion\"}]", null);
            RemoteProtection read = await fx.Protection.ReadAsync(fx.Vessel);
            AssertFalse(read.ReadyToPublish);
            AssertEqual("Unprotected Unprotected", read.BranchState + " " + read.TagState);
            AssertContains("require a pull request", String.Join(" ", read.Findings));
            AssertContains("Restrict updates", String.Join(" ", read.Findings));
        }

        private static async Task ClassicAsync(CancellationToken ct)
        {
            using PublishingFixture fx = await PublishingFixture.CreateAsync();
            fx.Remote(PublishingFixture.Commit, "[]", _Fixed);
            fx.GitHub.Json("GET", PublishingFixture.Repo + "/branches/main", "{\"name\":\"main\",\"protected\":true,\"commit\":{\"sha\":\"a\"}}");
            fx.GitHub.Json("GET", PublishingFixture.Repo + "/branches/main/protection", "{}");
            AssertEqual(RemoteProtectionStateEnum.Unprotected, (await fx.Protection.ReadAsync(fx.Vessel)).BranchState);
            fx.GitHub.Json("GET", PublishingFixture.Repo + "/branches/main/protection", "{\"required_pull_request_reviews\":{\"required_approving_review_count\":1}}");
            AssertEqual(RemoteProtectionStateEnum.Protected, (await fx.Protection.ReadAsync(fx.Vessel)).BranchState);
        }

        private static async Task UnknownAsync(CancellationToken ct)
        {
            using PublishingFixture fx = await PublishingFixture.CreateAsync();
            fx.Remote(PublishingFixture.Commit, "[]", _Fixed);
            fx.GitHub.Json("GET", PublishingFixture.Repo + "/branches/main", "{\"name\":\"main\",\"protected\":true,\"commit\":{\"sha\":\"a\"}}");
            fx.GitHub.Json("GET", PublishingFixture.Repo + "/branches/main/protection", "{\"message\":\"Forbidden\"}", HttpStatusCode.Forbidden);
            fx.GitHub.Json("GET", PublishingFixture.Repo + "/rulesets/7", "{\"message\":\"Forbidden\"}", HttpStatusCode.Forbidden);
            RemoteProtection read = await fx.Protection.ReadAsync(fx.Vessel);
            AssertEqual("Unknown Unknown False", read.BranchState + " " + read.TagState + " " + read.ReadyToPublish);
            AssertFalse(JsonHelper.Serialize(read).Contains(PublishingFixture.Canary, StringComparison.Ordinal), "the token is never in the answer");
        }

        private static async Task ExcludedAsync(CancellationToken ct)
        {
            using PublishingFixture fx = await PublishingFixture.CreateAsync();
            fx.Remote(PublishingFixture.Commit, _Pull, _Fixed, "\"refs/tags/v1*\"");
            AssertEqual(RemoteProtectionStateEnum.Unprotected, (await fx.Protection.ReadAsync(fx.Vessel)).TagState);
            fx.Remote(PublishingFixture.Commit, _Pull, _Fixed);
            fx.Vessel.ReleasePublisher = ReleasePublisherEnum.WorkflowOnTag;
            RemoteProtection read = await fx.Protection.ReadAsync(fx.Vessel);
            AssertFalse(read.ReadyToPublish, "anyone could push a tag, and the tag publishes");
            AssertContains("Restrict creations", String.Join(" ", read.Findings));
            await fx.Db.VesselReleaseSettings.SaveAsync(new VesselReleaseSettings { VesselId = fx.Vessel.Id, TenantId = fx.Vessel.TenantId!, TagPattern = "release/{version}" }, ct);
            AssertEqual(RemoteProtectionStateEnum.Unprotected, (await fx.Protection.ReadAsync(fx.Vessel)).TagState, "a ruleset for other tags");
        }

        private static async Task ElsewhereAsync(CancellationToken ct)
        {
            using PublishingFixture fx = await PublishingFixture.CreateAsync();
            fx.Vessel.RepoUrl = "/srv/git/widgets.git";
            RemoteProtection read = await fx.Protection.ReadAsync(fx.Vessel);
            AssertEqual("Unknown Unknown 0", read.BranchState + " " + read.TagState + " " + fx.GitHub.Log.Count);
            AssertTrue(read.Findings.Count > 0);
        }

        private static Task PatternsAsync(CancellationToken ct)
        {
            AssertTrue(RemoteProtectionService.Matches("v1.2.3", "v*"));
            AssertFalse(RemoteProtectionService.Matches("v1/2", "v*"));
            AssertTrue(RemoteProtectionService.Matches("v1/2", "v**"));
            AssertFalse(RemoteProtectionService.Matches("xv1", "v*"));
            AssertTrue(RemoteProtectionService.Matches("refs/tags/a/b", "refs/tags/**/*"));
            return Task.CompletedTask;
        }

        private static async Task MergeQueueAsync(CancellationToken ct)
        {
            using PublishingFixture fx = await PublishingFixture.CreateAsync();
            fx.Vessel.RequireMergeQueueForReleaseBranches = true;
            string branch = fx.Vessel.ReleaseBranchPrefix + "2.0";
            AssertContains("merge queue", (await ReleaseTagPolicy.RefusalAsync(fx.Db, fx.Vessel, branch))!);
            AssertNull(await ReleaseTagPolicy.RefusalAsync(fx.Db, fx.Vessel, "main"), "not a release branch");
            await fx.Db.MergeEntries.CreateAsync(new MergeEntry(branch, "main") { TenantId = EmployeeFixture.TenantA, VesselId = fx.Vessel.Id, Status = MergeStatusEnum.Landed });
            AssertNull(await ReleaseTagPolicy.RefusalAsync(fx.Db, fx.Vessel, branch), "it landed there");
            fx.Vessel.RequireMergeQueueForReleaseBranches = false;
            AssertNull(await ReleaseTagPolicy.RefusalAsync(fx.Db, fx.Vessel, fx.Vessel.ReleaseBranchPrefix + "3.0"), "the vessel does not ask for it");
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, caseId, displayName, body, tags: new List<string> { tag });
        }
    }
}
