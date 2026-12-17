namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The Helm <c>armada runtime-login</c> commands and the captain <c>--login</c> options against a recording Admiral
    /// stub: table and JSON output with emails as the server returns them, name resolution, add printing the host's
    /// sign-in commands, API keys read from standard input only and never printed, verify, remove with unbind,
    /// drain, discover, adopt and import, and captain add, update and list with logins.
    /// </summary>
    public sealed class HelmRuntimeLoginsSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.HelmRuntimeLogins";
        private const string Token = "login-token";
        private const string Logins = "/api/v1/runtime-logins";
        private const string SecretKey = "sk-example-not-a-real-key-7f3a";

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("list_renders_table_with_server_emails", "list shows name, runtime, account as the server returns it, host and status", TestTags.Positive, async () =>
            {
                using (RecordingAdmiralStub stub = new RecordingAdmiralStub())
                {
                    stub.Replies["GET " + Logins] = StubAdmiralReply.Json(Page(Login("rlg_a", "personal", "p***@example.com"), Login("rlg_b", "work", "work@example.net", harborId: "hbr_mac")));
                    HelmCliRun run = await Run(stub, "runtime-login", "list", "--runtime", "claude").ConfigureAwait(false);
                    AssertEqual(0, run.ExitCode, run.StandardError + run.Output);
                    AssertContains("p***@example.com", run.Output, "masked email shown as returned");
                    AssertContains("work@example.net", run.Output, "second account");
                    AssertContains("hbr_mac", run.Output, "Harbor host");
                    AssertContains("Admiral", run.Output, "Admiral host");
                    AssertContains("Signed in", run.Output, "status text");
                    RecordedAdmiralRequest request = stub.Requests().Last(r => r.Path == Logins);
                    AssertContains("runtime=ClaudeCode", request.Query, "runtime filter sent");
                }
            }));

            cases.Add(CaseAsync("list_json_writes_page_alone", "--json writes the server page alone on stdout", TestTags.Positive, async () =>
            {
                using (RecordingAdmiralStub stub = new RecordingAdmiralStub())
                {
                    stub.Replies["GET " + Logins] = StubAdmiralReply.Json(Page(Login("rlg_a", "personal", "personal@example.com")));
                    HelmCliRun run = await Run(stub, "runtime-login", "list", "--json").ConfigureAwait(false);
                    AssertEqual(0, run.ExitCode, run.StandardError + run.Output);
                    EnumerationResult<RuntimeLogin>? page = JsonSerializer.Deserialize<EnumerationResult<RuntimeLogin>>(run.StandardOutput, ArmadaJson.Options);
                    AssertEqual("personal@example.com", page?.Objects[0].AccountEmail, "JSON round trip");
                }
            }));

            cases.Add(CaseAsync("show_resolves_name_and_renders_usage_and_captains", "show <name> finds the login by name, then shows usage windows and bound captains", TestTags.Positive, async () =>
            {
                using (RecordingAdmiralStub stub = new RecordingAdmiralStub())
                {
                    stub.Replies["GET " + Logins] = StubAdmiralReply.Json(Page(Login("rlg_a", "personal", "personal@example.com"), Login("rlg_c", "personal-old", "old@example.com")));
                    stub.Replies["GET " + Logins + "/rlg_a/usage"] = StubAdmiralReply.Json(ArmadaJson.Serialize(new RuntimeLoginUsage
                    {
                        LoginId = "rlg_a",
                        Snapshots = new List<UsageSnapshotView> { new UsageSnapshotView { Windows = new List<UsageWindow> { new UsageWindow { Name = "five_hour", UsedPercent = 38 }, new UsageWindow { Name = "seven_day", UsedPercent = 71 } } } }
                    }));
                    stub.Replies["GET " + Logins + "/rlg_a/captains"] = StubAdmiralReply.Json(ArmadaJson.Serialize(EnumerationResult<Captain>.Create(new EnumerationQuery { MaxResults = 100 },
                        new List<Captain> { new Captain("claude-1") { Id = "cpt_1" } }, 1)));
                    HelmCliRun run = await Run(stub, "runtime-login", "show", "personal").ConfigureAwait(false);
                    AssertEqual(0, run.ExitCode, run.StandardError + run.Output);
                    AssertContains("rlg_a", run.Output, "exact name chosen over the longer match");
                    AssertFalse(run.Output.Contains("rlg_c", StringComparison.Ordinal), "partial match not shown");
                    AssertContains("62%", run.Output, "five-hour left");
                    AssertContains("29%", run.Output, "weekly left");
                    AssertContains("claude-1", run.Output, "bound captain");
                }
            }));

            cases.Add(CaseAsync("unknown_name_fails_with_hint", "A name that matches no login fails without further requests", TestTags.Negative, async () =>
            {
                using (RecordingAdmiralStub stub = new RecordingAdmiralStub())
                {
                    stub.Replies["GET " + Logins] = StubAdmiralReply.Json(Page());
                    HelmCliRun run = await Run(stub, "runtime-login", "verify", "nobody").ConfigureAwait(false);
                    AssertEqual(1, run.ExitCode, "refused");
                    AssertContains("No runtime login named 'nobody'", run.StandardError, "reason on stderr");
                    AssertFalse(stub.Requests().Any(r => r.Method == "POST"), "no verify sent");
                }
            }));

            cases.Add(CaseAsync("add_prints_sign_in_commands_and_verify_hint", "add posts the login, prints the host's sign-in commands preferred shell first, and without a terminal does not verify", TestTags.Positive, async () =>
            {
                using (RecordingAdmiralStub stub = new RecordingAdmiralStub())
                {
                    RuntimeLogin created = Login("rlg_n", "foundation", null, status: RuntimeLoginStatusEnum.Unverified);
                    created.ConfigDirectory = TestLoginPaths.HostForm("foundation");
                    stub.Replies["POST " + Logins] = StubAdmiralReply.Json(ArmadaJson.Serialize(created), 201);
                    stub.Replies["GET " + Logins + "/rlg_n/sign-in"] = StubAdmiralReply.Json(ArmadaJson.Serialize(new RuntimeLoginSignIn
                    {
                        LoginId = "rlg_n",
                        HostPlatform = HostPlatformEnum.Windows,
                        Commands = new List<RuntimeLoginShellCommand>
                        {
                            new RuntimeLoginShellCommand { Shell = HostShellEnum.PowerShell, Command = "$env:CLAUDE_CONFIG_DIR='~/.armada/logins/foundation'; claude" },
                            new RuntimeLoginShellCommand { Shell = HostShellEnum.Posix, Command = "CLAUDE_CONFIG_DIR=~/.armada/logins/foundation claude" }
                        },
                        Notes = new List<string> { "Sign in as foundation@example.org in the browser, then verify the login." }
                    }));
                    HelmCliRun run = await Run(stub, "runtime-login", "add", "foundation", "--runtime", "claude", "--config-dir", TestLoginPaths.HostForm("foundation")).ConfigureAwait(false);
                    AssertEqual(0, run.ExitCode, run.StandardError + run.Output);
                    Armada.Client.Models.RuntimeLoginRequest sent = Body<Armada.Client.Models.RuntimeLoginRequest>(stub, "POST", Logins);
                    AssertEqual("foundation", sent.Name);
                    AssertEqual(RuntimeLoginModeEnum.ConfigDirectory, sent.Mode, "own directory by default");
                    AssertEqual(TestLoginPaths.HostForm("foundation"), sent.ConfigDirectory);
                    int powershell = run.Output.IndexOf("PowerShell", StringComparison.Ordinal);
                    int posix = run.Output.IndexOf("Terminal", StringComparison.Ordinal);
                    AssertTrue(powershell >= 0 && posix > powershell, "host's preferred shell first: " + run.Output);
                    AssertContains("$env:CLAUDE_CONFIG_DIR", run.Output, "command printed verbatim");
                    AssertContains("armada runtime-login verify foundation", run.Output, "verify hint names the login");
                    AssertFalse(stub.Requests().Any(r => r.Path.EndsWith("/verify", StringComparison.Ordinal)), "no verify without a terminal");
                }
            }));

            cases.Add(CaseAsync("add_verify_flag_verifies_now", "add --verify verifies right away and prints the observed account", TestTags.Positive, async () =>
            {
                using (RecordingAdmiralStub stub = new RecordingAdmiralStub())
                {
                    stub.Replies["POST " + Logins] = StubAdmiralReply.Json(ArmadaJson.Serialize(Login("rlg_n", "codex-a", null, RuntimeLoginStatusEnum.Unverified, runtime: AgentRuntimeEnum.Codex)), 201);
                    stub.Replies["GET " + Logins + "/rlg_n/sign-in"] = StubAdmiralReply.Json(ArmadaJson.Serialize(new RuntimeLoginSignIn { LoginId = "rlg_n" }));
                    stub.Replies["POST " + Logins + "/rlg_n/verify"] = StubAdmiralReply.Json(ArmadaJson.Serialize(Login("rlg_n", "codex-a", "codex-a@example.com", runtime: AgentRuntimeEnum.Codex)));
                    HelmCliRun run = await Run(stub, "runtime-login", "add", "codex-a", "--runtime", "codex", "--verify").ConfigureAwait(false);
                    AssertEqual(0, run.ExitCode, run.StandardError + run.Output);
                    AssertEqual(AgentRuntimeEnum.Codex, Body<Armada.Client.Models.RuntimeLoginRequest>(stub, "POST", Logins).Runtime, "runtime alias parsed");
                    AssertContains("codex-a@example.com", run.Output, "verified account");
                }
            }));

            cases.Add(CaseAsync("add_api_key_reads_stdin_and_never_prints_it", "add --api-key-stdin sends the key read from standard input in the body only and never prints it", TestTags.Positive, async () =>
            {
                using (RecordingAdmiralStub stub = new RecordingAdmiralStub())
                {
                    RuntimeLogin created = Login("rlg_k", "billing", null, RuntimeLoginStatusEnum.Unverified);
                    created.Mode = RuntimeLoginModeEnum.ApiKey;
                    created.HasApiKey = true;
                    created.ApiKeyPreview = "7f3a";
                    stub.Replies["POST " + Logins] = StubAdmiralReply.Json(ArmadaJson.Serialize(created), 201);
                    HelmCliRun run = await RunWithInput(stub, SecretKey + "\n", "runtime-login", "add", "billing", "--api-key-stdin", "--no-verify").ConfigureAwait(false);
                    AssertEqual(0, run.ExitCode, run.StandardError + run.Output);
                    RecordedAdmiralRequest post = stub.Requests().Last(r => r.Method == "POST" && r.Path == Logins);
                    AssertContains(SecretKey, post.Body, "key sent once in the body");
                    AssertContains("\"Mode\":\"ApiKey\"", post.Body.Replace(" ", "", StringComparison.Ordinal), "mode implied");
                    AssertFalse(stub.Requests().Any(r => r.Path.Contains(SecretKey, StringComparison.Ordinal) || r.Query.Contains(SecretKey, StringComparison.Ordinal)), "never in a URL");
                    AssertFalse((run.Output + run.StandardOutput + run.StandardError).Contains(SecretKey, StringComparison.Ordinal), "never printed");
                    AssertContains("7f3a", run.Output, "preview shown");
                }
            }));

            cases.Add(CaseAsync("api_key_argument_is_rejected", "There is no option that takes a key as an argument: --api-key is refused before any request", TestTags.Negative, async () =>
            {
                using (RecordingAdmiralStub stub = new RecordingAdmiralStub())
                {
                    string failure;
                    try
                    {
                        HelmCliRun run = await Run(stub, "runtime-login", "add", "billing", "--api-key", SecretKey).ConfigureAwait(false);
                        AssertTrue(run.ExitCode != 0, "non-zero exit");
                        failure = run.StandardError + run.Output;
                    }
                    catch (Exception ex)
                    {
                        failure = ex.Message;
                    }

                    AssertContains("api-key", failure, "names the unknown option");
                    AssertFalse(stub.Requests().Any(), "no request sent");
                }
            }));

            cases.Add(CaseAsync("set_key_reads_stdin_and_shows_preview_only", "set-key puts the key read from standard input and prints only the preview", TestTags.Positive, async () =>
            {
                using (RecordingAdmiralStub stub = new RecordingAdmiralStub())
                {
                    stub.Replies["GET " + Logins + "/rlg_k"] = StubAdmiralReply.Json(ArmadaJson.Serialize(Login("rlg_k", "billing", null)));
                    stub.Replies["PUT " + Logins + "/rlg_k/api-key"] = StubAdmiralReply.Json(ArmadaJson.Serialize(new RuntimeLoginApiKeyResult { LoginId = "rlg_k", HasApiKey = true, ApiKeyPreview = "7f3a" }));
                    HelmCliRun run = await RunWithInput(stub, SecretKey + "\n", "runtime-login", "set-key", "rlg_k").ConfigureAwait(false);
                    AssertEqual(0, run.ExitCode, run.StandardError + run.Output);
                    RecordedAdmiralRequest put = stub.Requests().Last(r => r.Method == "PUT");
                    AssertContains(SecretKey, put.Body, "key in the body");
                    AssertFalse((run.Output + run.StandardOutput + run.StandardError).Contains(SecretKey, StringComparison.Ordinal), "never printed");
                    AssertContains("7f3a", run.Output, "preview");
                }
            }));

            cases.Add(CaseAsync("set_key_without_input_fails_before_any_request", "set-key with empty standard input fails and sends nothing", TestTags.Negative, async () =>
            {
                using (RecordingAdmiralStub stub = new RecordingAdmiralStub())
                {
                    HelmCliRun run = await RunWithInput(stub, "", "runtime-login", "set-key", "rlg_k").ConfigureAwait(false);
                    AssertEqual(1, run.ExitCode, "refused");
                    AssertContains("No API key on standard input", run.StandardError);
                    AssertFalse(stub.Requests().Any(r => r.Method == "PUT"), "nothing written");
                }
            }));

            cases.Add(CaseAsync("verify_reports_status_and_next_step", "verify posts and prints a signed-out login with the command to fix it", TestTags.Positive, async () =>
            {
                using (RecordingAdmiralStub stub = new RecordingAdmiralStub())
                {
                    stub.Replies["GET " + Logins + "/rlg_a"] = StubAdmiralReply.Json(ArmadaJson.Serialize(Login("rlg_a", "personal", "personal@example.com")));
                    stub.Replies["POST " + Logins + "/rlg_a/verify"] = StubAdmiralReply.Json(ArmadaJson.Serialize(Login("rlg_a", "personal", "personal@example.com", RuntimeLoginStatusEnum.SignedOut)));
                    HelmCliRun run = await Run(stub, "runtime-login", "verify", "rlg_a").ConfigureAwait(false);
                    AssertEqual(3, run.ExitCode, "UT-13: 3 when not signed in, distinct from 2 for an unreachable Admiral");
                    AssertContains("Signed out", run.Output);
                    AssertContains("armada runtime-login sign-in rlg_a", run.Output, "next step");
                }
            }));

            cases.Add(CaseAsync("remove_in_use_shows_server_message_and_unbind_sends_flag", "remove without options surfaces 409 RuntimeLoginInUse; --unbind sends unbind=true", TestTags.Negative, async () =>
            {
                using (RecordingAdmiralStub stub = new RecordingAdmiralStub())
                {
                    stub.Replies["GET " + Logins + "/rlg_a"] = StubAdmiralReply.Json(ArmadaJson.Serialize(Login("rlg_a", "personal", "personal@example.com")));
                    stub.Replies["DELETE " + Logins + "/rlg_a"] = StubAdmiralReply.Json("{\"Error\":\"Conflict\",\"Message\":\"Captains are bound to this login.\",\"Data\":{\"Code\":\"RuntimeLoginInUse\"}}", 409);
                    HelmCliRun refused = await RunHandled(stub, "runtime-login", "remove", "rlg_a", "--yes").ConfigureAwait(false);
                    AssertTrue(refused.ExitCode != 0, "non-zero exit");
                    AssertContains("RuntimeLoginInUse", refused.StandardError);

                    stub.Replies["DELETE " + Logins + "/rlg_a?unbind=true"] = StubAdmiralReply.Json(ArmadaJson.Serialize(new RuntimeLoginDeleteResult { LoginId = "rlg_a", CaptainIds = new List<string> { "cpt_1" } }));
                    HelmCliRun removed = await Run(stub, "runtime-login", "remove", "rlg_a", "--unbind", "--yes").ConfigureAwait(false);
                    AssertEqual(0, removed.ExitCode, removed.StandardError + removed.Output);
                    AssertContains("host default login", removed.Output, "captains unbound");
                }
            }));

            cases.Add(CaseAsync("remove_without_terminal_asks_for_yes", "UT-13: remove without a terminal and without --yes says to pass --yes, exits 1 and sends no delete", TestTags.Negative, async () =>
            {
                using (RecordingAdmiralStub stub = new RecordingAdmiralStub())
                {
                    stub.Replies["GET " + Logins + "/rlg_a"] = StubAdmiralReply.Json(ArmadaJson.Serialize(Login("rlg_a", "personal", "personal@example.com")));
                    HelmCliRun run = await RunWithInput(stub, "", "runtime-login", "remove", "rlg_a").ConfigureAwait(false);
                    AssertEqual(1, run.ExitCode, run.StandardError + run.Output);
                    AssertContains("--yes", run.StandardError, "names the option");
                    AssertFalse(run.StandardError.Contains("non-interactive mode", StringComparison.Ordinal), "no Spectre prompt failure");
                    AssertFalse(stub.Requests().Any(r => r.Method == "DELETE"), "nothing deleted");
                }
            }));

            cases.Add(CaseAsync("admiral_refusal_exits_one", "UT-13: a request the Admiral refuses prints its message and exits 1, like a login that is not found", TestTags.Negative, async () =>
            {
                using (RecordingAdmiralStub stub = new RecordingAdmiralStub())
                {
                    stub.Replies["POST " + Logins] = StubAdmiralReply.Json("{\"Error\":\"Conflict\",\"Message\":\"A ClaudeCode login named 'personal' already exists on the Admiral host.\",\"Data\":{\"Code\":\"DuplicateEntity\"}}", 409);
                    HelmCliRun run = await RunHandled(stub, "runtime-login", "add", "personal", "--runtime", "claude", "--no-verify").ConfigureAwait(false);
                    AssertEqual(1, run.ExitCode, run.StandardError + run.Output);
                    AssertContains("already exists", run.StandardError, "server message");
                    AssertContains("DuplicateEntity", run.StandardError, "stable code");
                }
            }));

            cases.Add(CaseAsync("drain_discover_adopt_import", "drain, discover, adopt and import call their routes and print the outcome", TestTags.Positive, async () =>
            {
                using (RecordingAdmiralStub stub = new RecordingAdmiralStub())
                {
                    stub.Replies["GET " + Logins + "/rlg_a"] = StubAdmiralReply.Json(ArmadaJson.Serialize(Login("rlg_a", "personal", "personal@example.com")));
                    stub.Replies["POST " + Logins + "/rlg_a/drain"] = StubAdmiralReply.Json(ArmadaJson.Serialize(new RuntimeLoginDrainResult { LoginId = "rlg_a", Idle = false, RunningMissionIds = new List<string> { "msn_1" } }));
                    HelmCliRun drain = await Run(stub, "runtime-login", "drain", "rlg_a").ConfigureAwait(false);
                    AssertEqual(0, drain.ExitCode, drain.StandardError + drain.Output);
                    AssertContains("msn_1", drain.Output, "running missions listed");

                    stub.Replies["GET " + Logins + "/discover"] = StubAdmiralReply.Json(ArmadaJson.Serialize(new RuntimeLoginDiscoveryResult
                    {
                        HarborId = "hbr_mac",
                        Candidates = new List<RuntimeLoginCandidate> { new RuntimeLoginCandidate { Runtime = AgentRuntimeEnum.Codex, Mode = RuntimeLoginModeEnum.ConfigDirectory, ConfigDirectory = TestLoginPaths.HostForm("codex-b"), AccountEmail = "codex-b@example.com" } }
                    }));
                    HelmCliRun discover = await Run(stub, "runtime-login", "discover", "--harbor", "hbr_mac").ConfigureAwait(false);
                    AssertEqual(0, discover.ExitCode, discover.StandardError + discover.Output);
                    AssertContains("codex-b@example.com", discover.Output);
                    AssertContains("harborId=hbr_mac", stub.Requests().Last(r => r.Path.EndsWith("/discover", StringComparison.Ordinal)).Query);

                    stub.Replies["POST " + Logins + "/adopt"] = StubAdmiralReply.Json(ArmadaJson.Serialize(Login("rlg_d", "codex-b", "codex-b@example.com", runtime: AgentRuntimeEnum.Codex)), 201);
                    HelmCliRun adopt = await Run(stub, "runtime-login", "adopt", "codex-b", "--runtime", "codex", "--config-dir", TestLoginPaths.HostForm("codex-b"), "--harbor", "hbr_mac").ConfigureAwait(false);
                    AssertEqual(0, adopt.ExitCode, adopt.StandardError + adopt.Output);
                    RuntimeLoginAdoptRequest adopted = Body<RuntimeLoginAdoptRequest>(stub, "POST", Logins + "/adopt");
                    AssertEqual(RuntimeLoginModeEnum.ConfigDirectory, adopted.Mode, "a directory implies config-directory");
                    AssertEqual("hbr_mac", adopted.HarborId);

                    stub.Replies["POST " + Logins + "/rlg_a/import"] = StubAdmiralReply.Json(ArmadaJson.Serialize(Login("rlg_a", "personal", "personal@example.com")));
                    HelmCliRun import = await Run(stub, "runtime-login", "import", "rlg_a").ConfigureAwait(false);
                    AssertEqual(0, import.ExitCode, import.StandardError + import.Output);
                    AssertEqual(RuntimeLoginImportSourceEnum.CurrentLogin, Body<RuntimeLoginImportRequest>(stub, "POST", Logins + "/rlg_a/import").Source);
                }
            }));

            cases.Add(CaseAsync("update_sends_only_given_fields", "update sends the changed fields and leaves the rest null so they keep their values", TestTags.Positive, async () =>
            {
                using (RecordingAdmiralStub stub = new RecordingAdmiralStub())
                {
                    stub.Replies["GET " + Logins + "/rlg_a"] = StubAdmiralReply.Json(ArmadaJson.Serialize(Login("rlg_a", "personal", "personal@example.com")));
                    stub.Replies["PUT " + Logins + "/rlg_a"] = StubAdmiralReply.Json(ArmadaJson.Serialize(Login("rlg_a", "personal", "personal@example.com")));
                    HelmCliRun run = await Run(stub, "runtime-login", "update", "rlg_a", "--max-concurrent", "2", "--active", "true").ConfigureAwait(false);
                    AssertEqual(0, run.ExitCode, run.StandardError + run.Output);
                    Armada.Client.Models.RuntimeLoginRequest sent = Body<Armada.Client.Models.RuntimeLoginRequest>(stub, "PUT", Logins + "/rlg_a");
                    AssertEqual(2, sent.MaxConcurrentMissions);
                    AssertEqual(true, sent.Active);
                    AssertTrue(sent.Name == null && sent.ConfigDirectory == null && sent.Mode == null && sent.ApiKey == null, "untouched fields omitted");
                }
            }));

            cases.Add(CaseAsync("captain_add_update_list_with_login", "captain add --login sends LoginId, update --host-default sends an empty LoginId, list --login filters and shows the Login column", TestTags.Positive, async () =>
            {
                using (RecordingAdmiralStub stub = new RecordingAdmiralStub())
                {
                    stub.Replies["GET " + Logins] = StubAdmiralReply.Json(Page(Login("rlg_a", "personal", "personal@example.com")));
                    Captain bound = new Captain("claude-1") { Id = "cpt_1", LoginId = "rlg_a", Login = new RuntimeLoginSummary { Id = "rlg_a", Name = "personal", AccountEmail = "personal@example.com" } };
                    stub.Replies["POST /api/v1/captains"] = StubAdmiralReply.Json(ArmadaJson.Serialize(bound), 201);
                    HelmCliRun add = await Run(stub, "captain", "add", "claude-1", "--runtime", "claude", "--login", "personal").ConfigureAwait(false);
                    AssertEqual(0, add.ExitCode, add.StandardError + add.Output);
                    AssertEqual("rlg_a", Body<Captain>(stub, "POST", "/api/v1/captains").LoginId, "login resolved by name");
                    AssertContains("runtime=ClaudeCode", stub.Requests().First(r => r.Path == Logins).Query, "name lookup limited to the captain's runtime");
                    AssertContains("personal@example.com", add.Output, "binding confirmed");

                    stub.Replies["GET /api/v1/captains"] = StubAdmiralReply.Json(ArmadaJson.Serialize(EnumerationResult<Captain>.Create(new EnumerationQuery { MaxResults = 100 }, new List<Captain> { bound }, 1)));
                    stub.Replies["GET /api/v1/captains/cpt_1"] = StubAdmiralReply.Json(ArmadaJson.Serialize(bound));
                    stub.Replies["PUT /api/v1/captains/cpt_1"] = StubAdmiralReply.Json(ArmadaJson.Serialize(new Captain("claude-1") { Id = "cpt_1" }));
                    HelmCliRun update = await Run(stub, "captain", "update", "cpt_1", "--host-default").ConfigureAwait(false);
                    AssertEqual(0, update.ExitCode, update.StandardError + update.Output);
                    string put = stub.Requests().Last(r => r.Method == "PUT").Body.Replace(" ", "", StringComparison.Ordinal);
                    AssertContains("\"LoginId\":\"\"", put, "empty string returns the captain to the host default");
                    AssertContains("host default", update.Output);

                    HelmCliRun keep = await Run(stub, "captain", "update", "cpt_1", "--name", "claude-one").ConfigureAwait(false);
                    AssertEqual(0, keep.ExitCode, keep.StandardError + keep.Output);
                    AssertFalse(stub.Requests().Last(r => r.Method == "PUT").Body.Contains("LoginId", StringComparison.Ordinal), "LoginId omitted keeps the binding");

                    HelmCliRun list = await Run(stub, "captain", "list", "--login", "personal").ConfigureAwait(false);
                    AssertEqual(0, list.ExitCode, list.StandardError + list.Output);
                    AssertContains("loginId=rlg_a", stub.Requests().Last(r => r.Path == "/api/v1/captains" && r.Method == "GET").Query, "filter sent");
                    AssertContains("Runs as", list.Output, "login column");
                    AssertContains("personal@example.com", list.Output, "account in the Login cell, unwrapped");
                }
            }));

            cases.Add(CaseAsync("list_shows_usage_from_include_usage", "list asks for includeUsage and shows what is left of the five-hour and weekly limits per row, as the dashboard does", TestTags.Positive, async () =>
            {
                using (RecordingAdmiralStub stub = new RecordingAdmiralStub())
                {
                    RuntimeLogin a = Login("rlg_a", "personal", "personal@example.com");
                    a.Usage = new RuntimeLoginUsageSummary { FiveHourUsedPercent = 38, WeeklyUsedPercent = 64, SnapshotCount = 1, Stale = false };
                    stub.Replies["GET " + Logins] = StubAdmiralReply.Json(Page(a, Login("rlg_b", "work", "work@example.net")));
                    HelmCliRun run = await Run(stub, "runtime-login", "list").ConfigureAwait(false);
                    AssertEqual(0, run.ExitCode, run.StandardError + run.Output);
                    AssertContains("includeUsage=true", stub.Requests().Last(r => r.Path == Logins).Query, "usage asked on the list");
                    AssertContains("62% / 36%", run.Output, "five-hour and weekly left");
                    AssertContains("Claude Code", run.Output, "runtime by display name");
                    AssertFalse(stub.Requests().Any(r => r.Path.EndsWith("/usage", StringComparison.Ordinal)), "no per-row usage reads");
                }
            }));

            cases.Add(CaseAsync("list_sort_status_words_and_json", "UX2: --sort weekly puts the login with the least weekly allowance left first (unknown last), --status takes the table's words, --json leaves null and request-only fields out", TestTags.Positive, async () =>
            {
                using (RecordingAdmiralStub stub = new RecordingAdmiralStub())
                {
                    RuntimeLogin personal = Login("rlg_a", "personal", "personal@example.com");
                    personal.Usage = new RuntimeLoginUsageSummary { FiveHourUsedPercent = 18, WeeklyUsedPercent = 31, SnapshotCount = 1 };
                    RuntimeLogin work = Login("rlg_b", "work", "work@example.net");
                    work.Usage = new RuntimeLoginUsageSummary { FiveHourUsedPercent = 71, WeeklyUsedPercent = 88, SnapshotCount = 1 };
                    RuntimeLogin fresh = Login("rlg_c", "fresh", null, RuntimeLoginStatusEnum.Unverified);
                    stub.Replies["GET " + Logins] = StubAdmiralReply.Json(Page(personal, fresh, work));
                    HelmCliRun run = await Run(stub, "runtime-login", "list", "--sort", "weekly").ConfigureAwait(false);
                    AssertEqual(0, run.ExitCode, run.StandardError + run.Output);
                    int workAt = run.Output.IndexOf("work@example.net", StringComparison.Ordinal);
                    int personalAt = run.Output.IndexOf("personal@example.com", StringComparison.Ordinal);
                    int freshAt = run.Output.IndexOf("fresh", StringComparison.Ordinal);
                    AssertTrue(workAt >= 0 && workAt < personalAt && personalAt < freshAt, "least weekly left first, unknown last:\n" + run.Output);
                    AssertContains("12%", run.Output, "work has 12% of its week left");

                    HelmCliRun status = await Run(stub, "runtime-login", "list", "--status", "host-unreachable").ConfigureAwait(false);
                    AssertEqual(0, status.ExitCode, status.StandardError + status.Output);
                    AssertContains("status=Unreachable", stub.Requests().Last(r => r.Path == Logins).Query, "table words map to the API status");
                    HelmCliRun bad = await RunHandled(stub, "runtime-login", "list", "--status", "online").ConfigureAwait(false);
                    AssertEqual(1, bad.ExitCode, "unknown status refused");
                    AssertContains("signed-in, signed-out", bad.StandardError + bad.Output, "error lists the accepted words");

                    HelmCliRun json = await Run(stub, "runtime-login", "list", "--json").ConfigureAwait(false);
                    AssertEqual(0, json.ExitCode, json.StandardError + json.Output);
                    string body = json.Output.Length > 0 ? json.Output : json.StandardOutput;
                    AssertFalse(body.Contains("\"apiKey\"", StringComparison.Ordinal), "no request-only apiKey field: " + body);
                    AssertFalse(body.Contains(": null", StringComparison.Ordinal), "nulls left out as the server leaves them out");
                    AssertContains("\"Id\": \"rlg_a\"", body, "IDs in --json");
                }
            }));

            cases.Add(CaseAsync("list_server_sorts_host_name_and_employee_matches_now", "UX2: --sort usage and --sort expiry sort on the server, hosts show the Admiral's HostName without a Harbor read, and employee priorities shows what each row matches now", TestTags.Positive, async () =>
            {
                using (RecordingAdmiralStub stub = new RecordingAdmiralStub())
                {
                    RuntimeLogin onHarbor = Login("rlg_a", "personal", "personal@example.com", harborId: "hbr_mac");
                    onHarbor.HostName = "studio-mac";
                    stub.Replies["GET " + Logins] = StubAdmiralReply.Json(Page(onHarbor));
                    HelmCliRun usage = await Run(stub, "runtime-login", "list", "--sort", "usage").ConfigureAwait(false);
                    AssertEqual(0, usage.ExitCode, usage.StandardError + usage.Output);
                    AssertContains("sortBy=Usage", stub.Requests().Last(r => r.Path == Logins).Query, "usage sorts on the server");
                    AssertContains("on studio-mac", usage.Output, "Harbor named from HostName");
                    AssertFalse(stub.Requests().Any(r => r.Path.Contains("/harbors", StringComparison.Ordinal)), "no Harbor read when HostName is present");
                    HelmCliRun expiry = await Run(stub, "runtime-login", "list", "--sort", "expiry").ConfigureAwait(false);
                    AssertEqual(0, expiry.ExitCode, expiry.StandardError + expiry.Output);
                    AssertContains("sortBy=LoginExpiresUtc", stub.Requests().Last(r => r.Path == Logins).Query, "expiry sorts on the server");

                    Employee employee = new Employee("Subscription Worker", "employee.worker");
                    employee.CaptainPriorities.Add(new EmployeeCaptainPriority { Runtime = AgentRuntimeEnum.ClaudeCode });
                    employee.SelectionStrategy = CaptainSelectionStrategyEnum.MostRemainingAllowance;
                    stub.Replies["GET /api/v1/employees/by-name/Subscription Worker"] = StubAdmiralReply.Json(ArmadaJson.Serialize(employee));
                    stub.Replies["GET /api/v1/employees/by-name/Subscription%20Worker"] = StubAdmiralReply.Json(ArmadaJson.Serialize(employee));
                    EmployeePriorityPreview preview = new EmployeePriorityPreview { EmployeeName = "Subscription Worker", SelectedIndex = 0 };
                    preview.Priorities.Add(new EmployeePriorityMatch { Index = 0, Priority = employee.CaptainPriorities[0], MatchCount = 3, EligibleCount = 2, FreeCount = 1 });
                    stub.Replies["POST /api/v1/captain-selection/employee-priorities/preview"] = StubAdmiralReply.Json(ArmadaJson.Serialize(preview));
                    HelmCliRun show = await Run(stub, "employee", "priorities", "Subscription Worker").ConfigureAwait(false);
                    AssertEqual(0, show.ExitCode, show.StandardError + show.Output);
                    AssertContains("Matches now", show.Output, "matches now table");
                    AssertContains("<- next", show.Output, "the row that runs next");
                    AssertContains("Lowest usage", show.Output, "strategy in words");
                    AssertContains("try lower priorities", show.Output, "availability in words");
                }
            }));

            cases.Add(CaseAsync("employee_priorities_name_login_accounts", "UX2-T21: employee priorities keeps the copyable login=rlg_ spec and adds the login's account after it; an unreadable login keeps the spec alone", TestTags.Positive, async () =>
            {
                using (RecordingAdmiralStub stub = new RecordingAdmiralStub())
                {
                    Employee employee = new Employee("Subscription Worker", "employee.worker");
                    employee.CaptainPriorities.Add(new EmployeeCaptainPriority { LoginId = "rlg_a" });
                    employee.CaptainPriorities.Add(new EmployeeCaptainPriority { LoginId = "rlg_gone" });
                    stub.Replies["GET /api/v1/employees/by-name/Subscription Worker"] = StubAdmiralReply.Json(ArmadaJson.Serialize(employee));
                    stub.Replies["GET /api/v1/employees/by-name/Subscription%20Worker"] = StubAdmiralReply.Json(ArmadaJson.Serialize(employee));
                    stub.Replies["GET " + Logins + "/rlg_a"] = StubAdmiralReply.Json(ArmadaJson.Serialize(Login("rlg_a", "personal", "personal@example.com")));
                    stub.Replies["POST /api/v1/captain-selection/employee-priorities/preview"] = StubAdmiralReply.Json(ArmadaJson.Serialize(new EmployeePriorityPreview { EmployeeName = "Subscription Worker" }));
                    HelmCliRun show = await Run(stub, "employee", "priorities", "Subscription Worker").ConfigureAwait(false);
                    AssertEqual(0, show.ExitCode, show.StandardError + show.Output);
                    AssertContains("login=rlg_a personal@example.com", show.Output, "account after the copyable spec");
                    AssertContains("login=rlg_gone", show.Output, "unreadable login keeps its spec");
                }
            }));

            cases.Add(CaseAsync("sign_in_commands_unwrapped_and_update_names_login", "UX2: sign-in commands print on one line however long (copyable), follow-ups use the login name, and captain update confirms the login it now runs as", TestTags.Positive, async () =>
            {
                using (RecordingAdmiralStub stub = new RecordingAdmiralStub())
                {
                    string longCommand = "CLAUDE_CONFIG_DIR=/Users/example/.armada/logins/rlg_0123456789abcdef CLAUDE_SECURESTORAGE_CONFIG_DIR=/Users/example/.armada/logins/rlg_0123456789abcdef claude auth login";
                    stub.Replies["GET " + Logins] = StubAdmiralReply.Json(Page(Login("rlg_a", "personal", "personal@example.com")));
                    stub.Replies["GET " + Logins + "/rlg_a"] = StubAdmiralReply.Json(ArmadaJson.Serialize(Login("rlg_a", "personal", "personal@example.com")));
                    stub.Replies["GET " + Logins + "/rlg_a/sign-in"] = StubAdmiralReply.Json(ArmadaJson.Serialize(new RuntimeLoginSignIn { LoginId = "rlg_a", HostPlatform = HostPlatformEnum.MacOs, CanOpenTerminal = true,
                        Commands = new List<RuntimeLoginShellCommand> { new RuntimeLoginShellCommand { Shell = HostShellEnum.Posix, Command = longCommand } } }));
                    HelmCliRun signIn = await Run(stub, "runtime-login", "sign-in", "personal").ConfigureAwait(false);
                    AssertEqual(0, signIn.ExitCode, signIn.StandardError + signIn.Output);
                    string text = signIn.Output + signIn.StandardOutput;
                    AssertContains("    " + longCommand, text, "the whole command on one line");
                    AssertContains("armada runtime-login open-terminal personal", text, "open-terminal names the login");
                    AssertContains("armada runtime-login verify personal", text, "verify names the login");

                    Captain before = new Captain("claude-1") { Id = "cpt_1" };
                    Captain after = new Captain("claude-1") { Id = "cpt_1", LoginId = "rlg_a", Login = new RuntimeLoginSummary { Id = "rlg_a", Name = "personal", AccountEmail = "personal@example.com" } };
                    stub.Replies["GET /api/v1/captains"] = StubAdmiralReply.Json(ArmadaJson.Serialize(EnumerationResult<Captain>.Create(new EnumerationQuery { MaxResults = 100 }, new List<Captain> { before }, 1)));
                    stub.Replies["GET /api/v1/captains/cpt_1"] = StubAdmiralReply.Json(ArmadaJson.Serialize(after));
                    stub.Replies["PUT /api/v1/captains/cpt_1"] = StubAdmiralReply.Json(ArmadaJson.Serialize(new Captain("claude-1") { Id = "cpt_1", LoginId = "rlg_a" }));
                    HelmCliRun update = await Run(stub, "captain", "update", "cpt_1", "--login", "personal").ConfigureAwait(false);
                    AssertEqual(0, update.ExitCode, update.StandardError + update.Output);
                    AssertContains("Login: personal@example.com (personal)", update.Output, "confirms the new login, not the host default");
                }
            }));

            cases.Add(CaseAsync("open_terminal_reports_outcome", "open-terminal posts the route; opened exits 0, refused prints the reason and the command and exits 1", TestTags.Positive, async () =>
            {
                using (RecordingAdmiralStub stub = new RecordingAdmiralStub())
                {
                    stub.Replies["GET " + Logins + "/rlg_a"] = StubAdmiralReply.Json(ArmadaJson.Serialize(Login("rlg_a", "personal", "personal@example.com")));
                    stub.Replies["POST " + Logins + "/rlg_a/open-terminal"] = StubAdmiralReply.Json(ArmadaJson.Serialize(new RuntimeLoginTerminalResult { LoginId = "rlg_a", Opened = true }));
                    HelmCliRun opened = await Run(stub, "runtime-login", "open-terminal", "rlg_a").ConfigureAwait(false);
                    AssertEqual(0, opened.ExitCode, opened.StandardError + opened.Output);
                    AssertContains("terminal opened", opened.Output, "opened text");

                    stub.Replies["POST " + Logins + "/rlg_a/open-terminal"] = StubAdmiralReply.Json(ArmadaJson.Serialize(new RuntimeLoginTerminalResult { LoginId = "rlg_a", Opened = false, Message = "The Admiral runs without a desktop session.", Command = "claude" }));
                    HelmCliRun refused = await Run(stub, "runtime-login", "open-terminal", "rlg_a").ConfigureAwait(false);
                    AssertEqual(1, refused.ExitCode, refused.StandardError + refused.Output);
                    AssertContains("without a desktop session", refused.StandardError + refused.Output, "reason");
                    AssertContains("Run this on the login's host instead", refused.StandardError + refused.Output, "what to do");
                }
            }));

            cases.Add(CaseAsync("pipeline_stage_target_set_and_clear", "pipeline stage-target sets one stage's target, keeps the other stages, and --clear sends a null target", TestTags.Positive, async () =>
            {
                using (RecordingAdmiralStub stub = new RecordingAdmiralStub())
                {
                    Pipeline pipeline = new Pipeline { Name = "Reviewed", Stages = new List<PipelineStage> { new PipelineStage(1, "Worker"), new PipelineStage(2, "Judge") { CaptainTarget = new CaptainTarget { Kind = CaptainTargetKindEnum.Runtime, Runtime = AgentRuntimeEnum.Codex } } } };
                    stub.Replies["GET /api/v1/pipelines/Reviewed"] = StubAdmiralReply.Json(ArmadaJson.Serialize(pipeline));
                    stub.Replies["PUT /api/v1/pipelines/Reviewed"] = StubAdmiralReply.Json(ArmadaJson.Serialize(pipeline));
                    HelmCliRun show = await Run(stub, "pipeline", "stage-target", "Reviewed").ConfigureAwait(false);
                    AssertEqual(0, show.ExitCode, show.StandardError + show.Output);
                    AssertContains("Any Codex captain", show.Output, "stage target listed");
                    AssertContains("Default routing", show.Output, "untargeted stage listed");

                    HelmCliRun set = await Run(stub, "pipeline", "stage-target", "Reviewed", "1", "--runtime", "claude", "--strategy", "lowest-usage").ConfigureAwait(false);
                    AssertEqual(0, set.ExitCode, set.StandardError + set.Output);
                    string body = stub.Requests().Last(r => r.Method == "PUT").Body;
                    PipelineStagesBody? sent = JsonSerializer.Deserialize<PipelineStagesBody>(body, ArmadaJson.Options);
                    AssertEqual(2, sent?.Stages.Count, "both stages sent");
                    AssertEqual<AgentRuntimeEnum?>(AgentRuntimeEnum.ClaudeCode, sent!.Stages[0].CaptainTarget?.Runtime, "stage 1 target");
                    AssertEqual<AgentRuntimeEnum?>(AgentRuntimeEnum.Codex, sent.Stages[1].CaptainTarget?.Runtime, "stage 2 kept");

                    HelmCliRun clear = await Run(stub, "pipeline", "stage-target", "Reviewed", "2", "--clear").ConfigureAwait(false);
                    AssertEqual(0, clear.ExitCode, clear.StandardError + clear.Output);
                    AssertContains("\"CaptainTarget\": null", stub.Requests().Last(r => r.Method == "PUT").Body, "explicit null clears the target");

                    HelmCliRun missing = await RunHandled(stub, "pipeline", "stage-target", "Reviewed", "9", "--clear").ConfigureAwait(false);
                    AssertEqual(1, missing.ExitCode, "unknown stage");
                    AssertContains("Stages: 1, 2", missing.StandardError + missing.Output, "lists the real stage orders");
                }
            }));

            cases.Add(CaseAsync("ux_capture_outputs", "UX pass 1: list, show, sign-in, drain and stage-target output written to ARMADA_HELM_UX_DIR when set; list rows stay whole at the harness width", TestTags.Positive, async () =>
            {
                using (RecordingAdmiralStub stub = new RecordingAdmiralStub())
                {
                    RuntimeLogin personal = Login("rlg_personal", "personal", "personal@example.com");
                    personal.Usage = new RuntimeLoginUsageSummary { FiveHourUsedPercent = 38, WeeklyUsedPercent = 12, SnapshotCount = 1, Stale = false };
                    RuntimeLogin foundation = Login("rlg_foundation", "foundation", "foundation@example.org");
                    foundation.Usage = new RuntimeLoginUsageSummary { FiveHourUsedPercent = 81, WeeklyUsedPercent = 64, SnapshotCount = 1, Stale = true };
                    RuntimeLogin work = Login("rlg_work", "work", "work@example.net", RuntimeLoginStatusEnum.SignedOut, "hbr_mac");
                    work.HostPlatform = HostPlatformEnum.MacOs;
                    RuntimeLogin codex = Login("rlg_codexa", "codex-a", "codex-a@example.com", RuntimeLoginStatusEnum.Unreachable, runtime: AgentRuntimeEnum.Codex);
                    codex.Active = false;
                    stub.Replies["GET " + Logins] = StubAdmiralReply.Json(Page(personal, foundation, work, codex));
                    stub.Replies["GET " + Logins + "/rlg_work"] = StubAdmiralReply.Json(ArmadaJson.Serialize(work));
                    stub.Replies["GET " + Logins + "/rlg_work/usage"] = StubAdmiralReply.Json(ArmadaJson.Serialize(new RuntimeLoginUsage { LoginId = "rlg_work" }));
                    stub.Replies["GET " + Logins + "/rlg_work/captains"] = StubAdmiralReply.Json(ArmadaJson.Serialize(EnumerationResult<Captain>.Create(new EnumerationQuery { MaxResults = 100 }, new List<Captain>(), 0)));
                    stub.Replies["GET " + Logins + "/rlg_work/sign-in"] = StubAdmiralReply.Json(ArmadaJson.Serialize(new RuntimeLoginSignIn { LoginId = "rlg_work", HostPlatform = HostPlatformEnum.MacOs, CanOpenTerminal = true,
                        Commands = new List<RuntimeLoginShellCommand> { new RuntimeLoginShellCommand { Shell = HostShellEnum.Posix, Command = "CLAUDE_CONFIG_DIR=~/.armada/logins/work claude" } }, Notes = new List<string> { "Sign in as work@example.net in the browser." } }));
                    stub.Replies["POST " + Logins + "/rlg_work/drain"] = StubAdmiralReply.Json(ArmadaJson.Serialize(new RuntimeLoginDrainResult { LoginId = "rlg_work", Idle = false, RunningMissionIds = new List<string> { "msn_1", "msn_2" } }));
                    Pipeline pipeline = new Pipeline { Name = "Reviewed", Stages = new List<PipelineStage> { new PipelineStage(1, "Worker") { CaptainTarget = new CaptainTarget { Kind = CaptainTargetKindEnum.Runtime, Runtime = AgentRuntimeEnum.ClaudeCode, Strategy = CaptainSelectionStrategyEnum.MostRemainingAllowance, Strict = true } }, new PipelineStage(2, "Judge") } };
                    stub.Replies["GET /api/v1/pipelines/Reviewed"] = StubAdmiralReply.Json(ArmadaJson.Serialize(pipeline));

                    Dictionary<string, HelmCliRun> runs = new Dictionary<string, HelmCliRun>();
                    runs["runtime-login-list"] = await Run(stub, "runtime-login", "list").ConfigureAwait(false);
                    runs["runtime-login-list-json"] = await Run(stub, "runtime-login", "list", "--json").ConfigureAwait(false);
                    runs["runtime-login-show"] = await Run(stub, "runtime-login", "show", "rlg_work").ConfigureAwait(false);
                    runs["runtime-login-sign-in"] = await Run(stub, "runtime-login", "sign-in", "rlg_work").ConfigureAwait(false);
                    runs["runtime-login-drain"] = await Run(stub, "runtime-login", "drain", "rlg_work").ConfigureAwait(false);
                    runs["pipeline-stage-target"] = await Run(stub, "pipeline", "stage-target", "Reviewed").ConfigureAwait(false);
                    runs["runtime-login-verify-unknown"] = await RunHandled(stub, "runtime-login", "verify", "nobody").ConfigureAwait(false);
                    foreach (string line in runs["runtime-login-list"].Output.Split('\n'))
                    {
                        int at = line.IndexOf("@example", StringComparison.Ordinal);
                        if (at >= 0) AssertTrue(line.Substring(at).StartsWith("@example.com", StringComparison.Ordinal) || line.Substring(at).StartsWith("@example.org", StringComparison.Ordinal) || line.Substring(at).StartsWith("@example.net", StringComparison.Ordinal), "account whole: " + line);
                    }

                    AssertContains("Host unreachable", runs["runtime-login-list"].Output, "status words match the dashboard");
                    string? dir = Environment.GetEnvironmentVariable("ARMADA_HELM_UX_DIR");
                    if (!String.IsNullOrEmpty(dir))
                    {
                        Directory.CreateDirectory(dir!);
                        Dictionary<string, string> commands = new Dictionary<string, string>
                        {
                            ["runtime-login-list"] = "runtime-login list",
                            ["runtime-login-list-json"] = "runtime-login list --json",
                            ["runtime-login-show"] = "runtime-login show rlg_work",
                            ["runtime-login-sign-in"] = "runtime-login sign-in rlg_work",
                            ["runtime-login-drain"] = "runtime-login drain rlg_work",
                            ["pipeline-stage-target"] = "pipeline stage-target Reviewed",
                            ["runtime-login-verify-unknown"] = "runtime-login verify nobody"
                        };
                        foreach (KeyValuePair<string, HelmCliRun> kvp in runs)
                        {
                            HelmCliRun r = kvp.Value;
                            string text = r.Output.Length > 0 ? r.Output : r.StandardOutput;
                            if (r.StandardError.Length > 0 && !text.Contains(r.StandardError, StringComparison.Ordinal)) text += r.StandardError;
                            File.WriteAllText(Path.Combine(dir!, kvp.Key + ".txt"), "$ armada " + commands[kvp.Key] + "\n" + text.TrimEnd('\n') + "\n(exit " + r.ExitCode + ")\n");
                        }
                    }
                }
            }));

            cases.Add(CaseAsync("help_lists_runtime_login_commands", "The command model registers every runtime-login subcommand", TestTags.Positive, () =>
            {
                string xml = Armada.Helm.Program.DescribeCommandModelXml();
                foreach (string name in new[] { "list", "show", "add", "update", "remove", "verify", "sign-in", "discover", "adopt", "import", "set-key", "drain", "open-terminal" })
                    AssertContains("Name=\"" + name + "\"", xml.Substring(xml.IndexOf("Name=\"runtime-login\"", StringComparison.Ordinal)), "runtime-login " + name);
                return Task.CompletedTask;
            }));

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "Helm runtime login commands", cases: cases);
        }

        #endregion

        #region Private-Methods

        private static RuntimeLogin Login(string id, string name, string? email, RuntimeLoginStatusEnum status = RuntimeLoginStatusEnum.SignedIn, string? harborId = null, AgentRuntimeEnum runtime = AgentRuntimeEnum.ClaudeCode)
            => new RuntimeLogin { Id = id, Name = name, AccountEmail = email, Status = status, HarborId = harborId, Runtime = runtime, LastVerifiedUtc = new DateTime(2026, 11, 27, 9, 0, 0, DateTimeKind.Utc) };

        private static string Page(params RuntimeLogin[] logins)
            => ArmadaJson.Serialize(EnumerationResult<RuntimeLogin>.Create(new EnumerationQuery { MaxResults = 100 }, logins.ToList(), logins.Length));

        private static T Body<T>(RecordingAdmiralStub stub, string method, string path) where T : class
        {
            List<T> bodies = stub.Requests().Where(r => r.Method == method && r.Path == path).Select(r => JsonSerializer.Deserialize<T>(r.Body, ArmadaJson.Options)!).ToList();
            AssertTrue(bodies.Count > 0, "a " + method + " " + path + " request");
            return bodies.Last();
        }

        private static Task<HelmCliRun> Run(RecordingAdmiralStub stub, params string[] args)
        {
            List<string> all = new List<string>(args) { "--server", stub.BaseUrl, "--token", Token };
            return HelmCliHarness.RunCapturedAsync(all.ToArray());
        }

        private static Task<HelmCliRun> RunHandled(RecordingAdmiralStub stub, params string[] args)
        {
            List<string> all = new List<string>(args) { "--server", stub.BaseUrl, "--token", Token };
            return HelmCliHarness.RunHandledAsync(all.ToArray());
        }

        private static async Task<HelmCliRun> RunWithInput(RecordingAdmiralStub stub, string input, params string[] args)
        {
            TextReader previous = Console.In;
            Console.SetIn(new StringReader(input));
            try
            {
                return await Run(stub, args).ConfigureAwait(false);
            }
            finally
            {
                Console.SetIn(previous);
            }
        }

        private static TestCaseDescriptor CaseAsync(string caseId, string displayName, string tag, Func<Task> body)
            => new TestCaseDescriptor(suiteId: SuiteId, caseId: caseId, displayName: displayName, executeAsync: (CancellationToken ct) => body(), tags: new List<string> { tag });

        #endregion
    }
}
