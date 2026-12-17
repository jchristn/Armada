namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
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
    /// Descriptors for the tier-up ladder (RS-5.6): a work stage moves to the next rung of its employee's ladder, skips
    /// rungs with no eligible captain, stops at the top, takes at most MaxTierUps hops, tiers up standalone missions,
    /// and never tiers up planning or review stages.
    /// </summary>
    public sealed class LadderSuite : IArmadaTestSuite
    {
        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the tier-up ladder suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("ladder_moves_up_one_rung", "Qwen3.8 tiers up to GPT-6.1, GPT-6.1 to Opus, and Opus at the top does not tier up", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                await CreateLadderEmployeeAsync(testDb).ConfigureAwait(false);
                Captain qwen = await CreateCaptainAsync(testDb, "qwen", "qwen3.8").ConfigureAwait(false);
                Captain gpt = await CreateCaptainAsync(testDb, "gpt", "gpt-6.1").ConfigureAwait(false);
                Captain opus = await CreateCaptainAsync(testDb, "opus", "claude-opus-5-5").ConfigureAwait(false);
                Mission mission = new Mission("Build", "Build it") { EmployeeName = "Worker" };

                TierUpChoice? first = await CaptainTierUpSelector.ChooseAsync(testDb.Driver, mission, qwen.Id, new List<Mission>()).ConfigureAwait(false);
                AssertEqual(gpt.Id, first!.Captain.Id);
                AssertEqual(1, first.Rung);
                AssertEqual("tier-up ladder rung 2 of 3", first.Describe());
                TierUpChoice? second = await CaptainTierUpSelector.ChooseAsync(testDb.Driver, mission, gpt.Id, new List<Mission>()).ConfigureAwait(false);
                AssertEqual(opus.Id, second!.Captain.Id);
                AssertNull(await CaptainTierUpSelector.ChooseAsync(testDb.Driver, mission, opus.Id, new List<Mission>()).ConfigureAwait(false), "the top rung has nowhere to go");
            }));

            cases.Add(CaseAsync("ladder_skips_rung_without_eligible_captain", "A rung whose captains are quarantined is skipped, and an idle captain is preferred over a busy one on a rung", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                await CreateLadderEmployeeAsync(testDb).ConfigureAwait(false);
                Captain qwen = await CreateCaptainAsync(testDb, "qwen", "qwen3.8").ConfigureAwait(false);
                Captain gpt = await CreateCaptainAsync(testDb, "gpt", "gpt-6.1", CaptainStateEnum.Quarantined).ConfigureAwait(false);
                Captain busyOpus = await CreateCaptainAsync(testDb, "opus-a", "claude-opus-5-5", CaptainStateEnum.Working).ConfigureAwait(false);
                Captain idleOpus = await CreateCaptainAsync(testDb, "opus-b", "claude-opus-5-5").ConfigureAwait(false);
                Mission mission = new Mission("Build", "Build it") { EmployeeName = "Worker" };
                TierUpChoice? choice = await CaptainTierUpSelector.ChooseAsync(testDb.Driver, mission, qwen.Id, new List<Mission>()).ConfigureAwait(false);
                AssertEqual(idleOpus.Id, choice!.Captain.Id, "the quarantined GPT rung is skipped and the idle Opus wins");
                AssertEqual(2, choice.Rung);
                AssertNotEqual(gpt.Id, choice.Captain.Id);
                AssertNotEqual(busyOpus.Id, choice.Captain.Id);
            }));

            cases.Add(CaseAsync("captain_off_the_ladder_starts_at_rung_one", "A failed captain that matches no rung tiers up to the first rung", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                await CreateLadderEmployeeAsync(testDb).ConfigureAwait(false);
                Captain other = await CreateCaptainAsync(testDb, "other", "some-local-model").ConfigureAwait(false);
                Captain qwen = await CreateCaptainAsync(testDb, "qwen", "qwen3.8").ConfigureAwait(false);
                TierUpChoice? choice = await CaptainTierUpSelector.ChooseAsync(testDb.Driver, new Mission("Build", "Build it") { EmployeeName = "Worker" }, other.Id, new List<Mission>()).ConfigureAwait(false);
                AssertEqual(qwen.Id, choice!.Captain.Id);
                AssertEqual(0, choice.Rung);
            }));

            cases.Add(CaseAsync("choose_tier_up_guards", "Standalone missions tier up; planning and review stages, spent hops and MaxTierUps 0 do not", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                ArmadaSettings settings = new ArmadaSettings();
                MissionService missions = CreateMissionService(testDb, settings);
                await CreateLadderEmployeeAsync(testDb).ConfigureAwait(false);
                Captain qwen = await CreateCaptainAsync(testDb, "qwen", "qwen3.8").ConfigureAwait(false);
                Captain gpt = await CreateCaptainAsync(testDb, "gpt", "gpt-6.1").ConfigureAwait(false);

                Mission standalone = new Mission("Build", "Build it") { EmployeeName = "Worker" };
                AssertEqual(gpt.Id, (await missions.ChooseTierUpAsync(standalone, qwen.Id).ConfigureAwait(false))!.Captain.Id, "a mission with no voyage tiers up");
                standalone.TierUpCount = 2;
                AssertNull(await missions.ChooseTierUpAsync(standalone, qwen.Id).ConfigureAwait(false), "two hops spent with MaxTierUps 2");
                standalone.TierUpCount = 0;
                settings.MaxTierUps = 0;
                AssertNull(await missions.ChooseTierUpAsync(standalone, qwen.Id).ConfigureAwait(false), "MaxTierUps 0 turns tier-up off");
                settings.MaxTierUps = 2;
                foreach (string employee in new[] { LegacyPersonaDuties.Judge, LegacyPersonaDuties.Architect, LegacyPersonaDuties.ProductManager, LegacyPersonaDuties.Recorder })
                    AssertNull(await missions.ChooseTierUpAsync(new Mission("Stage", "x") { EmployeeName = employee }, qwen.Id).ConfigureAwait(false), employee + " is not tiered up");
            }));

            cases.Add(CaseAsync("apply_tier_up_pins_and_records", "Tier-up returns the mission to Pending pinned to the chosen captain, counts the hop and records where it came from", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                MissionService missions = CreateMissionService(testDb, new ArmadaSettings());
                await CreateLadderEmployeeAsync(testDb).ConfigureAwait(false);
                Captain qwen = await CreateCaptainAsync(testDb, "qwen", "qwen3.8").ConfigureAwait(false);
                Captain gpt = await CreateCaptainAsync(testDb, "gpt", "gpt-6.1").ConfigureAwait(false);
                string output = new string('x', 3000) + "\nusing key sk-ant-abcdefghijklmnopqrstuv\nerror: tool call could not be parsed";
                Mission mission = await testDb.Driver.Missions.CreateAsync(new Mission("Build", "Build it") { EmployeeName = "Worker", Status = MissionStatusEnum.InProgress, CaptainId = qwen.Id, BranchName = "armada/b", AgentOutput = output }).ConfigureAwait(false);
                TierUpChoice choice = (await missions.ChooseTierUpAsync(mission, qwen.Id).ConfigureAwait(false))!;
                TierUpMemory memory = new TierUpMemory("exhausted resumes", BlackBoxStepEnum.InvalidOutput) { RuntimeFailureKind = RuntimeFailureKindEnum.TaskFailure, ExitCode = 1 };
                AssertTrue(await missions.ApplyTierUpAsync(mission, qwen, choice, memory).ConfigureAwait(false));
                AssertEqual(MissionFailureKindEnum.InvalidOutput, memory.FailureKind, "the mission kind comes from the runtime kind");
                AssertEqual("qwen3.8", memory.FromModel);
                Mission stored = (await testDb.Driver.Missions.ReadAsync(mission.Id).ConfigureAwait(false))!;
                AssertEqual(MissionStatusEnum.Pending, stored.Status);
                AssertEqual(gpt.Id, stored.RequestedCaptainId);
                AssertNull(stored.CaptainId);
                AssertEqual(1, stored.TierUpCount);
                AssertEqual(qwen.Id, stored.TieredUpFromCaptainId);
                AssertEqual("qwen3.8", stored.TieredUpFromModel);
                AssertEqual("armada/b", stored.BranchName, "the work continues on the same branch");
                string note = MissionNotes.Get(stored, MissionNoteKindEnum.TierUp)!;
                AssertContains("## Tiered up to gpt", MissionNotes.EffectiveDescription(stored));
                AssertContains("qwen (qwen3.8) could not finish this mission (exhausted resumes)", note);
                AssertContains("- Failure kind: InvalidOutput, runtime TaskFailure, exit 1", note);
                AssertContains("error: tool call could not be parsed", note, "the output tail reaches the next captain");
                AssertFalse(note.Contains("sk-ant-abcdefghijklmnopqrstuv"), "the output tail is redacted");
                AssertTrue(memory.OutputTail!.Length <= TierUpMemoryRenderer.MaxOutputTailChars, "the output tail is bounded");
                AssertNull(stored.AgentOutput, "the previous attempt's output does not leak into the tiered-up attempt");
            }));

            cases.Add(Case("tier_up_memory_renders_hint_and_files", "The tier-up note names the black box rule hint and the changed files, and leaves out what is unknown", TestTags.Positive, () =>
            {
                TierUpMemory memory = new TierUpMemory("it repeatedly completed with no changes", BlackBoxStepEnum.NoOp, MissionFailureKindEnum.NoOp) { FromCaptainName = "qwen" };
                TierUpMemoryRenderer.ApplyHint(memory);
                AssertNotNull(memory.Hint, "a no-op has a specific black box rule");
                AssertFalse(memory.HintRuleId!.StartsWith("BBX-UNKNOWN", StringComparison.Ordinal), "the catch-all rule is not a hint");
                memory.ChangedFiles = new List<string>();
                for (int i = 0; i < 30; i++) memory.ChangedFiles.Add("src/F" + i + ".cs");
                string note = TierUpMemoryRenderer.Render(memory, "opus");
                AssertContains("- Likely cause: ", note);
                AssertContains("(" + memory.HintRuleId + ")", note);
                AssertContains("- Changed files (30): src/F0.cs", note);
                AssertContains("and 5 more", note);
                AssertFalse(note.Contains("```text"), "no output section without output");
                AssertFalse(note.Contains("\u2014"), "no em-dashes");

                TierUpMemory bare = new TierUpMemory("stopped", BlackBoxStepEnum.Unknown);
                string bareNote = TierUpMemoryRenderer.Render(bare, "opus");
                AssertFalse(bareNote.Contains("### What the previous attempt left"), "nothing known, no memory section");
                AssertContains("The previous captain could not finish this mission (stopped).", bareNote);
            }));

            cases.Add(Case("ladder_entries_validated", "A ladder rung needs at least one matching field and is named in the error", TestTags.Negative, () =>
            {
                Employee employee = new Employee("Worker", "employee.worker");
                employee.Ladder = new List<EmployeeCaptainPriority> { new EmployeeCaptainPriority { Model = "qwen3.8" }, new EmployeeCaptainPriority() };
                AssertEqual("Ladder[1] requires at least one matching field", EmployeeCaptainPrioritySelector.Validate(employee));
                employee.Ladder = new List<EmployeeCaptainPriority> { new EmployeeCaptainPriority { Endpoint = "x" } };
                AssertEqual("Ladder[0].Endpoint requires Runtime Mux or ApiEndpoint", EmployeeCaptainPrioritySelector.Validate(employee));
                employee.Ladder = null!;
                AssertEqual(0, employee.Ladder.Count, "null becomes an empty ladder");
                AssertNull(EmployeeCaptainPrioritySelector.Validate(employee));
            }));

            return new TestSuiteDescriptor(
                suiteId: _SuiteId,
                displayName: "Tier-up Ladder",
                cases: cases);
        }

        #endregion

        #region Private-Methods

        private const string _SuiteId = "Services.Ladder";

        private static async Task CreateLadderEmployeeAsync(TestDatabase testDb)
        {
            Employee worker = new Employee("Worker", "employee.worker");
            worker.Ladder = new List<EmployeeCaptainPriority>
            {
                new EmployeeCaptainPriority { Model = "qwen3.8" },
                new EmployeeCaptainPriority { Model = "gpt-6.1" },
                new EmployeeCaptainPriority { Model = "claude-opus-5-5" }
            };
            await testDb.Driver.Employees.CreateAsync(worker).ConfigureAwait(false);
        }

        private static async Task<Captain> CreateCaptainAsync(TestDatabase testDb, string name, string model, CaptainStateEnum state = CaptainStateEnum.Idle)
        {
            Captain captain = new Captain(name, AgentRuntimeEnum.ClaudeCode);
            captain.Model = model;
            captain.State = state;
            if (state == CaptainStateEnum.Quarantined) captain.QuarantineUntilUtc = DateTime.UtcNow.AddHours(1);
            return await CaptainAssignmentFixture.CreateAsync(testDb.Driver, captain).ConfigureAwait(false);
        }

        private static MissionService CreateMissionService(TestDatabase testDb, ArmadaSettings settings)
        {
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            settings.DocksDirectory = Path.Combine(Path.GetTempPath(), "armada_ladder_docks_" + Guid.NewGuid().ToString("N"));
            settings.ReposDirectory = Path.Combine(Path.GetTempPath(), "armada_ladder_repos_" + Guid.NewGuid().ToString("N"));
            StubGitService git = new StubGitService();
            IDockService docks = new DockService(logging, testDb.Driver, settings, git);
            ICaptainService captains = new CaptainService(logging, testDb.Driver, settings, git, docks);
            return new MissionService(logging, testDb.Driver, settings, docks, captains, git: git);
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
                suiteId: _SuiteId,
                caseId: caseId,
                displayName: displayName,
                executeAsync: (CancellationToken ct) => body(),
                tags: new List<string> { tag });
        }

        #endregion
    }
}
