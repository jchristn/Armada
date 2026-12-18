namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Reflection;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Database.Sqlite;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Descriptors that guard cross-surface consistency of the Armada progress/verdict signal
    /// contract: embedded prompt templates, <see cref="MissionService"/> hardcoded fallbacks,
    /// <see cref="MissionPromptBuilder"/> captain-instruction/employee/launch surfaces, and the
    /// structured judge-verdict parser. Positive cases assert that documented RESULT and VERDICT
    /// signals appear consistently across every surface; the negative case asserts the verdict
    /// parser rejects non-documented signal lines.
    /// </summary>
    public sealed class PromptSignalConsistencySuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.PromptSignalConsistency";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the Prompt Signal Consistency suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("progress_signals_leave_result_and_verdict_lines_to_the_output_contract", "Embedded and fallback progress signals keep the blocked outcome and leave result and verdict lines to the one output contract", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    LoggingModule logging = CreateLogging();
                    PromptTemplateService templates = new PromptTemplateService(testDb.Driver, logging);
                    string embeddedSignals = await ResolveTemplateContentAsync(templates, "mission.progress_signals").ConfigureAwait(false);

                    MissionService missionService = CreateMissionService(logging, testDb.Driver, CreateSettings());
                    string fallbackSignals = GetMissionServiceFallback(missionService, "mission.progress_signals");

                    foreach (KeyValuePair<string, string> signals in new Dictionary<string, string> { ["embedded"] = embeddedSignals, ["fallback"] = fallbackSignals })
                    {
                        AssertContains("`" + VerifierContract.BlockedMarker + "` -- any employee", signals.Value, signals.Key + " runtime signals should document the blocked outcome for every employee");
                        AssertNotContains(StageOutputContract.ResultMarker, signals.Value, signals.Key + " runtime signals");
                        AssertNotContains(StageOutputContract.VerdictMarker, signals.Value, signals.Key + " runtime signals");
                        AssertNotContains(StageOutputContract.Heading, signals.Value, signals.Key + " runtime signals");
                    }
                }
            }));

            cases.Add(Case("structured_judge_verdict_parser_accepts_only_documented_verdict_signal_lines", "Structured judge verdict parser accepts only documented verdict signal lines", TestTags.Negative, () =>
            {
                AssertEqual("Pass", ParseStructuredJudgeVerdictSignal("[ARMADA:VERDICT] PASS"), "PASS verdict should parse");
                AssertEqual("Fail", ParseStructuredJudgeVerdictSignal("[ARMADA:VERDICT] FAIL"), "FAIL verdict should parse");
                AssertEqual("NeedsRevision", ParseStructuredJudgeVerdictSignal("[ARMADA:VERDICT] NEEDS_REVISION"), "NEEDS_REVISION verdict should parse");

                AssertNull(ParseStructuredJudgeVerdictSignal("[ARMADA:RESULT] PASS"), "RESULT PASS should not parse as a judge verdict");
                AssertNull(ParseStructuredJudgeVerdictSignal("[ARMADA:RESULT] COMPLETE"), "RESULT COMPLETE should not parse as a judge verdict");
                AssertNull(ParseStructuredJudgeVerdictSignal("[ARMADA:VERDICT] COMPLETE"), "VERDICT COMPLETE should not parse as a judge verdict");
            }));

            cases.Add(CaseAsync("architect_prompt_surfaces_consistently_forbid_result_and_verdict_lines", "Architect prompt surfaces consistently forbid result and verdict lines", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    LoggingModule logging = CreateLogging();
                    PromptTemplateService templates = new PromptTemplateService(testDb.Driver, logging);
                    string embeddedPrompt = await ResolveTemplateContentAsync(templates, "employee.architect").ConfigureAwait(false);

                    PromptFixtureResult fixture = CreatePromptFixture("Architect");
                    Dictionary<string, string> templateParams = MissionPromptBuilder.BuildTemplateParams(fixture.Mission, fixture.Vessel, fixture.Captain, fixture.Dock);
                    string fallbackPrompt = await MissionPromptBuilder.ResolveEmployeePromptAsync(
                        DutyEnum.Plan, "Architect",
                        templateParams,
                        null).ConfigureAwait(false);
                    string launchPrompt = await MissionPromptBuilder.BuildLaunchPromptAsync(
                        fixture.Mission,
                        fixture.Vessel,
                        fixture.Captain,
                        fixture.Dock,
                        null).ConfigureAwait(false);

                    AssertNotContains("armada-plan", embeddedPrompt, "architect embedded template leaves the plan contract to StageOutputContract");
                    AssertNotContains("[ARMADA:", embeddedPrompt, "architect embedded template");
                    AssertNotContains("[ARMADA:", templateParams["CaptainInstructions"], "architect captain instructions carry no contract");
                    AssertContains(StageOutputContract.For(DutyEnum.Plan), fallbackPrompt, "architect fallback prompt carries the generated contract");
                    AssertContains("\"contractVersion\": 5", fallbackPrompt, "architect fallback prompt shows a v5 example");
                    AssertNotContains("[ARMADA:MISSION]", fallbackPrompt, "architect fallback prompt shows only the versioned contract");
                    AssertContains("Do not emit [ARMADA:RESULT] or [ARMADA:VERDICT] lines.", fallbackPrompt, "architect fallback prompt should forbid result and verdict lines");
                    AssertContains("Do not emit [ARMADA:RESULT] or [ARMADA:VERDICT] lines.", launchPrompt, "architect launch prompt should forbid result and verdict lines");
                }
            }));

            cases.Add(CaseAsync("worker_test_engineer_and_judge_prompt_surfaces_keep_documented_signal_values", "Worker, test engineer, and judge prompt surfaces keep documented signal values", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    LoggingModule logging = CreateLogging();
                    PromptTemplateService templates = new PromptTemplateService(testDb.Driver, logging);

                    await AssertResultEmployeeSignalsAsync(templates, "Worker", "employee.worker").ConfigureAwait(false);
                    await AssertResultEmployeeSignalsAsync(templates, "Product Manager", "employee.product_manager").ConfigureAwait(false);
                    await AssertResultEmployeeSignalsAsync(templates, "Usability Engineer", "employee.usability_engineer").ConfigureAwait(false);
                    await AssertResultEmployeeSignalsAsync(templates, "Test Engineer", "employee.test_engineer").ConfigureAwait(false);
                    await AssertResultEmployeeSignalsAsync(templates, "Linter", "employee.linter").ConfigureAwait(false);
                    await AssertJudgeSignalsAsync(templates).ConfigureAwait(false);
                }
            }));

            cases.Add(CaseAsync("every_prompt_variant_keeps_identical_completion_and_signal_lines", "Current, Lean and Compact employee prompts keep identical completion and signal lines", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    LoggingModule logging = CreateLogging();
                    PromptTemplateService templates = new PromptTemplateService(testDb.Driver, logging);
                    PromptVariantEnum[] variants = new[] { PromptVariantEnum.Current, PromptVariantEnum.Lean, PromptVariantEnum.Compact };

                    foreach (string employee in new[] { "Worker", "Test Engineer", "Judge", "Architect" })
                    {
                        PromptFixtureResult fixture = CreatePromptFixture(employee);
                        Dictionary<string, string> templateParams = MissionPromptBuilder.BuildTemplateParams(fixture.Mission, fixture.Vessel, fixture.Captain, fixture.Dock);
                        string current = await MissionPromptBuilder.ResolveEmployeePromptAsync(DutyResolver.OfName(employee), employee, null, PromptVariantEnum.Current, templateParams, templates).ConfigureAwait(false);
                        List<string> currentSentences = SignalSentences(current);
                        List<string> currentSignals = SignalTokens(current);
                        AssertTrue(currentSentences.Count > 0, employee + " Current has a completion or signal sentence");

                        foreach (PromptVariantEnum variant in variants)
                        {
                            string label = employee + " " + variant;
                            string prompt = await MissionPromptBuilder.ResolveEmployeePromptAsync(DutyResolver.OfName(employee), employee, null, variant, templateParams, templates).ConfigureAwait(false);
                            foreach (string sentence in currentSentences)
                                AssertContains(sentence, prompt, label + " keeps the completion/signal sentence word for word");
                            AssertEqual(String.Join("|", currentSignals), String.Join("|", SignalTokens(prompt)), label + " uses exactly the Current signal values");

                            if (LegacyPersonaDuties.Matches(employee, LegacyPersonaDuties.Judge))
                            {
                                AssertNotContains("[ARMADA:RESULT]", prompt, label);
                            }
                            else if (LegacyPersonaDuties.Matches(employee, LegacyPersonaDuties.Architect))
                            {
                                AssertContains("armada-plan", prompt, label + " plan contract");
                                AssertContains("\"contractVersion\": 5", prompt, label + " plan contract version");
                            }
                            else
                            {
                                AssertContains("\n" + StageOutputContract.ResultCompleteLine + "\n", prompt, label);
                                AssertNotContains("[ARMADA:VERDICT]", prompt, label);
                            }
                            AssertNotContains("`[ARMADA:", prompt, label + " shows no marker in backticks");

                        }
                    }
                }
            }));

            return new TestSuiteDescriptor(
                suiteId: SuiteId,
                displayName: "Prompt Signal Consistency",
                cases: cases);
        }

        #endregion

        #region Private-Methods

        private sealed class PromptFixtureResult
        {
            public Mission Mission { get; set; } = null!;

            public Vessel Vessel { get; set; } = null!;

            public Captain Captain { get; set; } = null!;

            public Dock Dock { get; set; } = null!;
        }

        private static LoggingModule CreateLogging()
        {
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            return logging;
        }

        private static ArmadaSettings CreateSettings()
        {
            ArmadaSettings settings = new ArmadaSettings();
            settings.DocksDirectory = Path.Combine(Path.GetTempPath(), "armada_test_docks_" + Guid.NewGuid().ToString("N"));
            settings.ReposDirectory = Path.Combine(Path.GetTempPath(), "armada_test_repos_" + Guid.NewGuid().ToString("N"));
            return settings;
        }

        private static MissionService CreateMissionService(LoggingModule logging, DatabaseDriver db, ArmadaSettings settings)
        {
            StubGitService git = new StubGitService();
            IDockService dockService = new DockService(logging, db, settings, git);
            ICaptainService captainService = new CaptainService(logging, db, settings, git, dockService);
            return new MissionService(logging, db, settings, dockService, captainService);
        }

        private static PromptFixtureResult CreatePromptFixture(string employee)
        {
            string slug = employee.ToLowerInvariant().Replace(" ", "-");
            Vessel vessel = new Vessel("PromptSignalVessel", "https://github.com/test/repo");
            Captain captain = new Captain(slug + "-captain");
            captain.Runtime = AgentRuntimeEnum.Codex;

            Mission mission = new Mission(employee + " mission", "Validate the signal contract.");
            mission.EmployeeName = employee;
            mission.BranchName = "armada/" + slug + "-signal-contract";

            Dock dock = new Dock(vessel.Id);
            dock.BranchName = mission.BranchName;

            return new PromptFixtureResult
            {
                Mission = mission,
                Vessel = vessel,
                Captain = captain,
                Dock = dock
            };
        }

        private static async Task<string> ResolveTemplateContentAsync(PromptTemplateService templates, string templateName)
        {
            PromptTemplate? template = await templates.ResolveAsync(templateName).ConfigureAwait(false);
            AssertNotNull(template, templateName + " should resolve");
            return template!.Content;
        }

        private static string GetMissionServiceFallback(MissionService service, string templateName)
        {
            return service.Context.MissionInstructionWriter.GetHardcodedFallback(templateName) ?? String.Empty;
        }

        private static string? ParseStructuredJudgeVerdictSignal(string line)
        {
            return JudgeVerdictParser.ParseLine(line)?.ToString();
        }

        private static void AssertNotContains(string expectedToBeAbsent, string actual, string context)
        {
            AssertFalse(
                actual.Contains(expectedToBeAbsent, StringComparison.Ordinal),
                context + " should not contain " + expectedToBeAbsent);
        }

        private static List<string> SignalSentences(string text)
        {
            List<string> sentences = new List<string>();
            foreach (string line in text.Replace("\r\n", "\n").Split('\n'))
            {
                foreach (string sentence in Regex.Split(line.Trim(), "(?<=\\.)\\s+"))
                {
                    if (!sentence.Contains("[ARMADA:", StringComparison.Ordinal)) continue;
                    string trimmed = sentence.Trim();
                    int colon = trimmed.IndexOf("Output contract: ", StringComparison.Ordinal);
                    if (colon == 0) trimmed = trimmed.Substring("Output contract: ".Length);
                    if (!sentences.Contains(trimmed)) sentences.Add(trimmed);
                }
            }

            return sentences;
        }

        private static List<string> SignalTokens(string text)
        {
            SortedSet<string> tokens = new SortedSet<string>(StringComparer.Ordinal);
            foreach (Match match in Regex.Matches(text, "\\[ARMADA:[A-Z]+\\](?: [A-Z_]{2,})?"))
                tokens.Add(match.Value);
            return tokens.ToList();
        }

        private static async Task AssertResultEmployeeSignalsAsync(PromptTemplateService templates, string employee, string templateName)
        {
            string embeddedPrompt = await ResolveTemplateContentAsync(templates, templateName).ConfigureAwait(false);
            PromptFixtureResult fixture = CreatePromptFixture(employee);
            Dictionary<string, string> templateParams = MissionPromptBuilder.BuildTemplateParams(fixture.Mission, fixture.Vessel, fixture.Captain, fixture.Dock);

            string fallbackPrompt = await MissionPromptBuilder.ResolveEmployeePromptAsync(
                DutyResolver.OfName(employee), employee,
                templateParams,
                null).ConfigureAwait(false);
            string launchPrompt = await MissionPromptBuilder.BuildLaunchPromptAsync(
                fixture.Mission,
                fixture.Vessel,
                fixture.Captain,
                fixture.Dock,
                null).ConfigureAwait(false);

            AssertNotContains("[ARMADA:", embeddedPrompt, templateName + " embedded template carries no contract");
            AssertNotContains("[ARMADA:", templateParams["CaptainInstructions"], employee + " captain instructions carry no contract");
            AssertContains("\n" + StageOutputContract.ResultCompleteLine + "\n", fallbackPrompt, employee + " fallback prompt");
            AssertContains(StageOutputContract.ResultCompleteLine, launchPrompt, employee + " launch prompt");
            AssertNotContains("[ARMADA:VERDICT]", fallbackPrompt, employee + " fallback prompt");
            AssertNotContains("[ARMADA:VERDICT]", launchPrompt, employee + " launch prompt");
        }

        private static async Task AssertJudgeSignalsAsync(PromptTemplateService templates)
        {
            string embeddedPrompt = await ResolveTemplateContentAsync(templates, "employee.judge").ConfigureAwait(false);
            PromptFixtureResult fixture = CreatePromptFixture("Judge");
            Dictionary<string, string> templateParams = MissionPromptBuilder.BuildTemplateParams(fixture.Mission, fixture.Vessel, fixture.Captain, fixture.Dock);

            string fallbackPrompt = await MissionPromptBuilder.ResolveEmployeePromptAsync(
                DutyEnum.Judge, "Judge",
                templateParams,
                null).ConfigureAwait(false);
            string launchPrompt = await MissionPromptBuilder.BuildLaunchPromptAsync(
                fixture.Mission,
                fixture.Vessel,
                fixture.Captain,
                fixture.Dock,
                null).ConfigureAwait(false);

            AssertNotContains("[ARMADA:", embeddedPrompt, "judge embedded template carries no contract");
            AssertNotContains("[ARMADA:", templateParams["CaptainInstructions"], "judge captain instructions carry no contract");
            foreach (JudgeVerdictEnum verdict in StageOutputContract.AcceptedVerdicts)
            {
                AssertContains("\n" + StageOutputContract.VerdictLine(verdict) + "\n", fallbackPrompt, "judge fallback " + verdict);
                AssertContains(StageOutputContract.VerdictLine(verdict), launchPrompt, "judge launch prompt " + verdict);
            }

            AssertNotContains("[ARMADA:RESULT]", fallbackPrompt, "judge fallback");
            AssertNotContains("[ARMADA:RESULT]", launchPrompt, "judge launch prompt");
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Action body)
        {
            return new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: caseId,
                displayName: displayName,
                executeAsync: (CancellationToken ct) =>
                {
                    body();
                    return Task.CompletedTask;
                },
                tags: new List<string> { tag });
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
    }
}
