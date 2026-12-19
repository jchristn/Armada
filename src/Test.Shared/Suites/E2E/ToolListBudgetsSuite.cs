namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Armada.Runtimes.Mcp;
    using Armada.Server.Mcp;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// What each kind of caller is sent before it does anything (AG-0.28): scripted captains on a live Admiral list their tools
    /// as an executive, a manager, a builder, a judge, a wake and a consult, and a person's tokens list theirs.
    /// </summary>
    public sealed class ToolListBudgetsSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "E2E.ToolListBudgets";
        private const int TimeoutMs = 120000;

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Tool list budgets (AG-0.28)", new List<TestCaseDescriptor>
            {
                Case("every_caller_is_inside_its_budget", "Each kind of caller is offered a list inside its budget", TestTags.Positive, BudgetsAsync),
                Case("what_is_left_out_is_found_and_called", "The search tool reaches every other tool, with the checks of that tool", TestTags.Negative, ReachAsync),
                Case("pages_repeat_nothing", "A list in pages of any size is the same list", TestTags.Positive, PagesAsync),
                Case("a_window_too_small_is_refused_before_launch", "A model whose window cannot hold the work is never started, and the refusal says what to change", TestTags.Negative, WindowAsync)
            });
        }

        #endregion

        #region Private-Methods

        private static async Task BudgetsAsync(InProcessArmadaServer server, ArmadaClient client)
        {
            List<OfferedTools> callers = await MeasureAsync(server, client).ConfigureAwait(false);
            string table = OfferedTools.Table(callers);
            Console.WriteLine(table);
            foreach (OfferedTools caller in callers)
            {
                long list = ListBudget(caller.Caller);
                AssertTrue(caller.ToolTokens <= list, caller.Caller + " is sent " + caller.ToolTokens + " tokens of tools, over its " + list + ". Shorten a description, or move a tool behind find_tools (ToolOffers).\n" + table);
                AssertEqual(caller.Tools.Count, caller.Tools.Select(t => t.Name).Distinct(StringComparer.Ordinal).Count(), caller.Caller + " sees no tool twice");
                if (!caller.Caller.EndsWith("mission", StringComparison.Ordinal)) AssertTrue(caller.Tools.Any(t => t.Name == ToolOffers.FindTool), caller.Caller + " can search for the rest");
            }

            // The prompt counts for the callers whose budget says so.
            AssertTrue(Total("executive turn") <= ToolOffers.ExecutiveTokens, "an executive's turn\n" + table);
            AssertTrue(Total("wake") <= ToolOffers.ExecutiveTokens, "a wake\n" + table);
            AssertTrue(Total("manager turn") <= ToolOffers.ManagerTokens, "a manager's turn\n" + table);

            // A name that is misspelled in ToolOffers, or that its caller may not call, would silently never be sent.
            AssertEqual("", String.Join(", ", ToolOffers.Executive.Except(Of("executive turn").Tools.Select(t => t.Name))), "every tool named for an executive is sent");
            AssertEqual("", String.Join(", ", ToolOffers.Manager.Except(Of("manager turn").Tools.Select(t => t.Name))), "every tool named for a manager is sent");
            AssertEqual("", String.Join(", ", ToolOffers.Consult.Except(Of("consult").Tools.Select(t => t.Name))), "every tool named for a consult is sent");

            OfferedTools Of(string name) => callers.Single(c => c.Caller == name);
            long Total(string name) => Of(name).ToolTokens + Of(name).PromptTokens;
        }

        private static long ListBudget(string caller)
        {
            switch (caller)
            {
                case "executive turn":
                case "wake":
                    return ToolOffers.ExecutiveListTokens;
                case "manager turn":
                    return ToolOffers.ManagerListTokens;
                case "consult":
                case "builder mission":
                case "judge mission":
                    return ToolOffers.ContributorTokens;
                default:
                    return ToolOffers.PersonTokens;
            }
        }

        private static async Task ReachAsync(InProcessArmadaServer server, ArmadaClient client)
        {
            ScriptedOrganization organization = new ScriptedOrganization();
            organization.Install(server.Server!);
            Captain captain = (await client.Captains.CreateAsync(new Captain("finder", AgentRuntimeEnum.ClaudeCode)).ConfigureAwait(false))!;
            Conversation office = (await client.Conversations.CreateAsync(new ConversationCreateRequest { Title = "office", CaptainId = captain.Id }).ConfigureAwait(false))!;
            TaskCompletionSource<string> done = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
            organization.Play(captain.Name, run => new ScriptedCaptainScript().Then(async r =>
            {
                try
                {
                    await CheckReachAsync(r).ConfigureAwait(false);
                    done.TrySetResult("");
                }
                catch (Exception ex)
                {
                    done.TrySetResult(ex.ToString());
                }

                r.Say("Done.");
            }));
            await client.Conversations.SendMessageAsync(office.Id, "Look around").ConfigureAwait(false);
            AssertEqual("", await done.Task.WaitAsync(TimeSpan.FromMilliseconds(TimeoutMs)).ConfigureAwait(false));
            await LiveServerSetup.WaitUntilAsync(async () => (await server.Server!.Components.Database.Turns.EnumerateByStateAsync(TurnStateEnum.Running, 10).ConfigureAwait(false)).Count == 0, TimeoutMs).ConfigureAwait(false);
        }

        private static async Task CheckReachAsync(ScriptedCaptainRun run)
        {
            HashSet<string> listed = (await run.ListToolsAsync().ConfigureAwait(false)).Select(t => t.Name).ToHashSet(StringComparer.Ordinal);
            ToolSearchResult all = await SearchAsync(run, "*").ConfigureAwait(false);
            AssertEqual("", String.Join(", ", listed.Where(n => n != ToolOffers.FindTool).Except(all.Names!)), "the search knows every tool listed");
            AssertTrue(all.Names!.Count > 300, "and everything else an executive may call or propose: " + all.Names.Count);
            AssertFalse(all.Names.Contains("approve_proposal"), "and nothing it may never call");

            foreach (string name in all.Names.Where(n => !listed.Contains(n)))
            {
                ToolSearchResult one = await SearchAsync(run, name).ConfigureAwait(false);
                AssertEqual(1, one.Total, name + " is found by its name");
                AssertNotNull(one.Tools[0].InputSchema, name + " comes with its arguments");
            }

            AssertTrue((await SearchAsync(run, "fleet").ConfigureAwait(false)).Tools.Any(t => t.Name == "get_fleet"), "words find a tool");

            AssertFalse(listed.Contains("usage_status"), "the case needs a tool that is not listed");
            ScriptedCaptainCall found = await run.CallAsync(ToolOffers.FindTool, new { name = "usage_status", arguments = new { } }).ConfigureAwait(false);
            AssertFalse(found.IsError, "a tool found runs: " + found.Text);
            ScriptedCaptainCall asText = await run.CallAsync(ToolOffers.FindTool, new { name = "mcp__armada__usage_status", arguments = "{}" }).ConfigureAwait(false);
            AssertFalse(asText.IsError, "also with the prefix of a client and arguments as text: " + asText.Text);

            ScriptedCaptainCall unknown = await run.CallAsync(ToolOffers.FindTool, new { name = "usage_status", arguments = new { nonsense = 1 } }).ConfigureAwait(false);
            AssertTrue(unknown.IsError && unknown.Text.Contains("nonsense", StringComparison.Ordinal), "its arguments are checked as its own: " + unknown.Text);
            ScriptedCaptainCall refused = await run.CallAsync(ToolOffers.FindTool, new { name = "approve_proposal", arguments = new { proposalId = "cpa_none" } }).ConfigureAwait(false);
            AssertTrue(refused.IsError, "what a run may not call stays refused: " + refused.Text);
            ScriptedCaptainCall proposed = await run.CallAsync(ToolOffers.FindTool, new { name = "create_fleet", arguments = new { name = "found" } }).ConfigureAwait(false);
            AssertTrue(proposed.Text.StartsWith("Proposed as aap_", StringComparison.Ordinal), "an act still becomes a proposal: " + proposed.Text);
            AssertTrue((await run.CallAsync(ToolOffers.FindTool, new { name = ToolOffers.FindTool, arguments = new { query = "*" } }).ConfigureAwait(false)).IsError, "it cannot call itself");
            AssertTrue((await run.CallAsync(ToolOffers.FindTool, new { }).ConfigureAwait(false)).IsError, "nothing asked is an error");
        }

        private static async Task<ToolSearchResult> SearchAsync(ScriptedCaptainRun run, string query)
        {
            ScriptedCaptainCall answer = await run.CallAsync(ToolOffers.FindTool, new { query }).ConfigureAwait(false);
            AssertFalse(answer.IsError, answer.Text);
            return JsonSerializer.Deserialize<ToolSearchResult>(answer.Text)!;
        }

        private static async Task PagesAsync(InProcessArmadaServer server, ArmadaClient client)
        {
            List<string> whole = (await ListAsync(server, server.AdminToken).ConfigureAwait(false)).Select(t => t.Name).ToList();
            foreach (int size in new[] { 1000, 7, 100 })
            {
                server.Server!.Components.McpServer.PageSize = size;
                List<string> paged = (await ListAsync(server, server.AdminToken).ConfigureAwait(false)).Select(t => t.Name).ToList();
                AssertEqual(String.Join(",", whole), String.Join(",", paged), "pages of " + size + " give the same list, each tool once");
            }
        }

        private static async Task WindowAsync(InProcessArmadaServer server, ArmadaClient client)
        {
            DatabaseDriver db = server.Server!.Components.Database;
            ScriptedOrganization organization = new ScriptedOrganization();
            organization.Install(server.Server!);
            int started = 0;
            ModelEndpoint endpoint = await db.ModelEndpoints.CreateAsync(new ModelEndpoint
            {
                Name = "small", Kind = ModelEndpointKindEnum.Inference, Provider = ModelProviderEnum.OpenAICompatible, BaseUrl = "http://127.0.0.1:9", Model = "small", Enabled = true,
                InferenceOptions = new InferenceOptions { ContextLength = 8192 }
            }).ConfigureAwait(false);
            Captain captain = await db.Captains.CreateAsync(new Captain("small", AgentRuntimeEnum.ApiEndpoint) { TenantId = Constants.DefaultTenantId, ModelEndpointId = endpoint.Id }).ConfigureAwait(false);
            organization.Play(captain.Name, run => new ScriptedCaptainScript().Then(r =>
            {
                Interlocked.Increment(ref started);
                r.Say("Done.");
                return Task.CompletedTask;
            }));

            Conversation office = (await client.Conversations.CreateAsync(new ConversationCreateRequest { Title = "office", CaptainId = captain.Id }).ConfigureAwait(false))!;
            await client.Conversations.SendMessageAsync(office.Id, "Hello").ConfigureAwait(false);
            string? told = null;
            await LiveServerSetup.WaitUntilAsync(async () =>
            {
                ConversationMessagePage page = await db.ConversationMessages.EnumerateAsync(Constants.DefaultTenantId, office.Id, null, 20).ConfigureAwait(false);
                told = page.Messages.Select(m => m.ContentText).FirstOrDefault(t => t.Contains("context window", StringComparison.Ordinal));
                return told != null;
            }, TimeoutMs).ConfigureAwait(false);
            AssertNotNull(told, "the conversation says why");
            foreach (string part in new[] { "captain small", "8,192", "Raise the context window of its model endpoint" }) AssertContains(part, told!, "the refusal names it");

            VesselSetup setup = await LiveServerSetup.CreateVesselAsync(client, "small", LandingModeEnum.None).ConfigureAwait(false);
            await client.Voyages.CreateAsync(new Armada.Client.Models.VoyageCreateRequest
            {
                Title = "Too much", VesselId = setup.Vessel.Id,
                Missions = new List<Armada.Client.Models.DispatchRequest> { new Armada.Client.Models.DispatchRequest { Title = "Write a file", Description = "Write work.txt.", VesselId = setup.Vessel.Id } }
            }).ConfigureAwait(false);
            Mission? refused = null;
            bool ended = await LiveServerSetup.WaitUntilAsync(async () => (refused = (await db.Missions.EnumerateAsync().ConfigureAwait(false)).FirstOrDefault(m => m.VesselId == setup.Vessel.Id))?.Status == MissionStatusEnum.Failed, 60000).ConfigureAwait(false);
            AssertTrue(ended, "a mission that cannot fit ends instead of being tried again: " + refused?.Status);
            AssertContains("context window", refused!.FailureReason!, "the mission says why");
            AssertTrue((await db.Captains.ReadAsync(captain.Id).ConfigureAwait(false))!.State != CaptainStateEnum.Quarantined, "its captain stays in the pool for smaller work");
            AssertEqual(0, started, "nothing was started");
        }

        private static async Task<List<OfferedTools>> MeasureAsync(InProcessArmadaServer server, ArmadaClient client)
        {
            DatabaseDriver db = server.Server!.Components.Database;
            ScriptedOrganization organization = new ScriptedOrganization();
            organization.Install(server.Server!);
            Dictionary<string, OfferedTools> seen = new Dictionary<string, OfferedTools>(StringComparer.Ordinal);
            Captain captain = (await client.Captains.CreateAsync(new Captain("lists", AgentRuntimeEnum.ClaudeCode) { MaxConcurrency = 4 }).ConfigureAwait(false))!;

            Conversation office = (await client.Conversations.CreateAsync(new ConversationCreateRequest { Title = "office", CaptainId = captain.Id }).ConfigureAwait(false))!;
            Employee executive = (await db.Employees.ReadAsync(office.EmployeeId!).ConfigureAwait(false))!;
            Employee manager = (await client.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Team Lead", PromptTemplateName = "employee.worker", ParentEmployeeId = executive.Id, Duties = new List<DutyEnum> { DutyEnum.Manage }, DefaultCaptainId = captain.Id }).ConfigureAwait(false))!;
            await client.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Parser Expert", PromptTemplateName = "employee.worker", ParentEmployeeId = manager.Id }).ConfigureAwait(false);

            string next = "executive turn";
            organization.Play(captain.Name, run => new ScriptedCaptainScript().Then(async r =>
            {
                string caller = r.IsMission ? (r.Prompt.Contains("judge", StringComparison.OrdinalIgnoreCase) ? "judge mission" : "builder mission") : r.Prompt.Contains("(consult cns_", StringComparison.Ordinal) ? "consult" : next;
                string instructions = Path.Combine(r.WorkingDirectory, "CLAUDE.md");
                string prompt = r.IsMission && File.Exists(instructions) ? r.Prompt + File.ReadAllText(instructions) : r.Prompt;
                if (r.IsMission) caller = prompt.Contains("[ARMADA:VERDICT]", StringComparison.Ordinal) ? "judge mission" : "builder mission";
                OfferedTools offered = new OfferedTools(caller, await r.ListToolsAsync().ConfigureAwait(false), prompt);
                lock (seen) seen.TryAdd(caller, offered);
                if (caller == "executive turn") await r.CallAsync("consult_employee", new { employee = "Parser Expert", question = "Is the parser done?" }).ConfigureAwait(false);
                if (caller == "wake") await r.CallAsync("armada_submit_wake_outcome", new { outcome = "NoAction", summary = "Nothing to do" }).ConfigureAwait(false);
                if (caller == "builder mission")
                {
                    r.WriteFile("work.txt", "work\n");
                    r.Commit("work");
                    await r.CallAsync("armada_submit_result", new { summary = "Wrote one file.", status = "Complete" }).ConfigureAwait(false);
                }

                r.Say("Done.");
            }));

            await client.Conversations.SendMessageAsync(office.Id, "Say what you can do").ConfigureAwait(false);
            await SeenAsync("consult").ConfigureAwait(false);
            await IdleAsync().ConfigureAwait(false);

            next = "manager turn";
            Conversation team = (await client.Conversations.CreateAsync(new ConversationCreateRequest { Title = "team", EmployeeId = manager.Id, CaptainId = captain.Id }).ConfigureAwait(false))!;
            await client.Conversations.SendMessageAsync(team.Id, "Say what you can do").ConfigureAwait(false);
            await SeenAsync("manager turn").ConfigureAwait(false);
            await IdleAsync().ConfigureAwait(false);

            next = "wake";
            StandingOrder order = (await client.StandingOrders.CreateAsync(new StandingOrderRequest { EmployeeId = executive.Id, Objective = "Keep the main branch green", MinIntervalMinutes = 240 }).ConfigureAwait(false))!;
            await client.StandingOrders.WakeAsync(order.Id).ConfigureAwait(false);
            await SeenAsync("wake").ConfigureAwait(false);
            await IdleAsync().ConfigureAwait(false);

            VesselSetup setup = await LiveServerSetup.CreateVesselAsync(client, "lists", LandingModeEnum.None).ConfigureAwait(false);
            Pipeline reviewed = (await db.Pipelines.ReadByNameAsync("Reviewed").ConfigureAwait(false))!;
            await client.Voyages.CreateAsync(new Armada.Client.Models.VoyageCreateRequest
            {
                Title = "Reviewed work", VesselId = setup.Vessel.Id, PipelineId = reviewed.Id,
                Missions = new List<Armada.Client.Models.DispatchRequest> { new Armada.Client.Models.DispatchRequest { Title = "Write a file", Description = "Write work.txt.", VesselId = setup.Vessel.Id } }
            }).ConfigureAwait(false);
            await SeenAsync("judge mission").ConfigureAwait(false);

            string[] order2 = { "executive turn", "wake", "manager turn", "consult", "builder mission", "judge mission" };
            List<OfferedTools> callers = order2.Select(name => seen[name]).ToList();
            callers.Add(new OfferedTools("person's harness token (tenant admin)", await ListAsync(server, await HarnessTokenAsync(server).ConfigureAwait(false)).ConfigureAwait(false), null));
            callers.Add(new OfferedTools("global administrator's harness token", await ListAsync(server, server.AdminToken).ConfigureAwait(false), null));
            return callers;

            async Task SeenAsync(string caller)
            {
                bool listed = await LiveServerSetup.WaitUntilAsync(() => { lock (seen) return Task.FromResult(seen.ContainsKey(caller)); }, TimeoutMs).ConfigureAwait(false);
                AssertTrue(listed, caller + " listed its tools: " + String.Join("; ", organization.Errors) + " seen " + String.Join(", ", seen.Keys));
            }

            async Task IdleAsync()
            {
                AssertTrue(await LiveServerSetup.WaitUntilAsync(async () => (await db.Turns.EnumerateByStateAsync(TurnStateEnum.Running, 10).ConfigureAwait(false)).Count == 0, TimeoutMs).ConfigureAwait(false), "the turns ended");
            }
        }

        private static async Task<List<McpRemoteTool>> ListAsync(InProcessArmadaServer server, string token)
        {
            using McpToolClient mcp = new McpToolClient("http://127.0.0.1:" + server.Server!.Components.Settings.McpPort + "/mcp", token);
            await mcp.InitializeAsync().ConfigureAwait(false);
            return await mcp.ListToolsAsync().ConfigureAwait(false);
        }

        private static async Task<string> HarnessTokenAsync(InProcessArmadaServer server)
        {
            UserMaster user = new UserMaster(Constants.DefaultTenantId, "lists@armada.test", "password-of-a-test") { IsTenantAdmin = true };
            user = await server.Server!.Components.Database.Users.CreateAsync(user).ConfigureAwait(false);
            return (await server.Server!.Components.Credentials.CreateAsync(Constants.DefaultTenantId, user.Id, CredentialKindEnum.Harness, "lists", null, null).ConfigureAwait(false)).BearerToken!;
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<InProcessArmadaServer, ArmadaClient, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, caseId, displayName, async (CancellationToken token) =>
            {
                string dataDirectory = TestTemp.NewDirectory("tool-lists");
                DatabaseSettings database = new DatabaseSettings { Type = DatabaseTypeEnum.Sqlite, Filename = Path.Combine(dataDirectory, "armada.db") };
                using InProcessArmadaServer server = await InProcessArmadaServer.StartAsync(dataDirectory, database).ConfigureAwait(false);
                string session = (await TestAdmin.SignInAsync(server.Server!).ConfigureAwait(false)).Session;
                using ArmadaClient client = new ArmadaClient(new ArmadaClientOptions(server.BaseUrl) { BearerToken = session });
                await body(server, client).ConfigureAwait(false);
            }, tags: new[] { TestTags.EndToEnd, tag });
        }

        #endregion
    }
}
