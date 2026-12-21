namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Organization;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The one Needs You item that asks a 2.0 tenant to reorganize into the company structure, answered over REST, and the
    /// direct route.
    /// </summary>
    public sealed class CompanyStructureSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.CompanyStructure";
        private const string _Route = "/api/v1/organization/company-structure";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Reorganization into the company structure over REST", new List<TestCaseDescriptor>
            {
                Case("approve", "Approving the item in Needs You reorganizes in place, and Ask Armada still answers by its old name", TestTags.Positive, ApproveAsync),
                Case("deny", "Denying it is remembered and leaves the organization as it is", TestTags.Negative, DenyAsync),
                Case("route", "A token previews and is refused the apply; a signed-in tenant admin applies it", TestTags.Positive, RouteAsync)
            });
        }

        private static async Task ApproveAsync(E2EServerFixture fx)
        {
            E2ETenantUser admin = await EarlierTenantAsync(fx, "org-yes").ConfigureAwait(false);
            string executive = (await EmployeesAsync(fx, admin)).Single(e => e.HasOffice).Id;
            using HttpClient person = admin.CreateSessionClient(fx);
            InboxItem item = await ItemAsync(fx, person, admin).ConfigureAwait(false);

            // What cannot be carried out does not use up the item: a token, and a freeze on the tenant.
            using HttpClient token = admin.CreateClient(fx.BaseUrl);
            await RefusedAsync(token, item, "PersonOnly", "a token").ConfigureAwait(false);
            Freeze freeze = await fx.Server.Components.Database.Freezes.CreateAsync(new Freeze { TenantId = admin.TenantId, Scope = FreezeScopeEnum.Tenant, ScopeId = admin.TenantId, Reason = "audit" }).ConfigureAwait(false);
            await RefusedAsync(person, item, "Frozen", "a frozen tenant").ConfigureAwait(false);
            using HttpResponseMessage released = await person.PostAsync("/api/v1/freezes/" + freeze.Id + "/release", JsonHelper.ToJsonContent(new { Reason = "done" })).ConfigureAwait(false);
            AssertTrue(released.IsSuccessStatusCode, await released.Content.ReadAsStringAsync().ConfigureAwait(false));
            AssertEqual(ProposalStatusEnum.Pending, (await fx.Server.Components.CompanyStructure.PlanAsync(admin.TenantId).ConfigureAwait(false)).ProposalStatus, "the item still waits");

            await AnswerAsync(person, item, "approve").ConfigureAwait(false);

            CompanyReorganizationPlan plan = await fx.Server.Components.CompanyStructure.PlanAsync(admin.TenantId).ConfigureAwait(false);
            AssertEqual(ProposalStatusEnum.Executed, plan.ProposalStatus);
            AssertTrue(plan.InPlace, plan.Describe());
            using ArmadaClient client = new ArmadaClient(new ArmadaClientOptions(fx.BaseUrl) { BearerToken = admin.BearerToken });
            Employee ceo = (await client.Employees.GetByNameAsync("Ask Armada").ConfigureAwait(false))!;
            AssertEqual(executive, ceo.Id, "the old name finds the same employee");
            AssertEqual("CEO", ceo.Name);
        }

        private static async Task DenyAsync(E2EServerFixture fx)
        {
            E2ETenantUser admin = await EarlierTenantAsync(fx, "org-no").ConfigureAwait(false);
            using HttpClient person = admin.CreateSessionClient(fx);
            InboxItem item = await ItemAsync(fx, person, admin).ConfigureAwait(false);
            await AnswerAsync(person, item, "deny").ConfigureAwait(false);
            AssertNull(await fx.Server.Components.CompanyStructure.ProposeTenantAsync(admin.TenantId).ConfigureAwait(false), "never asked again");
            CompanyReorganizationPlan plan = await fx.Server.Components.CompanyStructure.PlanAsync(admin.TenantId).ConfigureAwait(false);
            AssertTrue(plan.Declined && !plan.InPlace, "declined and unchanged");
        }

        private static async Task RouteAsync(E2EServerFixture fx)
        {
            E2ETenantUser admin = await EarlierTenantAsync(fx, "org-cli").ConfigureAwait(false);
            using HttpClient token = admin.CreateClient(fx.BaseUrl);
            using HttpResponseMessage preview = await token.GetAsync(_Route).ConfigureAwait(false);
            AssertEqual(HttpStatusCode.OK, preview.StatusCode);
            AssertFalse((await JsonHelper.DeserializeAsync<CompanyReorganizationPlan>(preview).ConfigureAwait(false)).InPlace);
            using HttpResponseMessage dryRun = await token.PostAsync(_Route + "/adopt", JsonHelper.ToJsonContent(new { DryRun = true })).ConfigureAwait(false);
            AssertEqual(HttpStatusCode.OK, dryRun.StatusCode, "a token's dry run");
            using HttpResponseMessage refused = await token.PostAsync(_Route + "/adopt", JsonHelper.ToJsonContent(new { })).ConfigureAwait(false);
            AssertEqual(HttpStatusCode.Forbidden, refused.StatusCode, "a token");

            E2ETenantUser member = await E2ETenantUser.CreateAsync(fx.AuthClient, "org-member", false, admin.TenantId).ConfigureAwait(false);
            using HttpClient memberPerson = member.CreateSessionClient(fx);
            using HttpResponseMessage notAdmin = await memberPerson.PostAsync(_Route + "/adopt", JsonHelper.ToJsonContent(new { })).ConfigureAwait(false);
            AssertEqual(HttpStatusCode.Forbidden, notAdmin.StatusCode, "no tenant admin");

            using HttpClient person = admin.CreateSessionClient(fx);
            using HttpResponseMessage applied = await person.PostAsync(_Route + "/adopt", JsonHelper.ToJsonContent(new { Reason = "Our structure" })).ConfigureAwait(false);
            AssertEqual(HttpStatusCode.OK, applied.StatusCode, await applied.Content.ReadAsStringAsync().ConfigureAwait(false));
            CompanyReorganizationPlan plan = await JsonHelper.DeserializeAsync<CompanyReorganizationPlan>(applied).ConfigureAwait(false);
            AssertTrue(plan.Applied && plan.Steps.All(s => s.Done), String.Join(" | ", plan.Steps.Select(s => s.Describe() + " " + s.Error)));
        }

        // A tenant as an Admiral before the company structure left it.
        private static async Task<E2ETenantUser> EarlierTenantAsync(E2EServerFixture fx, string label)
        {
            DatabaseDriver db = fx.Server.Components.Database;
            TenantMetadata tenant = await db.Tenants.CreateAsync(new TenantMetadata(label + "-" + Guid.NewGuid().ToString("N").Substring(0, 8))).ConfigureAwait(false);
            await EarlierOrganization.CreateAsync(db, tenant.Id).ConfigureAwait(false);
            return await E2ETenantUser.CreateAsync(fx.AuthClient, label, true, tenant.Id).ConfigureAwait(false);
        }

        private static Task<List<Employee>> EmployeesAsync(E2EServerFixture fx, E2ETenantUser admin)
        {
            return fx.Server.Components.Database.Employees.EnumerateAsync(ScopedEnumerationFilter.ForTenant(admin.TenantId));
        }

        private static async Task<InboxItem> ItemAsync(E2EServerFixture fx, HttpClient person, E2ETenantUser admin)
        {
            Proposal asked = (await fx.Server.Components.CompanyStructure.ProposeTenantAsync(admin.TenantId).ConfigureAwait(false))!;
            using HttpResponseMessage listed = await person.PostAsync("/api/v1/inbox/enumerate", JsonHelper.ToJsonContent(new { MaxResults = 100 })).ConfigureAwait(false);
            string text = await listed.Content.ReadAsStringAsync().ConfigureAwait(false);
            AssertEqual(HttpStatusCode.OK, listed.StatusCode, text);
            InboxItem item = JsonHelper.Deserialize<EnumerationResult<InboxItem>>(text).Objects.SingleOrDefault(i => i.Id == asked.Id) ?? throw new InvalidOperationException("not in Needs You: " + text);
            AssertContains(CompanyReorganizationService.ProposalSummary, item.Title + " " + item.Detail);
            AssertEqual("/organization", item.Href);
            AssertTrue(item.Options.Contains("approve") && item.Options.Contains("deny") && !item.Options.Contains("approve_and_allow"), String.Join(",", item.Options));
            return item;
        }

        private static async Task RefusedAsync(HttpClient client, InboxItem item, string code, string who)
        {
            using HttpResponseMessage refused = await client.PostAsync("/api/v1/inbox/" + item.Id + "/answer", JsonHelper.ToJsonContent(new InboxAnswerRequest { Option = "approve" })).ConfigureAwait(false);
            string text = await refused.Content.ReadAsStringAsync().ConfigureAwait(false);
            AssertEqual(HttpStatusCode.Forbidden, refused.StatusCode, who + ": " + text);
            AssertContains(code, text, who);
        }

        private static async Task AnswerAsync(HttpClient person, InboxItem item, string option)
        {
            using HttpResponseMessage answered = await person.PostAsync("/api/v1/inbox/" + item.Id + "/answer", JsonHelper.ToJsonContent(new InboxAnswerRequest { Option = option, Reason = "decided", Confirm = true })).ConfigureAwait(false);
            AssertEqual(HttpStatusCode.OK, answered.StatusCode, await answered.Content.ReadAsStringAsync().ConfigureAwait(false));
        }

        private TestCaseDescriptor Case(string id, string name, string tag, Func<E2EServerFixture, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct => await body(await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false)).ConfigureAwait(false),
                tags: new List<string> { TestTags.EndToEnd, tag });
        }
    }
}
