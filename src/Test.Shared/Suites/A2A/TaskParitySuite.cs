namespace Test.Shared.Suites.A2A
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using Voltaic.A2A;
    using static Test.Shared.Infrastructure.Asserts;
    using ArmadaTask = Armada.Core.Models.AgentTask;

    /// <summary>
    /// E2E.TaskParity (AG-4.18): one question to the same employee through MCP (an executive's assign_work) and through A2A
    /// makes the same task record, apart from who asked.
    /// </summary>
    public sealed class TaskParitySuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.TaskParity";
        private const string Question = "PARITY: what is the build status?";
        private const string Answer = "The build is green.";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "One task model through MCP and A2A", new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(SuiteId, "mcp_and_a2a_make_the_same_record", "A question through assign_work and through A2A gives records that differ only in who asked", async (CancellationToken token) =>
                {
                    using A2AWorld world = await A2AWorld.StartAsync("a2a-parity").ConfigureAwait(false);
                    await RunAsync(world).ConfigureAwait(false);
                }, tags: new[] { TestTags.Positive })
            });
        }

        private static async Task RunAsync(A2AWorld world)
        {
            Employee report = (await world.Client.Employees.CreateAsync(new EmployeeCreateRequest
            {
                Name = "Parity Lead " + Guid.NewGuid().ToString("N").Substring(0, 4),
                ParentEmployeeId = world.Executive.Id,
                Duties = new List<DutyEnum> { DutyEnum.Manage },
                DefaultCaptainId = world.Captain.Id
            }).ConfigureAwait(false))!;
            await world.ExposeAsync(report, EmployeeExposureEnum.Tenant).ConfigureAwait(false);
            world.Organization.Play(world.Captain.Name, run => run.Prompt.Contains("PARITY:", StringComparison.Ordinal) && !run.Prompt.Contains("Assign it", StringComparison.Ordinal)
                ? new ScriptedCaptainScript().Say(Answer)
                : new ScriptedCaptainScript().Call("assign_work", new { employee = report.Id, kind = "Question", instructions = Question }).Say("Assigned it."));

            // Through MCP: the executive assigns the question to its direct report.
            Conversation thread = (await world.Client.Conversations.CreateAsync(new ConversationCreateRequest { Title = "parity", CaptainId = world.Captain.Id }).ConfigureAwait(false))!;
            await world.Client.Conversations.SendMessageAsync(thread.Id, "Assign it to the lead").ConfigureAwait(false);
            ArmadaTask? viaMcp = null;
            bool answered = await LiveServerSetup.WaitUntilAsync(async () =>
            {
                List<ArmadaTask> tasks = (await world.Client.AgentTasks.EnumerateAsync(new AgentTaskEnumerateRequest { MaxResults = 50 }).ConfigureAwait(false))!.Objects;
                viaMcp = tasks.FirstOrDefault(t => t.EmployeeId == report.Id && t.CallerKind == AgentTaskCallerKindEnum.Employee);
                return viaMcp != null && viaMcp.State == AgentTaskStateEnum.Completed;
            }, A2AWorld.TimeoutMs).ConfigureAwait(false);
            AssertTrue(answered, "the assignment was answered: " + viaMcp?.State + " " + String.Join("; ", world.Organization.Errors));

            // Through A2A: a person of the tenant asks the same employee.
            A2AClient client = new A2AClient(world.TenantUrl + "/" + report.Handle, world.Http(world.Server.AdminToken));
            Voltaic.A2A.AgentTask sent = (await client.SendMessageAsync(A2AWorld.Ask(Question)).ConfigureAwait(false)).Task!;
            if (sent.Status.State != TaskState.Completed) sent = await world.WaitForAsync(client, sent.Id, TaskState.Completed).ConfigureAwait(false);
            A2ATaskBinding binding = (await world.Db.A2A.ReadBindingAsync(Constants.DefaultTenantId + "/" + report.Handle, sent.Id).ConfigureAwait(false))!;
            ArmadaTask viaA2A = (await world.Db.AgentTasks.ReadAsync(binding.TaskId).ConfigureAwait(false))!;
            ArmadaTask mcp = (await world.Db.AgentTasks.ReadAsync(viaMcp!.Id).ConfigureAwait(false))!;

            AssertEqual(mcp.Kind, viaA2A.Kind, "kind");
            AssertEqual(mcp.State, viaA2A.State, "state");
            AssertEqual(mcp.EmployeeId, viaA2A.EmployeeId, "employee");
            AssertEqual(mcp.RevisionId, viaA2A.RevisionId, "revision");
            AssertEqual(mcp.Duty, viaA2A.Duty, "duty");
            AssertEqual(mcp.ExecutiveId, viaA2A.ExecutiveId, "executive of the tree");
            AssertEqual(mcp.Title, viaA2A.Title, "title");
            AssertEqual(mcp.Instructions, viaA2A.Instructions, "instructions");
            AssertEqual(mcp.ResultText, viaA2A.ResultText, "the answer");
            AssertEqual(mcp.Depth, viaA2A.Depth, "depth");
            AssertNotNull(viaA2A.ConversationId, "a turn in a conversation");
            AssertNotNull(viaA2A.CompletedUtc, "completed");

            // What differs is who asked.
            AssertEqual(AgentTaskCallerKindEnum.Employee, mcp.CallerKind, "MCP: an employee asked");
            AssertEqual(world.Executive.Id, mcp.CallerEmployeeId, "the executive");
            AssertEqual(AgentTaskCallerKindEnum.Person, viaA2A.CallerKind, "A2A: a person asked");
            AssertEqual(Constants.DefaultUserId, viaA2A.CallerUserId, "the admin");
            AssertEqual(TaskState.Completed, A2AStateOf(viaA2A), "the protocol shows the record's state");
        }

        private static TaskState A2AStateOf(ArmadaTask task)
        {
            return Armada.Server.A2A.A2AStateMapping.ToProtocol(task.State);
        }
    }
}
