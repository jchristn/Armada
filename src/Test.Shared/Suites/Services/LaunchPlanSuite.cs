namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Encodings.Web;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using Armada.Runtimes;
    using Armada.Server;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-1.18: what a mission's captain process is handed, for each runtime on the Admiral host and through a Harbor. The
    /// expected text was recorded before the launch plan was extracted from AgentLifecycleHandler, so a difference here is
    /// a change in what captains are launched with.
    /// </summary>
    public sealed class LaunchPlanSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.LaunchPlan";
        private const string HarborId = "hbr_launch_plan";
        private static readonly JsonSerializerOptions _RequestJson = new JsonSerializerOptions
        {
            WriteIndented = true,
            NewLine = "\n",
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            foreach (AgentRuntimeEnum runtime in new[]
            {
                AgentRuntimeEnum.ClaudeCode, AgentRuntimeEnum.Codex, AgentRuntimeEnum.Gemini, AgentRuntimeEnum.Cursor, AgentRuntimeEnum.Mux,
                AgentRuntimeEnum.OpenCode, AgentRuntimeEnum.Pi, AgentRuntimeEnum.Antigravity, AgentRuntimeEnum.ApiEndpoint
            })
            {
                cases.Add(LocalCase("local_" + runtime.ToString().ToLowerInvariant(), runtime + " on the Admiral host", runtime, null));
                cases.Add(HarborCase("harbor_" + runtime.ToString().ToLowerInvariant(), runtime + " through a Harbor", runtime, null));
            }

            cases.Add(LocalCase("local_no_token", "No run token: no MCP binding and no environment", AgentRuntimeEnum.ClaudeCode, s => s.HandsOutRunTokens = false));
            cases.Add(LocalCase("local_bypass", "The policy Bypass launches with the runtime's bypass", AgentRuntimeEnum.Codex, s => s.Captain.CliPermissionPolicy = CliPermissionPolicyEnum.Bypass));
            cases.Add(LocalCase("local_approve_in_armada", "Approve in Armada points Claude Code at Armada's prompt tool", AgentRuntimeEnum.ClaudeCode, s => s.Captain.CliPermissionPolicy = CliPermissionPolicyEnum.ApproveInArmada));
            cases.Add(LocalCase("local_run_approval_timeout", "A run's approval options set the prompt timeout", AgentRuntimeEnum.ClaudeCode, s =>
            {
                s.Captain.CliPermissionPolicy = CliPermissionPolicyEnum.ApproveInArmada;
                s.Voyage.ApprovalOptions = new RunApprovalOptions { TimeoutSeconds = 45 };
            }));
            cases.Add(LocalCase("local_login", "A bound login is set on the runtime", AgentRuntimeEnum.ClaudeCode, s => s.Login = NewLogin(null)));
            cases.Add(LocalCase("local_api_architect_timed", "An API endpoint Architect with a first-response timeout and Approve in Armada", AgentRuntimeEnum.ApiEndpoint, s =>
            {
                s.EmployeeName = "Architect";
                s.Captain.FirstResponseTimeoutMs = 45000;
                s.Captain.CliPermissionPolicy = CliPermissionPolicyEnum.ApproveInArmada;
            }));
            cases.Add(LocalCase("local_api_custom_employee", "An API endpoint captain with a custom employee has no submit tool", AgentRuntimeEnum.ApiEndpoint, s => s.EmployeeName = "Translator"));

            cases.Add(HarborCase("harbor_no_token", "A Harbor launch without a run token", AgentRuntimeEnum.ClaudeCode, s => s.HandsOutRunTokens = false));
            cases.Add(HarborCase("harbor_approve_in_armada", "A Harbor that can prompt is sent Approve in Armada and its timeout", AgentRuntimeEnum.ClaudeCode, s => s.Captain.CliPermissionPolicy = CliPermissionPolicyEnum.ApproveInArmada));
            cases.Add(HarborCase("harbor_login", "A Harbor launch carries the login's id, mode and directory", AgentRuntimeEnum.Codex, s => s.Login = NewLogin(HarborId)));
            cases.Add(CaseAsync("harbor_names_the_employee", "A Harbor launch names the employee, its duty and the revision the mission runs", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                using Scenario scenario = new Scenario(testDb, AgentRuntimeEnum.ClaudeCode);
                scenario.EmployeeName = "Judge";
                scenario.Mission.Duty = DutyEnum.Judge;
                await scenario.LinkHarborAsync().ConfigureAwait(false);
                scenario.Mission.EmployeeId = "emp_launch_plan";
                scenario.Mission.RevisionId = "erv_launch_plan";
                Employee executive = await testDb.Driver.Employees.CreateAsync(new Employee { TenantId = Constants.DefaultTenantId, Name = "Ada", HasOffice = true }).ConfigureAwait(false);
                Lineage lineage = new Lineage { TenantId = Constants.DefaultTenantId, RootEmployeeId = executive.Id };
                lineage.RootLineageId = lineage.Id;
                lineage = await testDb.Driver.Lineages.CreateAsync(lineage).ConfigureAwait(false);
                scenario.Mission.LineageId = lineage.Id;
                await scenario.LaunchAsync(true).ConfigureAwait(false);
                HarborLaunchRequest request = (HarborLaunchRequest)HarborProtocol.Deserialize(HarborProtocol.Serialize(scenario.HarborLaunches[0]))!;
                AssertEqual("emp_launch_plan", request.EmployeeId, "employeeId");
                AssertEqual("Judge", request.EmployeeName, "employeeName");
                AssertEqual("Judge", request.Duty?.ToString(), "duty");
                AssertEqual("erv_launch_plan", request.RevisionId, "revisionId");
                AssertEqual(lineage.Id, request.LineageId, "lineageId");
                AssertEqual(executive.Id, request.ExecutiveId, "executiveId");
                AssertEqual("Ada", request.Display?.ExecutiveName, "the executive's name");
            }));
            cases.Add(HarborCase("harbor_api_architect_timed", "An API endpoint Architect through a Harbor gets the stage contract in its environment", AgentRuntimeEnum.ApiEndpoint, s =>
            {
                s.EmployeeName = "Architect";
                s.Captain.FirstResponseTimeoutMs = 45000;
            }));

            cases.Add(CaseAsync("token_is_the_missions", "The token in the environment is the one the runtime is given, scoped to the mission and captain", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                using Scenario scenario = new Scenario(testDb, AgentRuntimeEnum.ClaudeCode);
                await scenario.LaunchAsync(false).ConfigureAwait(false);
                string token = scenario.Capture.Environment["ARMADA_MCP_TOKEN"];
                AssertEqual(token, scenario.Capture.McpSessionToken, "one token");
                RunToken row = await ReadRunTokenAsync(testDb.Driver, token).ConfigureAwait(false);
                AssertEqual(scenario.Mission.Id, row.MissionId, "the mission");
                AssertEqual(scenario.Captain.Id, row.CaptainId, "the captain");
            }));

            cases.Add(CaseAsync("prompt_is_the_same_on_both_hosts", "The instructions hold the launch prompt, the commit guidance and the repeated contract, and a Harbor gets the same text", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                using Scenario scenario = new Scenario(testDb, AgentRuntimeEnum.ClaudeCode);
                ModelProfile profile = new ModelProfile { TenantId = Constants.DefaultTenantId };
                profile.Rendering.RepeatContractAtEnd = true;
                profile = await testDb.Driver.ModelProfiles.CreateAsync(profile, "launch-plan").ConfigureAwait(false);
                scenario.Captain.ModelProfileId = profile.Id;
                await scenario.LaunchAsync(false).ConfigureAwait(false);
                string local = scenario.Capture.Prompt;
                int title = local.IndexOf("Launch plan mission", StringComparison.Ordinal);
                int commit = local.IndexOf(PromptTemplateService.CommitInstructionsPreambleDefault.Trim(), StringComparison.Ordinal);
                int contract = local.IndexOf("\n\nOutput contract, repeated: ", StringComparison.Ordinal);
                AssertTrue(title >= 0, "the mission");
                AssertTrue(commit > title, "the commit guidance after it");
                AssertTrue(contract > commit, "the repeated contract last");

                await scenario.LinkHarborAsync().ConfigureAwait(false);
                await scenario.LaunchAsync(true).ConfigureAwait(false);
                AssertEqual(local, scenario.HarborLaunches[0].Prompt, "the same instructions");
            }));

            cases.Add(CaseAsync("refused_login_leaves_the_policy_note", "A login on another host refuses the launch after the permission note is in the mission log", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                using Scenario scenario = new Scenario(testDb, AgentRuntimeEnum.ClaudeCode);
                scenario.Login = NewLogin("hbr_elsewhere");
                await AssertThrowsAsync<RuntimeLoginUnavailableException>(() => scenario.LaunchAsync(false)).ConfigureAwait(false);
                AssertEqual(0, scenario.Capture.Count, "nothing started");
                AssertNotNull(CliPermissionPolicyResolver.FindMissionLogNote(File.ReadAllText(scenario.MissionLog)), "the note");
            }));

            cases.Add(CaseAsync("dock_without_worktree_is_refused", "A dock without a worktree path starts nothing", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                using Scenario scenario = new Scenario(testDb, AgentRuntimeEnum.ClaudeCode);
                scenario.Dock.WorktreePath = null;
                await AssertThrowsAsync<InvalidOperationException>(() => scenario.LaunchAsync(false)).ConfigureAwait(false);
                AssertEqual(0, scenario.Capture.Count, "nothing started");
            }));

            cases.Add(CaseAsync("plan_text_hides_values", "The plan's text names each variable and why it is there, and shows no value, token, prompt or captain option", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                using Scenario scenario = new Scenario(testDb, AgentRuntimeEnum.ClaudeCode);
                scenario.Login = NewLogin(null);
                scenario.Login.ApiKeyInput = "key-secret";
                scenario.Captain.RuntimeOptionsJson = "{\"note\":\"option-secret\"}";
                AgentLaunchPlan plan = await scenario.PlanAsync("prompt-secret").ConfigureAwait(false);
                string text = plan.ToString();
                AssertTrue(plan.Environment.Entries.Count >= 3, "the plan has variables to hide");
                foreach (AgentLaunchEnvironmentEntry entry in plan.Environment.Entries)
                {
                    AssertContains(entry.Name + "=[redacted] (" + entry.Reason + ")", text, "the variable and its reason");
                    if (entry.Value.Length > 1) AssertFalse(text.Contains(entry.Value, StringComparison.Ordinal), "the value of " + entry.Name);
                }
                AssertFalse(text.Contains(plan.Mcp.SessionToken!, StringComparison.Ordinal), "the MCP token");
                AssertFalse(text.Contains("-secret", StringComparison.Ordinal), "the prompt, the login's key or the captain's options");
                AssertContains("login rlg_launch_plan (ConfigDirectory)", text, "the login");
            }));

            cases.Add(CaseAsync("tool_servers_of_the_employee", "A run is planned with the tool servers granted to its employee, its prompt names them as untrusted, and the run is recorded; a Harbor is not given them yet", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                using Scenario scenario = new Scenario(testDb, AgentRuntimeEnum.ClaudeCode);
                ToolServerService tools = new ToolServerService(testDb.Driver, scenario.Settings, null, null, null);
                Employee employee = await testDb.Driver.Employees.CreateAsync(new Employee("Scout", "employee.scout") { TenantId = Constants.DefaultTenantId }).ConfigureAwait(false);
                ToolServer server = await tools.CreateAsync(TestPeople.Elevated(), Constants.DefaultTenantId, new ToolServerRequest { Name = "docs", Transport = ToolServerTransportEnum.Stdio, Command = "docs-mcp", EffectClass = ToolServerEffectClassEnum.ReadOnly }).ConfigureAwait(false);
                await tools.GrantAsync(employee, server, null).ConfigureAwait(false);
                scenario.Mission.EmployeeId = employee.Id;
                await scenario.LaunchAsync(false).ConfigureAwait(false);
                AssertContains("- docs (ReadOnly)", scenario.Capture.Prompt, "the prompt names it");
                AgentLaunchPlan plan = await scenario.PlanAsync("Do it.").ConfigureAwait(false);
                AssertEqual("docs-mcp", plan!.ToolServers.Single().Command, "the plan carries it to the runtime");
                AssertContains("tool servers: docs (ReadOnly)", File.ReadAllText(scenario.MissionLog), "the log");
                List<ArmadaEvent> read = await testDb.Driver.Events.EnumerateByTypeAsync(Armada.Core.Services.Untrusted.UntrustedInputRecorder.EventType, 10).ConfigureAwait(false);
                AssertTrue(read.Count > 0 && read.All(e => e.MissionId == scenario.Mission.Id && e.Payload?.Contains("tool_servers", StringComparison.Ordinal) == true), "recorded as having untrusted input");

                await scenario.LinkHarborAsync().ConfigureAwait(false);
                await scenario.LaunchAsync(true).ConfigureAwait(false);
                AssertFalse(scenario.HarborLaunches[0].Prompt!.Contains("- docs (ReadOnly)", StringComparison.Ordinal), "nothing promised that a Harbor run lacks");
            }));

            cases.Add(Case("variable_has_one_owner", "A variable cannot be added to a launch twice", TestTags.Negative, () =>
            {
                AgentLaunchEnvironment environment = new AgentLaunchEnvironment();
                AssertNull(environment.ToDictionary(), "nothing to hand over");
                environment.Add("ARMADA_TEST", "1", "a test");
                AssertThrows<ArgumentException>(() => environment.Add("ARMADA_TEST", "2", "another"));
                AssertEqual("1", environment.ToDictionary()!["ARMADA_TEST"], "the first value stays");
            }));

            return new TestSuiteDescriptor(
                suiteId: SuiteId,
                displayName: "What a mission's captain process is launched with (AG-1.18)",
                cases: cases);
        }

        #endregion

        #region Private-Methods

        private static async Task<RunToken> ReadRunTokenAsync(DatabaseDriver db, string value)
        {
            string hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
            RunToken? row = await db.RunTokens.ReadByHashAsync(hash).ConfigureAwait(false);
            AssertNotNull(row, "the token is stored by its hash");
            return row!;
        }

        private static TestCaseDescriptor LocalCase(string caseId, string displayName, AgentRuntimeEnum runtime, Action<Scenario>? arrange)
        {
            return CaseAsync(caseId, displayName, TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                using Scenario scenario = new Scenario(testDb, runtime);
                arrange?.Invoke(scenario);
                await scenario.LaunchAsync(false).ConfigureAwait(false);
                AssertEqual(1, scenario.Capture.Count, "one local launch");
                Check(caseId, scenario.Normalize(scenario.Capture.Last));
            });
        }

        private static TestCaseDescriptor HarborCase(string caseId, string displayName, AgentRuntimeEnum runtime, Action<Scenario>? arrange)
        {
            return CaseAsync(caseId, displayName, TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                using Scenario scenario = new Scenario(testDb, runtime);
                arrange?.Invoke(scenario);
                await scenario.LinkHarborAsync().ConfigureAwait(false);
                await scenario.LaunchAsync(true).ConfigureAwait(false);
                AssertEqual(0, scenario.Capture.Count, "nothing ran on the Admiral host");
                AssertEqual(1, scenario.HarborLaunches.Count, "one Harbor launch");
                HarborLaunchRequest request = scenario.HarborLaunches[0];
                AssertFalse(String.IsNullOrEmpty(request.Prompt), "the instructions are sent");
                Check(caseId, scenario.Normalize(DescribeRequest(request)));
            });
        }

        // The request with unset fields left out. The job id is random and the prompt has its own case.
        private static string DescribeRequest(HarborLaunchRequest request)
        {
            HarborLaunchRequest copy = (HarborLaunchRequest)HarborProtocol.Deserialize(HarborProtocol.Serialize(request))!;
            copy.JobId = "<job>";
            copy.Prompt = "<prompt>";
            return JsonSerializer.Serialize(copy, _RequestJson);
        }

        private static void Check(string caseId, string actual)
        {
            AssertEqual(LaunchPlanExpectations.For(caseId), actual, caseId);
        }

        private static RuntimeLogin NewLogin(string? harborId)
        {
            return new RuntimeLogin
            {
                Id = "rlg_launch_plan",
                Name = "launch-plan",
                Runtime = harborId == HarborId ? AgentRuntimeEnum.Codex : AgentRuntimeEnum.ClaudeCode,
                HarborId = harborId,
                Mode = RuntimeLoginModeEnum.ConfigDirectory,
                ConfigDirectory = "/srv/logins/launch-plan"
            };
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Action body)
        {
            return CaseAsync(caseId, displayName, tag, () =>
            {
                body();
                return Task.CompletedTask;
            });
        }

        private static TestCaseDescriptor CaseAsync(string caseId, string displayName, string tag, Func<Task> body)
        {
            return new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: caseId,
                displayName: displayName,
                executeAsync: (CancellationToken ct) => body(),
                tags: new List<string> { tag });
        }

        #endregion

        #region Nested-Types

        private sealed class FixedLoginResolver : IRuntimeLoginResolver
        {
            private readonly Func<RuntimeLogin?> _Login;

            public FixedLoginResolver(Func<RuntimeLogin?> login)
            {
                _Login = login;
            }

            public Task<RuntimeLogin?> ResolveAsync(Captain captain, CancellationToken token = default)
            {
                return Task.FromResult(_Login());
            }
        }

        /// <summary>
        /// A mission, its vessel, voyage, captain and dock, with a lifecycle handler whose runtimes record their launch and
        /// a Harbor that records the requests it is sent.
        /// </summary>
        private sealed class Scenario : IDisposable
        {
            public ArmadaSettings Settings { get; } = new ArmadaSettings();

            public LaunchCapture Capture { get; } = new LaunchCapture();

            public bool HandsOutRunTokens { get; set; } = true;

            public Vessel Vessel { get; } = new Vessel("launch-plan-vessel", "https://github.com/test/repo.git") { TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId };

            public Voyage Voyage { get; } = new Voyage("Launch plan voyage") { TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId };

            public Captain Captain { get; }

            public Mission Mission { get; } = new Mission("Launch plan mission", "Describe the launch") { TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId, BranchName = "armada/launch-plan" };

            public Dock Dock { get; }

            public RuntimeLogin? Login { get; set; } = null;

            public string EmployeeName { get; set; } = "Worker";

            public List<HarborLaunchRequest> HarborLaunches { get; } = new List<HarborLaunchRequest>();

            public string MissionLog => Path.Combine(Settings.LogDirectory, "missions", Mission.Id + ".log");

            private readonly TestDatabase _Db;
            private readonly string _Root = TestTemp.NewDirectory("launch_plan");
            private readonly string _Worktree;
            private readonly HarborConnectionManager _Harbors;
            private readonly AgentLifecycleHandler _Handler;
            private readonly ModelEndpoint _Endpoint = new ModelEndpoint { Name = "launch-plan-endpoint", Kind = ModelEndpointKindEnum.Inference, Provider = ModelProviderEnum.OpenAICompatible, BaseUrl = "http://localhost:1", Model = "endpoint-model" };
            private bool _Stored = false;

            public Scenario(TestDatabase db, AgentRuntimeEnum runtime)
            {
                _Db = db;
                _Worktree = Path.Combine(_Root, "worktree");
                Directory.CreateDirectory(_Worktree);
                Settings.LogDirectory = Path.Combine(_Root, "logs");
                Settings.DocksDirectory = Path.Combine(_Root, "docks");
                Settings.ReposDirectory = Path.Combine(_Root, "repos");
                Captain = new Captain("launch-plan-captain", runtime) { TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId, Model = "captain-model" };
                Dock = new Dock { BranchName = "armada/launch-plan", WorktreePath = _Worktree };

                LoggingModule logging = new LoggingModule();
                logging.Settings.EnableConsole = false;
                AgentRuntimeFactory factory = new AgentRuntimeFactory(logging);
                Capture.ReplaceRuntimes(factory, logging);
                factory.LoginResolver = new FixedLoginResolver(() => Login);
                _Harbors = new HarborConnectionManager(new HarborService(db.Driver, logging), logging, null);
                DirCreatingGitService git = new DirCreatingGitService();
                IDockService docks = new DockService(logging, db.Driver, Settings, git);
                CaptainService captains = new CaptainService(logging, db.Driver, Settings, git, docks);
                MissionService missions = new MissionService(logging, db.Driver, Settings, docks, captains, git: git);
                AdmiralService admiral = new AdmiralService(logging, db.Driver, Settings, captains, missions, new VoyageService(logging, db.Driver), docks);
                _Handler = new AgentLifecycleHandler(logging, db.Driver, Settings, factory, admiral, new MessageTemplateService(logging), null, null,
                    (eventType, message, entityType, entityId, captainId, missionId, vesselId, voyageId) => Task.CompletedTask);
                _Handler.SetRunTokenService(new RunTokenService(db.Driver, logging));
                _Handler.SetEndpointResolver(id => id == _Endpoint.Id ? _Endpoint : null);
                _Handler.SetCliPermissionService(new CliPermissionService(db.Driver, Settings, logging));
            }

            public async Task LinkHarborAsync()
            {
                HarborSendDelegate send = async (message, token) =>
                {
                    if (message is HarborGitRequest git)
                        await _Harbors.OnMessageAsync(HarborId, new HarborGitResult { RequestId = git.RequestId, ExitCode = 0 }, token).ConfigureAwait(false);
                    if (message is HarborLaunchRequest launch)
                    {
                        HarborLaunches.Add(launch);
                        await _Harbors.OnMessageAsync(HarborId, new HarborStarted { JobId = launch.JobId, ProcessId = 7001 }, token).ConfigureAwait(false);
                    }
                };

                List<HarborCapability> capabilities = Enum.GetNames<AgentRuntimeEnum>().Select(name => new HarborCapability { Name = name, Available = true }).ToList();
                capabilities.Add(new HarborCapability { Name = HarborCapabilityFlags.RuntimeLogins, Available = true });
                capabilities.Add(new HarborCapability { Name = HarborProtocol.CliPermissionPromptCapability, Available = true, Detail = "ClaudeCode" });
                HarborHandshake handshake = new HarborHandshake { HarborId = HarborId, Name = HarborId, ProtocolVersion = HarborProtocol.Version, MaxConcurrentJobs = 4, Capabilities = capabilities };
                HarborHandshakeAck ack = await _Harbors.OnHandshakeAsync(handshake, null, Constants.DefaultUserId, send).ConfigureAwait(false);
                AssertTrue(ack.Accepted, "the Harbor linked");
            }

            public async Task LaunchAsync(bool onHarbor)
            {
                if (!HandsOutRunTokens) _Handler.SetRunTokenService(null);
                if (!_Stored)
                {
                    _Stored = true;
                    Mission.EmployeeName = EmployeeName;
                    await _Db.Driver.Vessels.CreateAsync(Vessel).ConfigureAwait(false);
                    await _Db.Driver.Voyages.CreateAsync(Voyage).ConfigureAwait(false);
                    if (Captain.Runtime == AgentRuntimeEnum.ApiEndpoint)
                    {
                        _Endpoint.TenantId = Constants.DefaultTenantId;
                        await _Db.Driver.ModelEndpoints.CreateAsync(_Endpoint).ConfigureAwait(false);
                        Captain.ModelEndpointId = _Endpoint.Id;
                    }
                    await _Db.Driver.Captains.CreateAsync(Captain).ConfigureAwait(false);
                    Mission.VesselId = Vessel.Id;
                    Mission.VoyageId = Voyage.Id;
                    await _Db.Driver.Missions.CreateAsync(Mission).ConfigureAwait(false);
                }

                _Handler.SetHarborConnections(onHarbor ? _Harbors : null);
                await _Handler.HandleLaunchAgentAsync(Captain, Mission, Dock).ConfigureAwait(false);
            }

            public Task<AgentLaunchPlan> PlanAsync(string instructions)
            {
                LoggingModule logging = new LoggingModule();
                logging.Settings.EnableConsole = false;
                return _Handler.LaunchPlanner.PlanAsync(new AgentLaunchContext
                {
                    Runtime = new ClaudeCodeRuntime(logging),
                    Captain = Captain,
                    Mission = Mission,
                    Dock = Dock,
                    Vessel = Vessel,
                    Instructions = instructions,
                    LogFilePath = MissionLog,
                    FinalMessageFilePath = Path.Combine(Settings.LogDirectory, "final.txt")
                });
            }

            public string Normalize(string text)
            {
                string? token = Capture.McpSessionToken ?? Capture.Environment.GetValueOrDefault("ARMADA_MCP_TOKEN") ?? HarborLaunches.FirstOrDefault()?.McpSessionToken;
                if (!String.IsNullOrEmpty(token)) text = text.Replace(token, "<token>", StringComparison.Ordinal);
                return text
                    .Replace(_Root, "<root>", StringComparison.Ordinal)
                    .Replace(JsonEncodedText.Encode(_Root).ToString(), "<root>", StringComparison.Ordinal)
                    .Replace(Mission.Id, "<mission>", StringComparison.Ordinal)
                    .Replace(Captain.Id, "<captain>", StringComparison.Ordinal)
                    .Replace(Vessel.Id, "<vessel>", StringComparison.Ordinal)
                    .Replace(Voyage.Id, "<voyage>", StringComparison.Ordinal)
                    .Replace(_Endpoint.Id, "<endpoint>", StringComparison.Ordinal)
                    .Replace("<root>\\logs\\missions\\", "<root>/logs/missions/", StringComparison.Ordinal)
                    .Replace("<root>\\logs\\final-messages\\", "<root>/logs/final-messages/", StringComparison.Ordinal)
                    .Replace("<root>\\worktree", "<root>/worktree", StringComparison.Ordinal)
                    .Replace("<root>\\\\worktree", "<root>/worktree", StringComparison.Ordinal)
                    .Trim();
            }

            public void Dispose()
            {
                TestTemp.TryDelete(_Root);
            }
        }

        #endregion
    }
}
