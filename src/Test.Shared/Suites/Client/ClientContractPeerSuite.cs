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
    /// Armada.Client contract against a live server for peers (AG-4.12), employees offered as MCP tools (AG-4.15), an
    /// employee's exposure and the card signing keys (AG-4.5, AG-4.6).
    /// </summary>
    public sealed class ClientContractPeerSuite : IArmadaTestSuite
    {
        private const string Suite = "Client.ContractPeers";

        /// <summary>
        /// Build the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                ClientContract.Case(Suite, this, "peer_lifecycle", "A peer is registered with its credential once, listed, read, suspended and removed", PeerAsync),
                ClientContract.Case(Suite, this, "employee_tool", "An employee is offered as an MCP tool, read and withdrawn, and a missing one is not found", ToolAsync),
                ClientContract.Case(Suite, this, "ask_an_employee", "A person asks an employee over REST and its WebSocket command: an employee that takes no questions and a missing one are refused", AskAsync),
                ClientContract.Case(Suite, this, "exposure_and_keys", "An employee's exposure is set, the card signing keys are listed and rotated, and a missing task cannot be cancelled", ExposureAsync)
            };
            return new TestSuiteDescriptor(suiteId: Suite, displayName: "Armada.Client contract: peers and employee tools", cases: cases);
        }

        private static async Task PeerAsync(ArmadaClient c, E2EServerFixture fx)
        {
            string name = "partner-" + ClientContract.Suffix();
            A2APeerRegistration registration = (await c.A2AManagement.RegisterPeerAsync(new A2APeerRequest { Name = name, Duties = new List<DutyEnum> { DutyEnum.Judge }, TasksPerHour = 10 }))!;
            AssertStartsWith("apr_", registration.Peer.Id, "id prefix");
            AssertStartsWith("armada_peer_", registration.Credential, "credential shown once");
            AssertEqual(10, registration.Peer.TasksPerHour);
            AssertTrue((await c.A2AManagement.EnumeratePeersAsync(new A2APeerEnumerateRequest { State = A2APeerStateEnum.Active }))!.Objects.Any(p => p.Id == registration.Peer.Id), "listed");
            AssertEqual(name, (await c.A2AManagement.GetPeerAsync(registration.Peer.Id))!.Name);
            AssertEqual(A2APeerStateEnum.Suspended, (await c.A2AManagement.UpdatePeerAsync(registration.Peer.Id, new A2APeerRequest { State = A2APeerStateEnum.Suspended, Reason = "paused" }))!.State);
            AssertEqual(A2APeerStateEnum.Removed, (await c.A2AManagement.RemovePeerAsync(registration.Peer.Id))!.State);
            await ClientContract.ExpectErrorAsync(() => c.A2AManagement.GetPeerAsync("apr_missing"), "missing peer", 404, 404);
        }

        private static async Task ToolAsync(ArmadaClient c, E2EServerFixture fx)
        {
            string suffix = ClientContract.Suffix();
            Employee employee = (await c.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Tool " + suffix, Duties = new List<DutyEnum> { DutyEnum.Manage }, Description = "Answers questions." }))!;
            EmployeeTool tool = (await c.A2AManagement.OfferEmployeeMcpToolAsync(employee.Id, new EmployeeToolRequest { ToolName = "ask_tool_" + suffix.ToLowerInvariant() }))!;
            AssertEqual(employee.Id, tool.EmployeeId);
            AssertEqual(tool.ToolName, (await c.A2AManagement.GetEmployeeMcpToolAsync(employee.Id))!.ToolName);
            AssertTrue((await c.A2AManagement.WithdrawEmployeeMcpToolAsync(employee.Id))!.Withdrawn, "withdrawn");
            await ClientContract.ExpectErrorAsync(() => c.A2AManagement.GetEmployeeMcpToolAsync(employee.Id), "no tool", 404, 404);
        }

        private static async Task AskAsync(ArmadaClient c, E2EServerFixture fx)
        {
            Employee manager = (await c.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Asked " + ClientContract.Suffix(), Duties = new List<DutyEnum> { DutyEnum.Manage } }))!;
            AgentTask task = (await c.AgentTasks.CreateAsync(new AgentTaskCreateRequest { Employee = manager.Name, Text = "How is the week?", Title = "Week" }))!;
            AssertStartsWith("tsk_", task.Id, "id prefix");
            AssertEqual("Week", task.Title);
            AgentTaskDetail detail = (await c.AgentTasks.GetAsync(task.Id))!;
            AssertEqual(AgentTaskCallerKindEnum.Person, detail.Task.CallerKind);
            AssertFalse((detail.Events[0].Text ?? "").Contains("usr_", System.StringComparison.Ordinal), "named, not an id: " + detail.Events[0].Text);
            Employee judge = (await c.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Quiet " + ClientContract.Suffix(), Duties = new List<DutyEnum> { DutyEnum.Judge } }))!;
            await ClientContract.ExpectErrorAsync(() => c.AgentTasks.CreateAsync(new AgentTaskCreateRequest { Employee = judge.Id, Text = "Hello" }), "runs no turns", 400, 400);
            await ClientContract.ExpectErrorAsync(() => c.AgentTasks.CreateAsync(new AgentTaskCreateRequest { Employee = "Nobody at all", Text = "Hello" }), "missing employee", 404, 404);
        }

        private static async Task ExposureAsync(ArmadaClient c, E2EServerFixture fx)
        {
            Employee employee = (await c.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Exposed " + ClientContract.Suffix(), Duties = new List<DutyEnum> { DutyEnum.Judge }, Description = "Answers questions." }))!;
            AssertEqual(EmployeeExposureEnum.Tenant, (await c.A2AManagement.SetExposureAsync(employee.Id, EmployeeExposureEnum.Tenant))!.Exposure);
            List<A2ASigningKey> rotated = (await c.A2AManagement.RotateSigningKeyAsync())!;
            AssertTrue(rotated.Count >= 1, "a key after the rotation");
            List<A2ASigningKey> keys = (await c.A2AManagement.ListSigningKeysAsync())!;
            AssertEqual(rotated[0].Id, keys[0].Id, "the newest key first");
            await ClientContract.ExpectErrorAsync(() => c.AgentTasks.CancelAsync("tsk_missing"), "missing task", 404, 404);
        }
    }
}
