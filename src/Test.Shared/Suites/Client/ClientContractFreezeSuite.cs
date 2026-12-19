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
    /// Armada.Client contract against a live server for freezes and lineages (AG-2.19, AG-2.20), and agent tasks (AG-3.4).
    /// </summary>
    public sealed class ClientContractFreezeSuite : IArmadaTestSuite
    {
        private const string Suite = "Client.ContractFreezes";

        /// <summary>
        /// Build the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                ClientContract.Case(Suite, this, "freeze_and_close", "A lineage is previewed, frozen, listed, read, released and closed", FreezeAsync),
                ClientContract.Case(Suite, this, "agent_tasks_read", "Agent tasks are listed with their filters, and a task that does not exist is not found", AgentTasksAsync),
                ClientContract.Case(Suite, this, "consults_and_messages", "A message is sent, listed and read in its thread, and consults are listed", ContactsAsync),
                ClientContract.Case(Suite, this, "findings_life", "A finding is listed, read, answered, reopened and verified", FindingsAsync)
            };
            return new TestSuiteDescriptor(suiteId: Suite, displayName: "Armada.Client contract: freezes, lineages, agent tasks and findings", cases: cases);
        }

        private static async Task FreezeAsync(ArmadaClient c, E2EServerFixture fx)
        {
            Mission mission = (await c.Missions.CreateAsync(new Mission("held " + ClientContract.Suffix(), "work")))!;
            FreezeRequest request = new FreezeRequest { Scope = FreezeScopeEnum.Lineage, ScopeId = mission.LineageId, Reason = "look first" };
            AssertEqual(mission.Id, (await c.Freezes.PreviewAsync(request))!.Work.Held.Single().Id, "what it would hold");
            Freeze freeze = (await c.Freezes.CreateAsync(request))!.Freeze;
            AssertStartsWith("frz_", freeze.Id, "id prefix");
            AssertEqual(freeze.Id, (await c.Freezes.EnumerateAsync(new FreezeEnumerateRequest { Status = "Active", ScopeId = mission.LineageId }))!.Objects.Single().Id);
            AssertEqual(mission.Id, (await c.Freezes.GetAsync(freeze.Id))!.Work.Held.Single().Id);
            AssertEqual(freeze.Id, (await c.Lineages.GetAsync(mission.LineageId!))!.Hold?.FreezeId);
            AssertTrue((await c.Lineages.EnumerateAsync(new LineageEnumerateRequest { Status = "Frozen" }))!.Objects.Any(l => l.Id == mission.LineageId), "listed as frozen");
            AssertEqual(FreezeStateEnum.Released, (await c.Freezes.ReleaseAsync(freeze.Id, "seen"))!.State);
            await c.Missions.DeleteAsync(mission.Id);
            AssertEqual(LineageStateEnum.Closed, (await c.Lineages.CloseAsync(mission.LineageId!))!.State);
        }

        private static async Task ContactsAsync(ArmadaClient c, E2EServerFixture fx)
        {
            Employee reader = (await c.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Contract reader", Duties = new List<DutyEnum> { DutyEnum.Build } }))!;
            AgentMessage sent = (await c.Messages.SendAsync(new MessageSendRequest { To = new List<string> { reader.Id }, Subject = "Contract", Body = "Hold the release." }))!;
            AssertEqual(reader.Id, sent.Recipients.Single().EmployeeId);
            AssertEqual(sent.Id, (await c.Messages.EnumerateAsync(new AgentMessageEnumerateRequest { MessageThreadId = sent.MessageThreadId }))!.Objects.Single().Id);
            AssertEqual(sent.MessageThreadId, (await c.Messages.EnumerateThreadsAsync(new MessageThreadEnumerateRequest { EmployeeId = reader.Id, Status = "Open" }))!.Objects.Single().Id);
            AssertEqual("Hold the release.", (await c.Messages.GetThreadAsync(sent.MessageThreadId))!.Messages.Single().BodyText);
            await ClientContract.ExpectErrorAsync(() => c.Messages.GetThreadAsync("mth_missing"), "missing thread", 404, 404);
            AssertEqual(0, (await c.Consults.EnumerateAsync(new ConsultEnumerateRequest { EmployeeId = reader.Id }))!.Objects.Count);
            await ClientContract.ExpectErrorAsync(() => c.Consults.GetAsync("cns_missing"), "missing consult", 404, 404);
        }

        private static async Task FindingsAsync(ArmadaClient c, E2EServerFixture fx)
        {
            Finding finding = new Finding { TenantId = Constants.DefaultTenantId, AuthorUserId = Constants.DefaultUserId, Scenario = "contract: an empty list throws" };
            await fx.Server.Database!.Findings.CreateAsync(finding, new FindingEvent { Act = FindingActEnum.Filed, Text = finding.Scenario });
            AssertTrue((await c.Findings.EnumerateAsync(new FindingEnumerateRequest { Status = "Open", UnsettledOnly = true }))!.Objects.Any(f => f.Id == finding.Id), "listed");
            FindingDisposeRequest fix = new FindingDisposeRequest { Disposition = FindingDispositionEnum.Fixed, CommitHash = "1234567" };
            AssertEqual(FindingStateEnum.Answered, (await c.Findings.DisposeAsync(finding.Id, fix))!.State);
            AssertEqual(FindingStateEnum.Reopened, (await c.Findings.ReopenAsync(finding.Id, new FindingVerifyRequest { Evidence = "still throws" }))!.State);
            await c.Findings.DisposeAsync(finding.Id, fix);
            AssertEqual(FindingStateEnum.Closed, (await c.Findings.VerifyAsync(finding.Id, new FindingVerifyRequest { Evidence = "holds" }))!.State);
            AssertEqual(5, (await c.Findings.GetAsync(finding.Id))!.Events.Count, "history");
            await ClientContract.ExpectErrorAsync(() => c.Findings.GetAsync("fnd_missing"), "missing finding", 404, 404);
        }

        private static async Task AgentTasksAsync(ArmadaClient c, E2EServerFixture fx)
        {
            EnumerationResult<AgentTask> page = (await c.AgentTasks.EnumerateAsync(new AgentTaskEnumerateRequest { Status = "Completed", Kind = AgentTaskKindEnum.Question, MaxResults = 5 }))!;
            AssertTrue(page.Objects.All(t => t.State == AgentTaskStateEnum.Completed && t.Kind == AgentTaskKindEnum.Question), "filtered");
            await ClientContract.ExpectErrorAsync(() => c.AgentTasks.GetAsync("tsk_missing"), "missing task", 404, 404);
        }
    }
}
