namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Remote;
    using Armada.Core.Services.Untrusted;
    using Armada.Core.Settings;
    using Armada.Server.Remote;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-4.15: employees offered as MCP tools: their names, who sees them, the budget of 20, and a call that creates a task.
    /// </summary>
    public sealed class EmployeeToolsSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.EmployeeTools";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("names", "A tool is employee_ and the handle unless renamed; armada_, a server tool, a bad shape and a taken name are refused", TestTags.Negative, NamesAsync),
                Case("who_sees_them", "Only a person's session sees employee tools, at most 20, and only employees it may see; a run sees none", TestTags.Positive, WhoSeesAsync),
                Case("call_creates_a_task", "A call asks the employee through a task, as any question; a remote employee's agent answers it, wrapped", TestTags.Positive, CallAsync),
                Case("no_questions_no_tool", "An employee that takes no questions is not offered as a tool, also when it was saved as one before", TestTags.Negative, NoQuestionsAsync),
                Case("offer_is_the_owners", "Only the owner or an admin offers or withdraws an employee as a tool, and a run never does", TestTags.Negative, OwnerAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Employees as MCP tools (AG-4.15)", cases);
        }

        private static async Task NamesAsync(Rig rig)
        {
            await rig.ManageAsync(rig.Fx.Director);
            await rig.ManageAsync(rig.Fx.Vp);
            EmployeeTool tool = await rig.Tools.OfferAsync(rig.Fx.Admin, rig.Fx.Director.Id, new EmployeeToolRequest());
            AssertEqual("employee_director", tool.ToolName);
            AssertEqual("employee_director", EmployeeToolService.DefaultName(rig.Fx.Director));
            EmployeeTool renamed = await rig.Tools.OfferAsync(rig.Fx.Admin, rig.Fx.Director.Id, new EmployeeToolRequest { ToolName = "ask_director", Description = "Ask the director." });
            AssertEqual("ask_director", renamed.ToolName);
            AssertEqual("ask_director", (await rig.Tools.ReadAsync(rig.Fx.Admin, rig.Fx.Director.Id))!.ToolName, "one tool per employee");
            await AssertThrowsAsync<ArgumentException>(() => rig.Tools.OfferAsync(rig.Fx.Admin, rig.Fx.Vp.Id, new EmployeeToolRequest { ToolName = "armada_vp" }), "armada_");
            await AssertThrowsAsync<ArgumentException>(() => rig.Tools.OfferAsync(rig.Fx.Admin, rig.Fx.Vp.Id, new EmployeeToolRequest { ToolName = "Ask VP" }), "a bad shape");
            await AssertThrowsAsync<ArgumentException>(() => rig.Tools.OfferAsync(rig.Fx.Admin, rig.Fx.Vp.Id, new EmployeeToolRequest { ToolName = "enumerate" }), "a server tool");
            await AssertThrowsAsync<DuplicateEntityException>(() => rig.Tools.OfferAsync(rig.Fx.Admin, rig.Fx.Vp.Id, new EmployeeToolRequest { ToolName = "ask_director" }), "taken");
            AssertTrue(await rig.Tools.WithdrawAsync(rig.Fx.Admin, rig.Fx.Director.Id));
            AssertNull(await rig.Tools.ReadAsync(rig.Fx.Admin, rig.Fx.Director.Id));
        }

        private static async Task WhoSeesAsync(Rig rig)
        {
            for (int i = 0; i < 22; i++)
            {
                Employee employee = await rig.Fx.Employees.HireAsync(rig.Fx.Admin, "Helper " + i, rig.Fx.Vp);
                await rig.ManageAsync(employee);
                await rig.Tools.OfferAsync(rig.Fx.Admin, employee.Id, new EmployeeToolRequest());
            }

            List<EmployeeToolOffer> offers = await rig.Tools.ListForAsync(rig.Fx.Admin);
            AssertEqual(EmployeeToolService.MaxPerCaller, offers.Count, "the budget");
            AssertTrue(offers.All(o => o.ToolName.StartsWith(EmployeeToolService.Prefix, StringComparison.Ordinal)));
            AssertContains("Give text", offers[0].Description);
            AssertEqual(0, (await rig.Tools.ListForAsync(rig.Fx.RunOf(rig.Fx.Vp))).Count, "a run has its own tools");
            AssertEqual(0, (await rig.Tools.ListForAsync(rig.Fx.Employees.AdminB)).Count, "another tenant");
            AssertNull(await rig.Tools.CallAsync(rig.Fx.RunOf(rig.Fx.Vp), offers[0].ToolName, new EmployeeToolCall { Text = "hi" }), "a run cannot call one");
            AssertNull(await rig.Tools.CallAsync(rig.Fx.Admin, "employee_nobody", new EmployeeToolCall { Text = "hi" }), "an unknown name is not answered");
        }

        private static async Task CallAsync(Rig rig)
        {
            using StandInRemoteAgent agent = await StandInRemoteAgent.StartAsync("Outside Reviewer");
            agent.AnswerText = "Ship it.";
            RemoteEmployee remote = await rig.Remotes.AddAsync(rig.Fx.Admin, new RemoteEmployeeRequest { Protocol = RemoteProtocolEnum.A2A, Endpoint = agent.BaseUrl, Duties = new List<DutyEnum> { DutyEnum.Judge } });
            EmployeeTool tool = await rig.Tools.OfferAsync(rig.Fx.Admin, remote.Employee.Id, new EmployeeToolRequest());
            AssertEqual("employee_outside_reviewer", tool.ToolName);
            AgentTask? task = await rig.Tools.CallAsync(rig.Fx.Admin, tool.ToolName, new EmployeeToolCall { Text = "Should we ship 2.0?" });
            AssertNotNull(task);
            AssertEqual(AgentTaskStateEnum.Completed, task!.State, task.ErrorText);
            AssertEqual(AgentTaskCallerKindEnum.Person, task.CallerKind);
            AssertTrue(UntrustedContent.HasBlock(task.ResultText), "wrapped");
            AssertContains("Ship it.", task.ResultText ?? "");
            AssertNotNull(task.LineageId, "the call opens a lineage");
            string? first = (await rig.Fx.Db.AgentTasks.EnumerateEventsAsync(task.Id, 10))[0].Text;
            AssertEqual("usr_employees_admin_a@example.com asked through tool employee_outside_reviewer; sent to the agent of Outside Reviewer.", first, "the history names the person and the tool");
            await AssertThrowsAsync<ArgumentException>(() => rig.Tools.CallAsync(rig.Fx.Admin, tool.ToolName, new EmployeeToolCall()), "no text");

        }

        private static async Task NoQuestionsAsync(Rig rig)
        {
            await AssertThrowsAsync<ArgumentException>(() => rig.Tools.OfferAsync(rig.Fx.Admin, rig.Fx.Builder.Id, new EmployeeToolRequest()), "a builder takes no questions");
            EmployeeTool stored = new EmployeeTool { EmployeeId = rig.Fx.Builder.Id, TenantId = rig.Fx.Builder.TenantId, ToolName = "employee_builder" };
            await rig.Fx.Db.EmployeeTools.UpsertAsync(stored);
            AssertEqual(0, (await rig.Tools.ListForAsync(rig.Fx.Admin)).Count, "a tool saved before is not listed");
            AssertNull(await rig.Tools.CallAsync(rig.Fx.Admin, "employee_builder", new EmployeeToolCall { Text = "hi" }), "nor called");
            AssertTrue(await rig.Tools.WithdrawAsync(rig.Fx.Admin, rig.Fx.Builder.Id), "and can be withdrawn");
        }

        private static async Task OwnerAsync(Rig rig)
        {
            await AssertThrowsAsync<UnauthorizedAccessException>(() => rig.Tools.OfferAsync(rig.Fx.RunOf(rig.Fx.Vp), rig.Fx.Director.Id, new EmployeeToolRequest()), "a run");
            Employee mine = await rig.Fx.Employees.HireAsync(rig.Fx.Employees.UserA, "Mine");
            await rig.ManageAsync(mine);
            AuthContext other = rig.Fx.Employees.OtherA;
            await AssertThrowsAsync<Exception>(() => rig.Tools.OfferAsync(other, mine.Id, new EmployeeToolRequest()), "another person");
            AssertEqual("employee_mine", (await rig.Tools.OfferAsync(rig.Fx.Employees.UserA, mine.Id, new EmployeeToolRequest())).ToolName, "the owner");
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<Rig, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                using AuthorityFixture fx = await AuthorityFixture.CreateAsync().ConfigureAwait(false);
                Rig rig = new Rig(fx);
                await RemoteVault.AllowAsync(fx.Db, rig.Policy, EmployeeFixture.TenantA, "127.0.0.0/8").ConfigureAwait(false);
                await body(rig).ConfigureAwait(false);
            }, tags: new List<string> { tag, TestTags.Database });
        }

        private sealed class Rig
        {
            // Only an employee that takes questions can be a tool; a manager does.
            internal async Task ManageAsync(Employee employee)
            {
                Employee stored = (await Fx.Db.Employees.ReadAsync(employee.Id))!;
                stored.Duties.Add(DutyEnum.Manage);
                await Fx.Db.Employees.UpdateAsync(stored, null, null);
            }

            internal AuthorityFixture Fx { get; }

            internal EmployeeToolService Tools { get; }

            internal RemoteEmployeeService Remotes { get; }

            internal OutboundAddressPolicy Policy { get; }

            internal Rig(AuthorityFixture fx)
            {
                Fx = fx;
                LoggingModule logging = new LoggingModule();
                logging.Settings.EnableConsole = false;
                ArmadaSettings settings = new ArmadaSettings();
                settings.RemoteEmployees.PollIntervalMs = 100;
                StubGitService git = new StubGitService();
                DockService docks = new DockService(logging, fx.Db, settings, git);
                CaptainService captains = new CaptainService(logging, fx.Db, settings, git, docks);
                MissionService missions = new MissionService(logging, fx.Db, settings, docks, captains);
                AdmiralService admiral = new AdmiralService(logging, fx.Db, settings, captains, missions, new VoyageService(logging, fx.Db), docks);
                LineageContext lineages = new LineageContext(fx.Db, settings, logging);
                AgentTaskService tasks = new AgentTaskService(fx.Db, fx.Authority, lineages, admiral, logging) { Turns = new RecordingManagementTurns(fx.Db) };
                Policy = new OutboundAddressPolicy(fx.Db, settings);
                VoltaicRemoteAgentClient client = new VoltaicRemoteAgentClient(new VaultRemoteOutboundHandlers(Policy), settings.RemoteEmployees);
                Armada.Core.Services.Interfaces.ISecretStore secrets = RemoteVault.Store(fx.Db);
                Remotes = new RemoteEmployeeService(fx.Db, client, new Armada.Core.Services.Hiring.HiringService(fx.Db, fx.Employees.Employees, fx.Grants, lineages.Guard), secrets, settings, logging);
                RemoteWorkSender sender = new RemoteWorkSender(fx.Db, client, secrets, Remotes, settings, logging);
                tasks.Remote = new RemoteTaskSender(fx.Db, sender, new RemoteConsultCheck(fx.Authority), logging) { Tasks = tasks };
                Tools = new EmployeeToolService(fx.Db, tasks, settings) { IsServerTool = name => Armada.Core.Authorization.McpToolAuthorizationRegistry.TryGet(name, out _) };
            }
        }
    }
}
