namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Database.Sqlite;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using Microsoft.Data.Sqlite;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Typed persistence of captain targets (migrations 146 to 149) on every provider the run uses: pipeline stage
    /// targets and their copy onto stage missions, mission target columns, employee captain and login matchers and the
    /// employee strategy, and voyage captain assignment rows with the backfill from the 1.5.0 JSON column (ML-5.2 to ML-5.5).
    /// </summary>
    public sealed class PipelineStageTargetsSuite : IArmadaTestSuite
    {
        private const string _SuiteId = "Services.PipelineStageTargets";

        /// <summary>Build the descriptors.</summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("stage_target_roundtrip", "A pipeline stage target persists, updates and clears with the stage rows", async token =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                Pipeline pipeline = TargetedPipeline(null);
                await db.Driver.Pipelines.CreateAsync(pipeline, token).ConfigureAwait(false);
                Pipeline read = (await db.Driver.Pipelines.ReadAsync(pipeline.Id, token).ConfigureAwait(false))!;
                AssertNull(read.Stages[0].CaptainTarget, "a stage without a target reads as none");
                CaptainTarget judge = read.Stages[1].CaptainTarget!;
                AssertEqual(CaptainTargetKindEnum.Runtime, judge.Kind);
                AssertEqual(AgentRuntimeEnum.Codex, judge.Runtime);
                AssertEqual(CaptainSelectionStrategyEnum.MostRemainingAllowance, judge.Strategy);
                AssertTrue(judge.Strict);

                read.Stages[1].CaptainTarget = new CaptainTarget { Kind = CaptainTargetKindEnum.Login, LoginId = "rlg_judge" };
                await db.Driver.Pipelines.UpdateAsync(read, token).ConfigureAwait(false);
                Pipeline updated = (await db.Driver.Pipelines.ReadAsync(pipeline.Id, token).ConfigureAwait(false))!;
                AssertEqual("rlg_judge", updated.Stages[1].CaptainTarget!.LoginId, "an update replaces the target");
                updated.Stages[1].CaptainTarget = null;
                await db.Driver.Pipelines.UpdateAsync(updated, token).ConfigureAwait(false);
                AssertNull((await db.Driver.Pipelines.ReadAsync(pipeline.Id, token).ConfigureAwait(false))!.Stages[1].CaptainTarget, "clearing removes the row");
                await db.Driver.Pipelines.DeleteAsync(pipeline.Id, token).ConfigureAwait(false);
                AssertNull(await db.Driver.Pipelines.ReadAsync(pipeline.Id, token).ConfigureAwait(false));
            }));

            cases.Add(CaseAsync("voyage_copies_stage_targets_onto_missions", "Voyage creation gives the first stage the dispatch target and later stages their stage target", async token =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                Scope scope = await Scope.CreateAsync(db.Driver).ConfigureAwait(false);
                Pipeline pipeline = TargetedPipeline(scope.Tenant.Id);
                await db.Driver.Pipelines.CreateAsync(pipeline, token).ConfigureAwait(false);
                AuthContext admin = AuthContext.Authenticated(scope.Tenant.Id, scope.Admin.Id, false, true, "Test");
                // A Login target must name a login of the vessel's tenant (ML-5 reference check).
                RuntimeLogin workerLogin = await db.Driver.RuntimeLogins.CreateAsync(new RuntimeLogin
                {
                    Name = "stage-target-worker", Runtime = AgentRuntimeEnum.ClaudeCode, TenantId = scope.Tenant.Id,
                    ConfigDirectory = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "armada-test-logins", "stage-target-" + Guid.NewGuid().ToString("N"))
                }, token).ConfigureAwait(false);
                MissionDescription described = new MissionDescription("targeted", "do the work")
                {
                    RequestedCaptainId = "cpt_ignored",
                    CaptainTarget = new CaptainTarget { Kind = CaptainTargetKindEnum.Login, LoginId = workerLogin.Id, Strategy = CaptainSelectionStrategyEnum.MostRemainingAllowance }
                };
                VoyageCreationRequest request = new VoyageCreationRequest { Title = "Targets", Description = "Objective", VesselId = scope.Vessel.Id, PipelineId = pipeline.Id,
                    Missions = new List<MissionDescription> { described } };
                Voyage voyage = await scope.Admiral.CreateVoyageAsync(admin, request, token).ConfigureAwait(false);
                List<Mission> missions = await db.Driver.Missions.EnumerateByVoyageAsync(voyage.Id, token).ConfigureAwait(false);
                Mission worker = missions.Single(m => m.EmployeeName == "Worker");
                Mission judge = missions.Single(m => m.EmployeeName == "Judge");
                AssertEqual(workerLogin.Id, worker.CaptainTarget!.LoginId, "the dispatch target goes to the first stage");
                AssertEqual(CaptainTargetSourceEnum.Mission, worker.CaptainTargetSource);
                AssertNull(worker.RequestedCaptainId, "the target wins over RequestedCaptainId");
                AssertEqual(AgentRuntimeEnum.Codex, judge.CaptainTarget!.Runtime, "later stages get their stage target");
                AssertEqual(CaptainTargetSourceEnum.Stage, judge.CaptainTargetSource);

                VoyageCreationRequest invalid = new VoyageCreationRequest { Title = "Bad", Description = "Objective", VesselId = scope.Vessel.Id,
                    Missions = new List<MissionDescription> { new MissionDescription("bad", "d") { CaptainTarget = new CaptainTarget { Kind = CaptainTargetKindEnum.Login } } } };
                await AssertThrowsAsync<ArgumentException>(() => scope.Admiral.CreateVoyageAsync(admin, invalid, token)).ConfigureAwait(false);
            }));

            cases.Add(CaseAsync("mission_target_columns_roundtrip", "A mission's target and tiered up-from login persist in typed columns, never in the description", async token =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                Mission mission = new Mission("typed", "plain description")
                {
                    CaptainTarget = new CaptainTarget { Kind = CaptainTargetKindEnum.Runtime, Runtime = AgentRuntimeEnum.ClaudeCode, Model = "opus", Strategy = CaptainSelectionStrategyEnum.MostUsedAllowance, Strict = true },
                    CaptainTargetSource = CaptainTargetSourceEnum.Stage,
                    TieredUpFromLoginId = "rlg_failed"
                };
                await db.Driver.Missions.CreateAsync(mission, token).ConfigureAwait(false);
                Mission read = (await db.Driver.Missions.ReadAsync(mission.Id, token).ConfigureAwait(false))!;
                AssertEqual("plain description", read.Description, "the description is untouched");
                AssertEqual(CaptainTargetKindEnum.Runtime, read.CaptainTarget!.Kind);
                AssertEqual("opus", read.CaptainTarget.Model);
                AssertEqual(CaptainSelectionStrategyEnum.MostUsedAllowance, read.CaptainTarget.Strategy);
                AssertTrue(read.CaptainTarget.Strict);
                AssertEqual(CaptainTargetSourceEnum.Stage, read.CaptainTargetSource);
                AssertEqual("rlg_failed", read.TieredUpFromLoginId);
                read.CaptainTarget = null;
                await db.Driver.Missions.UpdateAsync(read, token).ConfigureAwait(false);
                Mission cleared = (await db.Driver.Missions.ReadAsync(mission.Id, token).ConfigureAwait(false))!;
                AssertNull(cleared.CaptainTarget, "an update clears the target");
                AssertNull(cleared.CaptainTargetSource);
                Mission legacy = await db.Driver.Missions.CreateAsync(new Mission("legacy"), token).ConfigureAwait(false);
                AssertNull((await db.Driver.Missions.ReadAsync(legacy.Id, token).ConfigureAwait(false))!.CaptainTarget, "a mission without a target reads as 1.5.0");
            }));

            cases.Add(CaseAsync("employee_login_matchers_roundtrip", "Employee captain and login matchers, ladder rungs and the selection strategy persist", async token =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                Employee employee = new Employee("LoginRole", "employee.worker") { SelectionStrategy = CaptainSelectionStrategyEnum.MostRemainingAllowance };
                employee.CaptainPriorities.Add(new EmployeeCaptainPriority { LoginId = "rlg_a" });
                employee.CaptainPriorities.Add(new EmployeeCaptainPriority { CaptainId = "cpt_b", Runtime = AgentRuntimeEnum.ClaudeCode });
                employee.Ladder.Add(new EmployeeCaptainPriority { LoginId = "rlg_strong", MinimumTier = CaptainTierEnum.Premium });
                await db.Driver.Employees.CreateAsync(employee, token).ConfigureAwait(false);
                Employee read = (await db.Driver.Employees.ReadAsync(employee.Id, token).ConfigureAwait(false))!;
                AssertEqual(CaptainSelectionStrategyEnum.MostRemainingAllowance, read.SelectionStrategy);
                AssertEqual("rlg_a", read.CaptainPriorities[0].LoginId);
                AssertEqual("cpt_b", read.CaptainPriorities[1].CaptainId);
                AssertEqual(AgentRuntimeEnum.ClaudeCode, read.CaptainPriorities[1].Runtime);
                AssertEqual("rlg_strong", read.Ladder[0].LoginId);
                read.SelectionStrategy = null;
                read.CaptainPriorities[0].LoginId = "rlg_c";
                await db.Driver.Employees.UpdateAsync(read, token).ConfigureAwait(false);
                Employee updated = (await db.Driver.Employees.ReadAsync(employee.Id, token).ConfigureAwait(false))!;
                AssertNull(updated.SelectionStrategy, "null keeps the server setting");
                AssertEqual("rlg_c", updated.CaptainPriorities[0].LoginId);
                Employee legacy = await db.Driver.Employees.CreateAsync(new Employee("LegacyRole", "employee.worker"), token).ConfigureAwait(false);
                AssertNull((await db.Driver.Employees.ReadAsync(legacy.Id, token).ConfigureAwait(false))!.SelectionStrategy);
            }));

            cases.Add(CaseAsync("voyage_assignment_rows_and_backfill", "Voyage assignments are rows; migration 149 makes rows from the JSON column of a 1.5.0 voyage", async token =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                Voyage voyage = new Voyage("rows");
                voyage.CaptainAssignments.Add(new CaptainAssignmentOverride { EmployeeName = "Worker", Runtime = AgentRuntimeEnum.ClaudeCode, Model = "opus", Strategy = CaptainSelectionStrategyEnum.MostRemainingAllowance });
                voyage.CaptainAssignments.Add(new CaptainAssignmentOverride { EmployeeName = "Judge", LoginId = "rlg_judge", StrictCaptain = true, FallbackTier = CaptainTierEnum.Premium, PromptVariant = PromptVariantEnum.Lean });
                await db.Driver.Voyages.CreateAsync(voyage, token).ConfigureAwait(false);
                List<CaptainAssignmentOverride> rows = await db.Driver.Voyages.ReadCaptainAssignmentsAsync(voyage.Id, token).ConfigureAwait(false);
                AssertEqual(2, rows.Count);
                AssertEqual(AgentRuntimeEnum.ClaudeCode, rows[0].Runtime);
                AssertEqual("opus", rows[0].Model);
                AssertEqual(CaptainSelectionStrategyEnum.MostRemainingAllowance, rows[0].Strategy);
                AssertEqual("rlg_judge", rows[1].LoginId);
                AssertTrue(rows[1].StrictCaptain);
                AssertEqual(CaptainTierEnum.Premium, rows[1].FallbackTier);
                AssertEqual(PromptVariantEnum.Lean, rows[1].PromptVariant);

                MissionService missions = new MissionService(Logging(), db.Driver, new ArmadaSettings(), new DockService(Logging(), db.Driver, new ArmadaSettings(), new StubGitService()),
                    new CaptainService(Logging(), db.Driver, new ArmadaSettings(), new StubGitService(), new DockService(Logging(), db.Driver, new ArmadaSettings(), new StubGitService())));
                AssertEqual("rlg_judge", (await missions.Context.MissionCaptainRouter.ReadVoyageCaptainOverridesAsync(voyage.Id, token).ConfigureAwait(false))[1].LoginId, "routing reads the rows");
                Voyage legacy = await db.Driver.Voyages.CreateAsync(new Voyage("legacy"), token).ConfigureAwait(false);

                if (db.Driver is SqliteDatabaseDriver)
                {
                    using SqliteConnection connection = new SqliteConnection(db.ConnectionString);
                    await connection.OpenAsync(token).ConfigureAwait(false);

                    // 2.0 drops the column; the backfill of 1.6 runs against a database that still has it.
                    using (SqliteCommand column = connection.CreateCommand())
                    {
                        column.CommandText = "ALTER TABLE voyages ADD COLUMN captain_overrides_json TEXT;";
                        await column.ExecuteNonQueryAsync(token).ConfigureAwait(false);
                    }
                    using (SqliteCommand old = connection.CreateCommand())
                    {
                        old.CommandText = "UPDATE voyages SET captain_overrides_json = @json WHERE id = @id;";
                        old.Parameters.AddWithValue("@json", "[{\"Persona\":\"Worker\",\"CaptainId\":\"cpt_old\",\"FallbackTier\":\"Standard\",\"StrictCaptain\":true},{\"Persona\":\"*\",\"CaptainId\":null}]");
                        old.Parameters.AddWithValue("@id", legacy.Id);
                        await old.ExecuteNonQueryAsync(token).ConfigureAwait(false);
                    }
                    // The backfill writes the column name of 1.6; migration 164 renames it later.
                    using SqliteCommand backfill = connection.CreateCommand();
                    backfill.CommandText = "ALTER TABLE voyage_captain_assignments RENAME COLUMN employee_name TO persona;"
                        + VoyageCaptainAssignmentsSchema.Migration(DatabaseTypeEnum.Sqlite).Statements[1]
                        + "ALTER TABLE voyage_captain_assignments RENAME COLUMN persona TO employee_name;";
                    await backfill.ExecuteNonQueryAsync(token).ConfigureAwait(false);
                    List<CaptainAssignmentOverride> backfilled = await db.Driver.Voyages.ReadCaptainAssignmentsAsync(legacy.Id, token).ConfigureAwait(false);
                    AssertEqual(2, backfilled.Count, "migration 149 backfills the JSON rows");
                    AssertEqual("cpt_old", backfilled[0].CaptainId);
                    AssertEqual(CaptainTierEnum.Standard, backfilled[0].FallbackTier);
                    AssertTrue(backfilled[0].StrictCaptain);
                    AssertEqual("*", backfilled[1].EmployeeName);
                    AssertEqual(2, (await db.Driver.Voyages.ReadCaptainAssignmentsAsync(voyage.Id, token).ConfigureAwait(false)).Count, "voyages that have rows are left alone");
                }
            }));

            return new TestSuiteDescriptor(_SuiteId, "Pipeline stage targets and typed target persistence", cases);
        }

        private static Pipeline TargetedPipeline(string? tenantId)
        {
            Pipeline pipeline = new Pipeline("Targeted " + Guid.NewGuid().ToString("N").Substring(0, 8)) { TenantId = tenantId };
            pipeline.Stages.Add(new PipelineStage(1, "Worker"));
            pipeline.Stages.Add(new PipelineStage(2, "Judge")
            {
                CaptainTarget = new CaptainTarget { Kind = CaptainTargetKindEnum.Runtime, Runtime = AgentRuntimeEnum.Codex, Strategy = CaptainSelectionStrategyEnum.MostRemainingAllowance, Strict = true }
            });
            return pipeline;
        }

        private static LoggingModule Logging()
        {
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            return logging;
        }

        private static TestCaseDescriptor CaseAsync(string id, string name, Func<CancellationToken, Task> body)
            => new TestCaseDescriptor(_SuiteId, id, name, body);

        private sealed class Scope
        {
            public AdmiralService Admiral = null!;
            public TenantMetadata Tenant = null!;
            public UserMaster Admin = null!;
            public Vessel Vessel = null!;

            public static async Task<Scope> CreateAsync(DatabaseDriver db)
            {
                LoggingModule logging = Logging();
                ArmadaSettings settings = new ArmadaSettings();
                StubGitService git = new StubGitService();
                IDockService docks = new DockService(logging, db, settings, git);
                ICaptainService captains = new CaptainService(logging, db, settings, git, docks);
                IMissionService missions = new MissionService(logging, db, settings, docks, captains);
                Scope scope = new Scope();
                scope.Admiral = new AdmiralService(logging, db, settings, captains, missions, new VoyageService(logging, db), docks);
                scope.Tenant = await db.Tenants.CreateAsync(new TenantMetadata("Stage targets " + Guid.NewGuid().ToString("N").Substring(0, 8))).ConfigureAwait(false);
                scope.Admin = await db.Users.CreateAsync(new UserMaster(scope.Tenant.Id, "admin-" + Guid.NewGuid().ToString("N").Substring(0, 8) + "@example.com", "fixture-pass")).ConfigureAwait(false);
                Vessel vessel = new Vessel("targets-" + Guid.NewGuid().ToString("N").Substring(0, 8), "https://example.invalid/targets.git");
                vessel.TenantId = scope.Tenant.Id;
                vessel.UserId = scope.Admin.Id;
                scope.Vessel = await db.Vessels.CreateAsync(vessel).ConfigureAwait(false);
                return scope;
            }
        }
    }
}
