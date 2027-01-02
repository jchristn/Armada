namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.IO;
    using System.Linq;
    using System.Reflection;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Harbor;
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
    /// Descriptors for runtime model validation and launch passthrough in <see cref="AgentLifecycleHandler"/>.
    /// Cases cover model validation forwarding the requested model to the runtime, invalid-model and
    /// timeout error extraction, Mux endpoint and runtime-options JSON validation, launch model
    /// passthrough, heartbeat propagation to mission and voyage timestamps, silent-process liveness
    /// heartbeats, and final-message artifact preference over streamed output. Each case builds a fresh
    /// SQLite store; runtime-launching cases install a temporary cursor-agent shim on PATH.
    /// </summary>
    public sealed class AgentLifecycleHandlerSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.AgentLifecycleHandler";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the Agent Lifecycle Handler suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            foreach (AgentRuntimeEnum runtime in new[] { AgentRuntimeEnum.ClaudeCode, AgentRuntimeEnum.Codex })
            {
                AgentRuntimeEnum selected = runtime;
                cases.Add(CaseAsync("named_model_routes_to_owner_" + selected, "Named " + selected + " model validates on its owner's Harbor, never the Admiral", TestTags.Positive, async () =>
                {
                    using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                    AgentLifecycleHandler handler = CreateRoutedValidationHandler(db.Driver, out ArmadaSettings settings, out HarborConnectionManager manager);
                    LoggingModule logging = CreateLogging();
                    AgentRuntimeFactory factory = new AgentRuntimeFactory(logging);
                    factory.Override(selected, () => new StubCaptainRuntime(logging, new StubCaptainBehavior { OnPrompt = _ => "OK" }));
                    using InProcessHarbor harbor = await InProcessHarbor.ConnectAsync(manager, "hbr_model_owner", Constants.DefaultTenantId, "usr_model_owner", factory, new[] { selected.ToString() }, logging).ConfigureAwait(false);
                    Captain captain = new Captain("named", selected) { TenantId = Constants.DefaultTenantId, UserId = "usr_model_owner", Model = "frontier-test-model" };
                    CaptainModelValidationFailure? failure = await handler.Models.ValidateCaptainModelDetailedAsync(captain).ConfigureAwait(false);
                    AssertNull(failure, failure?.Message);
                    AssertEqual(1, harbor.Runner.Launches.Count);
                    HarborLaunchRequest request = harbor.Runner.Launches.Single();
                    AssertEqual("frontier-test-model", request.Model);
                    AssertEqual(selected.ToString(), request.Runtime);
                    AssertTrue(request.ScratchWorkingDirectory, "The Admiral's temporary paths cannot be used on a remote host.");
                    AssertEqual(String.Empty, request.WorkingDirectory);
                    AssertEqual(captain.Id, request.CaptainId);
                }));
            }
            cases.Add(CaseAsync("usage_credential_placement_preserves_host_and_branch", "Usage enforcement pins credentials and refuses branch or Harbor-policy conflicts", TestTags.Positive, async () =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                AgentLifecycleHandler handler = CreateRoutedValidationHandler(db.Driver, out ArmadaSettings settings, out _);
                Captain captain = new Captain("usage placement", AgentRuntimeEnum.ClaudeCode) { TenantId = Constants.DefaultTenantId, UserId = "owner" };
                Vessel vessel = new Vessel("usage vessel", "https://example.invalid/repo.git");
                DockPlacementRequest request = new DockPlacementRequest(captain, vessel) { RequiredCredentialHostId = "local", CredentialHostIsAdmiral = true };
                settings.RequireHarborForLaunch = false;
                AssertFalse((await handler.Placement.ResolveDockPlacementAsync(request).ConfigureAwait(false)).Wait);
                request.BranchHarborId = "hbr_branch";
                AssertTrue((await handler.Placement.ResolveDockPlacementAsync(request).ConfigureAwait(false)).Wait);
                request.BranchHarborId = null; settings.RequireHarborForLaunch = true;
                AssertTrue((await handler.Placement.ResolveDockPlacementAsync(request).ConfigureAwait(false)).Wait);
                settings.RequireHarborForLaunch = false; request.CredentialHostIsAdmiral = false; request.RequiredCredentialHostId = "hbr_usage";
                AssertTrue((await handler.Placement.ResolveDockPlacementAsync(request).ConfigureAwait(false)).Wait, "offline credential Harbor must not fall back locally");
                request.BranchOnAdmiral = true;
                AssertTrue((await handler.Placement.ResolveDockPlacementAsync(request).ConfigureAwait(false)).Wait);
                request.BranchOnAdmiral = false; request.BranchHarborId = "hbr_other";
                AssertTrue((await handler.Placement.ResolveDockPlacementAsync(request).ConfigureAwait(false)).Wait);
            }));
            cases.Add(CaseAsync("requested_harbor_placement_never_falls_back", "A chosen Harbor (a planning session's Run on) pins the dock there, and an offline or conflicting choice waits instead of using another host", TestTags.Negative, async () =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                AgentLifecycleHandler handler = CreateRoutedValidationHandler(db.Driver, out ArmadaSettings settings, out _);
                settings.RequireHarborForLaunch = false;
                Captain captain = new Captain("chosen harbor", AgentRuntimeEnum.ClaudeCode) { TenantId = Constants.DefaultTenantId, UserId = "owner" };
                Vessel vessel = new Vessel("chosen vessel", "https://example.invalid/repo.git");
                DockPlacementRequest automatic = new DockPlacementRequest(captain, vessel);
                DockPlacement placement = await handler.Placement.ResolveDockPlacementAsync(automatic).ConfigureAwait(false);
                AssertFalse(placement.Wait, "without a choice and with no Harbor, the dock goes on the Admiral host");
                DockPlacementRequest chosen = new DockPlacementRequest(captain, vessel) { RequestedHarborId = "hbr_offline" };
                placement = await handler.Placement.ResolveDockPlacementAsync(chosen).ConfigureAwait(false);
                AssertTrue(placement.Wait, "an offline chosen Harbor must not fall back to the Admiral host");
                AssertContains("hbr_offline", placement.Reason);
                chosen.BranchHarborId = "hbr_other";
                placement = await handler.Placement.ResolveDockPlacementAsync(chosen).ConfigureAwait(false);
                AssertTrue(placement.Wait, "a chosen Harbor that differs from the branch's Harbor waits");
                AssertContains("hbr_other", placement.Reason);
            }));
            foreach (bool otherTenant in new[] { false, true })
            {
                bool crossTenant = otherTenant;
                cases.Add(CaseAsync("named_model_refuses_" + (crossTenant ? "foreign_tenant" : "foreign_user"), "Named model validation refuses another " + (crossTenant ? "tenant's" : "user's") + " Harbor without local fallback", TestTags.Negative, async () =>
                {
                    using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                    AgentLifecycleHandler handler = CreateRoutedValidationHandler(db.Driver, out _, out HarborConnectionManager manager);
                    LoggingModule logging = CreateLogging();
                    ControlledHarborJobRunner jobs = new ControlledHarborJobRunner();
                    using InProcessHarbor harbor = await InProcessHarbor.ConnectAsync(manager, "hbr_foreign_model", crossTenant ? "ten_model_foreign" : Constants.DefaultTenantId, crossTenant ? "usr_model_owner" : "usr_model_other", new AgentRuntimeFactory(logging), new[] { "ClaudeCode" }, logging, jobs: jobs).ConfigureAwait(false);
                    Captain captain = new Captain("named", AgentRuntimeEnum.ClaudeCode) { TenantId = Constants.DefaultTenantId, UserId = "usr_model_owner", Model = "frontier-test-model" };
                    CaptainModelValidationFailure? failure = await handler.Models.ValidateCaptainModelDetailedAsync(captain).ConfigureAwait(false);
                    AssertNotNull(failure);
                    AssertEqual(CaptainModelValidationFailureEnum.RuntimeUnavailable, failure!.Reason);
                    AssertContains("Harbor", failure.Message);
                    AssertEqual(0, harbor.Runner.Launches.Count);
                }));
            }
            foreach (string mode in new[] { "disabled", "empty" })
            {
                string policyMode = mode;
                cases.Add(CaseAsync("api_mission_requires_tools_" + policyMode,
                    "An API mission with " + policyMode + " tools fails before runtime creation while its chat captain stays valid", TestTags.Negative, async () =>
                {
                    using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                    LoggingModule logging = CreateLogging();
                    ArmadaSettings settings = CreateSettings();
                    settings.RequireHarborForLaunch = false;
                    AgentRuntimeFactory factory = new AgentRuntimeFactory(logging);
                    int creations = 0;
                    factory.Override(AgentRuntimeEnum.ApiEndpoint, () =>
                    {
                        creations++;
                        throw new InvalidOperationException("Runtime creation reached before mission configuration validation.");
                    });
                    AgentLifecycleHandler handler = new AgentLifecycleHandler(logging, db.Driver, settings, factory,
                        new StubAdmiralService(), new MessageTemplateService(logging), null, null,
                        (eventType, message, entityType, entityId, captainId, missionId, vesselId, voyageId) => Task.CompletedTask);
                    InferenceOptions options = new InferenceOptions
                    {
                        ToolsEnabled = policyMode != "disabled",
                        AllowedTools = policyMode == "empty" ? new List<string>() : null
                    };
                    ModelEndpoint endpoint = await db.Driver.ModelEndpoints.CreateAsync(new ModelEndpoint
                    {
                        Name = "No instruction access", Provider = ModelProviderEnum.OpenAICompatible,
                        Kind = ModelEndpointKindEnum.Inference, Enabled = true, BaseUrl = "http://127.0.0.1:1",
                        Model = "fixture-no-network", InferenceOptions = options
                    }).ConfigureAwait(false);
                    Captain captain = new Captain("plain-chat captain", AgentRuntimeEnum.ApiEndpoint) { ModelEndpointId = endpoint.Id };
                    AssertNull(await handler.Models.ValidateCaptainModelDetailedAsync(captain).ConfigureAwait(false), "Plain chat remains valid; do not reject this captain globally.");
                    Exception? failure = null;
                    try
                    {
                        await handler.HandleLaunchAgentAsync(captain, new Mission("Read local instructions") { EmployeeName = "Worker" },
                            new Dock { WorktreePath = settings.LogDirectory, BranchName = "armada/configuration-fixture" }).ConfigureAwait(false);
                    }
                    catch (InvalidOperationException ex) { failure = ex; }
                    AssertNotNull(failure, "A mission cannot bootstrap without instruction-file access.");
                    AssertEqual(0, creations, "Configuration rejection must precede runtime creation/provider calls.");
                    AssertContains("tool", failure!.Message);
                    AssertContains("Configuration > Endpoints", failure.Message);
                }));
            }

            foreach (string mode in new[] { "unrestricted", "read_only", "process_only", "mcp_only" })
            {
                string policyMode = mode;
                cases.Add(CaseAsync("api_mission_preserves_policy_" + policyMode,
                    "Mission readiness preserves the nonempty " + policyMode + " tool policy", TestTags.Positive, async () =>
                {
                    using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                    LoggingModule logging = CreateLogging();
                    ArmadaSettings settings = CreateSettings();
                    settings.RequireHarborForLaunch = false;
                    AgentRuntimeFactory factory = new AgentRuntimeFactory(logging);
                    int creations = 0;
                    factory.Override(AgentRuntimeEnum.ApiEndpoint, () =>
                    {
                        creations++;
                        throw new InvalidOperationException("Runtime creation reached before mission configuration validation.");
                    });
                    AgentLifecycleHandler handler = new AgentLifecycleHandler(logging, db.Driver, settings, factory,
                        new StubAdmiralService(), new MessageTemplateService(logging), null, null,
                        (eventType, message, entityType, entityId, captainId, missionId, vesselId, voyageId) => Task.CompletedTask);
                    InferenceOptions options = new InferenceOptions
                    {
                        ToolsEnabled = true,
                        ReadOnlyTools = policyMode == "read_only",
                        AllowedTools = policyMode == "unrestricted" || policyMode == "read_only" ? null
                            : new List<string> { policyMode == "process_only" ? "run_process" : "status" }
                    };
                    ModelEndpoint endpoint = await db.Driver.ModelEndpoints.CreateAsync(new ModelEndpoint
                    {
                        Name = "No instruction access", Provider = ModelProviderEnum.OpenAICompatible,
                        Kind = ModelEndpointKindEnum.Inference, Enabled = true, BaseUrl = "http://127.0.0.1:1",
                        Model = "fixture-no-network", InferenceOptions = options
                    }).ConfigureAwait(false);
                    Captain captain = new Captain("plain-chat captain", AgentRuntimeEnum.ApiEndpoint) { ModelEndpointId = endpoint.Id };
                    AssertNull(await handler.Models.ValidateCaptainModelDetailedAsync(captain).ConfigureAwait(false), "Plain chat remains valid; do not reject this captain globally.");
                    Exception? failure = null;
                    try
                    {
                        await handler.HandleLaunchAgentAsync(captain, new Mission("Read local instructions") { EmployeeName = "Worker" },
                            new Dock { WorktreePath = settings.LogDirectory, BranchName = "armada/configuration-fixture" }).ConfigureAwait(false);
                    }
                    catch (InvalidOperationException ex) { failure = ex; }
                    AssertNotNull(failure, "The instrumented runtime factory should be reached, without a provider call.");
                    AssertEqual(1, creations, "Do not invent a mandatory read_file allowlist or broaden read-only policy.");
                    AssertContains("Runtime creation reached", failure!.Message);
                }));
            }

            foreach (string outcome in new[] { "rejected", "timeout", "cancelled" })
            {
                string selectedOutcome = outcome;
                cases.Add(CaseAsync("named_model_" + selectedOutcome + "_cleans_harbor_job", "Harbor model validation " + selectedOutcome + " is surfaced and cleans up its remote job", TestTags.Negative, async () =>
                {
                    using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                    AgentLifecycleHandler handler = CreateRoutedValidationHandler(db.Driver, out _, out HarborConnectionManager manager);
                    handler.ModelValidationTimeout = selectedOutcome == "timeout" ? TimeSpan.FromMilliseconds(100) : TimeSpan.FromSeconds(5);
                    LoggingModule logging = CreateLogging();
                    ControlledHarborJobRunner jobs = new ControlledHarborJobRunner();
                    using InProcessHarbor harbor = await InProcessHarbor.ConnectAsync(manager, "hbr_model_outcome", Constants.DefaultTenantId, "usr_model_owner", new AgentRuntimeFactory(logging), new[] { "ClaudeCode" }, logging, jobs: jobs).ConfigureAwait(false);
                    using CancellationTokenSource cancellation = new CancellationTokenSource();
                    Captain captain = new Captain("named", AgentRuntimeEnum.ClaudeCode) { TenantId = Constants.DefaultTenantId, UserId = "usr_model_owner", Model = "frontier-test-model" };
                    Task<CaptainModelValidationFailure?> validation = handler.Models.ValidateCaptainModelDetailedAsync(captain, cancellation.Token);
                    // RecordingHarborJobRunner publishes the received request before the inner runner
                    // registers callbacks. Wait for actual readiness before driving this controlled job.
                    await WaitForConditionAsync(() => Task.FromResult(harbor.Runner.Launches.Count == 1
                        && jobs.Launched(harbor.Runner.Launches.Single().JobId))).ConfigureAwait(false);
                    string job = harbor.Runner.Launches.Single().JobId;
                    jobs.Start(job, 43123);
                    if (selectedOutcome == "rejected")
                    {
                        jobs.Output(job, "Error: unknown model 'frontier-test-model'");
                        jobs.Exit(job, 1);
                        CaptainModelValidationFailure? failure = await validation.ConfigureAwait(false);
                        AssertEqual(CaptainModelValidationFailureEnum.ModelRejected, failure!.Reason);
                        AssertContains("unknown model", failure.Message);
                    }
                    else if (selectedOutcome == "timeout")
                    {
                        CaptainModelValidationFailure? failure = await validation.ConfigureAwait(false);
                        AssertEqual(CaptainModelValidationFailureEnum.TimedOut, failure!.Reason);
                    }
                    else
                    {
                        cancellation.Cancel();
                        bool cancelled = false;
                        try { await validation.ConfigureAwait(false); }
                        catch (OperationCanceledException) { cancelled = true; }
                        AssertTrue(cancelled, "Caller cancellation must propagate.");
                    }
                    if (selectedOutcome != "rejected")
                    {
                        // StopAsync awaits sending the stop command, not its receipt on the Harbor link.
                        // Observe bounded remote delivery before asserting cleanup; never race the transport.
                        await WaitForConditionAsync(() => Task.FromResult(jobs.Stopped.Contains(job))).ConfigureAwait(false);
                        AssertTrue(harbor.Runner.StopSnapshot().Contains(job), "A still-running job must be stopped with a live token even if the request is cancelled.");
                    }
                }));
            }

            cases.Add(CaseAsync("named_model_missing_harbor_cli_is_unavailable", "A missing CLI on the selected Harbor is an availability failure, not an invalid model", TestTags.Negative, async () =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                AgentLifecycleHandler handler = CreateRoutedValidationHandler(db.Driver, out _, out HarborConnectionManager manager);
                LoggingModule logging = CreateLogging();
                AgentRuntimeFactory factory = new AgentRuntimeFactory(logging);
                factory.Override(AgentRuntimeEnum.ClaudeCode, () => throw new InvalidOperationException("CLI missing on Harbor test host"));
                using InProcessHarbor harbor = await InProcessHarbor.ConnectAsync(manager, "hbr_model_missing_cli", Constants.DefaultTenantId, "usr_model_owner", factory, new[] { "ClaudeCode" }, logging).ConfigureAwait(false);
                Captain captain = new Captain("named", AgentRuntimeEnum.ClaudeCode) { TenantId = Constants.DefaultTenantId, UserId = "usr_model_owner", Model = "frontier-test-model" };
                CaptainModelValidationFailure? failure = await handler.Models.ValidateCaptainModelDetailedAsync(captain).ConfigureAwait(false);
                AssertEqual(CaptainModelValidationFailureEnum.RuntimeUnavailable, failure!.Reason);
                AssertContains("CLI missing on Harbor", failure.Message);
            }));

            cases.Add(CaseAsync("validate_model_async_returns_null_and_forwards_model", "ValidateModelAsync returns null and forwards model to runtime", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                using (CursorShimScope shim = CursorShimScope.Create())
                {
                    AgentLifecycleHandler handler = CreateHandler(testDb.Driver, out _, shim.ShimPath);

                    string? error = await handler.Models.ValidateModelAsync(AgentRuntimeEnum.Cursor, "gpt-5.4-mini").ConfigureAwait(false);
                    string args = await WaitForRecordedArgsAsync(shim.ArgsFile, "gpt-5.4-mini").ConfigureAwait(false);

                    AssertNull(error, "Valid model should pass validation");
                    AssertModelArgument(args, "gpt-5.4-mini", "Validation runtime args should pass --model gpt-5.4-mini");
                }
            }));

            cases.Add(CaseAsync("validate_captain_model_async_returns_runtime_error_for_invalid_model", "ValidateCaptainModelAsync returns extracted runtime error for invalid model", TestTags.Negative, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                using (CursorShimScope shim = CursorShimScope.Create())
                {
                    AgentLifecycleHandler handler = CreateHandler(testDb.Driver, out _, shim.ShimPath);
                    Captain captain = new Captain("validation-captain", AgentRuntimeEnum.Cursor)
                    {
                        Model = "bad-model"
                    };

                    CaptainModelValidationFailure? failure = await handler.Models.ValidateCaptainModelDetailedAsync(captain).ConfigureAwait(false);
                    string args = await WaitForRecordedArgsAsync(shim.ArgsFile, "bad-model").ConfigureAwait(false);

                    AssertNotNull(failure, "Invalid model should return a failure");
                    AssertEqual(CaptainModelValidationFailureEnum.ModelRejected, failure!.Reason, "typed reason for a rejected model");
                    // The message forwards the runtime's own diagnostic line to the operator.
                    AssertContains("unknown model 'bad-model'", failure.Message, "Message should include runtime output");
                    AssertModelArgument(args, "bad-model", "Captain validation should launch runtime with --model bad-model");
                }
            }));

            cases.Add(CaseAsync("validate_captain_model_async_returns_timeout_error", "ValidateCaptainModelAsync returns timeout error when runtime does not exit", TestTags.Negative, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                using (CursorShimScope shim = CursorShimScope.Create())
                {
                    AgentLifecycleHandler handler = CreateHandler(testDb.Driver, out _, shim.ShimPath);
                    Captain captain = new Captain("timeout-captain", AgentRuntimeEnum.Cursor)
                    {
                        Model = "hang-model"
                    };

                    CaptainModelValidationFailure? failure = await handler.Models.ValidateCaptainModelDetailedAsync(captain).ConfigureAwait(false);
                    string args = await WaitForRecordedArgsAsync(shim.ArgsFile, "hang-model").ConfigureAwait(false);

                    AssertNotNull(failure, "Timed-out validation should return a failure");
                    AssertEqual(CaptainModelValidationFailureEnum.TimedOut, failure!.Reason, "typed reason for a validation timeout");
                    AssertModelArgument(args, "hang-model", "Timed-out validation should still launch runtime with --model hang-model");
                }
            }));

            cases.Add(CaseAsync("validate_captain_model_async_requires_mux_endpoint", "ValidateCaptainModelAsync requires Mux endpoint", TestTags.Negative, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    AgentLifecycleHandler handler = CreateHandler(testDb.Driver, out _);
                    Captain captain = new Captain("mux-captain", AgentRuntimeEnum.Mux)
                    {
                        RuntimeOptionsJson = CaptainRuntimeOptions.Serialize(new MuxCaptainOptions())
                    };

                    CaptainModelValidationFailure? failure = await handler.Models.ValidateCaptainModelDetailedAsync(captain).ConfigureAwait(false);

                    AssertNotNull(failure, "Mux validation should fail without an endpoint");
                    AssertEqual(CaptainModelValidationFailureEnum.NamedEndpointRequired, failure!.Reason, "typed reason for a missing Mux endpoint");
                }
            }));

            cases.Add(CaseAsync("validate_captain_model_async_rejects_invalid_mux_options_json", "ValidateCaptainModelAsync rejects invalid Mux runtime options JSON", TestTags.Negative, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    AgentLifecycleHandler handler = CreateHandler(testDb.Driver, out _);
                    Captain captain = new Captain("mux-captain", AgentRuntimeEnum.Mux)
                    {
                        RuntimeOptionsJson = "{not valid json}"
                    };

                    CaptainModelValidationFailure? failure = await handler.Models.ValidateCaptainModelDetailedAsync(captain).ConfigureAwait(false);

                    AssertNotNull(failure, "Mux validation should fail when runtime options JSON is invalid");
                    AssertEqual(CaptainModelValidationFailureEnum.InvalidRuntimeOptions, failure!.Reason, "typed reason for invalid Mux options");
                    AssertEqual(failure.Message, await handler.Models.ValidateCaptainModelAsync(captain).ConfigureAwait(false), "the string API returns the same message");
                }
            }));

            cases.Add(CaseAsync("handle_launch_agent_async_passes_captain_model_to_runtime", "HandleLaunchAgentAsync passes captain model to runtime startup", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                using (CursorShimScope shim = CursorShimScope.Create())
                {
                    AgentLifecycleHandler handler = CreateHandler(testDb.Driver, out ArmadaSettings settings, shim.ShimPath);
                    string worktreePath = Path.Combine(Path.GetTempPath(), "armada_cursor_launch_" + Guid.NewGuid().ToString("N"));
                    Directory.CreateDirectory(worktreePath);

                    try
                    {
                        Captain captain = new Captain("launch-captain", AgentRuntimeEnum.Cursor)
                        {
                            Model = "cursor-model"
                        };

                        Mission mission = new Mission("Launch mission")
                        {
                            EmployeeName = "Test Engineer",
                            BranchName = "feature/model-pass"
                        };

                        Dock dock = new Dock
                        {
                            BranchName = "feature/model-pass",
                            WorktreePath = worktreePath
                        };
                        string logFilePath = Path.Combine(settings.LogDirectory, "missions", mission.Id + ".log");

                        int processId = await handler.HandleLaunchAgentAsync(captain, mission, dock).ConfigureAwait(false);
                        string logContents = await WaitForFileContainsAsync(logFilePath, "cursor-model").ConfigureAwait(false);

                        AssertTrue(processId > 0, "Launch should return a process id");
                        AssertContains("--model cursor-model", logContents, "Launch log should include captain model flag");
                        AssertModelArgument(await WaitForModelArgumentAsync(shim.ArgsFile, "cursor-model").ConfigureAwait(false), "cursor-model", "Launched runtime receives --model cursor-model");
                    }
                    finally
                    {
                        try { Directory.Delete(worktreePath, true); } catch { }
                    }
                }
            }));

            cases.Add(CaseAsync("launched_process_is_tracked_until_its_exit_is_received", "A launched process (synthetic id) is tracked while running and handed to the exit callback, so the health check never probes it", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    LoggingModule logging = CreateLogging();
                    ArmadaSettings settings = CreateSettings();
                    AgentRuntimeFactory runtimeFactory = new AgentRuntimeFactory(logging);
                    TaskCompletionSource<bool> release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                    StubCaptainBehavior behavior = new StubCaptainBehavior { MissionExitGate = release.Task };
                    runtimeFactory.Override(AgentRuntimeEnum.ClaudeCode, () => new StubCaptainRuntime(logging, behavior));
                    StubAdmiralService admiral = new StubAdmiralService();
                    AgentLifecycleHandler handler = new AgentLifecycleHandler(
                        logging, testDb.Driver, settings, runtimeFactory, admiral, new MessageTemplateService(logging), null, null,
                        (eventType, message, entityType, entityId, captainId, missionId, vesselId, voyageId) => Task.CompletedTask);

                    string worktreePath = Path.Combine(Path.GetTempPath(), "armada_tracked_launch_" + Guid.NewGuid().ToString("N"));
                    Directory.CreateDirectory(worktreePath);
                    try
                    {
                        Captain captain = new Captain("tracked-launch-captain", AgentRuntimeEnum.ClaudeCode);
                        Mission mission = new Mission("Tracked launch mission") { BranchName = "feature/tracked" };
                        Dock dock = new Dock { BranchName = "feature/tracked", WorktreePath = worktreePath };

                        int processId = await handler.HandleLaunchAgentAsync(captain, mission, dock).ConfigureAwait(false);
                        AssertTrue(handler.IsProcessTracked(processId), "A running launched process is tracked");
                        AssertFalse(handler.IsProcessExitHandled(processId), "Its exit has not been received");

                        release.TrySetResult(true);
                        MonotonicDeadline deadline = MonotonicDeadline.After(TimeSpan.FromSeconds(30));
                        while (!handler.IsProcessExitHandled(processId) && !deadline.Passed)
                            await Task.Delay(20).ConfigureAwait(false);

                        AssertTrue(handler.IsProcessExitHandled(processId), "The exit callback received the exit");
                        AssertFalse(handler.IsProcessTracked(processId), "An exited process is no longer tracked");
                    }
                    finally
                    {
                        release.TrySetResult(true);
                        try { Directory.Delete(worktreePath, true); } catch { }
                    }
                }
            }));

            cases.Add(CaseAsync("handle_launch_agent_async_hands_over_a_run_token", "A mission launch carries a run token, which stops working when the process ends", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                using (CursorShimScope shim = CursorShimScope.Create())
                {
                    AgentLifecycleHandler handler = CreateHandler(testDb.Driver, out ArmadaSettings settings, shim.ShimPath);
                    LoggingModule tokenLogging = LocalLogging.Create();
                    RunTokenService tokens = new RunTokenService(testDb.Driver, tokenLogging);
                    handler.SetRunTokenService(tokens);
                    string worktreePath = Path.Combine(Path.GetTempPath(), "armada_cursor_token_" + Guid.NewGuid().ToString("N"));
                    Directory.CreateDirectory(worktreePath);
                    try
                    {
                        Captain captain = new Captain("token-captain", AgentRuntimeEnum.Cursor) { Model = "token-model" };
                        Mission mission = new Mission("Token mission")
                        {
                            TenantId = Constants.DefaultTenantId,
                            UserId = Constants.DefaultUserId,
                            CaptainId = captain.Id,
                            BranchName = "feature/token"
                        };
                        mission.Status = MissionStatusEnum.InProgress;
                        await testDb.Driver.Captains.CreateAsync(captain).ConfigureAwait(false);
                        await testDb.Driver.Missions.CreateAsync(mission).ConfigureAwait(false);
                        Dock dock = new Dock { BranchName = "feature/token", WorktreePath = worktreePath };

                        await handler.HandleLaunchAgentAsync(captain, mission, dock).ConfigureAwait(false);
                        string recorded = await WaitForRecordedArgsAsync(shim.ArgsFile, "token-model").ConfigureAwait(false);
                        string? tokenLine = recorded.Split('\n').Select(l => l.Trim()).FirstOrDefault(l => l.StartsWith("ARMADA_MCP_TOKEN=", StringComparison.Ordinal));
                        AssertNotNull(tokenLine, "the captain process receives ARMADA_MCP_TOKEN");
                        string token = tokenLine!.Substring("ARMADA_MCP_TOKEN=".Length);
                        AssertTrue(RunTokenService.IsRunToken(token), "a run token");
                        // The shim exits at once, and with the process the token stops.
                        AssertTrue(await AskTestHarness.WaitUntilAsync(async () => (await tokens.ResolveAsync(token).ConfigureAwait(false)).Code == RunTokenResolution.RunEndedCode, 20000).ConfigureAwait(false), "refused once the process has ended");
                        AssertFalse(Directory.Exists(Path.Combine(worktreePath, ".cursor")), "no client configuration is written into the worktree");
                    }
                    finally
                    {
                        try { Directory.Delete(worktreePath, true); } catch { }
                    }
                }
            }));

            cases.Add(CaseAsync("failed_launch_ends_its_run_token", "A launch that fails after its run token was minted and before a process starts ends the token", TestTags.Negative, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    string? token = null;
                    LoggingModule logging = CreateLogging();
                    AgentRuntimeFactory runtimes = new AgentRuntimeFactory(logging);
                    runtimes.Override(AgentRuntimeEnum.ClaudeCode, () => new ScriptedLaunchRuntime(logging, value => token = value, new InvalidOperationException("the executable is gone")));
                    AgentLifecycleHandler handler = new AgentLifecycleHandler(
                        logging, testDb.Driver, CreateSettings(), runtimes, new StubAdmiralService(), new MessageTemplateService(logging), null, null,
                        (eventType, message, entityType, entityId, captainId, missionId, vesselId, voyageId) => Task.CompletedTask);
                    RunTokenService tokens = new RunTokenService(testDb.Driver, logging);
                    handler.SetRunTokenService(tokens);
                    string worktreePath = Path.Combine(Path.GetTempPath(), "armada_failed_launch_" + Guid.NewGuid().ToString("N"));
                    Directory.CreateDirectory(worktreePath);
                    try
                    {
                        Captain captain = new Captain("failed-launch-captain", AgentRuntimeEnum.ClaudeCode);
                        Mission mission = new Mission("Failed launch mission")
                        {
                            TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId, CaptainId = captain.Id,
                            BranchName = "feature/failed-launch", Status = MissionStatusEnum.InProgress
                        };
                        await testDb.Driver.Captains.CreateAsync(captain).ConfigureAwait(false);
                        await testDb.Driver.Missions.CreateAsync(mission).ConfigureAwait(false);
                        Dock dock = new Dock { BranchName = "feature/failed-launch", WorktreePath = worktreePath };

                        await AssertThrowsAsync<InvalidOperationException>(async () =>
                        {
                            try { await handler.HandleLaunchAgentAsync(captain, mission, dock).ConfigureAwait(false); }
                            catch (Exception ex)
                            {
                                AssertTrue(LaunchEvidence.ProvesNotStarted(ex), "no process started, so the launch may be repeated");
                                throw;
                            }
                        }, "the launch fails").ConfigureAwait(false);
                        AssertNotNull(token, "the launch was handed a run token");
                        AssertEqual(RunTokenResolution.RunEndedCode, (await tokens.ResolveAsync(token!).ConfigureAwait(false)).Code, "the token ended with the launch");
                    }
                    finally
                    {
                        try { Directory.Delete(worktreePath, true); } catch { }
                    }
                }
            }));

            cases.Add(CaseAsync("launch_whose_secrets_cannot_be_recorded_is_stopped", "A launch that fails after its process started stops the process and gives everything back", TestTags.Negative, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    string? token = null;
                    LoggingModule logging = CreateLogging();
                    ScriptedLaunchRuntime runtime = new ScriptedLaunchRuntime(logging, value => token = value, null) { KeepsRunning = true };
                    AgentRuntimeFactory runtimes = new AgentRuntimeFactory(logging);
                    runtimes.Override(AgentRuntimeEnum.ClaudeCode, () => runtime);
                    StubAdmiralService admiral = new StubAdmiralService();
                    AgentLifecycleHandler handler = new AgentLifecycleHandler(
                        logging, testDb.Driver, CreateSettings(), runtimes, admiral, new MessageTemplateService(logging), null, null,
                        (eventType, message, entityType, entityId, captainId, missionId, vesselId, voyageId) => Task.CompletedTask);
                    runtime.OnProcessExited += (processId, exitCode) => handler.HandleAgentProcessExited(processId, exitCode);
                    UnrecordableSecretDelivery delivery = new UnrecordableSecretDelivery();
                    handler.SecretDelivery = new MissionSecretDelivery(testDb.Driver, delivery, delivery, logging);
                    RunTokenService tokens = new RunTokenService(testDb.Driver, logging);
                    handler.SetRunTokenService(tokens);
                    string worktreePath = Path.Combine(Path.GetTempPath(), "armada_unrecorded_launch_" + Guid.NewGuid().ToString("N"));
                    Directory.CreateDirectory(worktreePath);
                    try
                    {
                        Captain captain = new Captain("unrecorded-launch-captain", AgentRuntimeEnum.ClaudeCode);
                        Mission mission = new Mission("Unrecorded launch mission")
                        {
                            TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId, CaptainId = captain.Id, EmployeeId = "emp_unrecorded",
                            BranchName = "feature/unrecorded", Status = MissionStatusEnum.InProgress
                        };
                        await testDb.Driver.Captains.CreateAsync(captain).ConfigureAwait(false);
                        await testDb.Driver.Missions.CreateAsync(mission).ConfigureAwait(false);
                        Dock dock = new Dock { BranchName = "feature/unrecorded", WorktreePath = worktreePath };

                        await AssertThrowsAsync<InvalidOperationException>(async () =>
                        {
                            try { await handler.HandleLaunchAgentAsync(captain, mission, dock).ConfigureAwait(false); }
                            catch (Exception ex)
                            {
                                AssertFalse(LaunchEvidence.ProvesNotStarted(ex), "a process ran, though it was stopped");
                                throw;
                            }
                        }, "the launch fails, so its caller gives the captain and the mission back").ConfigureAwait(false);
                        AssertEqual(1, runtime.Stopped.Count, "the process was stopped");
                        AssertFalse(handler.IsProcessTracked(ScriptedLaunchRuntime.ProcessId), "the process is not tracked");
                        AssertEqual(0, admiral.ExitInfos.Count, "the stop is not taken for the end of the mission");
                        AssertTrue(delivery.Released, "the files of the secrets are gone");
                        AssertTrue(delivery.Ended.Contains(mission.Id), "the uses of the secrets are closed");
                        AssertNotNull(token, "the launch was handed a run token");
                        AssertEqual(RunTokenResolution.RunEndedCode, (await tokens.ResolveAsync(token!).ConfigureAwait(false)).Code, "the token ended with the launch");
                    }
                    finally
                    {
                        try { Directory.Delete(worktreePath, true); } catch { }
                    }
                }
            }));

            cases.Add(CaseAsync("process_that_ended_before_the_launch_returned_is_not_tracked", "A process that ended before its launch returned is not tracked again", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    string? token = null;
                    LoggingModule logging = CreateLogging();
                    AgentRuntimeFactory runtimes = new AgentRuntimeFactory(logging);
                    runtimes.Override(AgentRuntimeEnum.ClaudeCode, () => new ScriptedLaunchRuntime(logging, value => token = value, null));
                    AgentLifecycleHandler handler = new AgentLifecycleHandler(
                        logging, testDb.Driver, CreateSettings(), runtimes, new StubAdmiralService(), new MessageTemplateService(logging), null, null,
                        (eventType, message, entityType, entityId, captainId, missionId, vesselId, voyageId) => Task.CompletedTask);
                    string worktreePath = Path.Combine(Path.GetTempPath(), "armada_ended_launch_" + Guid.NewGuid().ToString("N"));
                    Directory.CreateDirectory(worktreePath);
                    try
                    {
                        Captain captain = new Captain("ended-launch-captain", AgentRuntimeEnum.ClaudeCode);
                        Mission mission = new Mission("Ended launch mission") { BranchName = "feature/ended" };
                        Dock dock = new Dock { BranchName = "feature/ended", WorktreePath = worktreePath };

                        int processId = await handler.HandleLaunchAgentAsync(captain, mission, dock).ConfigureAwait(false);
                        AssertTrue(handler.IsProcessExitHandled(processId), "the exit was received during the launch");
                        AssertFalse(handler.IsProcessTracked(processId), "the launch does not bring the process back");
                        AssertNull(token, "no token service, no token");
                    }
                    finally
                    {
                        try { Directory.Delete(worktreePath, true); } catch { }
                    }
                }
            }));

            cases.Add(CaseAsync("process_exit_carries_structured_provider_error", "A reported provider error decides the typed exit outcome handed to the admiral", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    AgentLifecycleHandler handler = CreateHandler(testDb.Driver, out _, out StubAdmiralService admiral);

                    RuntimeProviderError error = new RuntimeProviderError { HttpStatusCode = 429, ErrorType = "rate_limit_error", RetryAfterSeconds = 120 };
                    handler.HandleAgentProviderError(9101, error);
                    await handler.HandleAgentProcessExitedAsync(9101, 1, "cpt_test", "msn_test").ConfigureAwait(false);

                    AssertEqual(1, admiral.ExitInfos.Count, "one typed exit outcome reaches the admiral");
                    AssertEqual(1, admiral.ExitInfos[0].ExitCode);
                    AssertEqual(RuntimeFailureKindEnum.Transient, admiral.ExitInfos[0].FailureKind, "a 429 with a short Retry-After is backpressure");
                    AssertEqual(120, admiral.ExitInfos[0].ProviderError!.RetryAfterSeconds);
                }
            }));

            cases.Add(CaseAsync("process_exit_without_provider_error_is_crash", "A non-zero exit with no provider error is a crash, whatever the output said", TestTags.Negative, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    AgentLifecycleHandler handler = CreateHandler(testDb.Driver, out _, out StubAdmiralService admiral);

                    // Output that the old substring classifier read as a usage limit or an auth failure.
                    handler.HandleAgentOutput(9102, "error CS0403: billing quota 429 permission denied in BillingService.cs");
                    await handler.HandleAgentProcessExitedAsync(9102, 1, "cpt_test", "msn_test").ConfigureAwait(false);

                    // A provider error from an earlier process id never leaks into this one.
                    handler.HandleAgentProviderError(9103, new RuntimeProviderError { HttpStatusCode = 401 });
                    await handler.HandleAgentProcessExitedAsync(9103, 0, "cpt_test", "msn_test").ConfigureAwait(false);
                    await handler.HandleAgentProcessExitedAsync(9103, 2, "cpt_test", "msn_test").ConfigureAwait(false);

                    AssertEqual(3, admiral.ExitInfos.Count);
                    AssertEqual(RuntimeFailureKindEnum.Unclassified, admiral.ExitInfos[0].FailureKind, "output text never classifies");
                    AssertNull(admiral.ExitInfos[0].ProviderError);
                    AssertEqual(RuntimeFailureKindEnum.Clean, admiral.ExitInfos[1].FailureKind, "a zero exit is clean even with a provider error");
                    AssertEqual(RuntimeFailureKindEnum.Unclassified, admiral.ExitInfos[2].FailureKind, "the provider error is consumed by the exit that read it");
                }
            }));

            cases.Add(CaseAsync("agent_status_line_cannot_complete_fail_or_review", "An [ARMADA:STATUS] line cannot complete, fail, cancel, or review a mission", TestTags.Negative, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    AgentLifecycleHandler handler = CreateHandler(testDb.Driver, out _);

                    Mission mission = new Mission("Status mission");
                    mission.Status = MissionStatusEnum.InProgress;
                    await testDb.Driver.Missions.CreateAsync(mission).ConfigureAwait(false);

                    // Before the fix any state-machine-valid status named in output was applied, so printing a doc
                    // containing "[ARMADA:STATUS] Complete" completed the mission without landing.
                    MissionStatusEnum[] refused = new MissionStatusEnum[]
                    {
                        MissionStatusEnum.Complete,
                        MissionStatusEnum.Failed,
                        MissionStatusEnum.Cancelled,
                        MissionStatusEnum.Review,
                        MissionStatusEnum.WorkProduced
                    };
                    foreach (MissionStatusEnum status in refused)
                    {
                        bool changed = await handler.ApplyAgentReportedStatusAsync(mission.Id, status).ConfigureAwait(false);
                        AssertFalse(changed, status + " must not be applied from an agent status line");
                    }

                    Mission? reread = await testDb.Driver.Missions.ReadAsync(mission.Id).ConfigureAwait(false);
                    AssertEqual(MissionStatusEnum.InProgress, reread!.Status, "mission stays InProgress");

                    AssertFalse(await handler.ApplyAgentReportedStatusAsync(mission.Id, MissionStatusEnum.Testing).ConfigureAwait(false), "Testing progress cannot free execution capacity");
                    reread = await testDb.Driver.Missions.ReadAsync(mission.Id).ConfigureAwait(false);
                    AssertEqual(MissionStatusEnum.InProgress, reread!.Status);
                    reread.Status = MissionStatusEnum.Testing;
                    await testDb.Driver.Missions.UpdateAsync(reread);
                    AssertTrue(await handler.ApplyAgentReportedStatusAsync(mission.Id, MissionStatusEnum.InProgress).ConfigureAwait(false), "InProgress is agent-reportable from Testing");
                }
            }));

            cases.Add(CaseAsync("combined_output_status_line_does_not_change_status", "A status line on the combined (stderr) channel is informational only", TestTags.Negative, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    AgentLifecycleHandler handler = CreateHandler(testDb.Driver, out _);

                    Captain captain = new Captain("status-captain", AgentRuntimeEnum.Codex);
                    Mission mission = new Mission("Status mission");
                    mission.Status = MissionStatusEnum.InProgress;
                    mission.CaptainId = captain.Id;
                    captain.Assignment = mission;
                    await CaptainAssignmentFixture.CreateAsync(testDb.Driver, captain).ConfigureAwait(false);
                    await testDb.Driver.Missions.CreateAsync(mission).ConfigureAwait(false);

                    int processId = 838383;
                    RegisterTrackedProcess(handler, processId, captain.Id, mission.Id);

                    // Codex prints command output (here: cat of a doc) on stderr, which reaches only the combined channel.
                    handler.HandleAgentOutput(processId, "[ARMADA:STATUS] Testing");

                    MonotonicDeadline deadline = MonotonicDeadline.After(TimeSpan.FromSeconds(5));
                    List<ArmadaEvent> progress = new List<ArmadaEvent>();
                    while (!deadline.Passed)
                    {
                        progress = await testDb.Driver.Events.EnumerateByTypeAsync(MissionActivityEvents.Progress, 50).ConfigureAwait(false);
                        if (progress.Count > 0) break;
                        await Task.Delay(25).ConfigureAwait(false);
                    }

                    AssertEqual(1, progress.Count, "the line is still recorded as an informational progress event");
                    Mission? reread = await testDb.Driver.Missions.ReadAsync(mission.Id).ConfigureAwait(false);
                    AssertEqual(MissionStatusEnum.InProgress, reread!.Status, "only the agent's stdout may toggle the phase");
                }
            }));

            cases.Add(CaseAsync("mission_heartbeat_throttle_uses_monotonic_clock", "The mission-heartbeat write throttle measures its interval on the monotonic clock, not the wall clock", TestTags.Reliability, async () =>
            {
                // The throttle compared DateTime.UtcNow readings: a wall-clock jump let every line through, and a
                // backward NTP step suppressed writes until the clock caught up, so the mission looked stalled. Every
                // wall-clock reading here is 10 minutes after the last.
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    AgentLifecycleHandler handler = CreateHandler(testDb.Driver, out _);
                    JumpingTimeProvider time = new JumpingTimeProvider();
                    handler.Time = time;

                    AssertTrue(handler.Liveness.ShouldPersistMissionHeartbeat("msn_throttle"), "the first heartbeat is written");
                    AssertFalse(handler.Liveness.ShouldPersistMissionHeartbeat("msn_throttle"), "a second heartbeat right away is throttled despite the wall-clock jump");
                    time.Advance(TimeSpan.FromSeconds(16));
                    AssertTrue(handler.Liveness.ShouldPersistMissionHeartbeat("msn_throttle"), "written again once the interval has passed on the monotonic clock");
                    AssertFalse(handler.Liveness.ShouldPersistMissionHeartbeat("msn_throttle"), "and throttled again");
                    AssertTrue(handler.Liveness.ShouldPersistMissionHeartbeat("msn_other"), "missions are throttled independently");
                }
            }));

            cases.Add(CaseAsync("handled_process_exit_retention_uses_monotonic_clock", "A handled process exit is remembered for 5 minutes of monotonic time; a wall-clock jump does not forget it early", TestTags.Reliability, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    AgentLifecycleHandler handler = CreateHandler(testDb.Driver, out _);
                    JumpingTimeProvider time = new JumpingTimeProvider();
                    handler.Time = time;
                    int processId = 919191;
                    RegisterTrackedProcess(handler, processId, "cpt_retention", "msn_retention");

                    handler.HandleAgentProcessExited(processId, 0);
                    AssertTrue(handler.IsProcessExitHandled(processId), "the exit is remembered right after it was handled, despite the wall-clock jump");
                    time.Advance(TimeSpan.FromMinutes(4));
                    AssertTrue(handler.IsProcessExitHandled(processId), "still remembered inside the 5-minute retention");
                    time.Advance(TimeSpan.FromMinutes(2));
                    AssertFalse(handler.IsProcessExitHandled(processId), "pruned once 5 minutes have passed on the monotonic clock");
                }
            }));

            cases.Add(CaseAsync("handle_agent_heartbeat_updates_mission_heartbeat_and_voyage_timestamps", "HandleAgentHeartbeat moves the mission heartbeat and the voyage, not the mission's LastUpdateUtc version (R17-1.6)", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    AgentLifecycleHandler handler = CreateHandler(testDb.Driver, out _);

                    Captain captain = new Captain("heartbeat-captain", AgentRuntimeEnum.Cursor);
                    await CaptainAssignmentFixture.CreateAsync(testDb.Driver, captain).ConfigureAwait(false);

                    Voyage voyage = new Voyage("Heartbeat voyage", "Telemetry proof");
                    await testDb.Driver.Voyages.CreateAsync(voyage).ConfigureAwait(false);

                    Mission mission = new Mission("Heartbeat mission")
                    {
                        VoyageId = voyage.Id
                    };
                    await testDb.Driver.Missions.CreateAsync(mission).ConfigureAwait(false);

                    Mission? beforeMission = await testDb.Driver.Missions.ReadAsync(mission.Id).ConfigureAwait(false);
                    Voyage? beforeVoyage = await testDb.Driver.Voyages.ReadAsync(voyage.Id).ConfigureAwait(false);
                    AssertNotNull(beforeMission);
                    AssertNotNull(beforeVoyage);

                    RegisterTrackedProcess(handler, 424242, captain.Id, mission.Id);

                    await Task.Delay(20).ConfigureAwait(false);
                    handler.HandleAgentHeartbeat(424242, "still running");

                    await WaitForConditionAsync(async () =>
                    {
                        Captain? refreshedCaptain = await testDb.Driver.Captains.ReadAsync(captain.Id).ConfigureAwait(false);
                        Mission? refreshedMission = await testDb.Driver.Missions.ReadAsync(mission.Id).ConfigureAwait(false);
                        Voyage? refreshedVoyage = await testDb.Driver.Voyages.ReadAsync(voyage.Id).ConfigureAwait(false);

                        return refreshedCaptain?.LastHeartbeatUtc.HasValue == true
                            && refreshedMission != null
                            && refreshedMission.LastHeartbeatUtc.HasValue
                            && refreshedVoyage != null
                            && refreshedVoyage.LastUpdateUtc > beforeVoyage!.LastUpdateUtc;
                    }).ConfigureAwait(false);
                    AssertEqual(beforeMission!.LastUpdateUtc, (await testDb.Driver.Missions.ReadAsync(mission.Id).ConfigureAwait(false))!.LastUpdateUtc,
                        "the heartbeat is not a change to the mission");
                }
            }));

            cases.Add(CaseAsync("silent_process_refreshes_liveness_not_heartbeat", "Silent running process refreshes process-liveness but not the output heartbeat", TestTags.Negative, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    AgentLifecycleHandler handler = CreateHandler(testDb.Driver, out ArmadaSettings settings);
                    settings.HeartbeatIntervalSeconds = 5;

                    Captain captain = new Captain("silent-heartbeat-captain", AgentRuntimeEnum.Cursor);
                    await CaptainAssignmentFixture.CreateAsync(testDb.Driver, captain).ConfigureAwait(false);

                    Voyage voyage = new Voyage("Silent heartbeat voyage", "Telemetry proof");
                    await testDb.Driver.Voyages.CreateAsync(voyage).ConfigureAwait(false);

                    Mission mission = new Mission("Silent heartbeat mission")
                    {
                        VoyageId = voyage.Id
                    };
                    await testDb.Driver.Missions.CreateAsync(mission).ConfigureAwait(false);

                    Mission? beforeMission = await testDb.Driver.Missions.ReadAsync(mission.Id).ConfigureAwait(false);
                    Voyage? beforeVoyage = await testDb.Driver.Voyages.ReadAsync(voyage.Id).ConfigureAwait(false);
                    AssertNotNull(beforeMission);
                    AssertNotNull(beforeVoyage);

                    using Process process = StartSilentProcess();
                    RegisterTrackedProcess(handler, process.Id, captain.Id, mission.Id);
                    StartTrackedProcessHeartbeat(handler, process.Id, captain.Id, mission.Id);

                    try
                    {
                        await WaitForConditionAsync(async () =>
                        {
                            Captain? refreshedCaptain = await testDb.Driver.Captains.ReadAsync(captain.Id).ConfigureAwait(false);
                            Mission? refreshedMission = await testDb.Driver.Missions.ReadAsync(mission.Id).ConfigureAwait(false);
                            Voyage? refreshedVoyage = await testDb.Driver.Voyages.ReadAsync(voyage.Id).ConfigureAwait(false);

                            // The liveness loop refreshes process-liveness for a merely-alive process.
                            return refreshedCaptain?.LastProcessAliveUtc.HasValue == true;
                        }, TimeSpan.FromSeconds(8)).ConfigureAwait(false);

                        // Invariant behind the stall-detection fix: a silent-but-alive process
                        // refreshes process-liveness but must NOT advance the output heartbeat,
                        // otherwise a stalled agent would be masked.
                        Captain? afterCaptain = await testDb.Driver.Captains.ReadAsync(captain.Id).ConfigureAwait(false);
                        AssertNotNull(afterCaptain);
                        AssertNotNull(afterCaptain!.LastProcessAliveUtc, "process-liveness refreshed for a silent process");
                        AssertNull(afterCaptain.LastHeartbeatUtc, "output heartbeat NOT advanced by a silent process");
                    }
                    finally
                    {
                        try
                        {
                            if (!process.HasExited)
                            {
                                process.Kill(entireProcessTree: true);
                                process.WaitForExit(5000);
                            }
                        }
                        catch { }
                    }
                }
            }));

            cases.Add(CaseAsync("stopping_old_liveness_loop_preserves_replacement", "Stopping an old liveness loop does not remove its replacement", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                AgentLifecycleHandler handler = CreateHandler(testDb.Driver, out _);
                using Process process = StartSilentProcess();
                const string captainId = "heartbeat-owner";
                const string missionId = "heartbeat-mission";
                RegisterTrackedProcess(handler, process.Id, captainId, missionId);

                System.Collections.Concurrent.ConcurrentDictionary<int, CancellationTokenSource> loops =
                    GetProcessHeartbeatLoops(handler);
                try
                {
                    for (int attempt = 0; attempt < 128; attempt++)
                    {
                        StartTrackedProcessHeartbeat(handler, process.Id, captainId, missionId);
                        StopTrackedProcessHeartbeat(handler, process.Id);
                        StartTrackedProcessHeartbeat(handler, process.Id, captainId, missionId);

                        await Task.Yield();
                        AssertTrue(loops.TryGetValue(process.Id, out CancellationTokenSource? current),
                            "The replacement liveness loop must remain registered after the old loop stops (attempt " + attempt + ").");
                        AssertFalse(current!.IsCancellationRequested,
                            "The old loop must not cancel its replacement (attempt " + attempt + ").");

                        StopTrackedProcessHeartbeat(handler, process.Id);
                    }
                }
                finally
                {
                    StopTrackedProcessHeartbeat(handler, process.Id);
                    try
                    {
                        process.Kill(entireProcessTree: true);
                        process.WaitForExit(5000);
                    }
                    catch { }
                }
            }));

            cases.Add(CaseAsync("get_and_clear_mission_output_prefers_final_artifact", "GetAndClearMissionOutput prefers final message artifact over streamed output", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    AgentLifecycleHandler handler = CreateHandler(testDb.Driver, out _);
                    string missionId = "msn_final_output_prefers_artifact";
                    string artifactDirectory = Path.Combine(Path.GetTempPath(), "armada_final_output_" + Guid.NewGuid().ToString("N"));
                    string artifactPath = Path.Combine(artifactDirectory, missionId + ".txt");
                    Directory.CreateDirectory(artifactDirectory);

                    try
                    {
                        SeedMissionOutput(handler, missionId, "streamed intermediate output");
                        RegisterFinalMessageArtifact(handler, missionId, artifactPath);
                        await File.WriteAllTextAsync(artifactPath, "[ARMADA:RESULT] COMPLETE\ncanonical final response").ConfigureAwait(false);

                        string? output = handler.GetAndClearMissionOutput(missionId);

                        AssertNotNull(output);
                        AssertContains("canonical final response", output!, "Canonical final response should win over streamed output");
                        AssertFalse(output!.Contains("streamed intermediate output", StringComparison.Ordinal), "Stream noise should not be persisted as AgentOutput when a final artifact exists");
                        AssertFalse(File.Exists(artifactPath), "Final message artifact should be deleted after retrieval");
                    }
                    finally
                    {
                        try { Directory.Delete(artifactDirectory, true); } catch { }
                    }
                }
            }));

            cases.Add(CaseAsync("handle_agent_output_stores_papercut_marker_as_event", "HandleAgentOutput stores a papercut marker as an event", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    AgentLifecycleHandler handler = CreateHandler(testDb.Driver, out _);

                    Vessel vessel = new Vessel("PapercutVessel", "https://github.com/test/papercut");
                    Voyage voyage = new Voyage("Papercut voyage");
                    Captain captain = new Captain("papercut-captain", AgentRuntimeEnum.Cursor);
                    Mission mission = new Mission("Papercut mission");
                    mission.VesselId = vessel.Id;
                    mission.VoyageId = voyage.Id;
                    mission.EmployeeName = "Worker";
                    mission.CaptainId = captain.Id;
                    captain.Assignment = mission;

                    await testDb.Driver.Vessels.CreateAsync(vessel).ConfigureAwait(false);
                    await testDb.Driver.Voyages.CreateAsync(voyage).ConfigureAwait(false);
                    await CaptainAssignmentFixture.CreateAsync(testDb.Driver, captain).ConfigureAwait(false);
                    await testDb.Driver.Missions.CreateAsync(mission).ConfigureAwait(false);

                    int processId = 828282;
                    RegisterTrackedProcess(handler, processId, captain.Id, mission.Id);

                    handler.HandleAgentOutput(
                        processId,
                        "[ARMADA:PAPERCUT] {\"category\":\"MissingDoc\",\"severity\":\"Medium\",\"title\":\"README names a build command that does not exist\",\"path\":\"README.md\"}");

                    List<Papercut> stored = await WaitForPapercutEventsAsync(testDb.Driver, 1).ConfigureAwait(false);

                    AssertEqual(1, stored.Count, "The marker line should produce exactly one papercut event");

                    Papercut papercut = stored[0];
                    AssertEqual(PapercutCategoryEnum.MissingDoc, papercut.Category, "Stored papercut category");
                    AssertEqual(PapercutSeverityEnum.Medium, papercut.Severity, "Stored papercut severity");
                    AssertEqual("README.md", papercut.Path, "Stored papercut path");

                    // The admiral supplies the context, never the captain.
                    AssertEqual(mission.Id, papercut.MissionId, "Admiral-supplied mission id");
                    AssertEqual(captain.Id, papercut.CaptainId, "Admiral-supplied captain id");
                    AssertEqual(vessel.Id, papercut.VesselId, "Admiral-supplied vessel id");
                    AssertEqual(voyage.Id, papercut.VoyageId, "Admiral-supplied voyage id");
                    AssertEqual("Cursor", papercut.Runtime, "Admiral-supplied runtime");

                    // A papercut is not progress: it must not be recorded as a progress event.
                    List<ArmadaEvent> progress = await testDb.Driver.Events.EnumerateByTypeAsync(MissionActivityEvents.Progress, 50).ConfigureAwait(false);
                    AssertEqual(0, progress.Count, "A papercut must not be recorded as a progress event");
                }
            }));

            cases.Add(CaseAsync("handle_agent_output_ignores_papercut_from_judge_mission", "HandleAgentOutput ignores a papercut from a judge mission", TestTags.Negative, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    AgentLifecycleHandler handler = CreateHandler(testDb.Driver, out _);

                    Vessel vessel = new Vessel("PapercutJudgeVessel", "https://github.com/test/papercut-judge");
                    Captain captain = new Captain("papercut-judge-captain", AgentRuntimeEnum.Cursor);
                    Mission mission = new Mission("Judge mission");
                    mission.VesselId = vessel.Id;
                    mission.EmployeeName = "Judge";
                    mission.CaptainId = captain.Id;
                    captain.Assignment = mission;

                    await testDb.Driver.Vessels.CreateAsync(vessel).ConfigureAwait(false);
                    await CaptainAssignmentFixture.CreateAsync(testDb.Driver, captain).ConfigureAwait(false);
                    await testDb.Driver.Missions.CreateAsync(mission).ConfigureAwait(false);

                    int processId = 838383;
                    RegisterTrackedProcess(handler, processId, captain.Id, mission.Id);

                    handler.HandleAgentOutput(
                        processId,
                        "[ARMADA:PAPERCUT] {\"category\":\"RepoFriction\",\"severity\":\"Low\",\"title\":\"the code under review is hard to follow\"}");

                    await Task.Delay(750).ConfigureAwait(false);

                    List<Papercut> stored = await CurrentPapercutEventsAsync(testDb.Driver).ConfigureAwait(false);

                    AssertEqual(0, stored.Count, "A judge reports through its verdict, not through papercuts");
                }
            }));

            cases.Add(CaseAsync("handle_agent_output_caps_stored_papercuts_per_mission", "HandleAgentOutput caps stored papercuts per mission", TestTags.Negative, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    AgentLifecycleHandler handler = CreateHandler(testDb.Driver, out _);

                    Vessel vessel = new Vessel("PapercutCapVessel", "https://github.com/test/papercut-cap");
                    Captain captain = new Captain("papercut-cap-captain", AgentRuntimeEnum.Cursor);
                    Mission mission = new Mission("Capped mission");
                    mission.VesselId = vessel.Id;
                    mission.EmployeeName = "Worker";
                    mission.CaptainId = captain.Id;
                    captain.Assignment = mission;

                    await testDb.Driver.Vessels.CreateAsync(vessel).ConfigureAwait(false);
                    await CaptainAssignmentFixture.CreateAsync(testDb.Driver, captain).ConfigureAwait(false);
                    await testDb.Driver.Missions.CreateAsync(mission).ConfigureAwait(false);

                    int processId = 848484;
                    RegisterTrackedProcess(handler, processId, captain.Id, mission.Id);

                    for (int i = 0; i < 18; i++)
                    {
                        handler.HandleAgentOutput(
                            processId,
                            "[ARMADA:PAPERCUT] {\"category\":\"Other\",\"severity\":\"Low\",\"title\":\"complaint number " + i + "\"}");
                    }

                    await WaitForPapercutEventsAsync(testDb.Driver, 10).ConfigureAwait(false);
                    await Task.Delay(500).ConfigureAwait(false);

                    List<Papercut> stored = await CurrentPapercutEventsAsync(testDb.Driver).ConfigureAwait(false);

                    AssertEqual(10, stored.Count, "The per-mission cap must bound how many reports one mission can store");
                }
            }));

            foreach (AgentRuntimeEnum runtimeType in new[] { AgentRuntimeEnum.ApiEndpoint, AgentRuntimeEnum.Codex })
            {
                AgentRuntimeEnum captured = runtimeType;
                cases.Add(CaseAsync("restore_harbor_mission_" + captured, "Admiral restart reattaches " + captured + " ownership and callbacks without relaunch", TestTags.Reliability, async () =>
                {
                    using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                    {
                        AgentLifecycleHandler handler = CreateHandler(testDb.Driver, out ArmadaSettings settings, out StubAdmiralService admiral);
                        HarborMissionSeed seed = await SeedHarborMissionAsync(testDb.Driver, settings, captured).ConfigureAwait(false);
                        List<Armada.Core.Harbor.HarborMessage> sent = new List<Armada.Core.Harbor.HarborMessage>();
                        HarborConnectionManager manager = new HarborConnectionManager(new HarborService(testDb.Driver, CreateLogging()), CreateLogging(), null);
                        handler.SetHarborConnections(manager);
                        AssertEqual(1, await handler.RestoreHarborMissionsAsync().ConfigureAwait(false), "one durable mission restored");
                        AssertEqual(0, await handler.RestoreHarborMissionsAsync().ConfigureAwait(false), "restoring twice is idempotent");
                        AssertTrue(handler.IsProcessTracked(seed.Captain.ProcessId!.Value), "synthetic PID is tracked without an OS probe");
                        Armada.Core.Harbor.HarborHandshakeAck ack = await manager.OnHandshakeAsync(new Armada.Core.Harbor.HarborHandshake
                        {
                            ProtocolVersion = Armada.Core.Harbor.HarborProtocol.Version,
                            HarborId = seed.Dock.HarborId!, Name = "Restart rig", LiveJobIds = new List<string> { seed.Job.JobId }, JobOutboxEpoch = "existing-harbor-process"
                        }, null, null, (message, _) => { sent.Add(message); return Task.CompletedTask; }).ConfigureAwait(false);
                        AssertTrue(ack.OwnedJobIds!.Contains(seed.Job.JobId), "Harbor must keep the original job alive");
                        AssertEqual(0, sent.Count, "reattachment sends neither a launch nor a kill");
                        Mission after = (await testDb.Driver.Missions.ReadAsync(seed.Mission.Id).ConfigureAwait(false))!;
                        AssertEqual(seed.Mission.StartedUtc, after.StartedUtc, "original start time retained");
                        AssertEqual(seed.Mission.BranchName, after.BranchName, "original branch retained");
                        AssertEqual(seed.Dock.Id, after.DockId, "same dock retained");
                        AssertEqual(0, after.RedispatchAttempts, "reattachment is not another execution attempt");
                        AssertEqual("uncommitted work", File.ReadAllText(Path.Combine(seed.Dock.WorktreePath!, "work.txt")), "worktree is untouched");
                        await manager.OnMessageAsync(seed.Dock.HarborId!, new Armada.Core.Harbor.HarborOutput { JobId = seed.Job.JobId, Stream = Armada.Core.Harbor.HarborOutputStreamEnum.FinalMessage, Data = "[ARMADA:RESULT] COMPLETE\nPreserved run finished." }).ConfigureAwait(false);
                        await manager.OnMessageAsync(seed.Dock.HarborId!, new Armada.Core.Harbor.HarborExited { JobId = seed.Job.JobId, ExitCode = 0 }).ConfigureAwait(false);
                        await WaitForConditionAsync(() => Task.FromResult(admiral.ExitInfos.Count == 1)).ConfigureAwait(false);
                        AssertEqual(0, admiral.ExitInfos[0].ExitCode, "original completion reaches normal lifecycle");
                        AssertContains("Preserved run finished", handler.GetAndClearMissionOutput(seed.Mission.Id) ?? "", "final artifact is delivered");
                        AssertFalse(manager.IsProcessTracked(seed.Captain.ProcessId.Value), "completion clears remote ownership");
                        AssertContains("Admiral reattached", File.ReadAllText(Path.Combine(settings.LogDirectory, "missions", seed.Mission.Id + ".log")), "reattachment is distinguished from a new launch");
                    }
                }));
            }

            foreach (bool claimed in new[] { false, true })
            {
                bool captured = claimed;
                cases.Add(CaseAsync("restore_harbor_mission_durable_exit_" + captured, "A durable exit is replayed even when the old Admiral already claimed it: " + captured, TestTags.Reliability, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    AgentLifecycleHandler handler = CreateHandler(testDb.Driver, out ArmadaSettings settings, out StubAdmiralService admiral);
                    HarborMissionSeed seed = await SeedHarborMissionAsync(testDb.Driver, settings, AgentRuntimeEnum.ApiEndpoint).ConfigureAwait(false);
                    if (captured)
                    {
                        seed.Mission.ProcessId = null;
                        await testDb.Driver.Missions.UpdateAsync(seed.Mission).ConfigureAwait(false);
                    }
                    seed.Job.EndedUtc = DateTime.UtcNow;
                    seed.Job.ExitCode = 0;
                    seed.Job.Outcome = HarborJobOutcomeEnum.Succeeded;
                    await testDb.Driver.HarborJobs.UpdateAsync(seed.Job).ConfigureAwait(false);
                    string final = Path.Combine(settings.LogDirectory, "final-messages", seed.Mission.Id + ".txt");
                    Directory.CreateDirectory(Path.GetDirectoryName(final)!);
                    File.WriteAllText(final, "[ARMADA:RESULT] COMPLETE\nDurable final result.");
                    HarborConnectionManager manager = new HarborConnectionManager(new HarborService(testDb.Driver, CreateLogging()), CreateLogging(), null);
                    handler.SetHarborConnections(manager);
                    // The replay waits for the Harbor to reconnect; none does here, so it runs once the (shortened) wait ends.
                    handler.RecordedExitReplayWait = TimeSpan.FromMilliseconds(300);
                    AssertEqual(1, await handler.RestoreHarborMissionsAsync().ConfigureAwait(false));
                    await Task.Delay(100).ConfigureAwait(false);
                    AssertEqual(0, admiral.ExitInfos.Count, "the exit is not replayed while the Harbor is still away");
                    await WaitForConditionAsync(() => Task.FromResult(admiral.ExitInfos.Count == 1)).ConfigureAwait(false);
                    AssertEqual(0, manager.OwnedJobIds(seed.Dock.HarborId!).Count, "ended job is not advertised as live");
                    AssertContains("Durable final result", handler.GetAndClearMissionOutput(seed.Mission.Id) ?? "");
                }
            }));
            }

            foreach (string reason in new[] { "cancelled", "wrong-process", "wrong-captain", "stopped", "inactive-dock" })
            {
                string captured = reason;
                cases.Add(CaseAsync("restore_harbor_mission_rejects_" + captured, "Restart does not adopt a " + captured + " job", TestTags.Negative, async () =>
                {
                    using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                    {
                        AgentLifecycleHandler handler = CreateHandler(testDb.Driver, out ArmadaSettings settings);
                        HarborMissionSeed seed = await SeedHarborMissionAsync(testDb.Driver, settings, AgentRuntimeEnum.ApiEndpoint).ConfigureAwait(false);
                        if (captured == "cancelled") seed.Mission.Status = MissionStatusEnum.Cancelled;
                        if (captured == "wrong-process") seed.Mission.ProcessId++;
                        if (captured == "wrong-captain") seed.Job.CaptainId = "different-captain";
                        if (captured == "stopped") { seed.Job.StopRequested = true; seed.Job.EndedUtc = DateTime.UtcNow; }
                        if (captured == "inactive-dock") seed.Dock.Active = false;
                        await testDb.Driver.Missions.UpdateAsync(seed.Mission).ConfigureAwait(false);
                        await testDb.Driver.HarborJobs.UpdateAsync(seed.Job).ConfigureAwait(false);
                        await testDb.Driver.Docks.UpdateAsync(seed.Dock).ConfigureAwait(false);
                        HarborConnectionManager manager = new HarborConnectionManager(new HarborService(testDb.Driver, CreateLogging()), CreateLogging(), null);
                        handler.SetHarborConnections(manager);
                        AssertEqual(0, await handler.RestoreHarborMissionsAsync().ConfigureAwait(false));
                        AssertEqual(0, manager.OwnedJobIds(seed.Dock.HarborId!).Count);
                    }
                }));
            }

            cases.Add(CaseAsync("one_captain_restores_three_harbor_assignments", "A restarted captain reattaches all three Harbor missions and keeps their process/output ownership separate", TestTags.Reliability, async () =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync();
                AgentLifecycleHandler handler = CreateHandler(db.Driver, out ArmadaSettings settings);
                List<HarborMissionSeed> seeds = new List<HarborMissionSeed>();
                for (int i = 0; i < 3; i++) seeds.Add(await SeedHarborMissionAsync(db.Driver, settings, AgentRuntimeEnum.ApiEndpoint, "_slot" + i));
                Captain owner = seeds[0].Captain;
                owner.MaxConcurrency = 3;
                await CaptainAssignmentFixture.UpdateAsync(db.Driver, owner, updateConcurrency: true);
                foreach (HarborMissionSeed seed in seeds)
                {
                    seed.Mission.CaptainId = owner.Id;
                    seed.Job.CaptainId = owner.Id;
                    await db.Driver.Missions.UpdateAsync(seed.Mission);
                    await db.Driver.HarborJobs.UpdateAsync(seed.Job);
                }
                await db.Driver.Captains.ReconcileMissionSlotsAsync();
                HarborConnectionManager manager = new HarborConnectionManager(new HarborService(db.Driver, CreateLogging()), CreateLogging(), null);
                handler.SetHarborConnections(manager);
                AssertEqual(3, await handler.RestoreHarborMissionsAsync());
                AssertEqual(0, await handler.RestoreHarborMissionsAsync(), "repeat restore is idempotent");
                List<int> pids = new List<int>();
                for (int i = 0; i < seeds.Count; i++)
                {
                    Mission mission = (await db.Driver.Missions.ReadAsync(seeds[i].Mission.Id))!;
                    pids.Add(mission.ProcessId!.Value);
                    AssertEqual(mission.ProcessId, await db.Driver.Captains.ReadMissionProcessAsync(owner.Id, mission.Id));
                    await manager.OnMessageAsync(seeds[i].Dock.HarborId!, new Armada.Core.Harbor.HarborOutput { JobId = seeds[i].Job.JobId, Data = "only-slot-" + i });
                    string output = handler.GetAndClearMissionOutput(mission.Id) ?? "";
                    AssertContains("only-slot-" + i, output);
                    foreach (int other in Enumerable.Range(0, 3).Where(n => n != i)) AssertFalse(output.Contains("only-slot-" + other));
                }
                AssertEqual(3, pids.Distinct().Count());
                handler.DetachHarborMissions();
                AgentLifecycleHandler next = CreateHandler(db.Driver, out _);
                HarborConnectionManager nextManager = new HarborConnectionManager(new HarborService(db.Driver, CreateLogging()), CreateLogging(), null);
                next.SetHarborConnections(nextManager);
                AssertEqual(3, await next.RestoreHarborMissionsAsync(), "a fresh handler restores every slot again");
                AssertEqual(3, (await db.Driver.Captains.ReadAsync(owner.Id))!.ActiveMissionCount);
                next.DetachHarborMissions();
            }));

            cases.Add(CaseAsync("unconfirmed_stop_is_restored_until_owned_exit", "Restart retains an unconfirmed stop and intentional exit does not trigger mission completion", TestTags.Reliability, async () =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                AgentLifecycleHandler handler = CreateHandler(db.Driver, out ArmadaSettings settings, out StubAdmiralService admiral);
                HarborMissionSeed seed = await SeedHarborMissionAsync(db.Driver, settings, AgentRuntimeEnum.ApiEndpoint).ConfigureAwait(false);
                seed.Job.StopRequested = true;
                await db.Driver.HarborJobs.UpdateAsync(seed.Job).ConfigureAwait(false);
                HarborConnectionManager manager = new HarborConnectionManager(new HarborService(db.Driver, CreateLogging()), CreateLogging(), null);
                handler.SetHarborConnections(manager);
                AssertEqual(1, await handler.RestoreHarborMissionsAsync().ConfigureAwait(false));
                bool disconnected = false;
                try { await handler.HandleStopAgentAsync(seed.Captain).ConfigureAwait(false); }
                catch (InvalidOperationException) { disconnected = true; }
                AssertTrue(disconnected);
                AssertTrue(handler.IsProcessTracked(seed.Captain.ProcessId!.Value), "Failed stop retains mission routing.");
                await manager.OnHandshakeAsync(new Armada.Core.Harbor.HarborHandshake { ProtocolVersion = Armada.Core.Harbor.HarborProtocol.Version, HarborId = seed.Dock.HarborId!, Name = "stop-owner", LiveJobIds = new List<string> { seed.Job.JobId } }, null, null,
                    async (message, token) =>
                    {
                        if (message is Armada.Core.Harbor.HarborKillRequest kill)
                            await manager.OnMessageAsync(seed.Dock.HarborId!, new Armada.Core.Harbor.HarborExited { JobId = kill.JobId, ExitCode = 137 }, token).ConfigureAwait(false);
                    }).ConfigureAwait(false);
                await handler.HandleStopAgentAsync(seed.Captain).ConfigureAwait(false);
                AssertFalse(handler.IsProcessTracked(seed.Captain.ProcessId.Value));
                AssertEqual(0, admiral.ExitInfos.Count, "An intentional stop is not an independent crash/completion callback.");
                AssertEqual(0, (await db.Driver.Missions.ReadAsync(seed.Mission.Id).ConfigureAwait(false))!.RedispatchAttempts);
            }));

            cases.Add(CaseAsync("freeze_stops_its_missions_on_the_harbor", "A freeze with cancel kills the Harbor jobs of the missions in its scope and no other", TestTags.Positive, async () =>
            {
                using LineageFixture fx = await LineageFixture.CreateAsync().ConfigureAwait(false);
                AgentLifecycleHandler handler = CreateHandler(fx.Db, out ArmadaSettings settings);
                List<HarborMissionSeed> seeds = new List<HarborMissionSeed>();
                List<string> killed = new List<string>();
                HarborConnectionManager manager = new HarborConnectionManager(new HarborService(fx.Db, CreateLogging()), CreateLogging(), null);
                foreach (Employee employee in new[] { fx.Report, fx.Other })
                {
                    HarborMissionSeed seed = await SeedHarborMissionAsync(fx.Db, settings, AgentRuntimeEnum.ApiEndpoint, "_" + seeds.Count).ConfigureAwait(false);
                    seed.Mission.TenantId = Constants.DefaultTenantId;
                    seed.Mission.EmployeeId = employee.Id;
                    await fx.Db.Missions.UpdateAsync(seed.Mission).ConfigureAwait(false);
                    seeds.Add(seed);
                }

                handler.SetHarborConnections(manager);
                AssertEqual(2, await handler.RestoreHarborMissionsAsync().ConfigureAwait(false));
                foreach (HarborMissionSeed seed in seeds)
                {
                    await manager.OnHandshakeAsync(new Armada.Core.Harbor.HarborHandshake { ProtocolVersion = Armada.Core.Harbor.HarborProtocol.Version, HarborId = seed.Dock.HarborId!, Name = "freeze", LiveJobIds = new List<string> { seed.Job.JobId } }, null, null,
                        async (message, token) =>
                        {
                            if (message is not Armada.Core.Harbor.HarborKillRequest kill) return;
                            lock (killed) killed.Add(kill.JobId);
                            await manager.OnMessageAsync(seed.Dock.HarborId!, new Armada.Core.Harbor.HarborExited { JobId = kill.JobId, ExitCode = 137 }, token).ConfigureAwait(false);
                        }).ConfigureAwait(false);
                }

                fx.Captains.OnStopAgent = handler.HandleStopAgentAsync;
                fx.Freezes.Register(new FreezableMissions(fx.Db, fx.Captains, null, fx.Admiral.LandingHolds));
                FreezeDetail placed = await fx.Freezes.PlaceAsync(fx.Admin, new FreezeRequest { Scope = FreezeScopeEnum.Subtree, ScopeId = fx.Executive.Id, Cancel = true, Reason = "stop" }, "test").ConfigureAwait(false);
                AssertEqual(0, placed.Failures.Count);
                AssertEqual(seeds[0].Job.JobId, killed.Single(), "only the job below the frozen executive");
                AssertEqual(MissionStatusEnum.InProgress, (await fx.Db.Missions.ReadAsync(seeds[1].Mission.Id).ConfigureAwait(false))!.Status, "the other executive's mission runs on");
                handler.DetachHarborMissions();
            }));

            cases.Add(CaseAsync("untracked_harbor_stop_never_falls_back_to_local_pid", "A missing remote map refuses local PID fallback; a confirmed remote exit makes repeated stop safe", TestTags.Negative, async () =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                AgentLifecycleHandler handler = CreateRoutedValidationHandler(db.Driver, out ArmadaSettings settings, out _);
                HarborMissionSeed seed = await SeedHarborMissionAsync(db.Driver, settings, AgentRuntimeEnum.ClaudeCode).ConfigureAwait(false);
                bool refused = false;
                try { await handler.HandleStopAgentAsync(seed.Captain).ConfigureAwait(false); }
                catch (InvalidOperationException ex) { refused = ex.Message.Contains("Local PID fallback is prohibited"); }
                AssertTrue(refused, "Never create a local runtime for a lost remote process handle.");
                seed.Job.StopRequested = true;
                seed.Job.EndedUtc = DateTime.UtcNow;
                await db.Driver.HarborJobs.UpdateAsync(seed.Job).ConfigureAwait(false);
                await handler.HandleStopAgentAsync(seed.Captain).ConfigureAwait(false);
                await handler.HandleStopAgentAsync(seed.Captain).ConfigureAwait(false);
            }));

            cases.Add(CaseAsync("restored_stop_intent_suppresses_late_exit", "An exit replayed after restart honors persisted stop intent without a second stop call", TestTags.Reliability, async () =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                AgentLifecycleHandler handler = CreateHandler(db.Driver, out ArmadaSettings settings, out StubAdmiralService admiral);
                HarborMissionSeed seed = await SeedHarborMissionAsync(db.Driver, settings, AgentRuntimeEnum.ApiEndpoint).ConfigureAwait(false);
                seed.Job.StopRequested = true;
                await db.Driver.HarborJobs.UpdateAsync(seed.Job).ConfigureAwait(false);
                HarborConnectionManager manager = new HarborConnectionManager(new HarborService(db.Driver, CreateLogging()), CreateLogging(), null);
                handler.SetHarborConnections(manager);
                AssertEqual(1, await handler.RestoreHarborMissionsAsync().ConfigureAwait(false));
                await manager.OnMessageAsync(seed.Dock.HarborId!, new HarborExited { JobId = seed.Job.JobId, ExitCode = 137 }).ConfigureAwait(false);
                await Task.Delay(100).ConfigureAwait(false);
                AssertEqual(0, admiral.ExitInfos.Count, "Persisted intentional stops are not crashes or successful product completion.");
                AssertFalse(handler.IsProcessTracked(seed.Captain.ProcessId!.Value));
            }));

            foreach (DutyEnum duty in new[] { DutyEnum.Build, DutyEnum.Operate })
            {
                DutyEnum captured = duty;
                cases.Add(CaseAsync("launch_row_failure_backs_off_" + captured, "A " + captured + " mission whose job row is refused sends nothing and waits without spending an allowance; after a restart it launches once and keeps its job", TestTags.Reliability, async () =>
                {
                    using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                    HarborJobAdmiral first = new HarborJobAdmiral(db);
                    first.Settings.RequireHarborForLaunch = true;
                    Mission mission = await first.CreateMissionAsync(captured).ConfigureAwait(false);
                    await first.LinkAsync(true).ConfigureAwait(false);

                    await using HarborJobTableFault fault = await HarborJobTableFault.StartAsync(db, "INSERT").ConfigureAwait(false);
                    AssertFalse(await first.TryLaunchAsync(mission.Id).ConfigureAwait(false));
                    AssertEqual(0, first.Launches.Count, "nothing was sent");
                    AssertEqual(0, first.Manager.OwnedJobIds(HarborJobAdmiral.HarborId).Count, "nothing is tracked");
                    Mission waiting = await first.ReadAsync(mission.Id).ConfigureAwait(false);
                    AssertEqual(MissionStatusEnum.Pending, waiting.Status, waiting.FailureReason);
                    AssertNull(waiting.LaunchIntentUtc);
                    AssertNull(waiting.LaunchJobId);
                    AssertEqual(0, waiting.RedispatchAttempts + waiting.StallRecoveryAttempts + waiting.HostLostRecoveries + waiting.ModelTimeoutRecoveries, "no allowance was spent");
                    List<RecoveryStateEntry> backoff = await db.Driver.RecoveryState.EnumerateAsync(RecoveryStateKinds.LaunchFailure).ConfigureAwait(false);
                    AssertEqual(mission.Id, backoff.Single().Key, "the mission waits in the launch backoff");
                    AssertContains("job record could not be stored", backoff[0].PayloadJson, "with the reason");

                    await fault.LiftAsync().ConfigureAwait(false);
                    HarborJobAdmiral second = new HarborJobAdmiral(db, first.Settings);
                    AssertEqual(0, await second.Handler.RestoreHarborMissionsAsync().ConfigureAwait(false), "there is no job to restore");
                    await second.LinkAsync(true).ConfigureAwait(false);
                    AssertTrue(await second.TryLaunchAsync(mission.Id).ConfigureAwait(false));
                    Mission running = await second.ReadAsync(mission.Id).ConfigureAwait(false);
                    string jobId = second.Launches.Single().JobId;
                    AssertEqual(jobId, running.LaunchJobId, "the mission names the job that was sent");
                    AssertNull(running.LaunchIntentUtc, "the intent ended with the launch; the id stays");
                    AssertEqual(mission.Id, (await db.Driver.HarborJobs.ReadByJobIdAsync(jobId).ConfigureAwait(false))!.MissionId);

                    HarborJobAdmiral third = new HarborJobAdmiral(db, first.Settings);
                    AssertEqual(1, await third.Handler.RestoreHarborMissionsAsync().ConfigureAwait(false));
                    HarborHandshakeAck ack = await third.LinkAsync(true, jobId).ConfigureAwait(false);
                    AssertEqual(jobId, String.Join(",", ack.OwnedJobIds!), "the Harbor keeps the job");
                    AssertEqual(0, third.Launches.Count + third.Kills.Count, "one launch in all, no kill");
                    AssertEqual(0, second.LocalLaunches + first.LocalLaunches);
                    third.Handler.DetachHarborMissions();
                    second.Handler.DetachHarborMissions();
                }));
            }

            cases.Add(CaseAsync("recovery_relaunch_has_its_own_job", "A relaunch in the same dock stores a new job id, so a restart reads the row of the relaunch; a refused row leaves the mission waiting in its dock", TestTags.Reliability, async () =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                HarborJobAdmiral admiral = new HarborJobAdmiral(db);
                admiral.Settings.RequireHarborForLaunch = true;
                Mission mission = await admiral.CreateMissionAsync(DutyEnum.Build).ConfigureAwait(false);
                await admiral.LinkAsync(true).ConfigureAwait(false);
                AssertTrue(await admiral.TryLaunchAsync(mission.Id).ConfigureAwait(false));
                Mission running = await admiral.ReadAsync(mission.Id).ConfigureAwait(false);
                Captain captain = (await db.Driver.Captains.ReadAsync(running.CaptainId!).ConfigureAwait(false))!;

                await using (HarborJobTableFault fault = await HarborJobTableFault.StartAsync(db, "INSERT").ConfigureAwait(false))
                    await admiral.Captains.TryRecoverAsync(captain.ForMission(running)).ConfigureAwait(false);
                AssertEqual(1, admiral.Launches.Count, "the refused relaunch was not sent");
                Mission waiting = await admiral.ReadAsync(mission.Id).ConfigureAwait(false);
                AssertEqual(MissionStatusEnum.InProgress, waiting.Status, waiting.FailureReason);
                AssertEqual(running.DockId, waiting.DockId);

                captain = (await db.Driver.Captains.ReadAsync(running.CaptainId!).ConfigureAwait(false))!;
                await admiral.Captains.TryRecoverAsync(captain.ForMission(waiting)).ConfigureAwait(false);
                AssertEqual(2, admiral.Launches.Count, "relaunched once the row could be stored");
                AssertTrue(admiral.Launches[0].JobId != admiral.Launches[1].JobId, "each launch has its own job");
                AssertEqual(admiral.Launches[1].JobId, (await admiral.ReadAsync(mission.Id).ConfigureAwait(false)).LaunchJobId);
                admiral.Handler.DetachHarborMissions();
            }));

            cases.Add(CaseAsync("restore_reads_the_named_job", "Restore takes the row the mission names, never that of an earlier run, and takes none when that row is missing", TestTags.Reliability, async () =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                AgentLifecycleHandler handler = CreateHandler(db.Driver, out ArmadaSettings settings, out StubAdmiralService admiral);
                handler.RecordedExitReplayWait = TimeSpan.Zero;
                HarborMissionSeed seed = await SeedHarborMissionAsync(db.Driver, settings, AgentRuntimeEnum.ApiEndpoint).ConfigureAwait(false);
                seed.Job.EndedUtc = DateTime.UtcNow;
                seed.Job.ExitCode = 0;
                seed.Job.Outcome = HarborJobOutcomeEnum.Succeeded;
                await db.Driver.HarborJobs.UpdateAsync(seed.Job).ConfigureAwait(false);
                seed.Mission.LaunchJobId = "current-job";
                await db.Driver.Missions.UpdateAsync(seed.Mission).ConfigureAwait(false);
                HarborConnectionManager manager = new HarborConnectionManager(new HarborService(db.Driver, CreateLogging()), CreateLogging(), null);
                handler.SetHarborConnections(manager);

                AssertEqual(0, await handler.RestoreHarborMissionsAsync().ConfigureAwait(false), "the named job has no row; the ended row of the earlier run does not stand in");
                bool refused = false;
                try { await handler.HandleStopAgentAsync(seed.Captain).ConfigureAwait(false); }
                catch (InvalidOperationException) { refused = true; }
                AssertTrue(refused, "nor does it confirm a stop of the current job");

                // The earlier row sorts last, so only the name tells the two apart.
                await db.Driver.HarborJobs.CreateAsync(new HarborJobRecord { JobId = "current-job", HarborId = seed.Dock.HarborId!, CaptainId = seed.Captain.Id, MissionId = seed.Mission.Id, Runtime = "ApiEndpoint", Kind = HarborJobKindEnum.Mission, LaunchedUtc = seed.Job.LaunchedUtc.AddMinutes(-1) }).ConfigureAwait(false);
                AssertEqual(1, await handler.RestoreHarborMissionsAsync().ConfigureAwait(false));
                AssertEqual("current-job", String.Join(",", manager.OwnedJobIds(seed.Dock.HarborId!)));
                await Task.Delay(300).ConfigureAwait(false);
                AssertEqual(0, admiral.ExitInfos.Count, "the exit of the earlier run is not replayed");
                handler.DetachHarborMissions();
            }));

            foreach (string changed in new[] { "harbor", "captain", "mission" })
            {
                string foreign = changed;
                cases.Add(CaseAsync("restore_refuses_a_named_job_of_another_" + foreign, "A named job row that belongs to another " + foreign + " is not restored, and the latest row does not stand in for it", TestTags.Negative, async () =>
                {
                    using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                    AgentLifecycleHandler handler = CreateHandler(db.Driver, out ArmadaSettings settings);
                    HarborMissionSeed seed = await SeedHarborMissionAsync(db.Driver, settings, AgentRuntimeEnum.ApiEndpoint).ConfigureAwait(false);
                    HarborConnectionManager manager = new HarborConnectionManager(new HarborService(db.Driver, CreateLogging()), CreateLogging(), null);
                    handler.SetHarborConnections(manager);
                    await db.Driver.HarborJobs.CreateAsync(new HarborJobRecord
                    {
                        JobId = "foreign-job",
                        HarborId = foreign == "harbor" ? "hbr_foreign" : seed.Dock.HarborId!,
                        CaptainId = foreign == "captain" ? "cpt_foreign" : seed.Captain.Id,
                        MissionId = foreign == "mission" ? "msn_foreign" : seed.Mission.Id,
                        Runtime = "ApiEndpoint",
                        Kind = HarborJobKindEnum.Mission
                    }).ConfigureAwait(false);
                    seed.Mission.LaunchJobId = "foreign-job";
                    await db.Driver.Missions.UpdateAsync(seed.Mission).ConfigureAwait(false);
                    AssertEqual(0, await handler.RestoreHarborMissionsAsync().ConfigureAwait(false));
                    AssertEqual(0, manager.OwnedJobIds(seed.Dock.HarborId!).Count + manager.OwnedJobIds("hbr_foreign").Count);

                    // The same mission without the id, as an older version left it, takes its latest own row.
                    seed.Mission.LaunchJobId = null;
                    await db.Driver.Missions.UpdateAsync(seed.Mission).ConfigureAwait(false);
                    AssertEqual(1, await handler.RestoreHarborMissionsAsync().ConfigureAwait(false));
                    AssertEqual(seed.Job.JobId, String.Join(",", manager.OwnedJobIds(seed.Dock.HarborId!)));
                    handler.DetachHarborMissions();
                }));
            }

            cases.Add(CaseAsync("refused_exit_completes_once_after_restart", "An exit that was refused until the Admiral restarted completes its mission once from the replay, without a relaunch", TestTags.Reliability, async () =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                HarborJobAdmiral first = new HarborJobAdmiral(db);
                first.Settings.RequireHarborForLaunch = true;
                Mission mission = await first.CreateMissionAsync(DutyEnum.Build).ConfigureAwait(false);
                await first.LinkAsync(true).ConfigureAwait(false);
                AssertTrue(await first.TryLaunchAsync(mission.Id).ConfigureAwait(false));
                string jobId = first.Launches.Single().JobId;
                await using HarborJobTableFault fault = await HarborJobTableFault.StartAsync(db, "UPDATE").ConfigureAwait(false);
                bool refused = false;
                try { await first.Manager.OnMessageAsync(HarborJobAdmiral.HarborId, new HarborExited { JobId = jobId, ExitCode = 0, OutboxSequence = 1 }).ConfigureAwait(false); }
                catch (Exception) { refused = true; }
                AssertTrue(refused, "the exit was not taken");
                first.Handler.DetachHarborMissions();

                AgentLifecycleHandler handler = CreateHandler(db.Driver, out _, out StubAdmiralService admiral);
                HarborConnectionManager manager = new HarborConnectionManager(new HarborService(db.Driver, CreateLogging()), CreateLogging(), null) { SweepInterval = TimeSpan.Zero };
                manager.Metrics = new HarborMetricsRecorder(db.Driver, CreateLogging(), new HarborServerSettings());
                handler.SetHarborConnections(manager);
                AssertEqual(1, await handler.RestoreHarborMissionsAsync().ConfigureAwait(false), "the open row restores the job");
                List<HarborMessage> sent = new List<HarborMessage>();
                await manager.OnHandshakeAsync(new HarborHandshake { ProtocolVersion = HarborProtocol.Version, HarborId = HarborJobAdmiral.HarborId, Name = "rig", LiveJobIds = new List<string>(), JobOutboxEpoch = "epoch-rows", HeartbeatIntervalMs = 15000 }, null, null,
                    (message, _) => { lock (sent) sent.Add(message); return Task.CompletedTask; }).ConfigureAwait(false);
                await fault.LiftAsync().ConfigureAwait(false);
                await manager.OnMessageAsync(HarborJobAdmiral.HarborId, new HarborExited { JobId = jobId, ExitCode = 0, OutboxSequence = 1 }).ConfigureAwait(false);
                await manager.OnMessageAsync(HarborJobAdmiral.HarborId, new HarborExited { JobId = jobId, ExitCode = 0, OutboxSequence = 1 }).ConfigureAwait(false);
                await manager.SweepAsync().ConfigureAwait(false);
                await WaitForConditionAsync(() => Task.FromResult(admiral.ExitInfos.Count > 0)).ConfigureAwait(false);
                await Task.Delay(200).ConfigureAwait(false);
                AssertEqual(1, admiral.ExitInfos.Count, "one completion");
                AssertEqual(0, admiral.ExitInfos[0].ExitCode);
                AssertEqual((int?)0, (await db.Driver.HarborJobs.ReadByJobIdAsync(jobId).ConfigureAwait(false))!.ExitCode);
                AssertEqual(0, sent.Count(message => message is HarborLaunchRequest || message is HarborKillRequest), "no relaunch and no kill");
            }));

            cases.Add(CaseAsync("legacy_link_exit_row_failure_b_resumes_once", "On a link that does not confirm results, a restart before the exit is stored costs the documented limit: one loss, one resume in the same dock", TestTags.Reliability, async () =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                HarborJobAdmiral first = new HarborJobAdmiral(db);
                first.Settings.RequireHarborForLaunch = true;
                Mission mission = await first.CreateMissionAsync(DutyEnum.Build).ConfigureAwait(false);
                await first.LinkAsync(false).ConfigureAwait(false);
                AssertTrue(await first.TryLaunchAsync(mission.Id).ConfigureAwait(false));
                HarborLaunchRequest launched = first.Launches.Single();
                await using HarborJobTableFault fault = await HarborJobTableFault.StartAsync(db, "UPDATE").ConfigureAwait(false);
                await first.Manager.OnMessageAsync(HarborJobAdmiral.HarborId, new HarborExited { JobId = launched.JobId, ExitCode = 0 }).ConfigureAwait(false);
                AssertEqual(MissionStatusEnum.InProgress, (await first.ReadAsync(mission.Id).ConfigureAwait(false)).Status, "not completed before its end is stored");
                first.Handler.DetachHarborMissions();
                await fault.LiftAsync().ConfigureAwait(false);

                HarborJobAdmiral second = new HarborJobAdmiral(db, first.Settings);
                second.Manager.VanishedJobGrace = TimeSpan.Zero;
                AssertEqual(1, await second.Handler.RestoreHarborMissionsAsync().ConfigureAwait(false));
                await second.LinkAsync(false).ConfigureAwait(false);
                AssertEqual(1, await second.Manager.SweepAsync().ConfigureAwait(false), "one loss");
                AssertEqual(HarborJobOutcomeEnum.Lost, (await db.Driver.HarborJobs.ReadByJobIdAsync(launched.JobId).ConfigureAwait(false))!.Outcome);
                await WaitForConditionAsync(() => Task.FromResult(second.Launches.Count > 0)).ConfigureAwait(false);
                await Task.Delay(300).ConfigureAwait(false);
                AssertEqual(1, second.Launches.Count, "one resume");
                AssertEqual(launched.WorkingDirectory, second.Launches[0].WorkingDirectory, "in the same dock");
                AssertTrue(launched.JobId != second.Launches[0].JobId, "as a job of its own");
                second.Handler.DetachHarborMissions();
            }));

            cases.Add(CaseAsync("legacy_link_exit_row_failure_c_completes_once", "With heartbeats off and jobAck on both sides, a mission whose exit was refused until the Admiral restarted completes once from the Harbor's outbox, without a relaunch", TestTags.Reliability, async () =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                HarborJobAdmiral first = new HarborJobAdmiral(db);
                first.Settings.RequireHarborForLaunch = true;
                Mission mission = await first.CreateMissionAsync(DutyEnum.Build).ConfigureAwait(false);
                ControlledHarborJobRunner runner = new ControlledHarborJobRunner();
                HarborJobState jobs = new HarborJobState();
                using CancellationTokenSource stop = new CancellationTokenSource();
                Func<HarborQueuedTransport, Task> run = transport => new HarborLinkClient(HarborJobAdmiral.HarborId, "Job rows rig", new List<HarborCapability> { new HarborCapability { Name = "ClaudeCode", Available = true } }, 4,
                    new StubHostCommandExecutor(new HostCommandResult { ExitCode = 0 }), CreateLogging(), 0, null, runner) { JobState = jobs }.RunSessionAsync(transport, stop.Token);

                Task session = run(new HarborQueuedTransport(first.Manager, HarborJobAdmiral.HarborId, false, false, Constants.DefaultUserId));
                await WaitForConditionAsync(() => Task.FromResult(jobs.Outbox.Mode == HarborJobOutboxModeEnum.Acknowledged)).ConfigureAwait(false);
                Task<bool> launch = first.TryLaunchAsync(mission.Id);
                await WaitForConditionAsync(() => Task.FromResult(first.Manager.OwnedJobIds(HarborJobAdmiral.HarborId).Exists(runner.Launched))).ConfigureAwait(false);
                string jobId = first.Manager.OwnedJobIds(HarborJobAdmiral.HarborId).Single();
                runner.Start(jobId, 7001);
                AssertTrue(await launch.ConfigureAwait(false));
                await WaitForConditionAsync(() => Task.FromResult(jobs.Outbox.Count == 0)).ConfigureAwait(false);

                StageSubmitResult submitted = await new StageSubmissionService(db.Driver, CreateLogging()).SubmitAsync(await first.ReadAsync(mission.Id).ConfigureAwait(false), StageSubmissionKindEnum.Result,
                    "{\"status\":\"complete\",\"summary\":\"Done before the outage.\"}", StageSubmissionSourceEnum.Mcp).ConfigureAwait(false);
                AssertTrue(submitted.Accepted, String.Join("; ", submitted.Errors));

                await using HarborJobTableFault fault = await HarborJobTableFault.StartAsync(db, "UPDATE").ConfigureAwait(false);
                runner.Exit(jobId, 0);
                await session.WaitAsync(TimeSpan.FromSeconds(20)).ConfigureAwait(false);
                AssertEqual(1, jobs.Outbox.Snapshot().OfType<HarborExited>().Count(), "the Harbor still holds the exit");
                AssertEqual(MissionStatusEnum.InProgress, (await first.ReadAsync(mission.Id).ConfigureAwait(false)).Status, "not completed before its end is stored");
                first.Handler.DetachHarborMissions();
                await fault.LiftAsync().ConfigureAwait(false);

                HarborJobAdmiral second = new HarborJobAdmiral(db, first.Settings);
                AssertEqual(1, await second.Handler.RestoreHarborMissionsAsync().ConfigureAwait(false));
                Task again = run(new HarborQueuedTransport(second.Manager, HarborJobAdmiral.HarborId, false, false, Constants.DefaultUserId));
                await WaitForConditionAsync(async () => MissionStateMachine.IsTerminalOrPostWork((await second.ReadAsync(mission.Id).ConfigureAwait(false)).Status)).ConfigureAwait(false);
                await WaitForConditionAsync(() => Task.FromResult(jobs.Outbox.Count == 0)).ConfigureAwait(false);
                second.Manager.VanishedJobGrace = TimeSpan.Zero;
                await second.Manager.SweepAsync().ConfigureAwait(false);
                await Task.Delay(300).ConfigureAwait(false);

                Mission done = await second.ReadAsync(mission.Id).ConfigureAwait(false);
                AssertEqual(MissionStatusEnum.WorkProduced, done.Status, done.FailureReason);
                AssertEqual(0, done.RedispatchAttempts + done.ProcessExitRecoveries + done.HostLostRecoveries + done.AdmiralRestartRecoveries, "no allowance spent");
                AssertEqual(1, (await db.Driver.Events.EnumerateByMissionAsync(mission.Id, 1000).ConfigureAwait(false)).Count(e => e.EventType == "captain.process_exited"), "one completion");
                HarborJobRecord row = (await db.Driver.HarborJobs.EnumerateAsync(HarborJobAdmiral.HarborId, DateTime.UtcNow.AddHours(-1), DateTime.UtcNow.AddHours(1)).ConfigureAwait(false)).Single();
                AssertEqual(jobId, row.JobId, "no relaunch: the mission has one job");
                AssertEqual((int?)0, row.ExitCode, "one stored end");
                AssertEqual(0, first.LocalLaunches + second.LocalLaunches);
                stop.Cancel();
                try { await again.ConfigureAwait(false); } catch (OperationCanceledException) { }
                second.Handler.DetachHarborMissions();
            }));

            cases.Add(CaseAsync("cancelled_stop_lets_agent_submit_and_complete", "An agent that works on after a stop that could not be delivered keeps its token, submits its result, and its exit completes the mission once", TestTags.Reliability, async () =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                HarborStopScenario run = await HarborStopScenario.StartAsync(db).ConfigureAwait(false);
                await run.FailStopWithoutLinkAsync().ConfigureAwait(false);
                await run.AssertNoTraceAsync().ConfigureAwait(false);
                await run.ReconnectAsync(true).ConfigureAwait(false);
                await run.WorkAsync().ConfigureAwait(false);
                await run.TickAsync(TimeSpan.FromSeconds(1)).ConfigureAwait(false);
                AssertContains("Resumed", (await run.EventsAsync("captain.reconciled").ConfigureAwait(false)).Single().Message);
                AssertEqual(0, (await run.ReadAsync().ConfigureAwait(false)).StallRecoveryAttempts, "the attempt is given back");
                await run.AssertNoTraceAsync().ConfigureAwait(false);
                await run.SubmitAsync().ConfigureAwait(false);
                await run.ExitAsync(0).ConfigureAwait(false);
                await run.AssertCompletedOnceAsync().ConfigureAwait(false);
                AssertContains("Done after the outage", (await run.ReadAsync().ConfigureAwait(false)).AgentOutput, "the submission is the result");
                AssertEqual(0, run.Admiral.Kills.Count, "no stop was ever sent");
            }));

            cases.Add(CaseAsync("cancelled_stop_exit_replayed_on_reconnect", "An agent that ended with 0 while the link was down, after a stop that could not be delivered, completes its mission once from the replayed exit", TestTags.Reliability, async () =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                HarborStopScenario run = await HarborStopScenario.StartAsync(db).ConfigureAwait(false);
                await run.FailStopWithoutLinkAsync().ConfigureAwait(false);
                // The submit tools are called over HTTP, so they work without the Harbor's link.
                await run.SubmitAsync().ConfigureAwait(false);
                await run.Admiral.LinkAsync(true).ConfigureAwait(false);
                await run.ExitAsync(0).ConfigureAwait(false);
                await run.HeartbeatAsync(false).ConfigureAwait(false);
                await run.AssertCompletedOnceAsync().ConfigureAwait(false);
            }));

            foreach (string moment in new[] { "before_exit", "after_stored_exit", "with_refused_withdrawal" })
            {
                string captured = moment;
                cases.Add(CaseAsync("cancelled_stop_survives_admiral_restart_" + captured, "A cancelled stop is still cancelled for the next Admiral, restarted " + captured.Replace('_', ' ') + ": one completion, no relaunch", TestTags.Reliability, async () =>
                {
                    using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                    HarborStopScenario run = await HarborStopScenario.StartAsync(db).ConfigureAwait(false);
                    if (captured == "with_refused_withdrawal")
                    {
                        // Only a stop that was sent has a mark to take back.
                        await run.FailSentStopAsync().ConfigureAwait(false);
                        AssertTrue((await run.ReadJobAsync().ConfigureAwait(false)).StopRequested, "the sent stop is on the row");
                        await run.DisconnectAsync().ConfigureAwait(false);
                    }
                    else
                    {
                        await run.FailStopWithoutLinkAsync().ConfigureAwait(false);
                    }

                    await run.ReconnectAsync(true).ConfigureAwait(false);
                    await run.WorkAsync().ConfigureAwait(false);
                    if (captured == "with_refused_withdrawal")
                    {
                        await using HarborJobTableFault fault = await HarborJobTableFault.StartAsync(db, "UPDATE").ConfigureAwait(false);
                        await run.TickAsync(TimeSpan.FromSeconds(1)).ConfigureAwait(false);
                        AssertEqual(0, (await run.EventsAsync("captain.reconciled").ConfigureAwait(false)).Count, "the episode stays open while the row cannot be written");
                    }
                    else
                    {
                        await run.TickAsync(TimeSpan.FromSeconds(1)).ConfigureAwait(false);
                        AssertEqual(1, (await run.EventsAsync("captain.reconciled").ConfigureAwait(false)).Count);
                        await run.AssertNoTraceAsync().ConfigureAwait(false);
                        await run.SubmitAsync().ConfigureAwait(false);
                    }

                    if (captured == "after_stored_exit")
                    {
                        // The exit is stored and the Admiral ends before the completion.
                        await run.Admiral.Manager.Metrics!.JobRecords.StoreExitAsync(HarborJobAdmiral.HarborId, null, new HarborExited { JobId = run.JobId, ExitCode = 0 }).ConfigureAwait(false);
                        AssertEqual(1, await run.RestartAsync().ConfigureAwait(false), "the ended job is restored for its completion");
                        await run.ReconnectAsync(false).ConfigureAwait(false);
                    }
                    else
                    {
                        AssertEqual(1, await run.RestartAsync().ConfigureAwait(false));
                        AssertTrue((await run.ReconnectAsync(true).ConfigureAwait(false)).OwnedJobIds!.Contains(run.JobId), "the same job goes on");
                        await run.TickAsync(TimeSpan.FromSeconds(1)).ConfigureAwait(false);
                        AssertEqual(1, (await run.EventsAsync("captain.reconciled").ConfigureAwait(false)).Count, "one end of the episode");
                        await run.AssertNoTraceAsync().ConfigureAwait(false);
                        if (captured == "with_refused_withdrawal") await run.SubmitAsync().ConfigureAwait(false);
                        await run.ExitAsync(0).ConfigureAwait(false);
                    }

                    await run.AssertCompletedOnceAsync().ConfigureAwait(false);
                }));
            }

            foreach (string act in new[] { "cancel", "recall" })
            {
                string captured = act;
                cases.Add(CaseAsync("refused_cancel_leaves_no_trace" + (act == "cancel" ? String.Empty : "_" + act), "A person's " + act + " that is refused because the Harbor is away changes nothing for the agent: it submits and completes", TestTags.Negative, async () =>
                {
                    using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                    HarborStopScenario run = await HarborStopScenario.StartAsync(db).ConfigureAwait(false);
                    await run.DisconnectAsync().ConfigureAwait(false);
                    bool refused = false;
                    try
                    {
                        if (captured == "cancel") await run.Admiral.Admiral.CancelMissionAsync(await run.ReadAsync().ConfigureAwait(false)).ConfigureAwait(false);
                        else await run.Admiral.Admiral.RecallCaptainAsync((await run.ReadAsync().ConfigureAwait(false)).CaptainId!).ConfigureAwait(false);
                    }
                    catch (InvalidOperationException) { refused = true; }
                    AssertTrue(refused, "nothing could be stopped");
                    await run.AssertNoTraceAsync().ConfigureAwait(false);
                    await run.ReconnectAsync(true).ConfigureAwait(false);
                    await run.SubmitAsync().ConfigureAwait(false);
                    await run.ExitAsync(0).ConfigureAwait(false);
                    await run.AssertCompletedOnceAsync().ConfigureAwait(false);
                }));
            }

            foreach (bool restart in new[] { false, true })
            {
                bool captured = restart;
                string when = captured ? "_after_restart" : String.Empty;
                cases.Add(CaseAsync("unconfirmed_stop_clean_exit_completes_once" + when, "An agent that ends with 0 after a sent stop that nobody waits for any more completes its mission once", TestTags.Reliability, async () =>
                {
                    using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                    HarborStopScenario run = await HarborStopScenario.StartAsync(db).ConfigureAwait(false);
                    await run.SubmitAsync().ConfigureAwait(false);
                    await run.FailSentStopAsync().ConfigureAwait(false);
                    await run.AssertTokenAsync(true, "a stop that is not confirmed does not end the token").ConfigureAwait(false);
                    if (captured)
                    {
                        // Stored by the old Admiral, completed by the new one.
                        await run.Admiral.Manager.Metrics!.JobRecords.StoreExitAsync(HarborJobAdmiral.HarborId, null, new HarborExited { JobId = run.JobId, ExitCode = 0 }).ConfigureAwait(false);
                        AssertTrue((await run.ReadJobAsync().ConfigureAwait(false)).StopRequested, "the ended row still carries the intent");
                        AssertEqual(1, await run.RestartAsync().ConfigureAwait(false));
                        await run.ReconnectAsync(false).ConfigureAwait(false);
                    }
                    else
                    {
                        await run.ExitAsync(0).ConfigureAwait(false);
                    }

                    await run.AssertCompletedOnceAsync().ConfigureAwait(false);
                }));

                cases.Add(CaseAsync("unconfirmed_stop_late_exit_recovers_once" + when, "The late exit of a stopped agent confirms the stop: no crash is reported, its token ends, and the mission is recovered once", TestTags.Reliability, async () =>
                {
                    using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                    HarborStopScenario run = await HarborStopScenario.StartAsync(db).ConfigureAwait(false);
                    await run.FailSentStopAsync().ConfigureAwait(false);
                    if (captured)
                    {
                        AssertEqual(1, await run.RestartAsync().ConfigureAwait(false));
                        AssertTrue(run.Admiral.Manager.IsStopRequested(run.JobId), "the sent stop stands for the next Admiral");
                        await run.Admiral.LinkAsync(true).ConfigureAwait(false);
                    }

                    await run.ExitAsync(137).ConfigureAwait(false);
                    AssertEqual(0, (await run.EventsAsync("captain.process_exited").ConfigureAwait(false)).Count, "no crash is reported");
                    AssertFalse(run.Admiral.Manager.IsStopRequested(run.JobId), "the stop ended with the exit");
                    if (!captured)
                        await HarborStopScenario.WaitAsync(async () => (await run.Admiral.Tokens.ResolveAsync(run.Token).ConfigureAwait(false)).Code == RunTokenResolution.RunEndedCode).ConfigureAwait(false);
                    for (int i = 0; i < 3; i++) await run.TickAsync(TimeSpan.FromSeconds(1)).ConfigureAwait(false);
                    AssertEqual(2, run.Launches, "one recovery");
                    await run.AssertTokenAsync(false, "the token of the stopped run is over").ConfigureAwait(false);
                    AssertEqual(HarborJobOutcomeEnum.Stopped, (await run.ReadJobAsync().ConfigureAwait(false)).Outcome);
                }));
            }

            cases.Add(CaseAsync("stop_that_cannot_be_sent_leaves_no_trace", "A stop whose send fails on an open link takes back what it noted, and the agent completes", TestTags.Negative, async () =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                HarborStopScenario run = await HarborStopScenario.StartAsync(db).ConfigureAwait(false);
                bool intentStored = false;
                run.Admiral.SendingKill = () =>
                {
                    intentStored = run.ReadJobAsync().GetAwaiter().GetResult().StopRequested;
                    throw new IOException("the socket is gone");
                };
                await AssertThrowsAsync<HarborStopNotSentException>(async () => await run.Admiral.Handler.HandleStopAgentAsync(await run.ReadCaptainAsync().ConfigureAwait(false)).ConfigureAwait(false)).ConfigureAwait(false);
                AssertTrue(intentStored, "the intent is stored before the send");
                await run.AssertNoTraceAsync().ConfigureAwait(false);
                await run.SubmitAsync().ConfigureAwait(false);
                await run.ExitAsync(0).ConfigureAwait(false);
                await run.AssertCompletedOnceAsync().ConfigureAwait(false);
            }));

            cases.Add(CaseAsync("stop_note_never_undoes_a_completion", "A health check that notes an unconfirmed stop does not overwrite the completion of an agent that ended at that moment", TestTags.Reliability, async () =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                HarborStopScenario run = await HarborStopScenario.StartAsync(db).ConfigureAwait(false);
                await run.SubmitAsync().ConfigureAwait(false);
                run.Admiral.Captains.OnStopAgent = async _ =>
                {
                    await run.ExitAsync(0).ConfigureAwait(false);
                    await HarborStopScenario.WaitAsync(async () => MissionStateMachine.IsTerminalOrPostWork((await run.ReadAsync().ConfigureAwait(false)).Status)).ConfigureAwait(false);
                    throw new TimeoutException("The stop was not confirmed.");
                };
                await run.StallAsync().ConfigureAwait(false);
                await run.AssertCompletedOnceAsync().ConfigureAwait(false);
                AssertEqual(0, (await run.EventsAsync("captain.stop_unconfirmed").ConfigureAwait(false)).Count, "nothing waits for a run that is over");
            }));

            cases.Add(CaseAsync("sent_stop_over_an_open_link_is_cancelled_for_a_working_agent", "An agent that works on after a stop was sent over an unbroken link keeps the stop until the Harbor had its 10 seconds and lists the job again; then nothing is left and it completes", TestTags.Reliability, async () =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                HarborStopScenario run = await HarborStopScenario.StartAsync(db).ConfigureAwait(false);
                await run.FailSentStopAsync().ConfigureAwait(false);
                await run.WorkAsync().ConfigureAwait(false);
                await run.TickAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
                AssertEqual(0, (await run.EventsAsync("captain.reconciled").ConfigureAwait(false)).Count, "the Harbor may still stop the agent");
                AssertTrue((await run.ReadJobAsync().ConfigureAwait(false)).StopRequested, "so the intent stands on the row");
                await run.TickAsync(TimeSpan.FromSeconds(6)).ConfigureAwait(false);
                AssertEqual(0, (await run.EventsAsync("captain.reconciled").ConfigureAwait(false)).Count, "no heartbeat after the 10 seconds listed the job");
                await run.HeartbeatAsync(true).ConfigureAwait(false);
                await run.TickAsync(TimeSpan.FromSeconds(1)).ConfigureAwait(false);
                AssertContains("Resumed", (await run.EventsAsync("captain.reconciled").ConfigureAwait(false)).Single().Message);
                AssertEqual(0, (await run.ReadAsync().ConfigureAwait(false)).StallRecoveryAttempts, "the attempt is given back");
                await run.AssertNoTraceAsync().ConfigureAwait(false);
                await run.SubmitAsync().ConfigureAwait(false);
                await run.ExitAsync(0).ConfigureAwait(false);
                await run.AssertCompletedOnceAsync().ConfigureAwait(false);
                AssertEqual(1, run.Admiral.Kills.Count, "the stop was not sent again");
                AssertEqual(HarborJobOutcomeEnum.Succeeded, (await run.ReadJobAsync().ConfigureAwait(false)).Outcome);
            }));

            cases.Add(CaseAsync("crash_after_a_cancelled_stop_is_a_crash", "An agent that crashes after its stop was cancelled is recovered as a process exit: the withdrawn stop does not hide it", TestTags.Negative, async () =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                HarborStopScenario run = await HarborStopScenario.StartAsync(db).ConfigureAwait(false);
                await run.FailSentStopAsync().ConfigureAwait(false);
                await run.DisconnectAsync().ConfigureAwait(false);
                await run.ReconnectAsync(true).ConfigureAwait(false);
                await run.WorkAsync().ConfigureAwait(false);
                await run.TickAsync(TimeSpan.FromSeconds(1)).ConfigureAwait(false);
                await run.AssertNoTraceAsync().ConfigureAwait(false);
                await run.ExitAsync(1).ConfigureAwait(false);
                await HarborStopScenario.WaitAsync(() => Task.FromResult(run.Launches == 2)).ConfigureAwait(false);
                AssertEqual(HarborJobOutcomeEnum.Failed, (await run.ReadJobAsync().ConfigureAwait(false)).Outcome, "the row says failed, not stopped");
                await HarborStopScenario.WaitAsync(async () => (await run.EventsAsync("captain.process_exited").ConfigureAwait(false)).Count == 1).ConfigureAwait(false);
                AssertEqual(MissionStatusEnum.InProgress, (await run.ReadAsync().ConfigureAwait(false)).Status, "resumed");
            }));

            cases.Add(CaseAsync("kept_exit_of_a_stopped_agent_is_no_crash", "An agent was active after its sent stop and then ended with 137 while the database refused the exit, over a link that does not confirm results: the health check does not take the stop back, and the exit is the stop's, not a crash", TestTags.Reliability, async () =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                HarborStopScenario run = await HarborStopScenario.StartAsync(db).ConfigureAwait(false);
                await run.Admiral.LinkAsync(false, run.JobId).ConfigureAwait(false);
                await run.FailSentStopAsync().ConfigureAwait(false);
                await run.WorkAsync().ConfigureAwait(false);
                await using (HarborJobTableFault fault = await HarborJobTableFault.StartAsync(db, "UPDATE").ConfigureAwait(false))
                    await run.ExitAsync(137).ConfigureAwait(false);
                await run.TickAsync(TimeSpan.FromSeconds(11)).ConfigureAwait(false);
                AssertEqual(0, (await run.EventsAsync("captain.reconciled").ConfigureAwait(false)).Count, "the episode is not closed as resumed");
                AssertTrue(run.Admiral.Manager.IsStopRequested(run.JobId), "the stop stands");
                AssertEqual(1, await run.Admiral.Manager.SweepAsync().ConfigureAwait(false), "the kept exit is stored");
                AssertEqual(HarborJobOutcomeEnum.Stopped, (await run.ReadJobAsync().ConfigureAwait(false)).Outcome);
                for (int i = 0; i < 3; i++) await run.TickAsync(TimeSpan.FromSeconds(1)).ConfigureAwait(false);
                AssertEqual(0, (await run.EventsAsync("captain.process_exited").ConfigureAwait(false)).Count, "no crash");
                AssertEqual(2, run.Launches, "one recovery");
            }));

            cases.Add(CaseAsync("kept_clean_exit_after_a_sent_stop_completes_once", "An agent finished with 0 after its unconfirmed stop while the database refused the exit, over a link that does not confirm results: the stop is not taken back, and the kept exit completes the mission once", TestTags.Reliability, async () =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                HarborStopScenario run = await HarborStopScenario.StartAsync(db).ConfigureAwait(false);
                await run.Admiral.LinkAsync(false, run.JobId).ConfigureAwait(false);
                await run.FailSentStopAsync().ConfigureAwait(false);
                await run.WorkAsync().ConfigureAwait(false);
                await run.SubmitAsync().ConfigureAwait(false);
                await using (HarborJobTableFault fault = await HarborJobTableFault.StartAsync(db, "UPDATE").ConfigureAwait(false))
                    await run.ExitAsync(0).ConfigureAwait(false);
                await run.TickAsync(TimeSpan.FromSeconds(11)).ConfigureAwait(false);
                AssertTrue(run.Admiral.Manager.IsStopRequested(run.JobId), "the stop stands");
                AssertEqual(MissionStatusEnum.InProgress, (await run.ReadAsync().ConfigureAwait(false)).Status, "nothing is decided before the exit is stored");
                AssertEqual(1, await run.Admiral.Manager.SweepAsync().ConfigureAwait(false), "the kept exit is stored");
                await run.AssertCompletedOnceAsync().ConfigureAwait(false);
            }));

            cases.Add(CaseAsync("refused_exit_of_a_stopped_agent_is_no_crash_when_sent_again", "The Harbor returned after a sent stop and the agent was active, then its exit 137 was refused by the database: the health check does not take the stop back, and the exit that the Harbor sends again after a reconnect is the stop's, not a crash", TestTags.Reliability, async () =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                HarborStopScenario run = await HarborStopScenario.StartAsync(db).ConfigureAwait(false);
                await run.FailSentStopAsync().ConfigureAwait(false);
                await run.DisconnectAsync().ConfigureAwait(false);
                await run.ReconnectAsync(true).ConfigureAwait(false);
                await run.WorkAsync().ConfigureAwait(false);
                bool refused = false;
                await using (HarborJobTableFault fault = await HarborJobTableFault.StartAsync(db, "UPDATE").ConfigureAwait(false))
                {
                    try { await run.ExitAsync(137).ConfigureAwait(false); }
                    catch (Exception) { refused = true; }
                }

                AssertTrue(refused, "the exit is handed back to the Harbor");
                await run.TickAsync(TimeSpan.FromSeconds(1)).ConfigureAwait(false);
                AssertEqual(0, (await run.EventsAsync("captain.reconciled").ConfigureAwait(false)).Count, "the episode is not closed as resumed");
                AssertTrue(run.Admiral.Manager.IsStopRequested(run.JobId), "the stop stands");
                await run.DisconnectAsync().ConfigureAwait(false);
                await run.ReconnectAsync(false).ConfigureAwait(false);
                await run.ExitAsync(137).ConfigureAwait(false);
                AssertEqual(HarborJobOutcomeEnum.Stopped, (await run.ReadJobAsync().ConfigureAwait(false)).Outcome);
                for (int i = 0; i < 3; i++) await run.TickAsync(TimeSpan.FromSeconds(1)).ConfigureAwait(false);
                AssertEqual(0, (await run.EventsAsync("captain.process_exited").ConfigureAwait(false)).Count, "no crash");
                AssertEqual(2, run.Launches, "one recovery");
            }));

            cases.Add(CaseAsync("confirmed_stop_keeps_a_clean_exit", "An agent that answers a stop somebody waits for with exit 0 was stopped: its token ends, the mission does not complete, and it is recovered once", TestTags.Negative, async () =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                HarborStopScenario run = await HarborStopScenario.StartAsync(db).ConfigureAwait(false);
                run.Admiral.KillExitCode = 0;
                await run.StallAsync().ConfigureAwait(false);
                for (int i = 0; i < 3; i++) await run.TickAsync(TimeSpan.FromSeconds(1)).ConfigureAwait(false);
                AssertEqual(1, run.Admiral.Kills.Count, "one stop");
                AssertEqual(2, run.Launches, "one recovery");
                AssertEqual(0, (await run.EventsAsync("captain.process_exited").ConfigureAwait(false)).Count, "the exit belongs to the stop");
                AssertEqual(MissionStatusEnum.InProgress, (await run.ReadAsync().ConfigureAwait(false)).Status);
                await run.AssertTokenAsync(false, "a confirmed stop ends the token").ConfigureAwait(false);
            }));

            cases.Add(CaseAsync("stored_exit_of_a_stopped_job_is_recovered_once_after_restart", "An Admiral that ends after it stored exit 137 of a stopped agent: the next one does not replay a crash, recovers the mission once, and the old token ends", TestTags.Reliability, async () =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                HarborStopScenario run = await HarborStopScenario.StartAsync(db).ConfigureAwait(false);
                await run.FailSentStopAsync().ConfigureAwait(false);
                await run.Admiral.Manager.Metrics!.JobRecords.StoreExitAsync(HarborJobAdmiral.HarborId, null, new HarborExited { JobId = run.JobId, ExitCode = 137 }).ConfigureAwait(false);
                AssertEqual(0, await run.RestartAsync().ConfigureAwait(false), "the exit is the one the stop waited for");
                await run.Admiral.LinkAsync(true).ConfigureAwait(false);
                await run.Admiral.Admiral.CleanupStaleCaptainsAsync().ConfigureAwait(false);
                await HarborStopScenario.WaitAsync(() => Task.FromResult(run.Launches == 2)).ConfigureAwait(false);
                for (int i = 0; i < 3; i++) await run.TickAsync(TimeSpan.FromSeconds(1)).ConfigureAwait(false);
                AssertEqual(2, run.Launches, "one recovery");
                AssertEqual(0, (await run.ReadAsync().ConfigureAwait(false)).ProcessExitRecoveries, "no crash is charged");
                await run.AssertTokenAsync(false, "the token of the stopped run is over").ConfigureAwait(false);
            }));

            cases.Add(CaseAsync("unconfirmed_cancel_lets_agent_complete", "A person's cancel that was sent and not confirmed is refused: the agent keeps its token and its clean exit completes the mission once", TestTags.Negative, async () =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                HarborStopScenario run = await HarborStopScenario.StartAsync(db).ConfigureAwait(false);
                bool refused = false;
                try { await run.Admiral.Admiral.CancelMissionAsync(await run.ReadAsync().ConfigureAwait(false)).ConfigureAwait(false); }
                catch (Exception ex) when (ex is TimeoutException || ex is InvalidOperationException) { refused = true; }
                AssertTrue(refused, "nothing was confirmed");
                AssertEqual(1, run.Admiral.Kills.Count, "the stop was sent");
                AssertEqual(MissionStatusEnum.InProgress, (await run.ReadAsync().ConfigureAwait(false)).Status);
                await run.SubmitAsync().ConfigureAwait(false);
                await run.ExitAsync(0).ConfigureAwait(false);
                await run.AssertCompletedOnceAsync().ConfigureAwait(false);
            }));

            cases.Add(CaseAsync("restore_colliding_harbor_pids_persists_unique_assignment", "Restart remaps legacy colliding Harbor PIDs, persists both assignments, and preserves output ownership", TestTags.Reliability, async () =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                AgentLifecycleHandler handler = CreateHandler(db.Driver, out ArmadaSettings settings);
                HarborMissionSeed a = await SeedHarborMissionAsync(db.Driver, settings, AgentRuntimeEnum.ApiEndpoint, "_a").ConfigureAwait(false);
                HarborMissionSeed b = await SeedHarborMissionAsync(db.Driver, settings, AgentRuntimeEnum.ApiEndpoint, "_b").ConfigureAwait(false);
                HarborConnectionManager manager = new HarborConnectionManager(new HarborService(db.Driver, CreateLogging()), CreateLogging(), null);
                handler.SetHarborConnections(manager);
                AssertEqual(2, await handler.RestoreHarborMissionsAsync().ConfigureAwait(false));
                Mission ca = (await db.Driver.Missions.ReadAsync(a.Mission.Id).ConfigureAwait(false))!;
                Mission cb = (await db.Driver.Missions.ReadAsync(b.Mission.Id).ConfigureAwait(false))!;
                AssertTrue(ca.ProcessId != cb.ProcessId);
                AssertEqual(ca.ProcessId, (await db.Driver.Missions.ReadAsync(a.Mission.Id).ConfigureAwait(false))!.ProcessId);
                AssertEqual(cb.ProcessId, (await db.Driver.Missions.ReadAsync(b.Mission.Id).ConfigureAwait(false))!.ProcessId);
                await manager.OnMessageAsync(a.Dock.HarborId!, new Armada.Core.Harbor.HarborOutput { JobId = a.Job.JobId, Data = "only-a" }).ConfigureAwait(false);
                await manager.OnMessageAsync(b.Dock.HarborId!, new Armada.Core.Harbor.HarborOutput { JobId = b.Job.JobId, Data = "only-b" }).ConfigureAwait(false);
                string oa = handler.GetAndClearMissionOutput(a.Mission.Id) ?? "";
                string ob = handler.GetAndClearMissionOutput(b.Mission.Id) ?? "";
                AssertContains("only-a", oa);
                AssertFalse(oa.Contains("only-b"));
                AssertContains("only-b", ob);
                AssertFalse(ob.Contains("only-a"));
                handler.DetachHarborMissions();
                AgentLifecycleHandler restarted = CreateHandler(db.Driver, out _);
                HarborConnectionManager nextManager = new HarborConnectionManager(new HarborService(db.Driver, CreateLogging()), CreateLogging(), null);
                restarted.SetHarborConnections(nextManager);
                AssertEqual(2, await restarted.RestoreHarborMissionsAsync().ConfigureAwait(false));
                AssertEqual(ca.ProcessId, await db.Driver.Captains.ReadMissionProcessAsync(a.Captain.Id, a.Mission.Id).ConfigureAwait(false));
                AssertEqual(cb.ProcessId, await db.Driver.Captains.ReadMissionProcessAsync(b.Captain.Id, b.Mission.Id).ConfigureAwait(false));
                restarted.DetachHarborMissions();
            }));

            cases.Add(CaseAsync("restored_harbor_job_vanished", "A restored job absent from the Harbor report exits through the interrupted lifecycle exactly once", TestTags.Reliability, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    AgentLifecycleHandler handler = CreateHandler(testDb.Driver, out ArmadaSettings settings, out StubAdmiralService admiral);
                    HarborMissionSeed seed = await SeedHarborMissionAsync(testDb.Driver, settings, AgentRuntimeEnum.ApiEndpoint).ConfigureAwait(false);
                    HarborConnectionManager manager = new HarborConnectionManager(new HarborService(testDb.Driver, CreateLogging()), CreateLogging(), null) { VanishedJobGrace = TimeSpan.Zero };
                    handler.SetHarborConnections(manager);
                    await handler.RestoreHarborMissionsAsync().ConfigureAwait(false);
                    await manager.OnHandshakeAsync(new Armada.Core.Harbor.HarborHandshake { ProtocolVersion = Armada.Core.Harbor.HarborProtocol.Version, HarborId = seed.Dock.HarborId!, Name = "Restarted Harbor", LiveJobIds = new List<string>() }, null, null,
                        (_, _) => Task.CompletedTask).ConfigureAwait(false);
                    await manager.SweepAsync().ConfigureAwait(false);
                    await manager.SweepAsync().ConfigureAwait(false);
                    await WaitForConditionAsync(() => Task.FromResult(admiral.ExitInfos.Count == 1)).ConfigureAwait(false);
                    AssertEqual(-1, admiral.ExitInfos[0].ExitCode, "missing job is an interruption");
                    AssertFalse(manager.IsProcessTracked(seed.Captain.ProcessId!.Value));
                }
            }));

            cases.Add(CaseAsync("shutdown_detaches_log_without_stopping_harbor_job", "Shutdown closes the old log handle without stopping or unowning the Harbor agent", TestTags.Reliability, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    AgentLifecycleHandler handler = CreateHandler(testDb.Driver, out ArmadaSettings settings);
                    HarborMissionSeed seed = await SeedHarborMissionAsync(testDb.Driver, settings, AgentRuntimeEnum.ApiEndpoint).ConfigureAwait(false);
                    HarborConnectionManager manager = new HarborConnectionManager(new HarborService(testDb.Driver, CreateLogging()), CreateLogging(), null);
                    handler.SetHarborConnections(manager);
                    await handler.RestoreHarborMissionsAsync().ConfigureAwait(false);
                    handler.DetachHarborMissions();
                    handler.DetachHarborMissions();
                    AssertTrue(manager.IsProcessTracked(seed.Captain.ProcessId!.Value), "detach is not a remote stop");
                    AssertTrue(manager.OwnedJobIds(seed.Dock.HarborId!).Contains(seed.Job.JobId));
                    using (FileStream exclusive = File.Open(Path.Combine(settings.LogDirectory, "missions", seed.Mission.Id + ".log"), FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                        AssertTrue(exclusive.Length > 0, "old observer releases its write handle, including on Windows");
                    await manager.OnMessageAsync(seed.Dock.HarborId!, new Armada.Core.Harbor.HarborExited { JobId = seed.Job.JobId, ExitCode = 0 }).ConfigureAwait(false);
                }
            }));

            cases.Add(CaseAsync("local_stop_refuses_a_reused_process_id", "A local stop leaves running a process whose start time does not match the recorded launch", TestTags.Negative, async () =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                AgentLifecycleHandler handler = CreateHandler(db.Driver, out _);
                using Process bystander = StartSleeper();
                try
                {
                    AssertTrue(ProcessSupervisor.TryReadStartTimeUtc(bystander.Id, out DateTime realStart), "start time readable");
                    Captain captain = await LocalStopCaptainAsync(db.Driver, bystander.Id, realStart.AddMinutes(-30)).ConfigureAwait(false);
                    await handler.HandleStopAgentAsync(captain).ConfigureAwait(false);
                    await Task.Delay(500).ConfigureAwait(false);
                    AssertFalse(bystander.HasExited, "a later process that reuses the agent's id is never signalled or killed");
                }
                finally
                {
                    try { if (!bystander.HasExited) bystander.Kill(true); } catch { }
                }
            }));

            cases.Add(CaseAsync("local_stop_stops_the_recorded_process", "A local stop stops the process whose start time matches the recorded launch", TestTags.Positive, async () =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                AgentLifecycleHandler handler = CreateHandler(db.Driver, out _);
                using Process agent = StartSleeper();
                try
                {
                    AssertTrue(ProcessSupervisor.TryReadStartTimeUtc(agent.Id, out DateTime realStart), "start time readable");
                    Captain captain = await LocalStopCaptainAsync(db.Driver, agent.Id, realStart).ConfigureAwait(false);
                    await handler.HandleStopAgentAsync(captain).ConfigureAwait(false);
                    AssertTrue(agent.WaitForExit(15000), "the recorded agent process is stopped");
                }
                finally
                {
                    try { if (!agent.HasExited) agent.Kill(true); } catch { }
                }
            }));

            cases.Add(CaseAsync("local_stop_without_record_still_stops", "A mission with no recorded start time (an upgraded install) is still stoppable through the launch-time check", TestTags.Positive, async () =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                AgentLifecycleHandler handler = CreateHandler(db.Driver, out _);
                using Process agent = StartSleeper();
                try
                {
                    Captain captain = await LocalStopCaptainAsync(db.Driver, agent.Id, null).ConfigureAwait(false);
                    await handler.HandleStopAgentAsync(captain).ConfigureAwait(false);
                    AssertTrue(agent.WaitForExit(15000), "the agent process is stopped");
                }
                finally
                {
                    try { if (!agent.HasExited) agent.Kill(true); } catch { }
                }
            }));

            return new TestSuiteDescriptor(
                suiteId: SuiteId,
                displayName: "Agent Lifecycle Handler",
                cases: cases);
        }

        #endregion

        #region Private-Methods

        private static async Task<HarborMissionSeed> SeedHarborMissionAsync(DatabaseDriver database, ArmadaSettings settings, AgentRuntimeEnum runtime, string suffix = "")
        {
            Vessel vessel = await database.Vessels.CreateAsync(new Vessel("Restart vessel" + suffix, "https://github.com/test/restart.git")).ConfigureAwait(false);
            Dock dock = new Dock(vessel.Id) { HarborId = "hbr_restart" + suffix, WorktreePath = Path.Combine(settings.LogDirectory, "dock" + suffix), BranchName = "armada/original" };
            Directory.CreateDirectory(dock.WorktreePath);
            File.WriteAllText(Path.Combine(dock.WorktreePath, "work.txt"), "uncommitted work");
            dock = await database.Docks.CreateAsync(dock).ConfigureAwait(false);
            Captain captain = new Captain("Restart captain" + suffix, runtime) { State = CaptainStateEnum.Working, ProcessId = 2000000007};
            captain = await CaptainAssignmentFixture.CreateAsync(database, captain).ConfigureAwait(false);
            Mission mission = new Mission("Original mission") { CaptainId = captain.Id, VesselId = vessel.Id, DockId = dock.Id, BranchName = dock.BranchName, ProcessId = captain.ProcessId, Status = MissionStatusEnum.InProgress, StartedUtc = DateTime.UtcNow.AddMinutes(-5) };
            mission = await database.Missions.CreateAsync(mission).ConfigureAwait(false);
            captain.Assignment = mission;
            await CaptainAssignmentFixture.UpdateAsync(database, captain).ConfigureAwait(false);
            HarborJobRecord job = await database.HarborJobs.CreateAsync(new HarborJobRecord { JobId = "existing-job" + suffix, HarborId = dock.HarborId!, CaptainId = captain.Id, MissionId = mission.Id, Runtime = runtime.ToString(), Kind = Armada.Core.Harbor.HarborJobKindEnum.Mission, StartedUtc = mission.StartedUtc }).ConfigureAwait(false);
            return new HarborMissionSeed(captain, mission, dock, job);
        }

        private static AgentLifecycleHandler CreateRoutedValidationHandler(DatabaseDriver database, out ArmadaSettings settings, out HarborConnectionManager manager)
        {
            LoggingModule logging = CreateLogging();
            settings = CreateSettings();
            settings.RequireHarborForLaunch = true;
            AgentRuntimeFactory factory = new AgentRuntimeFactory(logging);
            factory.Override(AgentRuntimeEnum.ClaudeCode, () => throw new InvalidOperationException("Admiral runtime must not be created"));
            factory.Override(AgentRuntimeEnum.Codex, () => throw new InvalidOperationException("Admiral runtime must not be created"));
            manager = new HarborConnectionManager(new HarborService(database, logging), logging, "http://127.0.0.1:59999/mcp");
            AgentLifecycleHandler handler = new AgentLifecycleHandler(logging, database, settings, factory, new StubAdmiralService(), new MessageTemplateService(logging), null, null,
                (eventType, message, entityType, entityId, captainId, missionId, vesselId, voyageId) => Task.CompletedTask);
            handler.SetHarborConnections(manager);
            return handler;
        }

        private static AgentLifecycleHandler CreateHandler(DatabaseDriver database, out ArmadaSettings settings)
        {
            return CreateHandler(database, out settings, out _);
        }

        private static AgentLifecycleHandler CreateHandler(DatabaseDriver database, out ArmadaSettings settings, string cursorExecutable)
        {
            return CreateHandler(database, out settings, out _, cursorExecutable);
        }

        private static AgentLifecycleHandler CreateHandler(DatabaseDriver database, out ArmadaSettings settings, out StubAdmiralService stubAdmiral, string? cursorExecutable = null)
        {
            LoggingModule logging = CreateLogging();
            settings = CreateSettings();
            AgentRuntimeFactory runtimeFactory = new AgentRuntimeFactory(logging);
            if (cursorExecutable != null)
            {
                // Launch the shim by absolute path, so nothing is written to the user's profile (%APPDATA%\npm on
                // Windows) or looked up through the host PATH.
                runtimeFactory.Override(AgentRuntimeEnum.Cursor, () => new CursorRuntime(logging) { ExecutablePath = cursorExecutable });
            }

            stubAdmiral = new StubAdmiralService();
            IAdmiralService admiral = stubAdmiral;
            IMessageTemplateService templateService = new MessageTemplateService(logging);

            return new AgentLifecycleHandler(
                logging,
                database,
                settings,
                runtimeFactory,
                admiral,
                templateService,
                null,
                null,
                (eventType, message, entityType, entityId, captainId, missionId, vesselId, voyageId) => Task.CompletedTask)
            {
                ModelValidationTimeout = TimeSpan.FromSeconds(5)
            };
        }

        private static LoggingModule CreateLogging()
        {
            LoggingModule logging = LocalLogging.Create();
            return logging;
        }

        private static ArmadaSettings CreateSettings()
        {
            ArmadaSettings settings = new ArmadaSettings();
            settings.LogDirectory = Path.Combine(Path.GetTempPath(), "armada_lifecycle_logs_" + Guid.NewGuid().ToString("N"));
            return settings;
        }

        private static void AssertModelArgument(string recordedArgs, string model, string label)
        {
            AssertTrue(HasModelArgument(recordedArgs, model), label + "; recorded:\n" + recordedArgs);
        }

        private static bool HasModelArgument(string recordedArgs, string model)
        {
            // The shim writes "$*" on the first line and then one argument per line; check the argv sequence.
            string[] lines = recordedArgs.Replace("\r", "").Split('\n');
            for (int i = 1; i + 1 < lines.Length; i++)
            {
                if (lines[i] == "--model" && lines[i + 1] == model) return true;
            }

            return false;
        }

        private static async Task<string> WaitForModelArgumentAsync(string argsFile, string model)
        {
            // The first line ("$*") already contains the model while the shim is still writing one argument per line,
            // so wait for the per-argument sequence itself rather than the substring.
            MonotonicDeadline deadline = MonotonicDeadline.After(TimeSpan.FromSeconds(10));
            string contents = "";
            while (!deadline.Passed)
            {
                if (File.Exists(argsFile))
                {
                    contents = await File.ReadAllTextAsync(argsFile).ConfigureAwait(false);
                    if (HasModelArgument(contents, model)) return contents;
                }

                await Task.Delay(50).ConfigureAwait(false);
            }

            return contents;
        }

        private static async Task<string> WaitForRecordedArgsAsync(string argsFile, string? expectedSubstring = null)
        {
            MonotonicDeadline deadline = MonotonicDeadline.After(TimeSpan.FromSeconds(5));

            while (!deadline.Passed)
            {
                if (File.Exists(argsFile))
                {
                    string contents = await File.ReadAllTextAsync(argsFile).ConfigureAwait(false);
                    if (!String.IsNullOrWhiteSpace(contents) &&
                        (String.IsNullOrEmpty(expectedSubstring) || contents.Contains(expectedSubstring, StringComparison.Ordinal)))
                    {
                        return contents;
                    }
                }

                await Task.Delay(50).ConfigureAwait(false);
            }

            throw new TimeoutException("Timed out waiting for runtime shim args file: " + argsFile);
        }

        private static async Task<string> WaitForFileContainsAsync(string path, string expectedSubstring)
        {
            MonotonicDeadline deadline = MonotonicDeadline.After(TimeSpan.FromSeconds(5));

            while (!deadline.Passed)
            {
                if (File.Exists(path))
                {
                    string contents = await ReadSharedTextAsync(path).ConfigureAwait(false);
                    if (contents.Contains(expectedSubstring, StringComparison.Ordinal))
                    {
                        return contents;
                    }
                }

                await Task.Delay(50).ConfigureAwait(false);
            }

            throw new TimeoutException("Timed out waiting for expected content in file: " + path);
        }

        private static async Task<string> ReadSharedTextAsync(string path)
        {
            using FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using StreamReader reader = new StreamReader(stream);
            return await reader.ReadToEndAsync().ConfigureAwait(false);
        }

        private static void RegisterTrackedProcess(AgentLifecycleHandler handler, int processId, string captainId, string missionId)
        {
            Dictionary<int, string> captainMap = handler.ProcessToCaptain;
            Dictionary<int, string> missionMap = handler.ProcessToMission;

            lock (captainMap)
            {
                captainMap[processId] = captainId;
                missionMap[processId] = missionId;
            }
        }

        private static void SeedMissionOutput(AgentLifecycleHandler handler, string missionId, string output)
        {
            System.Collections.Concurrent.ConcurrentDictionary<string, BoundedTextBuffer> outputMap = handler.MissionOutput;

            BoundedTextBuffer buffer = new BoundedTextBuffer(262144);
            buffer.Append(output);
            outputMap[missionId] = buffer;
        }

        private static void RegisterFinalMessageArtifact(AgentLifecycleHandler handler, string missionId, string artifactPath)
        {
            handler.MissionFinalMessageFiles[missionId] = artifactPath;
        }

        private static void StartTrackedProcessHeartbeat(AgentLifecycleHandler handler, int processId, string captainId, string missionId)
        {
            handler.Liveness.StartProcessLivenessHeartbeat(processId, captainId, missionId);
        }

        private static void StopTrackedProcessHeartbeat(AgentLifecycleHandler handler, int processId)
        {
            handler.Liveness.StopProcessLivenessHeartbeat(processId);
        }

        private static System.Collections.Concurrent.ConcurrentDictionary<int, CancellationTokenSource> GetProcessHeartbeatLoops(AgentLifecycleHandler handler)
        {
            return handler.ProcessHeartbeatLoops;
        }

        private static Process StartSilentProcess()
        {
            ProcessStartInfo startInfo;
            if (OperatingSystem.IsWindows())
            {
                startInfo = new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = "/c ping 127.0.0.1 -n 10 >nul",
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
            }
            else
            {
                startInfo = new ProcessStartInfo
                {
                    FileName = "/bin/sh",
                    Arguments = "-c \"sleep 10\"",
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
            }

            return Process.Start(startInfo)
                ?? throw new InvalidOperationException("Failed to start silent heartbeat test process");
        }

        /// <summary>
        /// Enumerate the papercuts currently stored as events, reading each candidate back through
        /// <see cref="PapercutService.TryFromEvent"/> so only genuine papercut events are counted.
        /// </summary>
        /// <param name="database">Database driver to read events from.</param>
        /// <returns>The papercuts read back from stored events.</returns>
        private static async Task<List<Papercut>> CurrentPapercutEventsAsync(DatabaseDriver database)
        {
            List<ArmadaEvent> events = await database.Events
                .EnumerateByTypeAsync(PapercutParser.EventType, 50)
                .ConfigureAwait(false);

            List<Papercut> papercuts = new List<Papercut>();
            foreach (ArmadaEvent evt in events)
            {
                Papercut? papercut = PapercutService.TryFromEvent(evt);
                if (papercut != null) papercuts.Add(papercut);
            }

            return papercuts;
        }

        /// <summary>
        /// Poll until at least the expected number of papercut events are stored, then return them.
        /// The handler writes papercuts on a background task, so a read taken immediately after the
        /// output line races the write.
        /// </summary>
        /// <param name="database">Database driver to read events from.</param>
        /// <param name="expected">Minimum number of papercuts to wait for.</param>
        /// <returns>The papercuts read back from stored events.</returns>
        private static async Task<List<Papercut>> WaitForPapercutEventsAsync(DatabaseDriver database, int expected)
        {
            MonotonicDeadline deadline = MonotonicDeadline.After(TimeSpan.FromSeconds(10));
            List<Papercut> stored = new List<Papercut>();

            while (!deadline.Passed)
            {
                stored = await CurrentPapercutEventsAsync(database).ConfigureAwait(false);
                if (stored.Count >= expected) return stored;
                await Task.Delay(100).ConfigureAwait(false);
            }

            return stored;
        }

        private static async Task WaitForConditionAsync(Func<Task<bool>> predicate, TimeSpan? timeout = null)
        {
            MonotonicDeadline deadline = MonotonicDeadline.After(timeout ?? TimeSpan.FromSeconds(3));

            while (!deadline.Passed)
            {
                if (await predicate().ConfigureAwait(false))
                    return;

                await Task.Delay(50).ConfigureAwait(false);
            }

            throw new TimeoutException("Timed out waiting for asynchronous condition");
        }

        private static Process StartSleeper()
        {
            ProcessStartInfo psi = OperatingSystem.IsWindows()
                ? new ProcessStartInfo("cmd.exe", "/c ping -n 120 127.0.0.1 > nul")
                : new ProcessStartInfo("sleep", "120");
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            return Process.Start(psi) ?? throw new InvalidOperationException("could not start the stand-in process");
        }

        private static async Task<Captain> LocalStopCaptainAsync(DatabaseDriver db, int processId, DateTime? recordedStartUtc)
        {
            Captain captain = await db.Captains.CreateAsync(new Captain("local-stop-" + processId, AgentRuntimeEnum.ClaudeCode)).ConfigureAwait(false);
            Mission mission = new Mission("Local stop identity") { Status = MissionStatusEnum.InProgress, CaptainId = captain.Id, ProcessId = processId, StartedUtc = DateTime.UtcNow };
            mission = await db.Missions.CreateAsync(mission).ConfigureAwait(false);
            if (recordedStartUtc.HasValue)
                AssertTrue(await db.Missions.SetProcessLaunchAsync(mission.Id, processId, recordedStartUtc.Value).ConfigureAwait(false), "launch recorded");
            captain.ProcessId = processId;
            captain.Assignment = mission;
            return captain;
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

        #region Private-Types

        /// <summary>
        /// Admiral service stub whose process-exit handler is a no-op and whose other operations throw.
        /// </summary>
        private sealed class StubAdmiralService : IAdmiralService
        {
            public ICaptainService Captains => throw new NotImplementedException();
            public IMissionService Missions => throw new NotImplementedException();
            public MissionTransitions Transitions => throw new NotImplementedException();

            public Task<Voyage> CreateVoyageAsync(AuthContext? caller, VoyageCreationRequest request, CancellationToken token = default)
            {
                throw new NotImplementedException();
            }

            public Task<Mission> DispatchMissionAsync(Mission mission, CancellationToken token = default)
            {
                throw new NotImplementedException();
            }

            public Task<ArmadaStatus> GetStatusAsync(CancellationToken token = default)
            {
                throw new NotImplementedException();
            }

            public Task<ArmadaStatus> GetStatusAsync(AuthContext caller, CancellationToken token = default)
            {
                throw new NotImplementedException();
            }

            public Task<Mission> CancelMissionAsync(Mission mission, CancellationToken token = default)
            {
                throw new NotImplementedException();
            }

            public Task<Mission> CancelMissionAsync(Mission mission, MissionCancelOptions? options, CancellationToken token = default)
            {
                throw new NotImplementedException();
            }

            public Task RecallCaptainAsync(string captainId, CancellationToken token = default)
            {
                throw new NotImplementedException();
            }

            public Task<Mission> DispatchMissionAsync(AuthContext? caller, Mission mission, CancellationToken token = default)
            {
                throw new NotImplementedException();
            }

            public Task StopAllAgentProcessesAsync(CancellationToken token = default)
            {
                return Task.CompletedTask;
            }

            public Task HealthCheckAsync(CancellationToken token = default)
            {
                throw new NotImplementedException();
            }

            public Task CleanupStaleCaptainsAsync(CancellationToken token = default)
            {
                throw new NotImplementedException();
            }

            public List<RuntimeExitInfo> ExitInfos { get; } = new List<RuntimeExitInfo>();

            public Task HandleProcessExitAsync(int processId, int? exitCode, string captainId, string missionId, CancellationToken token = default)
            {
                return Task.CompletedTask;
            }

            public Task HandleProcessExitAsync(int processId, RuntimeExitInfo exitInfo, string captainId, string missionId, CancellationToken token = default)
            {
                lock (ExitInfos) ExitInfos.Add(exitInfo);
                return Task.CompletedTask;
            }

            public Task<Armada.Core.Services.AutoLandDecision?> EvaluateAutoLandAsync(string missionId, CancellationToken token = default)
            {
                return Task.FromResult<Armada.Core.Services.AutoLandDecision?>(null);
            }

            public Task<Armada.Core.Services.DispatchValidationResult> ValidateDispatchAsync(string? objectiveId, string? pipelineId, string? pipelineName, string? vesselId, int missionCount, bool allowBareVoyage, CancellationToken token = default)
            {
                return Task.FromResult(Armada.Core.Services.DispatchValidationResult.Valid(pipelineId, allowBareVoyage && (string.IsNullOrEmpty(vesselId) || missionCount == 0)));
            }
        }

        /// <summary>
        /// Writes a temporary cursor-agent shim (launched by absolute path through a runtime factory override) that
        /// records its arguments and simulates success, invalid-model, and hang behaviors. Nothing outside the temp
        /// directory is touched: no PATH change and no file under the user profile.
        /// </summary>
        private sealed class HarborMissionSeed
        {
            public Captain Captain { get; }
            public Mission Mission { get; }
            public Dock Dock { get; }
            public HarborJobRecord Job { get; }

            public HarborMissionSeed(Captain captain, Mission mission, Dock dock, HarborJobRecord job)
            {
                Captain = captain;
                Mission = mission;
                Dock = dock;
                Job = job;
            }
        }

        private sealed class CursorShimScope : IDisposable
        {
            public string ArgsFile { get; }

            public string ShimPath { get; }

            private readonly string _tempDirectory;

            private CursorShimScope(string tempDirectory, string argsFile, string shimPath)
            {
                _tempDirectory = tempDirectory;
                ArgsFile = argsFile;
                ShimPath = shimPath;
            }

            public static CursorShimScope Create()
            {
                string tempDirectory = Path.Combine(Path.GetTempPath(), "armada_cursor_shim_" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(tempDirectory);

                string argsFile = Path.Combine(tempDirectory, "cursor-args.txt");
                Environment.SetEnvironmentVariable("TEST_CURSOR_ARGS_FILE", argsFile);

                string shimPath;
                if (OperatingSystem.IsWindows())
                {
                    shimPath = Path.Combine(tempDirectory, "cursor-agent.cmd");
                    File.WriteAllText(shimPath, BuildWindowsShim());
                }
                else
                {
                    shimPath = Path.Combine(tempDirectory, "cursor-agent");
                    File.WriteAllText(shimPath, BuildUnixShim());
                    File.SetUnixFileMode(
                        shimPath,
                        UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute |
                        UnixFileMode.GroupRead | UnixFileMode.GroupExecute |
                        UnixFileMode.OtherRead | UnixFileMode.OtherExecute);
                }

                return new CursorShimScope(tempDirectory, argsFile, shimPath);
            }

            public void Dispose()
            {
                Environment.SetEnvironmentVariable("TEST_CURSOR_ARGS_FILE", null);
                try { Directory.Delete(_tempDirectory, true); } catch { }
            }

            private static string BuildWindowsShim()
            {
                return "@echo off\r\n" +
                    "setlocal EnableExtensions EnableDelayedExpansion\r\n" +
                    "set \"ARGS_FILE=%TEST_CURSOR_ARGS_FILE%\"\r\n" +
                    "set \"ALL_ARGS=%*\"\r\n" +
                    "if defined ARMADA_MCP_TOKEN >> \"%ARGS_FILE%\" echo ARMADA_MCP_TOKEN=!ARMADA_MCP_TOKEN!\r\n" +
                    ">> \"%ARGS_FILE%\" echo(!ALL_ARGS!\r\n" +
                    "set \"MODEL=\"\r\n" +
                    ":loop\r\n" +
                    "if \"%~1\"==\"\" goto done\r\n" +
                    ">> \"%ARGS_FILE%\" echo %~1\r\n" +
                    "if /I \"%~1\"==\"--model\" set \"MODEL=%~2\"\r\n" +
                    "shift\r\n" +
                    "goto loop\r\n" +
                    ":done\r\n" +
                    "if /I \"%MODEL%\"==\"bad-model\" (\r\n" +
                    "  >&2 echo unknown model '%MODEL%'\r\n" +
                    "  exit /b 3\r\n" +
                    ")\r\n" +
                    "if /I \"%MODEL%\"==\"hang-model\" (\r\n" +
                    "  ping 127.0.0.1 -n 10 >nul\r\n" +
                    "  exit /b 0\r\n" +
                    ")\r\n" +
                    "echo ok\r\n" +
                    "exit /b 0\r\n";
            }

            private static string BuildUnixShim()
            {
                return "#!/usr/bin/env sh\n" +
                    "args_file=\"$TEST_CURSOR_ARGS_FILE\"\n" +
                    "if [ -n \"$ARMADA_MCP_TOKEN\" ]; then printf 'ARMADA_MCP_TOKEN=%s\\n' \"$ARMADA_MCP_TOKEN\" >> \"$args_file\"; fi\n" +
                    "printf '%s\\n' \"$*\" >> \"$args_file\"\n" +
                    "prev=\"\"\n" +
                    "model=\"\"\n" +
                    "for arg in \"$@\"; do\n" +
                    "  printf '%s\\n' \"$arg\" >> \"$args_file\"\n" +
                    "  if [ \"$prev\" = \"--model\" ]; then\n" +
                    "    model=\"$arg\"\n" +
                    "  fi\n" +
                    "  prev=\"$arg\"\n" +
                    "done\n" +
                    "if [ \"$model\" = \"bad-model\" ]; then\n" +
                    "  printf '%s\\n' \"unknown model '$model'\" >&2\n" +
                    "  exit 3\n" +
                    "fi\n" +
                    "if [ \"$model\" = \"hang-model\" ]; then\n" +
                    "  sleep 10\n" +
                    "  exit 0\n" +
                    "fi\n" +
                    "printf '%s\\n' ok\n" +
                    "exit 0\n";
            }
        }

        #endregion
    }
}
