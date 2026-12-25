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
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Descriptors for built-in employee and pipeline seeding via <see cref="PipelineSeedService"/>:
    /// creating new built-in employees and the expanded FullPipeline, upgrading the legacy built-in
    /// FullPipeline order in place, and renaming the legacy built-in TestEngineer employee to its
    /// canonical name. Each case builds a fresh SQLite store.
    /// </summary>
    public sealed class PipelineSeedServiceSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.PipelineSeedService";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the Employee Seed Service suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("seed_async_creates_new_built_in_employees_and_expanded_full_pipeline", "SeedAsync creates new built-in employees and expanded FullPipeline", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    LoggingModule logging = CreateLogging();
                    PipelineSeedService service = new PipelineSeedService(testDb.Driver, logging);

                    await service.SeedAsync().ConfigureAwait(false);
                    await new EmployeeSeedService(testDb.Driver, new EmployeeService(testDb.Driver, new OrganizationTreeService(testDb.Driver)), logging).SeedAsync().ConfigureAwait(false);

                    Employee? productManager = await testDb.Driver.Employees.ReadByNameAsync("Product Manager").ConfigureAwait(false);
                    Employee? usabilityEngineer = await testDb.Driver.Employees.ReadByNameAsync(BuiltInEmployeeNames.UxDesigner).ConfigureAwait(false);
                    AssertNotNull(productManager, "Product Manager employee should be seeded");
                    AssertNotNull(usabilityEngineer, "Usability Engineer employee should be seeded");
                    AssertEqual("employee.product_manager", productManager!.PromptTemplateName, "Product Manager prompt template");
                    AssertEqual("employee.usability_engineer", usabilityEngineer!.PromptTemplateName, "Usability Engineer prompt template");
                    Employee? testEngineer = await testDb.Driver.Employees.ReadByNameAsync(BuiltInEmployeeNames.QaEngineer).ConfigureAwait(false);
                    AssertNotNull(testEngineer, "Test Engineer employee should be seeded");
                    Employee? linter = await testDb.Driver.Employees.ReadByNameAsync(BuiltInEmployeeNames.CodeQualityEngineer).ConfigureAwait(false);
                    AssertNotNull(linter, "Linter employee should be seeded");
                    AssertTrue(linter!.IsBuiltIn, "Linter should be a built-in employee");
                    AssertEqual("employee.linter", linter.PromptTemplateName, "Linter prompt template");

                    Pipeline? fullPipeline = await testDb.Driver.Pipelines.ReadByNameAsync("FullPipeline").ConfigureAwait(false);
                    AssertNotNull(fullPipeline, "FullPipeline should be seeded");
                    string seededOrder = String.Join(" | ", fullPipeline!.Stages.OrderBy(s => s.Order).Select(s => s.EmployeeName));
                    AssertEqual(
                        "Product Manager | Architect | Worker | Usability Engineer | Test Engineer | Linter | Judge | Recorder",
                        seededOrder,
                        "FullPipeline employee order");
                }
            }));

            cases.Add(CaseAsync("seed_async_upgrades_the_legacy_built_in_full_pipeline_order", "SeedAsync upgrades the legacy built-in FullPipeline order", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    LoggingModule logging = CreateLogging();

                    Pipeline legacy = new Pipeline("FullPipeline");
                    legacy.TenantId = Armada.Core.Constants.DefaultTenantId;
                    legacy.Description = "Architect then Worker then TestEngineer then Judge.";
                    legacy.IsBuiltIn = true;
                    legacy.Stages = new List<PipelineStage>
                    {
                        new PipelineStage(1, "Architect") { PipelineId = legacy.Id, RequiresReview = true },
                        new PipelineStage(2, "Worker") { PipelineId = legacy.Id, RequiresReview = true },
                        new PipelineStage(3, LegacyPersonaDuties.LegacyTestEngineer) { PipelineId = legacy.Id, RequiresReview = true },
                        new PipelineStage(4, "Judge") { PipelineId = legacy.Id, RequiresReview = true, ReviewDenyAction = ReviewDenyActionEnum.FailPipeline }
                    };

                    await testDb.Driver.Pipelines.CreateAsync(legacy).ConfigureAwait(false);

                    PipelineSeedService service = new PipelineSeedService(testDb.Driver, logging);
                    await service.SeedAsync().ConfigureAwait(false);

                    Pipeline? upgraded = await testDb.Driver.Pipelines.ReadByNameAsync("FullPipeline").ConfigureAwait(false);
                    AssertNotNull(upgraded, "FullPipeline should still exist");
                    string upgradedOrder = String.Join(" | ", upgraded!.Stages.OrderBy(s => s.Order).Select(s => s.EmployeeName));
                    AssertEqual(
                        "Product Manager | Architect | Worker | Usability Engineer | Test Engineer | Linter | Judge | Recorder",
                        upgradedOrder,
                        "Legacy FullPipeline should be upgraded in place");
                }
            }));

            cases.Add(CaseAsync("seed_async_refreshes_the_evaluation_pipeline_text", "SeedAsync gives an upgraded ModelEvaluation pipeline today's description", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    PipelineSeedService service = new PipelineSeedService(testDb.Driver, CreateLogging());
                    await service.SeedAsync().ConfigureAwait(false);
                    Pipeline stored = (await testDb.Driver.Pipelines.ReadByNameAsync(BatteryFixtureService.PipelineName).ConfigureAwait(false))!;
                    string? current = stored.Description;
                    stored.Description = "Model evaluations: one stage whose persona each battery task sets.";
                    await testDb.Driver.Pipelines.UpdateAsync(stored).ConfigureAwait(false);

                    await service.SeedAsync().ConfigureAwait(false);

                    Pipeline refreshed = (await testDb.Driver.Pipelines.ReadByNameAsync(BatteryFixtureService.PipelineName).ConfigureAwait(false))!;
                    AssertEqual(current, refreshed.Description, "the text of 1.x is replaced");
                    AssertEqual(stored.Stages.Count, refreshed.Stages.Count, "its stages stay");
                }
            }));

            cases.Add(CaseAsync("seed_async_replaces_old_seeded_pipeline_text_and_keeps_edits", "SeedAsync replaces a built-in pipeline's 1.x seeded description and keeps one a person edited", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    PipelineSeedService service = new PipelineSeedService(testDb.Driver, CreateLogging());
                    await service.SeedAsync().ConfigureAwait(false);

                    Pipeline tested = (await testDb.Driver.Pipelines.ReadByNameAsync("Tested").ConfigureAwait(false))!;
                    AssertEqual("Build, then Test, then Judge.", tested.Description, "a fresh server seeds the 2.0 text");
                    int stageCount = tested.Stages.Count;
                    tested.Description = "Worker then Test Engineer then Judge.";
                    await testDb.Driver.Pipelines.UpdateAsync(tested).ConfigureAwait(false);

                    Pipeline reviewed = (await testDb.Driver.Pipelines.ReadByNameAsync("Reviewed").ConfigureAwait(false))!;
                    reviewed.Description = "Worker then Judge review, our way.";
                    await testDb.Driver.Pipelines.UpdateAsync(reviewed).ConfigureAwait(false);

                    await service.SeedAsync().ConfigureAwait(false);

                    Pipeline testedAfter = (await testDb.Driver.Pipelines.ReadByNameAsync("Tested").ConfigureAwait(false))!;
                    AssertEqual("Build, then Test, then Judge.", testedAfter.Description, "the exact old seeded text is replaced");
                    AssertEqual(stageCount, testedAfter.Stages.Count, "its stages stay");
                    Pipeline reviewedAfter = (await testDb.Driver.Pipelines.ReadByNameAsync("Reviewed").ConfigureAwait(false))!;
                    AssertEqual("Worker then Judge review, our way.", reviewedAfter.Description, "an edited description is kept");
                }
            }));

            return new TestSuiteDescriptor(
                suiteId: SuiteId,
                displayName: "Employee Seed Service",
                cases: cases);
        }

        #endregion

        #region Private-Methods

        private static LoggingModule CreateLogging()
        {
            LoggingModule logging = LocalLogging.Create();
            return logging;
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
