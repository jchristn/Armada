namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Organization;
    using Armada.Core.Settings;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The Operate duty where no other suite covers it: a review does not send operations back to be repeated, and the managers
    /// of engineering are told who does operations work, on a new and on an existing installation.
    /// </summary>
    public sealed class OperateDutySuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.OperateDuty";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("rework_does_not_repeat_operations", "A rejected review sends the work back for rework, but not when an Operate stage between them would run again", TestTags.Negative, ReworkAsync),
                Case("managers_are_told", "The instructions of the managers of engineering name the DevOps Engineer; an untouched stored copy takes the section once, an edited one is kept", TestTags.Positive, TemplatesAsync),
                Case("prompt_rules", "The instructions of the DevOps Engineer hold every rule of the duty", TestTags.Positive, PromptAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Operate duty", cases);
        }

        private static async Task ReworkAsync(DatabaseDriver db, CancellationToken token)
        {
            foreach (DutyEnum between in new[] { DutyEnum.Test, DutyEnum.Operate })
            {
                Voyage voyage = await db.Voyages.CreateAsync(new Voyage("Ship " + between) { Status = VoyageStatusEnum.InProgress }, token);
                Mission build = await StageAsync(db, voyage, DutyEnum.Build, null, token);
                Mission middle = await StageAsync(db, voyage, between, build, token);
                Mission judge = await StageAsync(db, voyage, DutyEnum.Judge, middle, token);
                judge.AgentOutput = "## Affected Case\nFile: src/a.cs:1\nScenario: it fails\n[ARMADA:VERDICT] NEEDS_REVISION";
                await db.Missions.UpdateAsync(judge, token);

                LoggingModule logging = LocalLogging.Create();
                ArmadaSettings settings = new ArmadaSettings();
                StubGitService git = new StubGitService();
                DockService docks = new DockService(logging, db, settings, git);
                MissionService missions = new MissionService(logging, db, settings, docks, new CaptainService(logging, db, settings, git, docks), git: git);
                foreach (bool operatorRestart in new[] { true, false })
                {
                    string? refused = null;
                    int before = (await db.Missions.EnumerateByVoyageAsync(voyage.Id, token)).Count;
                    bool scheduled = await missions.Context.MissionReworkService.TryScheduleReworkAsync(judge, token, reason => refused = reason, operatorRestart: operatorRestart);
                    int added = (await db.Missions.EnumerateByVoyageAsync(voyage.Id, token)).Count - before;
                    if (between == DutyEnum.Operate)
                    {
                        AssertFalse(scheduled, "operations are not repeated");
                        AssertContains(middle.Id, refused ?? "", "the reason names the stage");
                        AssertContains("never started again on its own", refused ?? "");
                        AssertEqual(0, added, "and nothing is created");
                    }
                    else
                    {
                        AssertTrue(scheduled, refused);
                        AssertEqual(3, added, "the rework, the tests and the review");
                        break;
                    }
                }
            }
        }

        private static async Task TemplatesAsync(DatabaseDriver db, CancellationToken token)
        {
            PromptTemplateService service = new PromptTemplateService(db, LocalLogging.Create());
            await service.SeedDefaultsAsync(token);
            foreach (string name in new[] { CompanyStructure.VpEngineeringTemplate, CompanyStructure.EngineeringManagerTemplate })
            {
                PromptTemplate stored = (await db.PromptTemplates.ReadByNameAsync(name, token))!;
                string shipped = stored.Content;
                AssertContains("DevOps Engineer", shipped, name);
                int start = shipped.IndexOf(name == CompanyStructure.VpEngineeringTemplate ? "## Handing Out Operations Work" : "## Operations Work", StringComparison.Ordinal);
                AssertTrue(start > 0, name + " has the section");
                int end = shipped.IndexOf("\n\n", start, StringComparison.Ordinal) + 2;
                string earlier = shipped.Remove(start, end - start);
                // The section on security reviews came with the Security Engineer, after this one.
                int later = earlier.IndexOf("## Security Reviews", StringComparison.Ordinal);
                if (later > 0) earlier = earlier.Remove(later, earlier.IndexOf("\n\n", later, StringComparison.Ordinal) + 2 - later);
                AssertFalse(earlier.Contains("duty Operate", StringComparison.Ordinal), "the earlier text says nothing of it");

                stored.Content = earlier;
                await db.PromptTemplates.UpdateAsync(stored, token);
                await service.SeedDefaultsAsync(token);
                PromptTemplate upgraded = (await db.PromptTemplates.ReadByNameAsync(name, token))!;
                AssertEqual(shipped, upgraded.Content, "an untouched copy of " + name + " upgrades");
                await service.SeedDefaultsAsync(token);
                AssertEqual(upgraded.LastUpdateUtc, (await db.PromptTemplates.ReadByNameAsync(name, token))!.LastUpdateUtc, "once");

                stored.Content = earlier + "\nOur own rule.\n";
                await db.PromptTemplates.UpdateAsync(stored, token);
                await service.SeedDefaultsAsync(token);
                AssertEqual(earlier + "\nOur own rule.\n", (await db.PromptTemplates.ReadByNameAsync(name, token))!.Content, "an edited copy of " + name + " stays");
            }

            AssertNotNull(await db.PromptTemplates.ReadByNameAsync(DutyCatalog.OperateTemplateName, token), "the DevOps Engineer's own instructions are stored");
        }

        private static Task PromptAsync(DatabaseDriver db, CancellationToken token)
        {
            foreach (string rule in new[] { "Run only what the mission asks for", "tag, version, target and environment", "missing or could mean more than one thing", "BLOCKED", "digest and platforms", "Never print", "do not edit it", "exactly what was pushed or deployed and what was not", "Changing no file is a normal result" })
                AssertContains(rule, DutyCatalog.OperatePrompt);
            AssertTrue(DutyCatalog.OperatePrompt.All(c => c < 128), "plain ASCII");
            return Task.CompletedTask;
        }

        private static async Task<Mission> StageAsync(DatabaseDriver db, Voyage voyage, DutyEnum duty, Mission? after, CancellationToken token)
        {
            return await db.Missions.CreateAsync(new Mission(duty + " stage", "Ship it.")
            {
                VoyageId = voyage.Id,
                EmployeeName = DutyCatalog.BuiltInEmployeeName(duty),
                Duty = duty,
                DependsOnMissionId = after?.Id,
                Status = MissionStatusEnum.WorkProduced
            }, token);
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<DatabaseDriver, CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                using TestDatabase database = await TestDatabaseHelper.CreateDatabaseAsync();
                await body(database.Driver, ct);
            }, tags: new List<string> { tag, TestTags.Database });
        }
    }
}
