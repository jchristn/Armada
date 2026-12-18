namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Ask;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using Armada.Runtimes;
    using Armada.Server;
    using Armada.Server.Ask;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Interactive captain launches (Ask Armada turns, direct captain chat, planning sessions) route through the same
    /// Harbor selection as missions. With an eligible Harbor connected the captain's CLI runs on the Harbor (a real
    /// in-process Harbor link and job runner driving shim CLIs), in a Harbor scratch directory, with the turn's MCP token,
    /// and its reply streams back; the Admiral-host runtime is never started. With requireHarborForLaunch on and no
    /// Harbor, or with the CLI missing on the Admiral host or on the Harbor, the turn fails with a typed error instead
    /// of the raw process-start exception. Stopping a turn kills the process on the Harbor.
    /// </summary>
    public sealed class HarborInteractiveLaunchSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.HarborInteractiveLaunch";
        private const string McpUrl = "http://127.0.0.1:59999/mcp";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("endpoint_restrictions_require_capable_harbor", "Restricted API captains exclude old Harbors that cannot enforce inference policy", TestTags.Positive, async () =>
            {
                using Scenario s = await Scenario.CreateAsync().ConfigureAwait(false);
                HarborHandshake handshake = new HarborHandshake { HarborId = "hbr_api_policy", Name = "API Harbor", ProtocolVersion = HarborProtocol.Version, MaxConcurrentJobs = 2,
                    Capabilities = new List<HarborCapability> { new HarborCapability { Name = "ApiEndpoint", Available = true } } };
                await s.Manager.OnHandshakeAsync(handshake, Constants.DefaultTenantId, "usr_ask", (message, token) => Task.CompletedTask).ConfigureAwait(false);
                ModelEndpoint endpoint = new ModelEndpoint { InferenceOptions = new InferenceOptions { ReadOnlyTools = true } };
                Captain captain = new Captain("api-policy") { Runtime = AgentRuntimeEnum.ApiEndpoint, ModelEndpointId = endpoint.Id };
                CaptainLaunchRouter router = new CaptainLaunchRouter(s.Settings, new AgentRuntimeFactory(s.Logging), s.Manager, id => endpoint, s.Logging);
                CaptainLaunchContext context = new CaptainLaunchContext(captain, "pipeline policy") { TenantId = Constants.DefaultTenantId, UserId = "usr_ask" };
                AssertNull((await router.DecideAsync(context).ConfigureAwait(false)).HarborId, "An old Harbor must not silently bypass restrictions.");
                handshake.Capabilities.Add(new HarborCapability { Name = HarborProtocol.InferencePolicyCapability, Available = true });
                await s.Manager.OnHandshakeAsync(handshake, Constants.DefaultTenantId, "usr_ask", (message, token) => Task.CompletedTask).ConfigureAwait(false);
                AssertEqual("hbr_api_policy", (await router.DecideAsync(context).ConfigureAwait(false)).HarborId, "Updated Harbor may execute the restricted endpoint.");
            }));

            cases.Add(CaseAsync("endpoint_context_window_requires_capable_harbor", "An endpoint with a context window excludes Harbors that would ignore it", TestTags.Negative, async () =>
            {
                using Scenario s = await Scenario.CreateAsync().ConfigureAwait(false);
                HarborHandshake handshake = new HarborHandshake { HarborId = "hbr_api_context", Name = "API Harbor", ProtocolVersion = HarborProtocol.Version, MaxConcurrentJobs = 2,
                    Capabilities = new List<HarborCapability> { new HarborCapability { Name = "ApiEndpoint", Available = true }, new HarborCapability { Name = HarborProtocol.InferencePolicyCapability, Available = true } } };
                await s.Manager.OnHandshakeAsync(handshake, Constants.DefaultTenantId, "usr_ask", (message, token) => Task.CompletedTask).ConfigureAwait(false);
                ModelEndpoint endpoint = new ModelEndpoint { InferenceOptions = new InferenceOptions { ContextLength = 16384 } };
                Captain captain = new Captain("api-context") { Runtime = AgentRuntimeEnum.ApiEndpoint, ModelEndpointId = endpoint.Id };
                CaptainLaunchRouter router = new CaptainLaunchRouter(s.Settings, new AgentRuntimeFactory(s.Logging), s.Manager, id => endpoint, s.Logging);
                CaptainLaunchContext context = new CaptainLaunchContext(captain, "pipeline context") { TenantId = Constants.DefaultTenantId, UserId = "usr_ask" };
                AssertNull((await router.DecideAsync(context).ConfigureAwait(false)).HarborId, "A Harbor that predates the context window must not run it and ignore it.");
                handshake.Capabilities.Add(new HarborCapability { Name = HarborProtocol.InferenceContextCapability, Available = true });
                await s.Manager.OnHandshakeAsync(handshake, Constants.DefaultTenantId, "usr_ask", (message, token) => Task.CompletedTask).ConfigureAwait(false);
                AssertEqual("hbr_api_context", (await router.DecideAsync(context).ConfigureAwait(false)).HarborId, "An updated Harbor may run it.");
            }));

            cases.Add(CaseAsync("endpoint_streaming_requires_capable_harbor", "An endpoint that streams or sets a first-response deadline excludes Harbors that would make blocking calls", TestTags.Negative, async () =>
            {
                foreach (InferenceOptions options in new[] { new InferenceOptions { Streaming = true }, new InferenceOptions { FirstResponseTimeoutMs = 300000 } })
                {
                    using Scenario s = await Scenario.CreateAsync().ConfigureAwait(false);
                    HarborHandshake handshake = new HarborHandshake { HarborId = "hbr_api_stream", Name = "API Harbor", ProtocolVersion = HarborProtocol.Version, MaxConcurrentJobs = 2,
                        Capabilities = new List<HarborCapability> { new HarborCapability { Name = "ApiEndpoint", Available = true }, new HarborCapability { Name = HarborProtocol.InferencePolicyCapability, Available = true }, new HarborCapability { Name = HarborProtocol.InferenceContextCapability, Available = true } } };
                    await s.Manager.OnHandshakeAsync(handshake, Constants.DefaultTenantId, "usr_ask", (message, token) => Task.CompletedTask).ConfigureAwait(false);
                    ModelEndpoint endpoint = new ModelEndpoint { InferenceOptions = options };
                    Captain captain = new Captain("api-stream") { Runtime = AgentRuntimeEnum.ApiEndpoint, ModelEndpointId = endpoint.Id };
                    CaptainLaunchRouter router = new CaptainLaunchRouter(s.Settings, new AgentRuntimeFactory(s.Logging), s.Manager, id => endpoint, s.Logging);
                    CaptainLaunchContext context = new CaptainLaunchContext(captain, "pipeline streaming") { TenantId = Constants.DefaultTenantId, UserId = "usr_ask" };
                    AssertNull((await router.DecideAsync(context).ConfigureAwait(false)).HarborId, "A Harbor that predates streaming must not run the endpoint with blocking calls.");
                    handshake.Capabilities.Add(new HarborCapability { Name = HarborProtocol.InferenceStreamingCapability, Available = true });
                    await s.Manager.OnHandshakeAsync(handshake, Constants.DefaultTenantId, "usr_ask", (message, token) => Task.CompletedTask).ConfigureAwait(false);
                    AssertEqual("hbr_api_stream", (await router.DecideAsync(context).ConfigureAwait(false)).HarborId, "An updated Harbor may run it.");
                }
            }));

            cases.Add(CaseAsync("endpoint_requires_harbor_refuses_local_fallback", "Endpoint-specific Harbor requirement applies to pipeline decisions and interactive launches", TestTags.Negative, async () =>
            {
                using Scenario s = await Scenario.CreateAsync().ConfigureAwait(false);
                ModelEndpoint endpoint = new ModelEndpoint { InferenceOptions = new InferenceOptions { RequireHarbor = true } };
                Captain captain = new Captain("api-required") { Runtime = AgentRuntimeEnum.ApiEndpoint, ModelEndpointId = endpoint.Id };
                CaptainLaunchRouter router = new CaptainLaunchRouter(s.Settings, new AgentRuntimeFactory(s.Logging), s.Manager, id => endpoint, s.Logging);
                CaptainLaunchContext context = new CaptainLaunchContext { Captain = captain, TenantId = Constants.DefaultTenantId, UserId = "usr_ask" };
                CaptainLaunchDecision decision = await router.DecideAsync(context).ConfigureAwait(false);
                AssertTrue(decision.HarborRequired, "Pipeline decision must enforce the endpoint requirement.");
                AssertNull(decision.HarborId, "No Harbor is connected.");
                bool refused = false;
                try { await router.SelectAsync(context).ConfigureAwait(false); } catch (HarborLaunchUnavailableException) { refused = true; }
                AssertTrue(refused, "Interactive launch must also refuse local fallback.");
                endpoint.InferenceOptions.RequireHarbor = false;
                AssertFalse((await router.DecideAsync(context).ConfigureAwait(false)).HarborRequired, "Default policy retains local fallback.");
                s.Settings.HostedMode = true;
                await AssertThrowsAsync<HarborLaunchUnavailableException>(() => router.SelectAsync(context), "A hosted Admiral runs no executive itself, API endpoints included.").ConfigureAwait(false);
            }));

            cases.Add(CaseAsync("ask_turn_runs_on_connected_harbor", "An Ask turn with an eligible Harbor connected runs the CLI on the Harbor and streams its reply back", TestTags.Positive, async () =>
            {
                using Scenario s = await Scenario.CreateAsync().ConfigureAwait(false);
                using InProcessHarbor harbor = await s.ConnectHarborAsync("hbr_ask_ok", Constants.DefaultTenantId, "usr_ask").ConfigureAwait(false);
                AuthContext owner = AuthContext.Authenticated(Constants.DefaultTenantId, "usr_ask", false, true, "Test");
                Captain captain = await s.CreateCaptainAsync("ask-harbor", AgentRuntimeEnum.ClaudeCode).ConfigureAwait(false);
                Conversation thread = await s.Threads.CreateConversationAsync(owner, new ConversationCreateRequest { CaptainId = captain.Id }).ConfigureAwait(false);

                AskTurnStart start = await s.Turns.SendMessageAsync(owner, thread.Id, new ConversationMessageSendRequest { Content = "Which voyages are running?" }).ConfigureAwait(false);
                AssertEqual(202, start.StatusCode);
                await s.WaitForTurnEndAsync(thread.Id).ConfigureAwait(false);

                ConversationMessagePage page = (await s.Threads.EnumerateMessagesAsync(owner, thread.Id, null).ConfigureAwait(false))!;
                ConversationMessage reply = page.Messages.Last();
                AssertEqual(ConversationMessageRoleEnum.Assistant, reply.Role, "the turn produced an assistant reply: " + reply.ContentText);
                AssertEqual("Hello from the Harbor", reply.ContentText);
                AssertTrue(s.EventsFor("usr_ask", "conversation.chunk").Count >= 2, "the reply streamed in chunks over the link");
                AssertTurnTelemetryFromClaudeShim(reply, "on the Harbor");

                AssertEqual(0, s.LocalLaunches, "the Admiral-host runtime was never created");
                AssertEqual(String.Empty, ChatShimCli.ReadRecord(s.LocalRecord, "cwd.txt"), "nothing ran on the Admiral host");

                List<HarborLaunchRequest> launches = harbor.Runner.LaunchSnapshot();
                AssertEqual(1, launches.Count, "one launch on the Harbor");
                AssertTrue(launches[0].ScratchWorkingDirectory, "the launch may use a Harbor scratch directory");
                AssertEqual(String.Empty, launches[0].WorkingDirectory, "no Admiral-host path is sent");
                AssertTrue(launches[0].StreamJsonOutput, "Claude Code streams JSON on the Harbor");
                AssertNotNull(launches[0].McpSessionToken, "the conversation-scoped MCP token travels with the launch");

                string cwd = ChatShimCli.ReadRecord(s.HarborRecord, "cwd.txt");
                AssertContains(Path.GetFileName(harbor.ScratchRoot), cwd, "the CLI ran in the Harbor's scratch area");
                AssertFalse(cwd.Contains("armada-chat-", StringComparison.Ordinal), "not in the Admiral's chat directory");
                AssertContains(launches[0].McpSessionToken!, ChatShimCli.ReadRecord(s.HarborRecord, "token.txt"), "the CLI received the turn's MCP token");
                AssertContains("--strict-mcp-config", ChatShimCli.ReadRecord(s.HarborRecord, "args.txt"), "the MCP connection is bound to the advertised URL");
                AssertContains("Which voyages are running?", ChatShimCli.ReadRecord(s.HarborRecord, "prompt.txt"), "the prompt reached the CLI on stdin");

                bool cleaned = await WaitUntilAsync(() => !Directory.Exists(Path.Combine(harbor.ScratchRoot, "scratch")) || Directory.GetDirectories(Path.Combine(harbor.ScratchRoot, "scratch")).Length == 0).ConfigureAwait(false);
                AssertTrue(cleaned, "the Harbor removed the scratch directory when the job ended");
            }));

            cases.Add(CaseAsync("ask_turn_without_harbor_runs_locally", "With requireHarborForLaunch off and no Harbor connected, an Ask turn still runs on the Admiral host", TestTags.Positive, async () =>
            {
                using Scenario s = await Scenario.CreateAsync().ConfigureAwait(false);
                AuthContext owner = AuthContext.Authenticated(Constants.DefaultTenantId, "usr_local", false, true, "Test");
                Captain captain = await s.CreateCaptainAsync("ask-local", AgentRuntimeEnum.ClaudeCode).ConfigureAwait(false);
                Conversation thread = await s.Threads.CreateConversationAsync(owner, new ConversationCreateRequest { CaptainId = captain.Id }).ConfigureAwait(false);

                await s.Turns.SendMessageAsync(owner, thread.Id, new ConversationMessageSendRequest { Content = "Status?" }).ConfigureAwait(false);
                await s.WaitForTurnEndAsync(thread.Id).ConfigureAwait(false);

                ConversationMessagePage page = (await s.Threads.EnumerateMessagesAsync(owner, thread.Id, null).ConfigureAwait(false))!;
                AssertEqual("Hello from the Admiral", page.Messages.Last().ContentText);
                AssertEqual(1, s.LocalLaunches, "ran on the Admiral host");
                AssertTurnTelemetryFromClaudeShim(page.Messages.Last(), "on the Admiral host");
            }));

            cases.Add(CaseAsync("require_harbor_without_harbor_fails_typed", "With requireHarborForLaunch on and no eligible Harbor, a chat turn fails with HarborRequired instead of starting a local process", TestTags.Negative, async () =>
            {
                using Scenario s = await Scenario.CreateAsync().ConfigureAwait(false);
                s.Settings.RequireHarborForLaunch = true;
                Captain captain = await s.CreateCaptainAsync("policy-none", AgentRuntimeEnum.ClaudeCode).ConfigureAwait(false);

                CaptainChatTurnResult none = await s.Chat.RunTurnAsync(s.TurnOptions(captain, "usr_policy")).ConfigureAwait(false);
                AssertFalse(none.Response.Success, "the turn failed");
                AssertEqual(CaptainChatErrorCodeEnum.HarborRequired, none.Response.ErrorCode);
                AssertContains("No Harbor is connected to run this captain", none.Response.Error ?? String.Empty);

                // A Harbor owned by someone else does not count either.
                using InProcessHarbor other = await s.ConnectHarborAsync("hbr_policy_other", Constants.DefaultTenantId, "usr_someone_else").ConfigureAwait(false);
                CaptainChatTurnResult foreign = await s.Chat.RunTurnAsync(s.TurnOptions(captain, "usr_policy")).ConfigureAwait(false);
                AssertEqual(CaptainChatErrorCodeEnum.HarborRequired, foreign.Response.ErrorCode, "another user's Harbor is not eligible");
                AssertEqual(0, other.Runner.LaunchSnapshot().Count, "nothing was sent to another user's Harbor");
                AssertEqual(0, s.LocalLaunches, "nothing started on the Admiral host");
            }));

            cases.Add(CaseAsync("local_missing_cli_fails_typed", "A chat turn on the Admiral host whose CLI is missing fails with RuntimeNotInstalled and suggests a Harbor", TestTags.Negative, async () =>
            {
                using Scenario s = await Scenario.CreateAsync().ConfigureAwait(false);
                s.LocalExecutable = Path.Combine(s.Root, "not-installed", "claude-missing");
                Captain captain = await s.CreateCaptainAsync("missing-cli", AgentRuntimeEnum.ClaudeCode).ConfigureAwait(false);

                CaptainChatTurnResult result = await s.Chat.RunTurnAsync(s.TurnOptions(captain, "usr_missing")).ConfigureAwait(false);
                AssertFalse(result.Response.Success, "the turn failed");
                AssertEqual(CaptainChatErrorCodeEnum.RuntimeNotInstalled, result.Response.ErrorCode);
                string error = result.Response.Error ?? String.Empty;
                AssertContains("not installed on the Admiral host", error);
                AssertContains("Harbor", error, "suggests connecting a Harbor");
                AssertFalse(error.Contains("An error occurred trying to start process", StringComparison.Ordinal), "not the raw .NET exception text");
            }));

            cases.Add(CaseAsync("captain_process_gets_its_turns_trace", "The captain process of a turn gets the turn's root span as TRACEPARENT, on the Admiral host and on a Harbor", TestTags.Positive, async () =>
            {
                using ActivityListener listener = new ActivityListener
                {
                    ShouldListenTo = source => source.Name == ArmadaMetrics.MeterName,
                    Sample = (ref ActivityCreationOptions<ActivityContext> options) => ActivitySamplingResult.AllDataAndRecorded
                };
                ActivitySource.AddActivityListener(listener);
                foreach (bool onHarbor in new[] { false, true })
                {
                    using Scenario s = await Scenario.CreateAsync().ConfigureAwait(false);
                    string record = Path.Combine(s.Root, "environment");
                    string echo = EnvironmentEchoHarness.Write(Path.Combine(s.Root, "echo"), "claude", record);
                    s.LocalExecutable = echo;
                    s.HarborExecutable = echo;
                    using InProcessHarbor? harbor = onHarbor ? await s.ConnectHarborAsync("hbr_trace", Constants.DefaultTenantId, Constants.DefaultUserId).ConfigureAwait(false) : null;
                    Captain captain = await s.CreateCaptainAsync("trace", AgentRuntimeEnum.ClaudeCode).ConfigureAwait(false);
                    Turn turn = await RunTokenFixture.StartTurnAsync(s.Db.Driver, Constants.DefaultTenantId, Constants.DefaultUserId, "conversation").ConfigureAwait(false);
                    string span = TurnTelemetry.Find(turn.Id)!.Id!;
                    CaptainChatTurnOptions options = s.TurnOptions(captain, Constants.DefaultUserId);
                    options.McpSessionToken = (await new RunTokenService(s.Db.Driver, s.Logging).MintForTurnAsync(turn, TimeSpan.FromMinutes(5)).ConfigureAwait(false)).Value;
                    await s.Chat.RunTurnAsync(options).ConfigureAwait(false);
                    AssertEqual(onHarbor ? 0 : 1, s.LocalLaunches, "where it ran");
                    AssertEqual(span, (await EnvironmentEchoHarness.ReadAsync(record).ConfigureAwait(false)).Get(TurnTelemetry.TraceParentVariable), onHarbor ? "on the Harbor" : "on the Admiral host");
                }
            }));

            cases.Add(CaseAsync("login_decides_the_harbor", "A captain with a runtime login runs on that login's Harbor and on no other", TestTags.Positive, async () =>
            {
                using Scenario s = await Scenario.CreateAsync().ConfigureAwait(false);
                using InProcessHarbor first = await s.ConnectHarborAsync("hbr_first", Constants.DefaultTenantId, "usr_login").ConfigureAwait(false);
                Captain captain = new Captain("executive", AgentRuntimeEnum.ClaudeCode) { TenantId = Constants.DefaultTenantId, LoginId = "rlg_executive", UsageCaptureHarborId = "hbr_second" };
                CaptainLaunchContext context = new CaptainLaunchContext(captain, "test") { TenantId = Constants.DefaultTenantId };
                CaptainLaunchDecision away = await s.Router.DecideAsync(context).ConfigureAwait(false);
                AssertNull(away.HarborId, "its Harbor is away");
                AssertContains("runtime login", away.Reason ?? "", "says why");

                using InProcessHarbor second = await s.ConnectHarborAsync("hbr_second", Constants.DefaultTenantId, "usr_login").ConfigureAwait(false);
                AssertEqual("hbr_second", (await s.Router.DecideAsync(context).ConfigureAwait(false)).HarborId, "its Harbor is back");
                List<Armada.Core.Services.Containment.ContainmentHarbor> hosts = s.Manager.ReadHosts();
                AssertEqual(2, hosts.Count, "both Harbors");
                AssertTrue(hosts.All(h => h.Host != null && h.Host.Account == Environment.UserName), "each says which account it runs under");
            }));

            cases.Add(CaseAsync("harbor_missing_cli_fails_fast_with_harbor_reason", "A Harbor whose CLI is missing fails the turn at once with the Harbor's reason", TestTags.Negative, async () =>
            {
                using Scenario s = await Scenario.CreateAsync().ConfigureAwait(false);
                s.HarborExecutable = Path.Combine(s.Root, "not-installed", "claude-missing");
                using InProcessHarbor harbor = await s.ConnectHarborAsync("hbr_missing_cli", Constants.DefaultTenantId, "usr_hmissing").ConfigureAwait(false);
                Captain captain = await s.CreateCaptainAsync("harbor-missing-cli", AgentRuntimeEnum.ClaudeCode).ConfigureAwait(false);

                Stopwatch elapsed = Stopwatch.StartNew();
                CaptainChatTurnResult result = await s.Chat.RunTurnAsync(s.TurnOptions(captain, "usr_hmissing")).ConfigureAwait(false);
                elapsed.Stop();

                AssertFalse(result.Response.Success, "the turn failed");
                AssertEqual(CaptainChatErrorCodeEnum.HarborLaunchFailed, result.Response.ErrorCode);
                AssertContains("hbr_missing_cli", result.Response.Error ?? String.Empty, "names the Harbor");
                AssertContains("not installed", result.Response.Error ?? String.Empty, "carries the Harbor's reason");
                AssertTrue(elapsed.Elapsed < TimeSpan.FromSeconds(30), "failed without waiting out the 60 s start timeout");
                AssertEqual(0, s.LocalLaunches, "did not fall back to the Admiral host");
            }));

            cases.Add(CaseAsync("harbor_mux_error_event_is_the_reason", "A Mux turn on a Harbor that prints Mux's error event (endpoint_not_found) fails with that message and code, not only an exit code", TestTags.Negative, async () =>
            {
                if (OperatingSystem.IsWindows()) return;
                using Scenario s = await Scenario.CreateAsync().ConfigureAwait(false);
                using InProcessHarbor harbor = await s.ConnectHarborAsync("hbr_mux_error", Constants.DefaultTenantId, "usr_mux_error").ConfigureAwait(false);
                Captain captain = await s.CreateCaptainAsync("mux-error", AgentRuntimeEnum.Mux).ConfigureAwait(false);

                CaptainChatTurnResult result = await s.Chat.RunTurnAsync(s.TurnOptions(captain, "usr_mux_error")).ConfigureAwait(false);

                AssertFalse(result.Response.Success, "the turn failed");
                string error = result.Response.Error ?? String.Empty;
                AssertContains("No endpoint named homedns-qwen was found in /home/u/.mux/endpoints.json.", error, "carries Mux's message");
                AssertContains("endpoint_not_found", error, "carries Mux's code");
                AssertEqual(1, harbor.Runner.LaunchSnapshot().Count, "it ran on the Harbor");
            }));

            cases.Add(CaseAsync("ask_thread_pinned_harbor_runs_in_its_folder", "A conversation with a HarborId and WorkingDirectory runs every turn on that Harbor in that folder and tells the captain where it is", TestTags.Positive, async () =>
            {
                using Scenario s = await Scenario.CreateAsync().ConfigureAwait(false);
                using InProcessHarbor first = await s.ConnectHarborAsync("hbr_pin_a", Constants.DefaultTenantId, "usr_pin").ConfigureAwait(false);
                using InProcessHarbor pinned = await s.ConnectHarborAsync("hbr_pin_b", Constants.DefaultTenantId, "usr_pin").ConfigureAwait(false);
                string folder = Path.Combine(s.Root, "user-folder-" + Guid.NewGuid().ToString("N").Substring(0, 8));
                Directory.CreateDirectory(folder);
                AuthContext owner = AuthContext.Authenticated(Constants.DefaultTenantId, "usr_pin", false, true, "Test");
                Captain captain = await s.CreateCaptainAsync("ask-pinned", AgentRuntimeEnum.ClaudeCode).ConfigureAwait(false);
                Conversation thread = await s.Threads.CreateConversationAsync(owner, new ConversationCreateRequest { CaptainId = captain.Id, HarborId = "hbr_pin_b", WorkingDirectory = folder }).ConfigureAwait(false);
                AssertEqual("hbr_pin_b", thread.HarborId);

                await s.Turns.SendMessageAsync(owner, thread.Id, new ConversationMessageSendRequest { Content = "What files do you see?" }).ConfigureAwait(false);
                await s.WaitForTurnEndAsync(thread.Id).ConfigureAwait(false);

                ConversationMessagePage page = (await s.Threads.EnumerateMessagesAsync(owner, thread.Id, null).ConfigureAwait(false))!;
                AssertEqual("Hello from the Harbor", page.Messages.Last().ContentText, "the turn ran: " + page.Messages.Last().ContentText);
                AssertEqual(0, first.Runner.LaunchSnapshot().Count, "the least-loaded Harbor was not chosen over the pinned one");
                List<HarborLaunchRequest> launches = pinned.Runner.LaunchSnapshot();
                AssertEqual(1, launches.Count, "one launch on the pinned Harbor");
                AssertEqual(folder, launches[0].WorkingDirectory, "the conversation's folder is sent to the Harbor");
                AssertFalse(launches[0].ScratchWorkingDirectory, "a named folder never falls back to scratch");
                AssertEqual(0, s.LocalLaunches, "nothing ran on the Admiral host");

                AssertContains(Path.GetFileName(folder), ChatShimCli.ReadRecord(s.HarborRecord, "cwd.txt"), "the CLI ran in the conversation's folder");
                AssertTrue(Directory.Exists(folder), "the Harbor did not remove the user's folder");
                string prompt = ChatShimCli.ReadRecord(s.HarborRecord, "prompt.txt");
                AssertContains("## Where you are running", prompt);
                AssertContains("on the user's machine, through the Harbor hbr_pin_b", prompt);
                AssertContains("Your working directory is " + folder, prompt);
                AssertContains("list the directory, read the files", prompt);
            }));

            cases.Add(CaseAsync("pinned_harbor_offline_fails_without_fallback", "A turn pinned to a Harbor that is not connected fails with a clear message and never runs on the Admiral host or another Harbor", TestTags.Negative, async () =>
            {
                using Scenario s = await Scenario.CreateAsync().ConfigureAwait(false);
                Captain captain = await s.CreateCaptainAsync("pinned-offline", AgentRuntimeEnum.ClaudeCode).ConfigureAwait(false);
                CaptainChatTurnOptions options = s.TurnOptions(captain, "usr_off");
                options.HarborId = "hbr_gone";
                options.HarborName = "gone-laptop";

                CaptainChatTurnResult none = await s.Chat.RunTurnAsync(options).ConfigureAwait(false);
                AssertFalse(none.Response.Success, "the turn failed");
                AssertEqual(CaptainChatErrorCodeEnum.HarborRequired, none.Response.ErrorCode);
                AssertContains("The Harbor gone-laptop that runs this conversation is not connected", none.Response.Error ?? String.Empty);

                using InProcessHarbor other = await s.ConnectHarborAsync("hbr_off_other", Constants.DefaultTenantId, "usr_off").ConfigureAwait(false);
                CaptainChatTurnResult elsewhere = await s.Chat.RunTurnAsync(options).ConfigureAwait(false);
                AssertEqual(CaptainChatErrorCodeEnum.HarborRequired, elsewhere.Response.ErrorCode, "another connected Harbor does not stand in");
                AssertContains("is not connected", elsewhere.Response.Error ?? String.Empty);
                AssertEqual(0, other.Runner.LaunchSnapshot().Count, "nothing was sent to the other Harbor");

                s.Settings.RequireHarborForLaunch = true;
                CaptainChatTurnResult required = await s.Chat.RunTurnAsync(options).ConfigureAwait(false);
                AssertContains("The Harbor gone-laptop that runs this conversation is not connected", required.Response.Error ?? String.Empty, "same message under requireHarborForLaunch");
                AssertEqual(String.Empty, ChatShimCli.ReadRecord(s.LocalRecord, "cwd.txt"), "nothing ran on the Admiral host");
            }));

            cases.Add(CaseAsync("pinned_harbor_missing_folder_fails", "A turn on a Harbor whose working directory does not exist there fails instead of running in a scratch folder", TestTags.Negative, async () =>
            {
                using Scenario s = await Scenario.CreateAsync().ConfigureAwait(false);
                using InProcessHarbor harbor = await s.ConnectHarborAsync("hbr_nofolder", Constants.DefaultTenantId, "usr_nofolder").ConfigureAwait(false);
                Captain captain = await s.CreateCaptainAsync("pinned-nofolder", AgentRuntimeEnum.ClaudeCode).ConfigureAwait(false);
                string missing = Path.Combine(s.Root, "no-such-folder");
                CaptainChatTurnOptions options = s.TurnOptions(captain, "usr_nofolder");
                options.HarborId = "hbr_nofolder";
                options.WorkingDirectory = missing;

                CaptainChatTurnResult result = await s.Chat.RunTurnAsync(options).ConfigureAwait(false);
                AssertFalse(result.Response.Success, "the turn failed");
                AssertEqual(CaptainChatErrorCodeEnum.HarborLaunchFailed, result.Response.ErrorCode);
                AssertContains("does not exist on this Harbor host", result.Response.Error ?? String.Empty);
                AssertContains(missing, result.Response.Error ?? String.Empty, "names the folder");
                List<HarborLaunchRequest> launches = harbor.Runner.LaunchSnapshot();
                AssertEqual(1, launches.Count, "the launch reached the Harbor");
                AssertFalse(launches[0].ScratchWorkingDirectory, "scratch fallback was off");
                AssertEqual(String.Empty, ChatShimCli.ReadRecord(s.HarborRecord, "cwd.txt"), "the CLI never started");
            }));

            cases.Add(CaseAsync("local_turn_runs_in_working_directory", "Without a Harbor a turn with a WorkingDirectory runs on the Admiral host in that folder, and the reply still comes back", TestTags.Positive, async () =>
            {
                using Scenario s = await Scenario.CreateAsync().ConfigureAwait(false);
                Captain captain = await s.CreateCaptainAsync("local-folder", AgentRuntimeEnum.ClaudeCode).ConfigureAwait(false);
                string folder = Path.Combine(s.Root, "admiral-folder-" + Guid.NewGuid().ToString("N").Substring(0, 8));
                Directory.CreateDirectory(folder);
                CaptainChatTurnOptions options = s.TurnOptions(captain, "usr_lfolder");
                options.WorkingDirectory = folder;
                options.DescribeRunLocation = true;

                CaptainChatTurnResult result = await s.Chat.RunTurnAsync(options).ConfigureAwait(false);
                AssertTrue(result.Response.Success, "the turn succeeded: " + result.Response.Error);
                AssertEqual("Hello from the Admiral", result.Response.Reply);
                AssertContains(Path.GetFileName(folder), ChatShimCli.ReadRecord(s.LocalRecord, "cwd.txt"), "the CLI ran in the conversation's folder");
                AssertTrue(Directory.Exists(folder), "the folder is not removed after the turn");
                string prompt = ChatShimCli.ReadRecord(s.LocalRecord, "prompt.txt");
                AssertContains("on the Armada server's machine", prompt);
                AssertContains("Your working directory is " + folder, prompt);

                CaptainChatTurnOptions scratch = s.TurnOptions(captain, "usr_lfolder");
                scratch.DescribeRunLocation = true;
                CaptainChatTurnResult plain = await s.Chat.RunTurnAsync(scratch).ConfigureAwait(false);
                AssertTrue(plain.Response.Success, "a turn without a folder still runs");
                AssertContains("armada-chat-", ChatShimCli.ReadRecord(s.LocalRecord, "cwd.txt"), "without a folder the turn runs in its scratch directory");
                AssertContains("temporary scratch folder", ChatShimCli.ReadRecord(s.LocalRecord, "prompt.txt"));
            }));

            cases.Add(CaseAsync("local_turn_missing_working_directory_fails", "A turn on the Admiral host whose WorkingDirectory does not exist fails with the path in the message", TestTags.Negative, async () =>
            {
                using Scenario s = await Scenario.CreateAsync().ConfigureAwait(false);
                Captain captain = await s.CreateCaptainAsync("local-nofolder", AgentRuntimeEnum.ClaudeCode).ConfigureAwait(false);
                string missing = Path.Combine(s.Root, "missing-admiral-folder");
                CaptainChatTurnOptions options = s.TurnOptions(captain, "usr_lnofolder");
                options.WorkingDirectory = missing;

                CaptainChatTurnResult result = await s.Chat.RunTurnAsync(options).ConfigureAwait(false);
                AssertFalse(result.Response.Success, "the turn failed");
                AssertContains("The working directory '" + missing + "' does not exist on the Armada server's machine", result.Response.Error ?? String.Empty);
                AssertEqual(String.Empty, ChatShimCli.ReadRecord(s.LocalRecord, "cwd.txt"), "the CLI never started");
            }));

            cases.Add(CaseAsync("stop_kills_the_harbor_process","Stopping an Ask turn that runs on a Harbor kills the captain process on the Harbor", TestTags.Positive, async () =>
            {
                using Scenario s = await Scenario.CreateAsync().ConfigureAwait(false);
                s.HarborSleeps = true;
                using InProcessHarbor harbor = await s.ConnectHarborAsync("hbr_stop", Constants.DefaultTenantId, "usr_stop").ConfigureAwait(false);
                AuthContext owner = AuthContext.Authenticated(Constants.DefaultTenantId, "usr_stop", false, true, "Test");
                Captain captain = await s.CreateCaptainAsync("stop-harbor", AgentRuntimeEnum.ClaudeCode).ConfigureAwait(false);
                Conversation thread = await s.Threads.CreateConversationAsync(owner, new ConversationCreateRequest { CaptainId = captain.Id }).ConfigureAwait(false);

                await s.Turns.SendMessageAsync(owner, thread.Id, new ConversationMessageSendRequest { Content = "Take your time." }).ConfigureAwait(false);
                AssertTrue(await WaitUntilAsync(() => harbor.Runner.StartedSnapshot().Count == 1).ConfigureAwait(false), "the captain started on the Harbor");
                int pid = harbor.Runner.StartedSnapshot()[0];
                AssertTrue(IsRunning(pid), "the Harbor process is running");

                int status = await s.Turns.CancelAsync(owner, thread.Id).ConfigureAwait(false);
                AssertEqual(200, status, "the running turn was cancelled");
                await s.WaitForTurnEndAsync(thread.Id).ConfigureAwait(false);

                AssertTrue(await WaitUntilAsync(() => harbor.Runner.StopSnapshot().Count == 1).ConfigureAwait(false), "the Admiral asked the Harbor to stop the job");
                AssertTrue(await WaitUntilAsync(() => !IsRunning(pid)).ConfigureAwait(false), "the captain process on the Harbor is gone");
                List<AskTurnEventPayload> turns = s.EventsFor("usr_stop", "turn.changed").Select(e => AskTurnEventPayload.From(e.Payload)).ToList();
                AssertEqual("cancelled", turns.Last().State, "the turn ended as cancelled");
                AssertEqual(0, s.LocalLaunches, "nothing ran on the Admiral host");
            }));

            cases.Add(CaseAsync("freeze_stops_its_scopes_jobs_on_the_harbor", "Turns name their lineage and executive on the Harbor, and a freeze with cancel kills the frozen executive's process there and no other", TestTags.Positive, async () =>
            {
                using Scenario s = await Scenario.CreateAsync().ConfigureAwait(false);
                s.HarborSleeps = true;
                using InProcessHarbor harbor = await s.ConnectHarborAsync("hbr_freeze", Constants.DefaultTenantId, Constants.DefaultUserId).ConfigureAwait(false);
                LineageContext lineages = new LineageContext(s.Db.Driver, s.Settings, s.Logging);
                s.Turns.Lineages = lineages;
                FreezeService freezes = new FreezeService(s.Db.Driver, s.Logging, lineages);
                freezes.Register(new FreezableTurns(s.Db.Driver, s.Turns));
                AuthContext admin = new AuthContext { IsAuthenticated = true, TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId, IsTenantAdmin = true, AuthMethod = "Session", CredentialKind = CredentialKindEnum.Session };
                List<Employee> executives = new List<Employee>();
                List<Conversation> threads = new List<Conversation>();
                foreach (string name in new[] { "Ada", "Grace" })
                {
                    Employee executive = await s.Db.Driver.Employees.CreateAsync(new Employee { TenantId = Constants.DefaultTenantId, OwnerUserId = Constants.DefaultUserId, Name = name, HasOffice = true }).ConfigureAwait(false);
                    executives.Add(executive);
                    Captain captain = await s.CreateCaptainAsync("freeze-" + name, AgentRuntimeEnum.ClaudeCode).ConfigureAwait(false);
                    threads.Add(await s.Threads.CreateConversationAsync(admin, new ConversationCreateRequest { CaptainId = captain.Id, EmployeeId = executive.Id }).ConfigureAwait(false));
                    AssertEqual(202, (await s.Turns.SendMessageAsync(admin, threads.Last().Id, new ConversationMessageSendRequest { Content = "Take your time." }).ConfigureAwait(false)).StatusCode);
                    int expected = threads.Count;
                    AssertTrue(await WaitUntilAsync(() => harbor.Runner.StartedSnapshot().Count == expected).ConfigureAwait(false), name + " started on the Harbor");
                }

                List<HarborLaunchRequest> launches = harbor.Runner.LaunchSnapshot();
                for (int i = 0; i < 2; i++)
                {
                    AssertEqual(executives[i].Id, launches[i].EmployeeId, "the employee is the executive");
                    AssertEqual(executives[i].Id, launches[i].ExecutiveId, "executiveId");
                    AssertEqual(executives[i].Name, launches[i].Display?.ExecutiveName, "its name");
                    Turn turn = await s.Db.Driver.Turns.ReadAsync(s.Turns.ActiveTurnId(threads[i].Id)!).ConfigureAwait(false) ?? throw new InvalidOperationException("turn");
                    AssertNotNull(turn.LineageId);
                    AssertEqual(turn.LineageId, launches[i].LineageId, "lineageId");
                }

                List<int> pids = harbor.Runner.StartedSnapshot();
                FreezeDetail placed = await freezes.PlaceAsync(admin, new FreezeRequest { Scope = FreezeScopeEnum.Employee, ScopeId = executives[0].Id, Cancel = true, Reason = "stop" }, "test").ConfigureAwait(false);
                AssertEqual(0, placed.Failures.Count);
                AssertTrue(await WaitUntilAsync(() => !IsRunning(pids[0])).ConfigureAwait(false), "the frozen executive's process is gone from the Harbor");
                AssertEqual(launches[0].JobId, harbor.Runner.StopSnapshot().Single(), "only its job was stopped");
                AssertTrue(IsRunning(pids[1]), "the other executive works on");
                AssertEqual(200, await s.Turns.CancelAsync(admin, threads[1].Id).ConfigureAwait(false));
                AssertTrue(await WaitUntilAsync(() => !IsRunning(pids[1])).ConfigureAwait(false), "cleaned up");
                foreach (Conversation thread in threads) await s.WaitForTurnEndAsync(thread.Id).ConfigureAwait(false);
            }));

            cases.Add(CaseAsync("codex_ask_turn_on_harbor_records_usage", "A Codex Ask turn on a Harbor runs 'codex exec --json', and the reply carries the usage and tool call streamed back over the link", TestTags.Positive, async () =>
            {
                using Scenario s = await Scenario.CreateAsync().ConfigureAwait(false);
                s.HarborCodexJson = true;
                using InProcessHarbor harbor = await s.ConnectHarborAsync("hbr_codex_json", Constants.DefaultTenantId, "usr_codex_json").ConfigureAwait(false);
                AuthContext owner = AuthContext.Authenticated(Constants.DefaultTenantId, "usr_codex_json", false, true, "Test");
                Captain captain = await s.CreateCaptainAsync("codex-json", AgentRuntimeEnum.Codex).ConfigureAwait(false);
                Conversation thread = await s.Threads.CreateConversationAsync(owner, new ConversationCreateRequest { CaptainId = captain.Id }).ConfigureAwait(false);

                await s.Turns.SendMessageAsync(owner, thread.Id, new ConversationMessageSendRequest { Content = "List the files." }).ConfigureAwait(false);
                await s.WaitForTurnEndAsync(thread.Id).ConfigureAwait(false);

                List<HarborLaunchRequest> launches = harbor.Runner.LaunchSnapshot();
                AssertEqual(1, launches.Count, "one launch on the Harbor");
                AssertTrue(launches[0].StreamJsonOutput, "Codex runs in JSON mode on the Harbor");
                AssertContains("--json", ChatShimCli.ReadRecord(s.HarborRecord, "args.txt"), "codex exec --json");

                ConversationMessage reply = (await s.Threads.EnumerateMessagesAsync(owner, thread.Id, null).ConfigureAwait(false))!.Messages.Last();
                AssertEqual("CodexJsonReply", reply.ContentText, "the final message is the reply");
                EnumerationResult<ConversationToolCall>? callPage = await s.Threads.EnumerateToolCallsAsync(owner, thread.Id, new ConversationToolCallQuery { MessageId = reply.Id, MaxResults = 1000, Order = EnumerationOrderEnum.CreatedAscending }).ConfigureAwait(false);
                List<ConversationToolCall> replyCalls = callPage?.Objects ?? new List<ConversationToolCall>();
                AssertEqual(1, replyCalls.Count, "the command execution became a tool call");
                AssertEqual("shell", replyCalls[0].ToolName);
                AssertEqual(true, replyCalls[0].Ok, "exit code 0");
                CaptainChatMetrics? m = reply.Metrics;
                AssertNotNull(m, "the reply carries the turn telemetry");
                AssertEqual(1200, m!.PromptTokens, "input from turn.completed");
                AssertEqual(1000, m.CachedTokens, "cached input from turn.completed");
                AssertEqual(33, m.CompletionTokens, "output from turn.completed");
                AssertEqual(false, m.TokensEstimated, "reported, not estimated");
                AssertNull(m.CostUsd, "Codex reports no cost");
                AssertNotNull(m.TimeToFirstTokenMs, "first output observed");
                AssertNotNull(m.TimeToFirstTextMs, "first text observed");
                AssertTrue(m.TimeToFirstTokenMs <= m.TimeToFirstTextMs, "reasoning came before the reply text");
                AssertEqual(1, m.ToolCallCount, "one tool call");
                AssertEqual(reply.DurationMs.HasValue ? (double)reply.DurationMs.Value : -1, m.TotalMs, "total is the turn duration");
            }));

            cases.Add(CaseAsync("pi_chat_streams_text_tools_and_usage", "A direct chat with a pi captain returns the final reply, its three tool calls with pi's durations, and pi's reported usage and cost", TestTags.Positive, async () =>
            {
                if (OperatingSystem.IsWindows()) return;
                using Scenario s = await Scenario.CreateAsync().ConfigureAwait(false);
                Captain captain = await s.CreateCaptainAsync("pi-local", AgentRuntimeEnum.Pi).ConfigureAwait(false);
                AuthContext admin = AuthContext.Authenticated(Constants.DefaultTenantId, "usr_pi", true, true, "Test");

                CaptainChatResponse response = await s.Chat.ChatAsync(captain.Id, new CaptainChatRequest { Message = "Do the three steps." }, admin).ConfigureAwait(false);

                AssertTrue(response.Success, "the chat succeeded: " + response.Error);
                AssertEqual("DONE", response.Reply, "the reply is the final assistant text, not raw JSON");
                AssertEqual("claude-haiku-4-5-20251001", response.Model);
                CaptainChatMetrics m = response.Metrics;
                AssertEqual(3, m.ToolCallCount, "bash, write and edit");
                AssertEqual(10639, m.PromptTokens);
                AssertEqual(261, m.CompletionTokens);
                AssertEqual(false, m.TokensEstimated, "reported, not estimated");
                AssertTrue(m.CostUsd.HasValue && Math.Abs(m.CostUsd.Value - 0.011944) < 1e-9, "cost from message_end usage");
                AssertEqual(1, s.LocalLaunches);
            }));

            cases.Add(CaseAsync("direct_chat_runs_on_harbor_with_final_message", "Direct captain chat runs on the Harbor, and the CLI's final-message file is returned over the link", TestTags.Positive, async () =>
            {
                using Scenario s = await Scenario.CreateAsync().ConfigureAwait(false);
                using InProcessHarbor harbor = await s.ConnectHarborAsync("hbr_codex", Constants.DefaultTenantId, "usr_codex").ConfigureAwait(false);
                Captain captain = await s.CreateCaptainAsync("codex-harbor", AgentRuntimeEnum.Codex).ConfigureAwait(false);
                AuthContext admin = AuthContext.Authenticated(Constants.DefaultTenantId, "usr_codex", true, true, "Test");

                CaptainChatResponse response = await s.Chat.ChatAsync(captain.Id, new CaptainChatRequest { Message = "Summarize the fleet." }, admin).ConfigureAwait(false);

                AssertTrue(response.Success, "the chat succeeded: " + response.Error);
                AssertEqual("FinalFromHarborCodex", response.Reply, "the reply is the final message, not the CLI's progress output");
                AssertEqual(0, s.LocalLaunches, "the Admiral-host runtime was never created");
                List<HarborLaunchRequest> launches = harbor.Runner.LaunchSnapshot();
                AssertEqual(1, launches.Count, "one launch on the Harbor");
                AssertTrue(launches[0].ReturnFinalMessage, "the Harbor was asked to return the final message");
                AssertContains("--output-last-message", ChatShimCli.ReadRecord(s.HarborRecord, "args.txt"));
                AssertContains(Path.GetFileName(harbor.ScratchRoot), ChatShimCli.ReadRecord(s.HarborRecord, "cwd.txt"), "ran in the Harbor's scratch area");
            }));

            cases.Add(CaseAsync("planning_turn_runs_on_harbor", "A planning-session turn runs on the Harbor with its context inlined, and its reply streams back", TestTags.Positive, async () =>
            {
                using Scenario s = await Scenario.CreateAsync().ConfigureAwait(false);
                using InProcessHarbor harbor = await s.ConnectHarborAsync("hbr_plan", null, null).ConfigureAwait(false);
                PlanningSessionCoordinator planning = s.CreatePlanningCoordinator();
                Vessel vessel = await s.CreateVesselAsync("plan-vessel").ConfigureAwait(false);
                Captain captain = await s.CreateCaptainAsync("planner-harbor", AgentRuntimeEnum.ClaudeCode).ConfigureAwait(false);

                PlanningSession session = await planning.CreateAsync(null, null, captain, vessel, new PlanningSessionCreateRequest { Title = "Plan on the Harbor" }).ConfigureAwait(false);
                await planning.SendMessageAsync(session, "Plan the API hardening.").ConfigureAwait(false);

                string lastReply = String.Empty;
                bool answered = await WaitUntilAsync(async () =>
                {
                    PlanningSession? current = await s.Db.Driver.PlanningSessions.ReadAsync(session.Id).ConfigureAwait(false);
                    List<PlanningSessionMessage> messages = await s.Db.Driver.PlanningSessionMessages.EnumerateBySessionAsync(session.Id).ConfigureAwait(false);
                    PlanningSessionMessage? reply = messages.Where(m => m.Role == "Assistant").OrderBy(m => m.Sequence).LastOrDefault();
                    lastReply = reply?.Content ?? String.Empty;
                    return current != null && current.Status == PlanningSessionStatusEnum.Active && lastReply == "Hello from the Harbor";
                }).ConfigureAwait(false);
                AssertTrue(answered, "the planning reply came back from the Harbor (last reply '" + lastReply + "')");

                AssertEqual(0, s.LocalLaunches, "the Admiral-host runtime was never created");
                List<HarborLaunchRequest> launches = harbor.Runner.LaunchSnapshot();
                AssertEqual(1, launches.Count, "one launch on the Harbor");
                AssertTrue(launches[0].ScratchWorkingDirectory, "a missing dock path falls back to the Harbor's scratch area");
                AssertTrue(launches[0].StreamJsonOutput, "the planning turn streams JSON");
                string prompt = ChatShimCli.ReadRecord(s.HarborRecord, "prompt.txt");
                AssertContains("## Session context", prompt, "the Admiral-side context file was inlined");
                AssertContains("Plan the API hardening.", prompt, "the transcript reached the Harbor");
                await planning.StopAsync(session).ConfigureAwait(false);
            }));

            cases.Add(CaseAsync("pi_planning_turn_keeps_only_reply_text", "A planning turn on a pi captain (run on a Harbor) stores the joined reply text and no pi protocol lines", TestTags.Positive, async () =>
            {
                if (OperatingSystem.IsWindows()) return;
                using Scenario s = await Scenario.CreateAsync().ConfigureAwait(false);
                using InProcessHarbor harbor = await s.ConnectHarborAsync("hbr_pi_plan", null, null).ConfigureAwait(false);
                PlanningSessionCoordinator planning = s.CreatePlanningCoordinator();
                Vessel vessel = await s.CreateVesselAsync("pi-plan-vessel").ConfigureAwait(false);
                Captain captain = await s.CreateCaptainAsync("planner-pi", AgentRuntimeEnum.Pi).ConfigureAwait(false);

                PlanningSession session = await planning.CreateAsync(null, null, captain, vessel, new PlanningSessionCreateRequest { Title = "Plan with pi" }).ConfigureAwait(false);
                await planning.SendMessageAsync(session, "Plan the change.").ConfigureAwait(false);

                string lastReply = String.Empty;
                bool answered = await WaitUntilAsync(async () =>
                {
                    PlanningSession? current = await s.Db.Driver.PlanningSessions.ReadAsync(session.Id).ConfigureAwait(false);
                    List<PlanningSessionMessage> messages = await s.Db.Driver.PlanningSessionMessages.EnumerateBySessionAsync(session.Id).ConfigureAwait(false);
                    PlanningSessionMessage? reply = messages.Where(m => m.Role == "Assistant").OrderBy(m => m.Sequence).LastOrDefault();
                    lastReply = reply?.Content ?? String.Empty;
                    return current != null && current.Status == PlanningSessionStatusEnum.Active && lastReply.Contains("DONE", StringComparison.Ordinal);
                }).ConfigureAwait(false);
                AssertTrue(answered, "the planning reply arrived (last reply '" + lastReply + "')");
                AssertFalse(lastReply.Contains("\"type\"", StringComparison.Ordinal), "no pi protocol JSON in the planning reply: " + lastReply);
                AssertEqual("DONE", lastReply.Trim(), "the reply is pi's final assistant text");
                AssertEqual(0, s.LocalLaunches, "the Admiral-host runtime was never created");
                AssertEqual(1, harbor.Runner.LaunchSnapshot().Count, "one launch on the Harbor");
                await planning.StopAsync(session).ConfigureAwait(false);
            }));

            return new TestSuiteDescriptor(
                suiteId: SuiteId,
                displayName: "Harbor Interactive Launches",
                cases: cases);
        }

        #endregion

        #region Private-Methods

        private static bool IsRunning(int processId)
        {
            try
            {
                using (Process process = Process.GetProcessById(processId))
                {
                    return !process.HasExited;
                }
            }
            catch (ArgumentException)
            {
                return false;
            }
            catch (InvalidOperationException)
            {
                return false;
            }
        }

        private static Task<bool> WaitUntilAsync(Func<bool> condition)
        {
            return WaitUntilAsync(() => Task.FromResult(condition()));
        }

        private static async Task<bool> WaitUntilAsync(Func<Task<bool>> condition)
        {
            MonotonicDeadline deadline = MonotonicDeadline.After(TimeSpan.FromSeconds(30));
            while (!deadline.Passed)
            {
                if (await condition().ConfigureAwait(false)) return true;
                await Task.Delay(25).ConfigureAwait(false);
            }

            return await condition().ConfigureAwait(false);
        }

        /// <summary>
        /// The reply of a turn answered by <see cref="ChatShimCli.WriteClaudeStreamShim"/> carries the usage and cost of
        /// its result event and the timing the server observed, wherever the CLI ran.
        /// </summary>
        private static void AssertTurnTelemetryFromClaudeShim(ConversationMessage reply, string where)
        {
            CaptainChatMetrics? m = reply.Metrics;
            AssertNotNull(m, "the reply carries the turn telemetry " + where);
            AssertEqual(350, m!.PromptTokens, "input = input + cache read + cache creation " + where);
            AssertEqual(300, m.CachedTokens, "cache reads " + where);
            AssertEqual(7, m.CompletionTokens, "output tokens from the result event " + where);
            AssertEqual(357, m.TotalTokens, "total tokens " + where);
            AssertEqual(false, m.TokensEstimated, "reported, not estimated " + where);
            AssertTrue(m.CostUsd.HasValue && Math.Abs(m.CostUsd.Value - 0.0042) < 1e-9, "cost from total_cost_usd " + where);
            AssertNotNull(m.TimeToFirstTokenMs, "first token observed " + where);
            AssertNotNull(m.TimeToFirstTextMs, "first text observed " + where);
            AssertNotNull(m.StreamingMs, "streaming time " + where);
            AssertTrue(m.TimeToFirstTokenMs <= m.TotalMs, "first token within the turn " + where);
            AssertEqual(0, m.ToolCallCount, "no tool calls " + where);
            AssertEqual(0.0, m.ToolTimeMs, "no tool time " + where);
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

        /// <summary>
        /// An Admiral with a test database, a Harbor connection manager, the launch router, a captain chat service, and an
        /// Ask turn coordinator. Admiral-host runtimes and Harbor runtimes point at different shim CLIs (and record into
        /// different directories), and every Admiral-host runtime creation is counted.
        /// </summary>
        private sealed class Scenario : IDisposable
        {
            public TestDatabase Db { get; }

            public LoggingModule Logging { get; }

            public ArmadaSettings Settings { get; }

            public HarborConnectionManager Manager { get; }

            public CaptainLaunchRouter Router { get; }

            public CaptainChatService Chat { get; }

            public ConversationService Threads { get; }

            public AskTurnCoordinator Turns { get; }

            public string Root { get; }

            public string LocalRecord { get; }

            public string HarborRecord { get; }

            public string? LocalExecutable { get; set; } = null;

            public string? HarborExecutable { get; set; } = null;

            public bool HarborSleeps { get; set; } = false;

            public bool HarborCodexJson { get; set; } = false;

            public int LocalLaunches => _LocalLaunches;

            private readonly AgentRuntimeFactory _LocalRuntimes;
            private readonly List<AskRecordedEvent> _Events = new List<AskRecordedEvent>();
            private int _LocalLaunches = 0;

            private Scenario(TestDatabase db)
            {
                Db = db;
                Logging = new LoggingModule();
                Logging.Settings.EnableConsole = false;
                Root = TestTemp.NewDirectory("harbor_interactive");
                LocalRecord = Path.Combine(Root, "local-record");
                HarborRecord = Path.Combine(Root, "harbor-record");

                Settings = new ArmadaSettings
                {
                    DataDirectory = Root,
                    DatabasePath = Path.Combine(Root, "armada.db"),
                    LogDirectory = Path.Combine(Root, "logs"),
                    DocksDirectory = Path.Combine(Root, "docks"),
                    ReposDirectory = Path.Combine(Root, "repos")
                };
                Settings.InitializeDirectories();

                string localShims = Path.Combine(Root, "local-bin");
                string localClaude = ChatShimCli.WriteClaudeStreamShim(localShims, LocalRecord, new List<string> { "Hello from ", "the Admiral" });
                _LocalRuntimes = new AgentRuntimeFactory(Logging);
                _LocalRuntimes.Override(AgentRuntimeEnum.ClaudeCode, () =>
                {
                    Interlocked.Increment(ref _LocalLaunches);
                    return new ClaudeCodeRuntime(Logging) { ExecutablePath = LocalExecutable ?? localClaude };
                });
                _LocalRuntimes.Override(AgentRuntimeEnum.Codex, () =>
                {
                    Interlocked.Increment(ref _LocalLaunches);
                    return new CodexRuntime(Logging) { ExecutablePath = LocalExecutable ?? localClaude };
                });

                if (!OperatingSystem.IsWindows())
                {
                    string piStubDirectory = Path.Combine(Root, "pi-stub");
                    string piStub = StubAgentProcesses.WritePiStub(piStubDirectory);
                    File.WriteAllText(Path.Combine(piStubDirectory, "pi-replay.jsonl"), String.Join("\n", PiStreamFixtures.ToolCalls) + "\n");
                    _LocalRuntimes.Override(AgentRuntimeEnum.Pi, () =>
                    {
                        Interlocked.Increment(ref _LocalLaunches);
                        return new PiRuntime(Logging) { ExecutablePath = piStub };
                    });
                }

                Manager = new HarborConnectionManager(new HarborService(db.Driver, Logging), Logging, McpUrl);
                Router = new CaptainLaunchRouter(Settings, _LocalRuntimes, Manager, null, Logging);
                Chat = new CaptainChatService(db.Driver, _LocalRuntimes, null, 0, Logging);
                Chat.LaunchRouter = Router;

                Threads = new ConversationService(db.Driver, Settings, Logging);
                Turns = new AskTurnCoordinator(db.Driver, Threads, Chat, new StubTurnDispatcher(db.Driver), new RunTokenService(db.Driver, Logging), null, Settings, Logging);
                Threads.ActiveTurnResolver = Turns.ActiveTurnId;
                Threads.OnUserEvent = (tenantId, userId, eventType, payload) =>
                {
                    lock (_Events) _Events.Add(new AskRecordedEvent { TenantId = tenantId, UserId = userId, EventType = eventType, Payload = payload });
                };
            }

            public static async Task<Scenario> CreateAsync()
            {
                TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                return new Scenario(db);
            }

            public async Task<InProcessHarbor> ConnectHarborAsync(string harborId, string? tenantId, string? userId)
            {
                string harborShims = Path.Combine(Root, "harbor-bin-" + harborId);
                string claude = HarborSleeps
                    ? ChatShimCli.WriteSleepingShim(harborShims, "claude", HarborRecord)
                    : ChatShimCli.WriteClaudeStreamShim(harborShims, HarborRecord, new List<string> { "Hello from ", "the Harbor" });
                string codex = HarborCodexJson
                    ? ChatShimCli.WriteCodexJsonShim(harborShims, HarborRecord, "CodexJsonReply")
                    : ChatShimCli.WriteCodexFinalMessageShim(harborShims, HarborRecord, "FinalFromHarborCodex");

                AgentRuntimeFactory harborRuntimes = new AgentRuntimeFactory(Logging);
                string? missing = HarborExecutable;
                harborRuntimes.Override(AgentRuntimeEnum.ClaudeCode, () => new ClaudeCodeRuntime(Logging) { ExecutablePath = missing ?? claude });
                harborRuntimes.Override(AgentRuntimeEnum.Codex, () => new CodexRuntime(Logging) { ExecutablePath = missing ?? codex });
                if (!OperatingSystem.IsWindows())
                {
                    string piDirectory = Path.Combine(harborShims, "pi-stub");
                    string pi = StubAgentProcesses.WritePiStub(piDirectory);
                    File.WriteAllText(Path.Combine(piDirectory, "pi-replay.jsonl"), String.Join("\n", PiStreamFixtures.ToolCalls) + "\n");
                    harborRuntimes.Override(AgentRuntimeEnum.Pi, () => new PiRuntime(Logging) { ExecutablePath = missing ?? pi });
                    string mux = ChatShimCli.WriteMuxEndpointNotFoundShim(Path.Combine(harborShims, "mux-stub"), HarborRecord);
                    harborRuntimes.Override(AgentRuntimeEnum.Mux, () => new MuxRuntime(Logging) { ExecutablePath = missing ?? mux });
                }

                return await InProcessHarbor.ConnectAsync(
                    Manager,
                    harborId,
                    tenantId,
                    userId,
                    harborRuntimes,
                    new List<string> { "git", "ClaudeCode", "Codex", "Pi", "Mux" },
                    Logging).ConfigureAwait(false);
            }

            public async Task<Captain> CreateCaptainAsync(string name, AgentRuntimeEnum runtime)
            {
                return await Db.Driver.Captains.CreateAsync(new Captain(name, runtime) { TenantId = Constants.DefaultTenantId }).ConfigureAwait(false);
            }

            public async Task<Vessel> CreateVesselAsync(string name)
            {
                Fleet fleet = await Db.Driver.Fleets.CreateAsync(new Fleet("fleet-" + name)).ConfigureAwait(false);
                Vessel vessel = new Vessel(name, "https://github.com/test/" + name + ".git")
                {
                    FleetId = fleet.Id,
                    LocalPath = Path.Combine(Settings.ReposDirectory, name + ".git"),
                    WorkingDirectory = Path.Combine(Settings.ReposDirectory, name + ".git"),
                    DefaultBranch = "main"
                };
                return await Db.Driver.Vessels.CreateAsync(vessel).ConfigureAwait(false);
            }

            public PlanningSessionCoordinator CreatePlanningCoordinator()
            {
                StubGitService git = new StubGitService();
                DockService docks = new DockService(Logging, Db.Driver, Settings, git);
                ICaptainService captains = new CaptainService(Logging, Db.Driver, Settings, git, docks);
                IMissionService missions = new MissionService(Logging, Db.Driver, Settings, docks, captains);
                AdmiralService admiral = new AdmiralService(Logging, Db.Driver, Settings, captains, missions, new VoyageService(Logging, Db.Driver), docks);
                PlanningSessionCoordinator coordinator = new PlanningSessionCoordinator(
                    Logging,
                    Db.Driver,
                    Settings,
                    docks,
                    admiral,
                    _LocalRuntimes,
                    (eventType, message, entityType, entityId, captainId, missionId, vesselId, voyageId) => Task.CompletedTask);
                coordinator.LaunchRouter = Router;
                return coordinator;
            }

            public CaptainChatTurnOptions TurnOptions(Captain captain, string userId)
            {
                CaptainChatTurnOptions options = new CaptainChatTurnOptions();
                options.Captain = captain;
                options.Prompt = "User: hello";
                options.TenantId = Constants.DefaultTenantId;
                options.UserId = userId;
                options.TimeoutMs = 60000;
                return options;
            }

            public List<AskRecordedEvent> EventsFor(string userId, string eventType)
            {
                lock (_Events) return _Events.Where(e => e.UserId == userId && e.EventType == eventType).ToList();
            }

            public async Task WaitForTurnEndAsync(string conversationId)
            {
                bool done = await WaitUntilAsync(() => Turns.ActiveTurnId(conversationId) == null).ConfigureAwait(false);
                AssertTrue(done, "turn finished");
                bool reported = await WaitUntilAsync(() =>
                {
                    lock (_Events)
                    {
                        return _Events.Any(e => e.EventType == "turn.changed" && AskTurnEventPayload.From(e.Payload).State != "started");
                    }
                }).ConfigureAwait(false);
                AssertTrue(reported, "turn end reported");
            }

            public void Dispose()
            {
                Db.Dispose();
                TestTemp.TryDelete(Root);
            }
        }

        #endregion
    }
}
