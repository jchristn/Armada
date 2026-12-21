namespace Test.Shared.Suites.Client
{
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Armada.Client contract against a live server for executives and the people in their offices (AG-2.12, AG-2.36).
    /// </summary>
    public sealed class ClientContractExecutiveSuite : IArmadaTestSuite
    {
        private const string Suite = "Client.ContractExecutives";

        /// <summary>
        /// Build the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                ClientContract.Case(Suite, this, "office", "An executive is listed, read and changed, takes a member, and is retired", OfficeAsync),
                ClientContract.Case(Suite, this, "create", "The templates are listed, a preview is read, and a session creates an executive", CreateAsync)
            };
            return new TestSuiteDescriptor(suiteId: Suite, displayName: "Armada.Client contract: executives", cases: cases);
        }

        private static async Task CreateAsync(ArmadaClient c, E2EServerFixture fx)
        {
            AssertEqual("VpOfProduct", (await c.Executives.GetTemplatesAsync())!.Templates.First().Id);
            ExecutiveCreateRequest request = new ExecutiveCreateRequest { Name = "Made " + ClientContract.Suffix(), StartingPoint = ExecutiveStartingPointEnum.Dispatch };
            request.Reach.Add(new AuthorityScope(AuthorityScopeKindEnum.Vessel, AuthorityScope.Any));
            ExecutivePreview preview = (await c.Executives.PreviewAsync(request))!;
            AssertEqual(3, preview.Authority.Count);
            AssertEqual("In every fleet and vessel.", preview.Lines.Single(l => l.Kind == AuthorityKindEnum.Dispatch).Grants.Single().Limits.Single().Text);
            using ArmadaClient person = new ArmadaClient(new ArmadaClientOptions(fx.BaseUrl) { Token = fx.Admin.Session, AskPassword = token => Task.FromResult<string?>(TestAdmin.Password) });
            Employee made = (await person.Executives.CreateAsync(request))!;
            AssertTrue(made.HasOffice, "an executive");
            await c.Executives.RetireAsync(made.Id);
        }

        private static async Task OfficeAsync(ArmadaClient c, E2EServerFixture fx)
        {
            Employee made = new Employee("Office " + ClientContract.Suffix(), "executive.system") { TenantId = Constants.DefaultTenantId, OwnerUserId = Constants.DefaultUserId, HasOffice = true };
            await fx.Server.Components.Database.Employees.CreateAsync(made, new EmployeeRevision(made, EmployeeRevisionOriginEnum.Person), null);
            AssertTrue((await c.Executives.EnumerateAsync(new EmployeeEnumerateRequest { MaxResults = 1000 }))!.Objects.Any(e => e.Id == made.Id), "listed");
            AssertEqual(made.Name, (await c.Executives.GetAsync(made.Id))!.Name);
            AssertNull((await c.Executives.GetReadinessAsync(made.Id))!.Captains, "whether it can answer now, without the captains");
            AssertNotNull((await c.Executives.GetCaptainReadinessAsync(made.Id))!.Captains, "and with the captains to choose from");
            AssertEqual("Operations", (await c.Executives.UpdateAsync(made.Id, new EmployeeUpdateRequest { Title = "Operations" }))!.Title);

            OfficeMember member = (await c.Executives.SetMemberAsync(made.Id, Constants.DefaultUserId, true))!;
            AssertTrue(member.CanApprove, "may approve");
            AssertEqual(member.UserId, (await c.Executives.EnumerateMembersAsync(made.Id))!.Objects.Single().UserId);
            await c.Executives.RemoveMemberAsync(made.Id, member.UserId);
            AssertEqual(0L, (await c.Executives.EnumerateMembersAsync(made.Id))!.TotalRecords, "removed");
            await ClientContract.ExpectErrorAsync(() => c.Executives.RemoveMemberAsync(made.Id, member.UserId), "nobody to remove", 404, 404);

            AssertEqual(EmployeeStatusEnum.Retired, (await c.Executives.RetireAsync(made.Id))!.Status);
        }
    }
}
