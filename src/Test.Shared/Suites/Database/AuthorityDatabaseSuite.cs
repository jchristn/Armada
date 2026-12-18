namespace Test.Shared.Suites.Database
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-2.2 and AG-2.4: authority items with their scopes, and lent approvals, keep every field on both database providers.
    /// </summary>
    public sealed class AuthorityDatabaseSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Database.Authority";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Authority items and lent approvals", new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(SuiteId, "item_round_trip", "An authority item keeps every field and scope", async ct => await ItemAsync(), tags: new List<string> { TestTags.Positive, TestTags.Database }),
                new TestCaseDescriptor(SuiteId, "lent_round_trip", "Lent approvals are replaced as a whole and remember their last use", async ct => await LentAsync(), tags: new List<string> { TestTags.Positive, TestTags.Database })
            });
        }

        private static async Task ItemAsync()
        {
            using EmployeeFixture fx = await EmployeeFixture.CreateAsync();
            DateTime expires = new DateTime(2030, 1, 2, 3, 4, 5, DateTimeKind.Utc);
            Employee holder = await fx.HireAsync(fx.AdminA, "Holder");
            AuthorityItem item = await fx.Db.AuthorityItems.CreateAsync(new AuthorityItem
            {
                TenantId = EmployeeFixture.TenantA, EmployeeId = holder.Id, Kind = AuthorityKindEnum.Hire, Delegable = true, ParallelLimit = 3, HeadcountLimit = 4, DepthLimit = 2,
                GrantedByUserId = "usr_x", GrantedByEmployeeId = "emp_x", SourceItemId = "aui_x", Reason = "because", ExpiresUtc = expires,
                Scopes = new List<AuthorityScope> { new AuthorityScope(AuthorityScopeKindEnum.Duty, "Build"), new AuthorityScope(AuthorityScopeKindEnum.Subtree, holder.Id) }
            });
            AuthorityItem read = (await fx.Db.AuthorityItems.EnumerateHeldAsync(EmployeeFixture.TenantA, holder.Id)).Single();
            AssertEqual(JsonHelper.Serialize(new { item.Id, item.Kind, item.Delegable, item.ParallelLimit, item.HeadcountLimit, item.DepthLimit, item.GrantedByUserId, item.GrantedByEmployeeId, item.SourceItemId, item.Reason }),
                JsonHelper.Serialize(new { read.Id, read.Kind, read.Delegable, read.ParallelLimit, read.HeadcountLimit, read.DepthLimit, read.GrantedByUserId, read.GrantedByEmployeeId, read.SourceItemId, read.Reason }));
            AssertEqual(expires, read.ExpiresUtc!.Value.ToUniversalTime());
            AssertEqual("Duty Build,Subtree " + holder.Id, String.Join(",", read.Scopes.Select(s => s.Kind + " " + s.Value).OrderBy(s => s, StringComparer.Ordinal)));
            AssertEqual(0, (await fx.Db.AuthorityItems.EnumerateHeldAsync(EmployeeFixture.TenantB, holder.Id)).Count, "another tenant");
        }

        private static async Task LentAsync()
        {
            using EmployeeFixture fx = await EmployeeFixture.CreateAsync();
            DateTime now = new DateTime(2030, 1, 2, 3, 4, 5, DateTimeKind.Utc);
            LentApproval all = new LentApproval { Kind = LendableApprovalEnum.Proposal, LentByUserId = "usr_x", LentUtc = now };
            LentApproval one = new LentApproval { Kind = LendableApprovalEnum.Deployment, VesselId = "vsl_x", ExpiresUtc = now.AddDays(1), LentByUserId = "usr_x", LentUtc = now };
            await fx.Db.CredentialApprovals.ReplaceAsync(EmployeeFixture.TenantA, "crd_x", new List<LentApproval> { all, one });
            await fx.Db.CredentialApprovals.MarkUsedAsync("crd_x", LendableApprovalEnum.Deployment, now.AddHours(1));
            List<LentApproval> read = await fx.Db.CredentialApprovals.EnumerateAsync("crd_x");
            AssertEqual(2, read.Count);
            LentApproval deployment = read.Single(a => a.Kind == LendableApprovalEnum.Deployment);
            AssertEqual("vsl_x usr_x", deployment.VesselId + " " + deployment.LentByUserId);
            AssertEqual(now.AddDays(1), deployment.ExpiresUtc!.Value.ToUniversalTime());
            AssertEqual(now.AddHours(1), deployment.LastUsedUtc!.Value.ToUniversalTime());
            LentApproval proposal = read.Single(a => a.Kind == LendableApprovalEnum.Proposal);
            AssertTrue(proposal.VesselId == null && proposal.ExpiresUtc == null && proposal.LastUsedUtc == null, "nothing is made up");
            await fx.Db.CredentialApprovals.ReplaceAsync(EmployeeFixture.TenantA, "crd_x", new List<LentApproval>());
            AssertEqual(0, (await fx.Db.CredentialApprovals.EnumerateAsync("crd_x")).Count);
        }
    }
}
