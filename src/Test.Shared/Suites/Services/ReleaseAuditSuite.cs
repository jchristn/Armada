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
    /// AG-8.21: the record of a release says who approved, built and published it, names what it cannot say, and holds no secret value.
    /// </summary>
    public sealed class ReleaseAuditSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.ReleaseAudit";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Release audit", new List<TestCaseDescriptor>
            {
                Case("record", "Approval, stages, workflow and posts come in order with names and hashes", TestTags.Positive, RecordAsync),
                Case("gaps", "A release nobody approved says so, and a part that cannot be read is named", TestTags.Negative, GapsAsync)
            });
        }

        private static async Task RecordAsync(CancellationToken ct)
        {
            using PublishingFixture fx = await PublishingFixture.CreateAsync();
            Release release = await fx.ReleaseAsync(ReleasePublisherEnum.WorkflowDispatch);
            fx.Approval!.ApprovedUtc = DateTime.UtcNow.AddHours(-2);
            Mission build = await fx.Db.Missions.CreateAsync(new Mission("Build widgets") { TenantId = EmployeeFixture.TenantA, UserId = fx.Authority.Admin.UserId, EmployeeId = fx.Authority.Builder.Id, Duty = DutyEnum.Build, VesselId = fx.Vessel.Id, CommitHash = PublishingFixture.Commit, Status = MissionStatusEnum.Complete, CompletedUtc = DateTime.UtcNow.AddHours(-1) });
            release.MissionIds.Add(build.Id);
            await fx.Db.Releases.UpdateAsync(release);
            fx.Issue(4);
            fx.Posts.Redactor = new StubOutwardRedactor("plain-canary-value");
            PublishingOutcome<OutwardPost> post = await fx.Posts.PostAsync(fx.Authority.Admin, new OutwardPostRequest { Kind = OutwardPostKindEnum.IssueComment, VesselId = fx.Vessel.Id, ReleaseId = release.Id, Target = "4", Text = "Out: plain-canary-value" });
            AssertTrue(post.Value != null, post.Message);

            ReleaseAudit audit = await fx.Audit.ReadAsync(release);
            AssertEqual("Approval,Build,OutwardPost", String.Join(",", audit.Acts.Select(a => a.Kind)));
            AssertEqual("Ada", audit.Acts[0].PersonName);
            AssertEqual("Builder " + PublishingFixture.Commit + " admiral", audit.Acts[1].EmployeeName + " " + audit.Acts[1].Hash + " " + audit.Acts[1].HostId);
            AssertEqual(post.Value!.Url + " " + post.Value.TextHash, audit.Acts[2].Url + " " + audit.Acts[2].Hash);
            string json = JsonHelper.Serialize(audit);
            foreach (string value in new[] { "plain-canary-value", PublishingFixture.Canary }) AssertFalse(json.Contains(value, StringComparison.Ordinal), "no value");
        }

        private static async Task GapsAsync(CancellationToken ct)
        {
            using PublishingFixture fx = await PublishingFixture.CreateAsync();
            Release release = await fx.ReleaseAsync(ReleasePublisherEnum.Agent);
            fx.Approval = null;
            release.MissionIds.Add("msn_gone");
            fx.Audit.Sources.Add(new FailingAuditSource());
            string missing = String.Join(" ", (await fx.Audit.ReadAsync(release)).Missing);
            AssertContains("No approval", missing);
            AssertContains("msn_gone", missing);
            AssertContains("FailingAuditSource", missing);
            AssertFalse(missing.Contains("plain-canary-value", StringComparison.Ordinal), "the failure's text stays in the log");
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, caseId, displayName, body, tags: new List<string> { tag });
        }
    }
}
