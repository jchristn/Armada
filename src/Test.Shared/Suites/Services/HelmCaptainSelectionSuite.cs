namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Helm;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The Helm captain-selection commands against a recording Admiral stub: <c>mission selection</c> shows recovery
    /// permissions with the summary, and <c>mission selection-recovery</c> reads the current revision, posts the
    /// audited request, honors an explicit revision, refuses non-administrators before writing, and requires a reason. Unknown options are rejected by strict parsing.
    /// </summary>
    public sealed class HelmCaptainSelectionSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.HelmCaptainSelection";
        private const string Token = "selection-token";
        private const string Summary = "GET /api/v1/missions/msn_1/captain-selection";
        private const string Recovery = "/api/v1/missions/msn_1/captain-selection/recovery";

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("recovery_reads_revision_and_posts_audited_request", "selection-recovery reads the current revision, then posts flags and the trimmed reason", TestTags.Positive, async () =>
            {
                using (RecordingAdmiralStub stub = new RecordingAdmiralStub())
                {
                    stub.Replies[Summary] = StubAdmiralReply.Json(SummaryJson(canManage: true, revision: 4));
                    stub.Replies["POST " + Recovery] = StubAdmiralReply.Json(ArmadaJson.Serialize(Record(5, true, true, "Preferred captain offline")));
                    HelmCliRun run = await Run(stub, "mission", "selection-recovery", "msn_1", "--allow-fallback", "--reserve-exception", "--reason", "  Preferred captain offline  ", "--yes").ConfigureAwait(false);
                    AssertEqual(0, run.ExitCode, run.StandardError + run.Output);
                    UsageSelectionRecoveryRequest sent = Body<UsageSelectionRecoveryRequest>(stub, "POST", Recovery);
                    AssertEqual(4, sent.ExpectedRevision, "current revision is used");
                    AssertTrue(sent.AllowFallback && sent.ReserveException, "flags");
                    AssertEqual("Preferred captain offline", sent.Reason, "reason trimmed");
                    AssertContains("Saved recovery revision 5", run.Output, "confirmation");
                }
            }));

            cases.Add(CaseAsync("recovery_explicit_revision_skips_read", "--expected-revision is sent as given without reading the summary", TestTags.Positive, async () =>
            {
                using (RecordingAdmiralStub stub = new RecordingAdmiralStub())
                {
                    stub.Replies["POST " + Recovery] = StubAdmiralReply.Json(ArmadaJson.Serialize(Record(8, false, false, "Revoke")));
                    HelmCliRun run = await Run(stub, "mission", "selection-recovery", "msn_1", "--expected-revision", "7", "--reason", "Revoke", "--json").ConfigureAwait(false);
                    AssertEqual(0, run.ExitCode, run.StandardError + run.Output);
                    AssertEqual(7, Body<UsageSelectionRecoveryRequest>(stub, "POST", Recovery).ExpectedRevision);
                    AssertFalse(stub.Requests().Any(r => r.Method == "GET" && r.Path == "/api/v1/missions/msn_1/captain-selection"), "no summary read");
                    UsageSelectionRecovery? saved = JsonSerializer.Deserialize<UsageSelectionRecovery>(run.StandardOutput, ArmadaJson.Options);
                    AssertEqual(8, saved?.Revision, "JSON alone on stdout");
                }
            }));

            cases.Add(CaseAsync("recovery_refused_for_viewers_and_without_reason", "A caller who cannot manage recovery gets no write; a missing reason is rejected", TestTags.Negative, async () =>
            {
                using (RecordingAdmiralStub stub = new RecordingAdmiralStub())
                {
                    stub.Replies[Summary] = StubAdmiralReply.Json(SummaryJson(canManage: false, revision: 0));
                    HelmCliRun viewer = await Run(stub, "mission", "selection-recovery", "msn_1", "--allow-fallback", "--reason", "x", "--yes").ConfigureAwait(false);
                    AssertEqual(1, viewer.ExitCode, "refused");
                    AssertFalse(stub.Requests().Any(r => r.Method == "POST"), "nothing written");
                    // Spectre settings validation surfaces as an exception from the captured harness, before any request.
                    string refusal;
                    try
                    {
                        HelmCliRun missing = await Run(stub, "mission", "selection-recovery", "msn_1", "--allow-fallback").ConfigureAwait(false);
                        refusal = missing.ExitCode != 0 ? missing.StandardError + missing.Output : "";
                    }
                    catch (Exception ex)
                    {
                        refusal = ex.Message;
                    }

                    AssertContains("--reason is required", refusal, "reason required");
                    AssertFalse(stub.Requests().Any(r => r.Method == "POST"), "still nothing written");
                }
            }));

            cases.Add(CaseAsync("summary_shows_recovery_permissions", "mission selection prints the recovery revision and permissions with the summary", TestTags.Positive, async () =>
            {
                using (RecordingAdmiralStub stub = new RecordingAdmiralStub())
                {
                    stub.Replies[Summary] = StubAdmiralReply.Json(SummaryJson(canManage: true, revision: 2));
                    HelmCliRun run = await Run(stub, "mission", "selection", "msn_1").ConfigureAwait(false);
                    AssertEqual(0, run.ExitCode, run.StandardError + run.Output);
                    AssertContains("Recovery permissions revision 2", run.Output, "recovery line");
                    AssertContains("Fallback allowed", run.Output, "fallback state");
                }
            }));

            cases.Add(CaseAsync("decision_lists_omitted_candidates_by_reason", "mission selection --decision prints the listed comparison and counts unlisted candidates by reason", TestTags.Positive, async () =>
            {
                using (RecordingAdmiralStub stub = new RecordingAdmiralStub())
                {
                    CaptainSelectionDecisionDetail detail = new CaptainSelectionDecisionDetail
                    {
                        Decision = new CaptainSelectionDecisionView { Id = "csd_1", TenantId = "default", MissionId = "msn_1", Outcome = CaptainSelectionOutcomes.Admitted, Mode = UsageSelectionModeEnum.Enforce,
                            SelectedCaptainId = "cpt_a", SelectedCaptainName = "Alpha", ReasonCode = UsageSelectionReasonCodes.SelectedForHeadroom, EvaluatedUtc = DateTime.UtcNow },
                        Candidates = EnumerationResult<CaptainSelectionCandidateView>.Create(new EnumerationQuery { MaxResults = 10 }, new List<CaptainSelectionCandidateView>
                            { new CaptainSelectionCandidateView { CaptainId = "cpt_a", CaptainName = "Alpha", Rank = 1, ActualSelection = true, AvailablePercent = 70 } }, 1),
                        OmittedCandidates = new List<CaptainSelectionOmittedReason>
                        {
                            new CaptainSelectionOmittedReason { ReasonCode = UsageSelectionReasonCodes.BelowReserve, Count = 812 },
                            new CaptainSelectionOmittedReason { ReasonCode = UsageSelectionReasonCodes.UsageStale, Count = 187 }
                        }
                    };
                    stub.Replies["GET /api/v1/captain-selection-decisions/csd_1"] = StubAdmiralReply.Json(ArmadaJson.Serialize(detail));
                    HelmCliRun run = await Run(stub, "mission", "selection", "msn_1", "--decision", "csd_1").ConfigureAwait(false);
                    AssertEqual(0, run.ExitCode, run.StandardError + run.Output);
                    AssertContains("Other captains considered but not listed: 999", run.Output, "omitted total");
                    AssertContains("812", run.Output, "largest reason count");
                    AssertContains("Remaining allowance would cross the protected reserve.", run.Output, "reason text");
                }
            }));

            cases.Add(CaseAsync("server_errors_go_to_stderr_with_the_server_message", "A 404 or 409 prints the server's message on stderr, not raw JSON on stdout", TestTags.Negative, async () =>
            {
                using (RecordingAdmiralStub stub = new RecordingAdmiralStub())
                {
                    stub.Replies[Summary] = StubAdmiralReply.Json("{\"Error\":\"NotFound\",\"Message\":\"Mission not found.\",\"StatusCode\":404}", 404);
                    HelmCliRun missing = await RunHandled(stub, "mission", "selection", "msn_1").ConfigureAwait(false);
                    AssertTrue(missing.ExitCode != 0, "non-zero exit");
                    AssertContains("Mission not found.", missing.StandardError, "server message on stderr");
                    AssertContains("HTTP 404", missing.StandardError, "status on stderr");
                    AssertFalse(missing.Output.Contains("Mission not found", StringComparison.Ordinal), "nothing on stdout: " + missing.Output);
                    AssertFalse(missing.StandardError.Contains("{", StringComparison.Ordinal), "no raw JSON: " + missing.StandardError);

                    stub.Replies[Summary] = StubAdmiralReply.Json(SummaryJson(canManage: true, revision: 2));
                    stub.Replies["POST " + Recovery] = StubAdmiralReply.Json("{\"Error\":\"Conflict\",\"Message\":\"Recovery authorization changed. Refresh before retrying.\",\"Data\":{\"Code\":\"RecoveryRevisionConflict\"}}", 409);
                    HelmCliRun conflict = await RunHandled(stub, "mission", "selection-recovery", "msn_1", "--allow-fallback", "--reason", "retry", "--yes").ConfigureAwait(false);
                    AssertTrue(conflict.ExitCode != 0, "non-zero exit");
                    AssertContains("Recovery authorization changed. Refresh before retrying.", conflict.StandardError);
                    AssertContains("RecoveryRevisionConflict", conflict.StandardError);
                    AssertFalse(conflict.StandardError.Contains("{\"", StringComparison.Ordinal), "no raw JSON: " + conflict.StandardError);
                }
            }));

            cases.Add(CaseAsync("unknown_options_are_rejected_before_any_request", "Strict parsing: an unknown option fails without calling the Admiral", TestTags.Negative, async () =>
            {
                using (RecordingAdmiralStub stub = new RecordingAdmiralStub())
                {
                    stub.Replies[Summary] = StubAdmiralReply.Json(SummaryJson(canManage: true, revision: 2));
                    string failure;
                    try
                    {
                        HelmCliRun run = await Run(stub, "mission", "selection", "msn_1", "--bogus").ConfigureAwait(false);
                        AssertTrue(run.ExitCode != 0, "non-zero exit for an unknown option");
                        failure = run.StandardError + run.Output;
                    }
                    catch (Exception ex)
                    {
                        failure = ex.Message;
                    }

                    AssertContains("bogus", failure, "names the unknown option");
                    AssertFalse(stub.Requests().Any(), "no request sent");
                }
            }));

            cases.Add(CaseAsync("go_runtime_lowest_usage_sends_strict_target", "go --runtime claude --strategy lowest-usage sends a strict Runtime target on the voyage", TestTags.Positive, async () =>
            {
                using (RecordingAdmiralStub stub = new RecordingAdmiralStub())
                {
                    stub.Replies["GET /api/v1/vessels"] = StubAdmiralReply.Json(ArmadaJson.Serialize(EnumerationResult<Vessel>.Create(new EnumerationQuery { MaxResults = 100 },
                        new List<Vessel> { new Vessel("demo", "https://example.com/demo.git") { Id = "vsl_1" } }, 1)));
                    stub.Replies["GET /api/v1/captains"] = StubAdmiralReply.Json(ArmadaJson.Serialize(EnumerationResult<Captain>.Create(new EnumerationQuery { MaxResults = 100 },
                        new List<Captain> { new Captain("claude-1") { Id = "cpt_1" } }, 1)));
                    stub.Replies["POST /api/v1/freezes/enumerate"] = StubAdmiralReply.Json(ArmadaJson.Serialize(new EnumerationResult<Freeze>()));
                    stub.Replies["POST /api/v1/voyages"] = StubAdmiralReply.Json(ArmadaJson.Serialize(new Voyage("Update dependencies") { Id = "vyg_1" }), 201);
                    HelmCliRun run = await Run(stub, "go", "Update dependencies", "--vessel", "demo", "--runtime", "claude", "--strategy", "lowest-usage").ConfigureAwait(false);
                    AssertEqual(0, run.ExitCode, run.StandardError + run.Output);
                    CaptainTarget? target = Body<Armada.Client.Models.VoyageCreateRequest>(stub, "POST", "/api/v1/voyages").CaptainTarget;
                    AssertNotNull(target, "target sent");
                    AssertEqual(CaptainTargetKindEnum.Runtime, target!.Kind);
                    AssertEqual(AgentRuntimeEnum.ClaudeCode, target.Runtime);
                    AssertEqual(CaptainSelectionStrategyEnum.MostRemainingAllowance, target.Strategy);
                    AssertTrue(target.Strict, "any Claude Code never silently runs elsewhere");
                    AssertContains("Any Claude Code captain (lowest-usage, strict)", run.Output, "target echoed");
                }
            }));

            cases.Add(CaseAsync("mission_create_targets_captain_and_login", "mission create --captain is not strict by default; --login resolves a name and --no-strict turns strict off", TestTags.Positive, async () =>
            {
                using (RecordingAdmiralStub stub = new RecordingAdmiralStub())
                {
                    stub.MissionCreateReply = ArmadaJson.Serialize(new Mission("Fix tests") { Id = "msn_9" });
                    stub.Replies["GET /api/v1/captains"] = StubAdmiralReply.Json(ArmadaJson.Serialize(EnumerationResult<Captain>.Create(new EnumerationQuery { MaxResults = 100 },
                        new List<Captain> { new Captain("claude-1") { Id = "cpt_1" } }, 1)));
                    stub.Replies["GET /api/v1/runtime-logins"] = StubAdmiralReply.Json(ArmadaJson.Serialize(EnumerationResult<RuntimeLogin>.Create(new EnumerationQuery { MaxResults = 100 },
                        new List<RuntimeLogin> { new RuntimeLogin { Id = "rlg_f", Name = "foundation", AccountEmail = "foundation@example.org" } }, 1)));

                    HelmCliRun captain = await Run(stub, "mission", "create", "Fix tests", "--captain", "claude-1").ConfigureAwait(false);
                    AssertEqual(0, captain.ExitCode, captain.StandardError + captain.Output);
                    CaptainTarget? first = Body<Mission>(stub, "POST", "/api/v1/missions").CaptainTarget;
                    AssertEqual(CaptainTargetKindEnum.Captain, first?.Kind);
                    AssertEqual("cpt_1", first?.CaptainId, "name resolved");
                    AssertFalse(first!.Strict, "a captain target may fall back by default");

                    HelmCliRun login = await Run(stub, "mission", "create", "Fix tests", "--login", "foundation", "--no-strict").ConfigureAwait(false);
                    AssertEqual(0, login.ExitCode, login.StandardError + login.Output);
                    CaptainTarget? second = Body<Mission>(stub, "POST", "/api/v1/missions").CaptainTarget;
                    AssertEqual(CaptainTargetKindEnum.Login, second?.Kind);
                    AssertEqual("rlg_f", second?.LoginId);
                    AssertFalse(second!.Strict, "--no-strict");
                    AssertContains("foundation@example.org", login.Output, "target names the account");

                    HelmCliRun none = await Run(stub, "mission", "create", "Fix tests").ConfigureAwait(false);
                    AssertEqual(0, none.ExitCode, none.StandardError + none.Output);
                    AssertNull(Body<Mission>(stub, "POST", "/api/v1/missions").CaptainTarget, "no option keeps 1.5.0 routing");
                }
            }));

            cases.Add(CaseAsync("voyage_create_runtime_with_model", "voyage create --runtime codex --model sends the model and is strict", TestTags.Positive, async () =>
            {
                using (RecordingAdmiralStub stub = new RecordingAdmiralStub())
                {
                    stub.Replies["POST /api/v1/freezes/enumerate"] = StubAdmiralReply.Json(ArmadaJson.Serialize(new EnumerationResult<Freeze>()));
                    stub.Replies["POST /api/v1/voyages"] = StubAdmiralReply.Json(ArmadaJson.Serialize(new Voyage("Docs") { Id = "vyg_2" }), 201);
                    HelmCliRun run = await Run(stub, "voyage", "create", "Docs", "--vessel", "vsl_1", "--mission", "Write docs", "--runtime", "codex", "--model", "gpt-5.5", "--strategy", "drain").ConfigureAwait(false);
                    AssertEqual(0, run.ExitCode, run.StandardError + run.Output);
                    CaptainTarget? target = Body<Armada.Client.Models.VoyageCreateRequest>(stub, "POST", "/api/v1/voyages").CaptainTarget;
                    AssertEqual(AgentRuntimeEnum.Codex, target?.Runtime);
                    AssertEqual("gpt-5.5", target?.Model);
                    AssertEqual(CaptainSelectionStrategyEnum.MostUsedAllowance, target?.Strategy);
                    AssertTrue(target!.Strict, "strict by default");
                }
            }));

            cases.Add(CaseAsync("invalid_target_options_send_nothing", "Conflicting or incomplete target options are refused before any write", TestTags.Negative, async () =>
            {
                using (RecordingAdmiralStub stub = new RecordingAdmiralStub())
                {
                    string[][] invalid = new string[][]
                    {
                        new[] { "--captain", "cpt_1", "--runtime", "claude" },
                        new[] { "--login", "rlg_1", "--model", "opus" },
                        new[] { "--runtime", "claude", "--strategy", "cheapest" },
                        new[] { "--runtime", "claude", "--strict", "--no-strict" },
                        new[] { "--strategy", "lowest-usage" },
                        new[] { "--runtime", "nonsense" }
                    };
                    foreach (string[] options in invalid)
                    {
                        List<string> args = new List<string> { "mission", "create", "Fix tests" };
                        args.AddRange(options);
                        HelmCliRun run = await Run(stub, args.ToArray()).ConfigureAwait(false);
                        AssertEqual(1, run.ExitCode, String.Join(" ", options));
                        AssertTrue(run.StandardError.Trim().Length > 0, "reason on stderr for " + String.Join(" ", options));
                    }

                    AssertFalse(stub.Requests().Any(r => r.Method == "POST"), "nothing written");
                }
            }));

            cases.Add(CaseAsync("summary_shows_target_strategy_source_login_band", "mission selection shows the target, where the strategy came from, the chosen login, its band and remaining percent", TestTags.Positive, async () =>
            {
                using (RecordingAdmiralStub stub = new RecordingAdmiralStub())
                {
                    CaptainSelectionDecisionView decision = new CaptainSelectionDecisionView
                    {
                        Id = "csd_7", TenantId = "default", MissionId = "msn_1", Outcome = CaptainSelectionOutcomes.Admitted, Mode = UsageSelectionModeEnum.Enforce,
                        Strategy = CaptainSelectionStrategyEnum.MostRemainingAllowance, SelectedCaptainId = "cpt_b", SelectedCaptainName = "claude-2",
                        ReasonCode = UsageSelectionReasonCodes.SelectedForHeadroom, EvaluatedUtc = DateTime.UtcNow,
                        Target = new CaptainTarget { Kind = CaptainTargetKindEnum.Runtime, Runtime = AgentRuntimeEnum.ClaudeCode, Strict = true },
                        TargetSource = CaptainTargetSourceEnum.Mission, EffectiveStrategy = CaptainSelectionStrategyEnum.MostRemainingAllowance,
                        StrategySource = CaptainTargetSourceEnum.Employee, SelectedLoginId = "rlg_f", SelectedBand = UsageSelectionBandEnum.Comfortable, SelectedAvailablePercent = 62
                    };
                    stub.Replies[Summary] = StubAdmiralReply.Json(ArmadaJson.Serialize(new CaptainSelectionSummary
                    {
                        MissionId = "msn_1", CurrentMode = UsageSelectionModeEnum.Enforce, CurrentStrategy = CaptainSelectionStrategyEnum.MostRemainingAllowance, CurrentAttempt = decision
                    }));
                    stub.Replies["GET /api/v1/captain-selection-decisions/csd_7"] = StubAdmiralReply.Json(ArmadaJson.Serialize(new CaptainSelectionDecisionDetail
                    {
                        Decision = decision,
                        Candidates = EnumerationResult<CaptainSelectionCandidateView>.Create(new EnumerationQuery { MaxResults = 10 }, new List<CaptainSelectionCandidateView>
                        {
                            new CaptainSelectionCandidateView { CaptainId = "cpt_b", CaptainName = "claude-2", Rank = 1, ActualSelection = true, AvailablePercent = 62, LoginId = "rlg_f" },
                            new CaptainSelectionCandidateView { CaptainId = "cpt_a", CaptainName = "claude-1", Rank = 2, AvailablePercent = 20, LoginId = "rlg_p", LossReasonCode = UsageSelectionReasonCodes.LessRemainingAllowance }
                        }, 2)
                    }));
                    stub.Replies["GET /api/v1/runtime-logins/rlg_f"] = StubAdmiralReply.Json(ArmadaJson.Serialize(new RuntimeLogin { Id = "rlg_f", Name = "foundation", AccountEmail = "foundation@example.org" }));
                    HelmCliRun run = await Run(stub, "mission", "selection", "msn_1").ConfigureAwait(false);
                    AssertEqual(0, run.ExitCode, run.StandardError + run.Output);
                    string flat = String.Join(" ", run.Output.Split(new[] { ' ', '\n', '\r', '│', '|' }, StringSplitOptions.RemoveEmptyEntries));
                    AssertContains("Any Claude Code captain (strict) from the mission", flat, "target and its source");
                    AssertContains("Lowest usage (from the employee)", flat, "strategy source in the words every surface uses");
                    AssertContains("foundation@example.org", flat, "chosen login account");
                    AssertContains("Comfortable, 62% left", flat, "band and remaining percent");
                    AssertContains("Another login has more remaining allowance.", flat, "why the runner-up lost");
                }
            }));

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "Helm captain selection commands", cases: cases);
        }

        #endregion

        #region Private-Methods

        private static UsageSelectionRecovery Record(int revision, bool fallback, bool reserve, string reason)
            => new UsageSelectionRecovery { Id = "ura_" + revision, MissionId = "msn_1", ActorUserId = "usr_admin", Reason = reason,
                AllowFallback = fallback, ReserveException = reserve, Revision = revision, CreatedUtc = DateTime.UtcNow };

        private static string SummaryJson(bool canManage, int revision)
            => ArmadaJson.Serialize(new CaptainSelectionSummary
            {
                MissionId = "msn_1", CurrentMode = UsageSelectionModeEnum.Enforce, CurrentStrategy = CaptainSelectionStrategyEnum.FirstAvailable,
                CanManageRecovery = canManage, Recovery = revision == 0 ? null : Record(revision, true, false, "Earlier approval")
            });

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

        private static TestCaseDescriptor CaseAsync(string caseId, string displayName, string tag, Func<Task> body)
            => new TestCaseDescriptor(suiteId: SuiteId, caseId: caseId, displayName: displayName, executeAsync: (CancellationToken ct) => body(), tags: new List<string> { tag });

        #endregion
    }
}
