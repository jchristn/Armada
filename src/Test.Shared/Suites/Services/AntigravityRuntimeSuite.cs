namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Runtimes;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// ML-2.20 to ML-2.27: the Antigravity (<c>agy</c>) runtime. Print-mode arguments, the login environment contract,
    /// the capability probe (run against a fake <c>agy</c> written as a shell script on Linux and macOS and a batch file on
    /// Windows), provider error parsing from the stream-json result and stderr, final-message extraction, and a full
    /// launch through <see cref="AntigravityRuntime"/>. Stream fixtures are lines recorded from <c>agy</c> 1.5.18.
    /// </summary>
    public sealed class AntigravityRuntimeSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.AntigravityRuntime";

        // Recorded from agy 1.5.18 (tool list shortened, path replaced).
        private const string InitLine = "{\"event\":\"init\",\"conversation_id\":\"39561b94-4e27-4c21-a1d8-ef387652d478\",\"init\":{\"cwd\":\"/work\",\"tools\":[\"run_command\",\"view_file\"],\"permission_mode\":\"request-review\"}}";
        private const string UserStepLine = "{\"event\":\"step_update\",\"step_update\":{\"conversation_id\":\"39561b94-4e27-4c21-a1d8-ef387652d478\",\"step_index\":0,\"state\":\"DONE\",\"step_type\":\"user_input\"}}";
        private const string DeltaLine = "{\"event\":\"step_update\",\"step_update\":{\"conversation_id\":\"39561b94-4e27-4c21-a1d8-ef387652d478\",\"step_index\":1,\"state\":\"ACTIVE\",\"step_type\":\"agent_response\",\"text_delta\":\"ok\"}}";
        private const string DoneLine = "{\"event\":\"step_update\",\"step_update\":{\"conversation_id\":\"39561b94-4e27-4c21-a1d8-ef387652d478\",\"step_index\":1,\"state\":\"DONE\",\"step_type\":\"agent_response\",\"text_delta\":\"\\n\",\"duration_seconds\":3.77,\"usage\":{\"input_tokens\":10585,\"output_tokens\":30,\"thinking_tokens\":28,\"cache_read_tokens\":0,\"total_tokens\":10615}}}";
        private const string SuccessLine = "{\"event\":\"result\",\"result\":{\"conversation_id\":\"39561b94-4e27-4c21-a1d8-ef387652d478\",\"status\":\"SUCCESS\",\"response\":\"ok\\n\",\"duration_seconds\":3.798259,\"num_turns\":1,\"usage\":{\"input_tokens\":10585,\"output_tokens\":30,\"thinking_tokens\":28,\"cache_read_tokens\":0,\"total_tokens\":10615}}}";
        private const string AuthFailedLine = "{\"event\":\"result\",\"result\":{\"conversation_id\":\"\",\"status\":\"ERROR\",\"response\":\"\",\"error\":\"authentication failed or timed out\",\"duration_seconds\":0,\"num_turns\":0,\"usage\":{\"input_tokens\":0,\"output_tokens\":0,\"thinking_tokens\":0,\"cache_read_tokens\":0,\"total_tokens\":0},\"finished_reason\":\"error\"}}";
        private const string InvalidModelLine = "{\"event\":\"result\",\"result\":{\"conversation_id\":\"\",\"status\":\"ERROR\",\"response\":\"\",\"error\":\"invalid model selection (--model \\\"no-such-model-xyz\\\" --effort \\\"\\\"): model no-such-model-xyz is not recognized as a known model or custom model in settings\\nAvailable models:\\n  Gemini 4 Neon (High)\",\"duration_seconds\":0,\"num_turns\":0,\"finished_reason\":\"error\"}}";
        // Constructed from the message text in the agy 1.5.18 binary; not observed live (it would spend quota).
        private const string QuotaLine = "{\"event\":\"result\",\"result\":{\"conversation_id\":\"c\",\"status\":\"ERROR\",\"response\":\"\",\"error\":\"You have exhausted your quota on this model.\",\"finished_reason\":\"error\"}}";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            // ---- Arguments ----
            cases.Add(Case("print_args_core_shape", "Print args request stream-json, auto-approve, and end with --print and the prompt", TestTags.Positive, () =>
            {
                List<string> args = AntigravityCommandBuilder.BuildPrintArguments("do the thing\nline two", null, null, true);
                int format = args.IndexOf("--output-format");
                AssertTrue(format >= 0, "expected --output-format");
                AssertEqual("stream-json", args[format + 1]);
                AssertTrue(args.Contains("--dangerously-skip-permissions"), "expected the auto-approve flag");
                AssertEqual("--print", args[args.Count - 2]);
                AssertEqual("do the thing\nline two", args[args.Count - 1], "the prompt is one argument");
                AssertFalse(args.Contains("--model"), "no model flag without a model");
                AssertFalse(args.Contains("--effort"), "no effort flag without an effort");
                return Task.CompletedTask;
            }));

            cases.Add(Case("print_args_model_effort", "Print args carry the model and effort when set", TestTags.Positive, () =>
            {
                List<string> args = AntigravityCommandBuilder.BuildPrintArguments("hi", "gemini-4-neon-high", "high", true);
                AssertEqual("gemini-4-neon-high", args[args.IndexOf("--model") + 1]);
                AssertEqual("high", args[args.IndexOf("--effort") + 1]);
                return Task.CompletedTask;
            }));

            cases.Add(Case("print_args_no_auto_approve_and_dash_prompt", "Without auto-approve the flag is omitted; a prompt that starts with a dash is attached to --print", TestTags.Negative, () =>
            {
                List<string> args = AntigravityCommandBuilder.BuildPrintArguments("--not a flag", null, null, false);
                AssertFalse(args.Contains("--dangerously-skip-permissions"), "no auto-approve flag");
                AssertEqual("--print=--not a flag", args[args.Count - 1]);
                AssertThrows<ArgumentNullException>(() => AntigravityCommandBuilder.BuildPrintArguments("", null, null, true));
                return Task.CompletedTask;
            }));

            cases.Add(Case("effort_mapping", "Captain reasoning effort maps to agy --effort", TestTags.Positive, () =>
            {
                AssertEqual("low", ReasoningEffortTranslator.ToAntigravityEffort(ReasoningEffortEnum.Minimal));
                AssertEqual("low", ReasoningEffortTranslator.ToAntigravityEffort(ReasoningEffortEnum.Low));
                AssertEqual("medium", ReasoningEffortTranslator.ToAntigravityEffort(ReasoningEffortEnum.Medium));
                AssertEqual("high", ReasoningEffortTranslator.ToAntigravityEffort(ReasoningEffortEnum.High));
                AssertNull(ReasoningEffortTranslator.ToAntigravityEffort(ReasoningEffortEnum.Off));
                AssertNull(ReasoningEffortTranslator.ToAntigravityEffort(null));
                return Task.CompletedTask;
            }));

            cases.Add(Case("runtime_registered_and_builds_args", "The factory creates AntigravityRuntime, the default command is agy, and the captain's effort reaches the args", TestTags.Positive, () =>
            {
                AgentRuntimeFactory factory = new AgentRuntimeFactory(CreateLogging());
                AssertTrue(factory.Create(AgentRuntimeEnum.Antigravity) is AntigravityRuntime, "factory registration");
                InspectableAntigravityRuntime runtime = new InspectableAntigravityRuntime(CreateLogging());
                AssertEqual("Antigravity", runtime.Name);
                if (!OperatingSystem.IsWindows()) AssertEqual("agy", runtime.Command());
                Captain captain = new Captain("agy-captain", AgentRuntimeEnum.Antigravity) { ReasoningEffort = ReasoningEffortEnum.Medium };
                List<string> args = runtime.Args("hello", "gemini-3.8-flash-low", captain);
                AssertEqual("medium", args[args.IndexOf("--effort") + 1]);
                AssertEqual("gemini-3.8-flash-low", args[args.IndexOf("--model") + 1]);
                AssertTrue(AgentRuntimeParser.TryParse("agy", out AgentRuntimeEnum parsed) && parsed == AgentRuntimeEnum.Antigravity, "agy alias parses");
                AssertContains("antigravity", AgentRuntimeParser.AcceptedValues, "help text names antigravity");
                AssertContains("agy", AgentRuntimeParser.DescribeInvalid("gpt"), "the error names the agy alias");
                AssertEqual("agy", Armada.Core.Harbor.HarborRuntimeDetector.CommandFor(AgentRuntimeEnum.Antigravity));
                return Task.CompletedTask;
            }));

            // ---- Login environment ----
            cases.Add(Case("login_host_default_is_empty", "A host-default login changes nothing", TestTags.Positive, () =>
            {
                AntigravityLoginPlan plan = AntigravityLoginEnvironment.Plan(RuntimeLoginModeEnum.HostDefault, null, null, null);
                AssertTrue(plan.IsEmpty, "host default plan is empty");
                AssertFalse(plan.RequiresAccountIsolation, "no isolation check for the host default");
                return Task.CompletedTask;
            }));

            cases.Add(Case("login_google_account_environment", "A Google-account login sets the profile directory, the file token store, the SSH indicator and the native provider", TestTags.Positive, () =>
            {
                string dir = Path.Combine(Path.GetTempPath(), "armada-agy-login");
                AntigravityLoginPlan plan = AntigravityLoginEnvironment.Plan(RuntimeLoginModeEnum.ConfigDirectory, dir, null, null);
                AssertTrue(plan.RequiresAccountIsolation, "account logins need the capability check");
                AssertEqual("--gemini_dir", plan.ExtraArguments[0]);
                AssertEqual(dir, plan.ExtraArguments[1]);
                AssertEqual("--settings", plan.ExtraArguments[2]);
                AssertEqual("{\"modelProvider\":\"\"}", plan.ExtraArguments[3]);
                AssertEqual("true", plan.SetEnvironment["AGY_CLI_FORCE_FILE_TOKEN_STORAGE"]);
                AssertEqual("true", plan.SetEnvironment["AGY_CLI_DISABLE_AUTO_UPDATE"]);
                AssertEqual(AntigravityLoginEnvironment.PlaceholderSshConnection, plan.SetEnvironment["SSH_CONNECTION"]);
                AssertFalse(plan.SetEnvironment.ContainsKey("GEMINI_API_KEY"), "no API key for an account login");

                AntigravityLoginPlan overSsh = AntigravityLoginEnvironment.Plan(RuntimeLoginModeEnum.ConfigDirectory, dir, null, "10.0.0.5 50000 10.0.0.9 22");
                AssertEqual("10.0.0.5 50000 10.0.0.9 22", overSsh.SetEnvironment["SSH_CONNECTION"], "a real SSH_CONNECTION is kept");
                return Task.CompletedTask;
            }));

            cases.Add(Case("login_strips_inherited_credentials", "Applying a login plan removes inherited provider credentials and directory overrides and keeps everything else", TestTags.Positive, () =>
            {
                Dictionary<string, string?> environment = new Dictionary<string, string?>
                {
                    ["PATH"] = "/usr/bin",
                    ["GEMINI_API_KEY"] = "inherited-key",
                    ["GOOGLE_API_KEY"] = "inherited-google",
                    ["ANTIGRAVITY_GEMINI_DIR"] = "/elsewhere",
                    ["ANTIGRAVITY_APP_DATA_DIR"] = "/elsewhere/app",
                    ["AGY_LLM_GATEWAY_URL"] = "https://gateway.example.com",
                    ["AGY_CDE_SEAMLESS_AUTH"] = "1",
                    ["AGY_ACCOUNT"] = "someone"
                };
                AntigravityLoginEnvironment.Plan(RuntimeLoginModeEnum.ConfigDirectory, Path.GetTempPath(), null, null).ApplyTo(environment);
                AssertEqual("/usr/bin", environment["PATH"]);
                foreach (string removed in new[] { "GEMINI_API_KEY", "GOOGLE_API_KEY", "ANTIGRAVITY_GEMINI_DIR", "ANTIGRAVITY_APP_DATA_DIR", "AGY_LLM_GATEWAY_URL", "AGY_CDE_SEAMLESS_AUTH", "AGY_ACCOUNT" })
                    AssertFalse(environment.ContainsKey(removed), removed + " is removed");
                AssertEqual("true", environment["AGY_CLI_FORCE_FILE_TOKEN_STORAGE"]);

                ProcessStartInfo start = new ProcessStartInfo("agy");
                start.Environment["GEMINI_API_KEY"] = "inherited-key";
                AntigravityLoginEnvironment.Plan(RuntimeLoginModeEnum.ApiKey, Path.GetTempPath(), "login-key", null).ApplyTo(start);
                AssertEqual("login-key", start.Environment["GEMINI_API_KEY"], "the login's key replaces the inherited one");
                AssertTrue(start.ArgumentList.Contains("--gemini_dir"), "arguments are appended");
                return Task.CompletedTask;
            }));

            cases.Add(Case("login_api_key_environment", "An API-key login passes GEMINI_API_KEY and the gemini provider and skips the account isolation check", TestTags.Positive, () =>
            {
                AntigravityLoginPlan plan = AntigravityLoginEnvironment.Plan(RuntimeLoginModeEnum.ApiKey, Path.GetTempPath(), "key-1234", null);
                AssertFalse(plan.RequiresAccountIsolation, "API-key logins skip the check");
                AssertEqual("key-1234", plan.SetEnvironment["GEMINI_API_KEY"]);
                AssertEqual("{\"modelProvider\":\"gemini\"}", plan.ExtraArguments[3]);
                AssertFalse(plan.SetEnvironment.ContainsKey("AGY_CLI_FORCE_FILE_TOKEN_STORAGE"), "no file token store for an API key");
                AssertFalse(plan.ExtraArguments.Contains("key-1234"), "the key never appears in arguments");
                return Task.CompletedTask;
            }));

            cases.Add(Case("login_rejects_missing_inputs", "A directory login without a directory, or an API-key login without a key, is rejected", TestTags.Negative, () =>
            {
                AssertThrows<ArgumentNullException>(() => AntigravityLoginEnvironment.Plan(RuntimeLoginModeEnum.ConfigDirectory, null, null, null));
                AssertThrows<ArgumentNullException>(() => AntigravityLoginEnvironment.Plan(RuntimeLoginModeEnum.ApiKey, Path.GetTempPath(), null, null));
                return Task.CompletedTask;
            }));

            cases.Add(Case("isolation_override_arguments", "Directory, provider, flag-file, remote and updater arguments are recognized as isolation overrides", TestTags.Negative, () =>
            {
                foreach (string arg in new[] { "--gemini_dir", "--gemini-dir=/x", "--settings", "--flagfile=a", "--remote-agent", "--remote_control", "update", "--app_data_dir" })
                    AssertTrue(AntigravityLoginEnvironment.OverridesIsolation(arg), arg + " overrides isolation");
                foreach (string arg in new[] { "--model", "--effort=high", "--add-dir", "--sandbox" })
                    AssertFalse(AntigravityLoginEnvironment.OverridesIsolation(arg), arg + " is allowed");
                return Task.CompletedTask;
            }));

            cases.Add(Case("persisted_provider_aligned", "The profile's persisted modelProvider follows the login and other settings are kept", TestTags.Positive, () =>
            {
                string dir = NewTempDirectory();
                try
                {
                    string settings = Path.Combine(dir, "antigravity-cli", "settings.json");
                    Directory.CreateDirectory(Path.GetDirectoryName(settings)!);
                    File.WriteAllText(settings, "{\"modelProvider\":\"gemini\",\"theme\":\"dark\"}");
                    AntigravityLoginEnvironment.AlignPersistedProvider(dir, RuntimeLoginModeEnum.ConfigDirectory);
                    string text = File.ReadAllText(settings);
                    AssertFalse(text.Contains("modelProvider", StringComparison.Ordinal), "account logins drop the provider");
                    AssertContains("\"theme\":\"dark\"", text);
                    AntigravityLoginEnvironment.AlignPersistedProvider(dir, RuntimeLoginModeEnum.ApiKey);
                    AssertContains("\"modelProvider\":\"gemini\"", File.ReadAllText(settings));
                    File.WriteAllText(settings, "[1,2]");
                    AssertThrows<InvalidDataException>(() => AntigravityLoginEnvironment.AlignPersistedProvider(dir, RuntimeLoginModeEnum.ApiKey));
                }
                finally
                {
                    DeleteDirectory(dir);
                }
                return Task.CompletedTask;
            }));

            // ---- Stream output and final message ----
            cases.Add(Case("stream_events_recognized", "Recorded agy stream-json lines are protocol events; plain text and foreign JSON are not", TestTags.Positive, () =>
            {
                foreach (string line in new[] { InitLine, UserStepLine, DeltaLine, DoneLine, SuccessLine, AuthFailedLine })
                    AssertTrue(AntigravityRuntime.IsProtocolEventLine(line), "protocol line");
                AssertFalse(AntigravityRuntime.IsProtocolEventLine("Building the project..."), "plain text");
                AssertFalse(AntigravityRuntime.IsProtocolEventLine("{\"event\":\"something_else\"}"), "unknown event");
                AssertFalse(AntigravityRuntime.IsProtocolEventLine("{\"type\":\"text\"}"), "another runtime's JSON");
                AssertEqual("ok", AntigravityRuntime.TryExtractAssistantText(DeltaLine));
                AssertNull(AntigravityRuntime.TryExtractAssistantText(UserStepLine), "the prompt step carries no reply");
                AssertNull(AntigravityRuntime.TryExtractAssistantText(SuccessLine), "the result is not a delta");
                return Task.CompletedTask;
            }));

            cases.Add(Case("final_message_from_result", "The final message is the result's response; exit 0 is kept", TestTags.Positive, () =>
            {
                string dir = NewTempDirectory();
                try
                {
                    string path = Path.Combine(dir, "final.md");
                    AntigravityFinalMessage final = new AntigravityFinalMessage();
                    final.Begin(path);
                    foreach (string line in new[] { InitLine, UserStepLine, DeltaLine, DoneLine, SuccessLine }) final.Observe(line);
                    AssertEqual("ok", final.Text());
                    AssertEqual(0, final.Complete(0));
                    AssertEqual("ok", File.ReadAllText(path).Trim());
                }
                finally
                {
                    DeleteDirectory(dir);
                }
                return Task.CompletedTask;
            }));

            cases.Add(Case("final_message_from_deltas_without_result", "Without a result event the reply is joined from the last agent_response step", TestTags.Positive, () =>
            {
                AntigravityFinalMessage final = new AntigravityFinalMessage();
                final.Begin(null);
                final.Observe(DeltaLine.Replace("\"text_delta\":\"ok\"", "\"text_delta\":\"first \""));
                final.Observe(DeltaLine.Replace("\"text_delta\":\"ok\"", "\"text_delta\":\"reply\""));
                AssertEqual("first reply", final.Text());
                return Task.CompletedTask;
            }));

            cases.Add(Case("failed_result_reports_failure", "An ERROR result turns exit 0 into a failure and writes no final message; nonzero exits are unchanged", TestTags.Negative, () =>
            {
                string dir = NewTempDirectory();
                try
                {
                    string path = Path.Combine(dir, "final.md");
                    AntigravityFinalMessage final = new AntigravityFinalMessage();
                    final.Begin(path);
                    final.Observe(AuthFailedLine);
                    AssertEqual(AntigravityFinalMessage.FailedRunExitCode, final.Complete(0));
                    AssertFalse(File.Exists(path), "no final message for a failed run");
                    AssertEqual(2, final.Complete(2));
                    AssertNull(final.Complete(null));
                }
                finally
                {
                    DeleteDirectory(dir);
                }
                return Task.CompletedTask;
            }));

            // ---- Provider errors ----
            cases.Add(Case("errors_from_result", "Failed results map to auth, model and quota failures by whole-line matching", TestTags.Positive, () =>
            {
                RuntimeProviderError? auth = RuntimeProviderErrorParser.TryParseAntigravityJsonLine(AuthFailedLine);
                AssertNotNull(auth);
                AssertEqual("authentication_error", auth!.ErrorType);
                AssertEqual(RuntimeFailureKindEnum.AuthFailure, RuntimeFailureClassifier.Classify(1, auth));

                RuntimeProviderError? model = RuntimeProviderErrorParser.TryParseAntigravityJsonLine(InvalidModelLine);
                AssertNotNull(model);
                AssertEqual("model_not_found", model!.ErrorType);
                AssertEqual(RuntimeFailureKindEnum.ModelUnavailable, RuntimeFailureClassifier.Classify(1, model));

                RuntimeProviderError? quota = RuntimeProviderErrorParser.TryParseAntigravityJsonLine(QuotaLine);
                AssertNotNull(quota);
                AssertEqual("usage_limit_reached", quota!.ErrorType);
                AssertEqual(RuntimeFailureKindEnum.UsageLimit, RuntimeFailureClassifier.Classify(1, quota));

                string rpc = QuotaLine.Replace("You have exhausted your quota on this model.", "rpc error: code = ResourceExhausted desc = RESOURCE_EXHAUSTED");
                RuntimeProviderError? rpcError = RuntimeProviderErrorParser.TryParseAntigravityJsonLine(rpc);
                AssertNotNull(rpcError);
                AssertEqual("rate_limit_exceeded", rpcError!.ErrorType);
                return Task.CompletedTask;
            }));

            cases.Add(Case("errors_not_from_keywords", "Successful results, reply text and sentences that only contain the words are not provider errors", TestTags.Negative, () =>
            {
                AssertNull(RuntimeProviderErrorParser.TryParseAntigravityJsonLine(SuccessLine), "a successful result");
                AssertNull(RuntimeProviderErrorParser.TryParseAntigravityJsonLine(DeltaLine.Replace("\"ok\"", "\"You have exhausted your quota on this model.\"")), "reply text is never parsed");
                RuntimeProviderError? embedded = RuntimeProviderErrorParser.TryParseAntigravityJsonLine(QuotaLine.Replace("You have exhausted your quota on this model.", "the test said you have exhausted your quota on this model."));
                AssertNotNull(embedded, "a failed result is still reported");
                AssertNull(embedded!.ErrorType, "but a sentence that merely contains the words is not classified");
                AssertEqual(RuntimeFailureKindEnum.Unclassified, RuntimeFailureClassifier.Classify(1, embedded));
                AssertNull(RuntimeProviderErrorParser.TryParseAntigravityStderrLine("note: authentication failed or timed out earlier, retrying"), "an embedded phrase on stderr");
                return Task.CompletedTask;
            }));

            cases.Add(Case("errors_from_stderr", "agy stderr sign-in and model lines are classified as whole lines", TestTags.Positive, () =>
            {
                AssertEqual("authentication_error", RuntimeProviderErrorParser.TryParseAntigravityStderrLine("error: authentication failed or timed out")?.ErrorType);
                AssertEqual("authentication_error", RuntimeProviderErrorParser.TryParseAntigravityStderrLine("Authentication required. Please visit the URL to log in:")?.ErrorType);
                AssertEqual("authentication_error", RuntimeProviderErrorParser.TryParseAntigravityStderrLine("Error: authentication required. Run 'agy' to log in, then retry.")?.ErrorType);
                AssertEqual("authentication_error", RuntimeProviderErrorParser.TryParseAntigravityStderrLine("Error: Please sign in to view available models. Launch the CLI without arguments to sign in.")?.ErrorType);
                AssertEqual("model_not_found", RuntimeProviderErrorParser.TryParseAntigravityStderrLine("error: invalid model selection (--model \"x\" --effort \"\"): model x is not recognized as a known model or custom model in settings")?.ErrorType);
                AssertEqual(429, RuntimeProviderErrorParser.TryParseAntigravityStderrLine("request failed: status 429")?.HttpStatusCode);
                AssertNull(RuntimeProviderErrorParser.TryParseAntigravityStderrLine("Fetching available models..."));
                return Task.CompletedTask;
            }));

            cases.Add(Case("log_formatter", "The runtime-log formatter shows reply text and errors and drops init and result records", TestTags.Positive, () =>
            {
                AssertEqual("ok", RuntimeLogFormatter.Format(DeltaLine, AgentRuntimeEnum.Antigravity).Text);
                AssertTrue(RuntimeLogFormatter.Format(InitLine, AgentRuntimeEnum.Antigravity).Dropped, "init dropped");
                AssertTrue(RuntimeLogFormatter.Format(SuccessLine, AgentRuntimeEnum.Antigravity).Dropped, "result dropped");
                AssertContains("authentication failed or timed out", RuntimeLogFormatter.Format(AuthFailedLine, AgentRuntimeEnum.Antigravity).Text);
                FormattedLogLine tool = RuntimeLogFormatter.Format(UserStepLine.Replace("user_input", "run_command"), AgentRuntimeEnum.Antigravity);
                AssertTrue(tool.IsToolCall, "a finished tool step is a tool call");
                AssertEqual("run_command", tool.ToolName);
                return Task.CompletedTask;
            }));

            // ---- Capability probe (fake agy) ----
            cases.Add(Case("probe_known_version_with_isolation", "A known version that honors the profile directory and file token store may launch without a warning", TestTags.Positive, async () =>
            {
                using FakeAgy fake = FakeAgy.Create("1.5.18", FakeAgyIsolationEnum.Isolates);
                AntigravityCompatibilityProbe probe = new AntigravityCompatibilityProbe();
                AntigravityCompatibilityReport report = await probe.CheckAsync(fake.Path, null, true).ConfigureAwait(false);
                AssertEqual("1.5.18", report.Version);
                AssertTrue(report.IsolationChecked, "isolation checked");
                AssertTrue(report.CanLaunch, "may launch: " + report.RefusalReason);
                AssertNull(report.Warning, "known good version");
                AssertNull(report.RefusalReason);
            }));

            cases.Add(Case("probe_unverified_version_warns_once_and_caches", "A new version launches with a one-time warning; the isolation check runs once per executable and version", TestTags.Positive, async () =>
            {
                using FakeAgy fake = FakeAgy.Create("1.6.0", FakeAgyIsolationEnum.Isolates);
                AntigravityCompatibilityProbe probe = new AntigravityCompatibilityProbe();
                AntigravityCompatibilityReport first = await probe.CheckAsync(fake.Path, null, true).ConfigureAwait(false);
                AntigravityCompatibilityReport second = await probe.CheckAsync(fake.Path, null, true).ConfigureAwait(false);
                AssertTrue(first.CanLaunch && second.CanLaunch, "an unverified version is not blocked");
                AssertEqual("agy 1.6.0 has not been verified with Armada.", first.Warning);
                AssertTrue(first.WarningIsNew, "first warning is new");
                AssertFalse(second.WarningIsNew, "the warning is reported once");
                AssertEqual(1, fake.IsolationRuns(), "the isolation check is cached per version");

                probe.KnownGoodVersions = new List<string> { "1.6.0" };
                AntigravityCompatibilityReport known = await probe.CheckAsync(fake.Path, null, true).ConfigureAwait(false);
                AssertNull(known.Warning, "KnownGoodVersions suppresses the warning");
            }));

            cases.Add(Case("probe_below_minimum_refuses", "A version below MinimumVersion is refused with a reason naming the minimum", TestTags.Negative, async () =>
            {
                using FakeAgy fake = FakeAgy.Create("1.5.3", FakeAgyIsolationEnum.Isolates);
                AntigravityCompatibilityProbe probe = new AntigravityCompatibilityProbe();
                AntigravityCompatibilityReport report = await probe.CheckAsync(fake.Path, null, true).ConfigureAwait(false);
                AssertFalse(report.CanLaunch, "refused");
                AssertTrue(report.BelowMinimumVersion, "below minimum");
                AssertContains("older than the minimum", report.RefusalReason!);
                probe.MinimumVersion = "1.5.0";
                AssertTrue((await probe.CheckAsync(fake.Path, null, true).ConfigureAwait(false)).CanLaunch, "a lower configured minimum allows it");
            }));

            cases.Add(Case("probe_keyring_leak_refuses", "An empty profile that still finds a signed-in account is refused as missing the file token store", TestTags.Negative, async () =>
            {
                using FakeAgy fake = FakeAgy.Create("1.5.18", FakeAgyIsolationEnum.LeaksToKeyring);
                AntigravityCompatibilityReport report = await new AntigravityCompatibilityProbe().CheckAsync(fake.Path, null, true).ConfigureAwait(false);
                AssertFalse(report.CanLaunch, "refused");
                AssertEqual(1, report.MissingCapabilities.Count);
                AssertContains("file token store", report.MissingCapabilities[0]);
                AssertContains("No session was started", report.RefusalReason!);
            }));

            cases.Add(Case("launch_runs_capability_probe", "A Google-account launch runs the capability probe under the login's lease: a leaking agy is refused with RuntimeLoginUnavailable before any session, an isolating one launches and records its version", TestTags.Negative, async () =>
            {
                string root = RuntimeLoginTestKit.NewRoot("armada-agy-launch");
                try
                {
                    RuntimeLogin login = RuntimeLoginTestKit.NewLogin(root, AgentRuntimeEnum.Antigravity, RuntimeLoginModeEnum.ConfigDirectory);
                    string work = Path.Combine(root, "work");
                    Directory.CreateDirectory(work);

                    using (FakeAgy leaking = FakeAgy.Create("1.5.18", FakeAgyIsolationEnum.LeaksToKeyring))
                    {
                        AntigravityRuntime refused = new AntigravityRuntime(RuntimeLoginTestKit.QuietLogging()) { ExecutablePath = leaking.Path, CompatibilityProbe = new AntigravityCompatibilityProbe() };
                        refused.LoginLeases = new Armada.Runtimes.RuntimeLoginLeases();
                        Armada.Runtimes.Logins.RuntimeLoginBinding.Bind(refused, null, login);
                        string? refusal = null;
                        try { await refused.StartAsync(work, "hello", token: CancellationToken.None).ConfigureAwait(false); }
                        catch (RuntimeLoginUnavailableException ex) { refusal = ex.Message; }
                        AssertNotNull(refusal, "the launch is refused with RuntimeLoginUnavailable");
                        AssertContains("file token store", refusal!);
                        AssertEqual(0, refused.LoginLeases.SharedCount(login.Id), "the lease is released after the refusal");
                        AssertEqual(1, leaking.IsolationRuns(), "only the probe ran; no session was started");
                    }

                    using (FakeAgy isolating = FakeAgy.Create("1.5.18", FakeAgyIsolationEnum.Isolates))
                    {
                        AntigravityRuntime runtime = new AntigravityRuntime(RuntimeLoginTestKit.QuietLogging()) { ExecutablePath = isolating.Path, CompatibilityProbe = new AntigravityCompatibilityProbe() };
                        runtime.LoginLeases = new Armada.Runtimes.RuntimeLoginLeases();
                        Armada.Runtimes.Logins.RuntimeLoginBinding.Bind(runtime, null, login);
                        TaskCompletionSource<bool> exited = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                        runtime.OnProcessExited += (int pid, int? code) => exited.TrySetResult(true);
                        await runtime.StartAsync(work, "hello", token: CancellationToken.None).ConfigureAwait(false);
                        await Task.WhenAny(exited.Task, Task.Delay(30000)).ConfigureAwait(false);
                        AssertEqual("1.5.18", runtime.LaunchedHarnessVersion, "the launch records the agy version");
                        AssertEqual(2, isolating.IsolationRuns(), "the probe and then the session ran");
                    }
                }
                finally
                {
                    RuntimeLoginTestKit.DeleteRoot(root);
                }
            }));

            cases.Add(Case("probe_ignored_directory_refuses", "A CLI that ignores --gemini_dir is refused as missing the profile directory", TestTags.Negative, async () =>
            {
                using FakeAgy fake = FakeAgy.Create("1.5.18", FakeAgyIsolationEnum.IgnoresDirectory);
                AntigravityCompatibilityReport report = await new AntigravityCompatibilityProbe().CheckAsync(fake.Path, null, true).ConfigureAwait(false);
                AssertFalse(report.CanLaunch, "refused");
                AssertContains("--gemini_dir", report.MissingCapabilities[0]);
            }));

            cases.Add(Case("probe_version_only_for_api_keys", "Without the account isolation check only the version is read, and nothing is refused", TestTags.Positive, async () =>
            {
                using FakeAgy fake = FakeAgy.Create("1.5.3", FakeAgyIsolationEnum.LeaksToKeyring);
                AntigravityCompatibilityReport report = await new AntigravityCompatibilityProbe().CheckAsync(fake.Path, null, false).ConfigureAwait(false);
                AssertEqual("1.5.3", report.Version);
                AssertFalse(report.IsolationChecked, "no isolation check");
                AssertTrue(report.CanLaunch, "API-key logins are not gated");
                AssertEqual(0, fake.IsolationRuns());
            }));

            cases.Add(Case("probe_missing_executable_and_settings", "A missing executable is refused; invalid settings are rejected", TestTags.Negative, async () =>
            {
                string missing = Path.Combine(Path.GetTempPath(), "armada-no-such-agy-" + Guid.NewGuid().ToString("N"));
                AntigravityCompatibilityReport report = await new AntigravityCompatibilityProbe().CheckAsync(missing, null, true).ConfigureAwait(false);
                AssertFalse(report.CanLaunch, "refused");
                AssertNull(report.Version);
                AssertContains("could not be started", report.MissingCapabilities[0]);

                AntigravityCompatibilityProbe probe = new AntigravityCompatibilityProbe();
                AssertThrows<ArgumentException>(() => probe.MinimumVersion = "latest");
                AssertThrows<ArgumentOutOfRangeException>(() => probe.ProbeTimeout = TimeSpan.Zero);
                AssertThrows<ArgumentNullException>(() => probe.KnownGoodVersions = null!);
                AssertEqual(new Version(1, 5, 18), AntigravityCompatibilityProbe.TryParseVersion("1.5.18\n"));
                AssertNull(AntigravityCompatibilityProbe.TryParseVersion("agy"));
            }));

            // ---- Full launch through the runtime (fake agy prints a recorded stream) ----
            cases.Add(Case("launch_writes_final_message", "A launch against a fake agy writes the result's reply as the final message and exits 0", TestTags.Positive, async () =>
            {
                LaunchOutcome outcome = await LaunchAsync(new[] { InitLine, UserStepLine, DeltaLine, DoneLine, SuccessLine }, 0).ConfigureAwait(false);
                AssertEqual(0, outcome.ExitCode);
                AssertEqual("ok", outcome.FinalMessage);
                AssertNull(outcome.ProviderError, "no provider error");
            }));

            cases.Add(Case("launch_failed_result", "A launch whose stream ends in an ERROR result reports a failure and the auth provider error", TestTags.Negative, async () =>
            {
                LaunchOutcome outcome = await LaunchAsync(new[] { AuthFailedLine }, 0).ConfigureAwait(false);
                AssertEqual(1, outcome.ExitCode);
                AssertNull(outcome.FinalMessage, "no final message");
                AssertNotNull(outcome.ProviderError);
                AssertEqual("authentication_error", outcome.ProviderError!.ErrorType);
            }));

            return new TestSuiteDescriptor(
                suiteId: SuiteId,
                displayName: "Antigravity Runtime",
                cases: cases);
        }

        #endregion

        #region Private-Methods

        private static async Task<LaunchOutcome> LaunchAsync(string[] lines, int exitCode)
        {
            string dir = NewTempDirectory();
            try
            {
                string fixture = Path.Combine(dir, "stream.jsonl");
                await File.WriteAllLinesAsync(fixture, lines).ConfigureAwait(false);
                string work = Path.Combine(dir, "work");
                Directory.CreateDirectory(work);
                string script = FakeAgy.WriteStreamScript(dir, fixture, exitCode);
                string finalPath = Path.Combine(dir, "final.md");

                AntigravityRuntime runtime = new AntigravityRuntime(CreateLogging()) { ExecutablePath = script, HostProfileDirectory = Path.Combine(dir, "profile") };
                TaskCompletionSource<int?> exited = new TaskCompletionSource<int?>(TaskCreationOptions.RunContinuationsAsynchronously);
                LaunchOutcome outcome = new LaunchOutcome();
                runtime.OnProviderError += (int pid, RuntimeProviderError error) => outcome.ProviderError = error;
                runtime.OnProcessExited += (int pid, int? code) => exited.TrySetResult(code);
                await runtime.StartAsync(work, "say ok", finalMessageFilePath: finalPath).ConfigureAwait(false);
                Task finished = await Task.WhenAny(exited.Task, Task.Delay(20000)).ConfigureAwait(false);
                AssertTrue(finished == exited.Task, "the fake agy exited");
                outcome.ExitCode = await exited.Task.ConfigureAwait(false);
                outcome.FinalMessage = File.Exists(finalPath) ? File.ReadAllText(finalPath).Trim() : null;
                return outcome;
            }
            finally
            {
                DeleteDirectory(dir);
            }
        }

        private static LoggingModule CreateLogging()
        {
            LoggingModule logging = LocalLogging.Create();
            return logging;
        }

        private static string NewTempDirectory()
        {
            string dir = Path.Combine(Path.GetTempPath(), "armada-agy-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            return dir;
        }

        private static void DeleteDirectory(string dir)
        {
            try { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<Task> body)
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

        private sealed class LaunchOutcome
        {
            public int? ExitCode { get; set; } = null;

            public string? FinalMessage { get; set; } = null;

            public RuntimeProviderError? ProviderError { get; set; } = null;
        }

        private sealed class InspectableAntigravityRuntime : AntigravityRuntime
        {
            public InspectableAntigravityRuntime(LoggingModule logging) : base(logging)
            {
            }

            public string Command() => GetCommand();

            public List<string> Args(string prompt, string? model, Captain? captain) => BuildArguments(Path.GetTempPath(), prompt, model, null, captain);
        }

        #endregion
    }
}
