namespace Test.Shared.Suites.Client
{
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Armada.Client contract against a live server for the directory, Agent Cards, employee skills and team connections
    /// (AG-3.8 to AG-3.11).
    /// </summary>
    public sealed class ClientContractDirectorySuite : IArmadaTestSuite
    {
        private const string Suite = "Client.ContractDirectory";

        /// <summary>
        /// Build the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                ClientContract.Case(Suite, this, "cards_skills_directory", "A card is read, overridden and linted; skills attach; the directory finds the employee", CardsAsync),
                ClientContract.Case(Suite, this, "team_connections", "Two teams are connected, listed, read and disconnected", ConnectionsAsync)
            };
            return new TestSuiteDescriptor(suiteId: Suite, displayName: "Armada.Client contract: directory and cards", cases: cases);
        }

        private static async Task CardsAsync(ArmadaClient c, E2EServerFixture fx)
        {
            string suffix = ClientContract.Suffix();
            Employee employee = (await c.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Card " + suffix, Duties = new List<DutyEnum> { DutyEnum.Judge }, Description = "Reviews contracts." }))!;
            AgentCardDetail card = (await c.AgentCards.GetAsync(employee.Id))!;
            AssertEqual(employee.Name, card.Card.Name);
            AssertEqual("duty-judge", card.Card.Skills.Single().Id);
            AssertEqual(card.EmployeeId, (await c.AgentCards.GetAsync(card.Handle))!.EmployeeId, "by handle");
            AgentCardDetail changed = (await c.AgentCards.UpdateAsync(employee.Id, new AgentCardOverrides { Description = "Written over." }))!;
            AssertEqual("Written over.", changed.Card.Description);
            AssertTrue((await c.AgentCards.LintAsync(employee.Id))!.Passed, "lint");

            Skill skill = (await c.Skills.CreateAsync(new Skill { Name = "Contract skill " + suffix, Content = "Read the contract.", Scope = ScopeEnum.TenantWide }))!;
            EmployeeSkills attached = (await c.Skills.SetForEmployeeAsync(employee.Id, new EmployeeSkillsRequest { Skills = new List<string> { skill.Name } }))!;
            AssertEqual(skill.Id, attached.Attached.Single().Id);
            AssertEqual(skill.Id, (await c.Skills.GetForEmployeeAsync(employee.Id))!.Attached.Single().Id);

            EnumerationResult<DirectoryEntry> found = (await c.Directory.SearchAsync(new DirectorySearchRequest { Skill = skill.Name, Duty = DutyEnum.Judge }))!;
            AssertEqual(employee.Id, found.Objects.Single().EmployeeId);
            await c.Skills.DeleteAsync(skill.Id);
            AssertEqual(0, (await c.Skills.GetForEmployeeAsync(employee.Id))!.Attached.Count, "deleting detaches");
        }

        private static async Task ConnectionsAsync(ArmadaClient c, E2EServerFixture fx)
        {
            string suffix = ClientContract.Suffix();
            Employee first = (await c.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Team one " + suffix }))!;
            Employee second = (await c.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Team two " + suffix }))!;
            TeamConnection connection = (await c.Organization.ConnectTeamsAsync(new TeamConnectionRequest { FirstEmployeeId = first.Id, SecondEmployeeId = second.Id, Reason = "contract" }))!;
            AssertStartsWith("tcn_", connection.Id, "id prefix");
            AssertEqual(connection.Id, (await c.Organization.EnumerateTeamConnectionsAsync(new TeamConnectionEnumerateRequest { EmployeeId = first.Id }))!.Objects.Single().Id);
            AssertEqual("contract", (await c.Organization.GetTeamConnectionAsync(connection.Id))!.Reason);
            AssertEqual(connection.Id, (await c.Organization.DisconnectTeamsAsync(connection.Id))!.Id);
        }
    }
}
