namespace Test.Shared.Suites.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Database.Sqlite;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Npgsql;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Migrations 290 to 295 (AG-8.16 to AG-8.21): a database at schema 289 upgrades with its vessels and authorities
    /// unchanged, and every new record round-trips on both providers, inside its tenant.
    /// </summary>
    public sealed class PublishingDatabaseSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Database.Publishing";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Dependencies, propagations, posts, workflows and toolchains (migrations 290 to 295)", new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(SuiteId, "upgrade_from_289", "Upgrading from schema 289 leaves a vessel published by the agent and an authority without new permissions", UpgradeAsync, tags: new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "round_trip", "Every field of a post, a workflow, a toolchain and a propagation round-trips", RoundTripAsync, tags: new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "dependencies", "A vessel's packages and dependencies are replaced as a whole", DependenciesAsync, tags: new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "tenant_scoped", "Lists and reads stay inside their tenant, and one release has one propagation and one workflow", TenantAsync, tags: new List<string> { TestTags.Negative })
            });
        }

        private static async Task UpgradeAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase isolated = await IsolatedTestDatabase.CreateAsync("publish290", token: ct);
            LoggingModule log = new LoggingModule();
            log.Settings.EnableConsole = false;
            using DatabaseDriver db = DatabaseDriverFactory.Create(isolated.Settings, log);
            string provider = isolated.Type.ToString();
            using (DbConnection connection = Connection(isolated))
            {
                await connection.OpenAsync(ct);
                using IDisposable? lease = isolated.Type == DatabaseTypeEnum.Sqlite ? await SqliteWriteGate.ForConnectionString(isolated.ConnectionString).EnterAsync(ct) : null;
                string ddl = isolated.Type == DatabaseTypeEnum.Sqlite
                    ? "CREATE TABLE IF NOT EXISTS schema_migrations(version INTEGER NOT NULL PRIMARY KEY,description TEXT NOT NULL,applied_utc TEXT NOT NULL);"
                    : "CREATE TABLE IF NOT EXISTS schema_migrations(version INTEGER NOT NULL PRIMARY KEY,description TEXT NOT NULL,applied_utc TIMESTAMP NOT NULL);";
                await ExecuteAsync(connection, ddl, ct);
                foreach (SchemaMigration migration in db.GetMigrationsForVerification().Where(m => m.Version < 290))
                {
                    using DbTransaction tx = await connection.BeginTransactionAsync(ct);
                    await db.ApplyMigrationAsync(connection, tx, migration, ct);
                    using DbCommand record = connection.CreateCommand();
                    record.Transaction = tx;
                    record.CommandText = "INSERT INTO schema_migrations(version,description,applied_utc) VALUES(@version,@description,@utc);";
                    AddParameter(record, "@version", migration.Version);
                    AddParameter(record, "@description", migration.Description);
                    AddParameter(record, "@utc", isolated.Type == DatabaseTypeEnum.Sqlite ? DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture) : DateTime.UtcNow);
                    await record.ExecuteNonQueryAsync(ct);
                    await tx.CommitAsync(ct);
                }

                string at = "'2026-11-01T00:00:00Z'";
                await ExecuteAsync(connection, "INSERT INTO vessels(id,name,repo_url,created_utc,last_update_utc) VALUES('vsl_legacy','legacy','https://example.invalid/repo'," + at + "," + at + ");", ct);
                await ExecuteAsync(connection, "INSERT INTO employee_authority_items(id,tenant_id,employee_id,kind,created_utc) VALUES('aui_legacy','default','emp_legacy','" + AuthorityKindEnum.Dispatch + "'," + at + ");", ct);
            }

            await db.InitializeAsync(ct);
            AssertTrue(await db.GetSchemaVersionAsync(ct) >= 295, provider + " reaches migration 295");
            Vessel legacy = (await db.Vessels.ReadAsync("vsl_legacy", ct))!;
            AssertEqual("legacy Agent", legacy.Name + " " + legacy.ReleasePublisher, provider);
            AssertNull(legacy.ReleaseWorkflow);
            AssertNull(legacy.ReleaseTagPattern);
            AuthorityItem item = (await db.AuthorityItems.EnumerateHeldAsync("default", "emp_legacy", ct)).Single();
            AssertFalse(item.AfterUntrusted, provider + " nothing may post after untrusted content");
            AssertNull(item.RatePerHour);
        }

        private static async Task RoundTripAsync(CancellationToken ct)
        {
            using TestDatabase fixture = await TestDatabaseHelper.CreateDatabaseAsync();
            DatabaseDriver db = fixture.Driver;
            DateTime at = new DateTime(2026, 12, 2, 9, 0, 0, DateTimeKind.Utc);
            string tenant = Constants.DefaultTenantId;
            OutwardPost post = new OutwardPost
            {
                TenantId = tenant, Kind = OutwardPostKindEnum.ReleaseNotes, Channel = "github:a/b/releases", Target = "v1", VesselId = "vsl_a", ReleaseId = "rel_a", Text = "text", TextHash = "ab", Redacted = true,
                EmployeeId = "emp_a", EmployeeName = "Ann", RevisionId = "rev_a", ExecutiveId = "emp_b", UserId = "usr_a", MissionId = "msn_a", ConversationId = "cnv_a", LineageId = "lin_a", AfterUntrusted = true, CreatedUtc = at
            };
            await db.OutwardPosts.CreateAsync(post, ct);
            post.State = OutwardPostStateEnum.Posted;
            post.Url = "https://example.invalid/1";
            post.Message = "ok";
            post.CompletedUtc = at.AddSeconds(3);
            await db.OutwardPosts.SettleAsync(post, ct);
            Same(post, await db.OutwardPosts.ReadAsync(tenant, post.Id, ct), "post");
            AssertEqual(1L, await db.OutwardPosts.CountSinceAsync(tenant, post.Channel, "emp_a", at.AddMinutes(-1), ct));
            AssertEqual(0L, await db.OutwardPosts.CountSinceAsync(tenant, post.Channel, "emp_x", at.AddMinutes(-1), ct));

            ReleaseWorkflow workflow = new ReleaseWorkflow
            {
                ReleaseId = "rel_a", TenantId = tenant, VesselId = "vsl_a", Publisher = ReleasePublisherEnum.WorkflowOnTag, Workflow = "release.yml", Version = "1.0.0", Commit = "abc", TagName = "v1.0.0", ApprovalId = "apr",
                State = ReleaseWorkflowStateEnum.Claimed, EmployeeId = "emp_a", LineageId = "lin_a", CreatedUtc = at, LastUpdateUtc = at
            };
            AssertTrue(await db.ReleaseWorkflows.TryClaimAsync(workflow, ct));
            AssertEqual(1, (await db.ReleaseWorkflows.ListUnfinishedAsync(10, ct)).Count);
            workflow.State = ReleaseWorkflowStateEnum.Succeeded;
            workflow.RunId = 9007199254740993L;
            workflow.RunUrl = "https://example.invalid/run";
            workflow.Message = "done";
            workflow.CompletedUtc = at.AddMinutes(4);
            await db.ReleaseWorkflows.UpdateAsync(workflow, ct);
            ReleaseWorkflow ended = (await db.ReleaseWorkflows.ReadAsync(tenant, "rel_a", ct))!;
            workflow.LastUpdateUtc = ended.LastUpdateUtc;
            Same(workflow, ended, "workflow");
            AssertEqual(0, (await db.ReleaseWorkflows.ListUnfinishedAsync(10, ct)).Count);

            HostToolchain tool = new HostToolchain { TenantId = tenant, HostId = "hbr_a", HostName = "Host", Tool = "dotnet", Available = true, Version = "10.0.1", ProbedUtc = at };
            await db.HostToolchains.ReplaceForHostAsync("hbr_a", new List<HostToolchain> { tool, new HostToolchain { TenantId = tenant, HostId = "hbr_a", HostName = "Host", Tool = "npm", Message = "gone", ProbedUtc = at } }, ct);
            await db.HostToolchains.ReplaceForHostAsync("hbr_a", new List<HostToolchain> { tool }, ct);
            Same(tool, (await db.HostToolchains.ListByHostAsync("hbr_a", ct)).Single(), "toolchain");

            Propagation propagation = Open(tenant, "rel_a");
            AssertTrue(await db.Propagations.TryCreateAsync(propagation, ct));
            Same(propagation, await db.Propagations.ReadAsync(tenant, propagation.Id, ct), "propagation");
            propagation.Targets[0].State = PropagationTargetStateEnum.Running;
            propagation.Targets[0].LineageId = "lin_t";
            await db.Propagations.UpdateTargetAsync(propagation.Targets[0], ct);
            AssertEqual(propagation.Targets[0].VesselId, (await db.Propagations.FindTargetByLineageAsync("lin_t", ct))!.VesselId);
            propagation.State = PropagationStateEnum.Completed;
            propagation.CompletedUtc = at;
            await db.Propagations.UpdateAsync(propagation, ct);
            AssertEqual(0, (await db.Propagations.ListOpenAsync(10, ct)).Count);

            Vessel vessel = await db.Vessels.CreateAsync(new Vessel("flow", "https://example.invalid/flow") { TenantId = tenant, ReleasePublisher = ReleasePublisherEnum.WorkflowDispatch, ReleaseWorkflow = "ship.yml", ReleaseTagPattern = "r*" }, ct);
            Vessel read = (await db.Vessels.ReadAsync(vessel.Id, ct))!;
            AssertEqual("WorkflowDispatch ship.yml r*", read.ReleasePublisher + " " + read.ReleaseWorkflow + " " + read.ReleaseTagPattern);
            read.ReleasePublisher = ReleasePublisherEnum.Agent;
            read.ReleaseWorkflow = null;
            await db.Vessels.UpdateAsync(read, ct);
            AssertEqual("Agent ", (await db.Vessels.ReadAsync(vessel.Id, ct))!.ReleasePublisher + " " + (await db.Vessels.ReadAsync(vessel.Id, ct))!.ReleaseWorkflow);

            await db.AuthorityItems.CreateAsync(new AuthorityItem { TenantId = tenant, EmployeeId = "emp_a", Kind = AuthorityKindEnum.PostOutward, AfterUntrusted = true, RatePerHour = 4 }, ct);
            AuthorityItem held = (await db.AuthorityItems.EnumerateHeldAsync(tenant, "emp_a", ct)).Single();
            AssertEqual("True 4", held.AfterUntrusted + " " + held.RatePerHour);
        }

        private static async Task DependenciesAsync(CancellationToken ct)
        {
            using TestDatabase fixture = await TestDatabaseHelper.CreateDatabaseAsync();
            DatabaseDriver db = fixture.Driver;
            string tenant = Constants.DefaultTenantId;
            DateTime at = new DateTime(2026, 12, 2, 9, 0, 0, DateTimeKind.Utc);
            await db.Vessels.CreateAsync(new Vessel("core", "https://example.invalid/core") { Id = "vsl_core", TenantId = tenant }, ct);
            await db.Vessels.CreateAsync(new Vessel("app", "https://example.invalid/app") { Id = "vsl_app", TenantId = tenant }, ct);
            FleetPackage core = new FleetPackage { TenantId = tenant, VesselId = "vsl_core", Ecosystem = PackageEcosystemEnum.NuGet, Name = "Core" };
            FleetDependency uses = new FleetDependency { TenantId = tenant, VesselId = "vsl_app", Ecosystem = PackageEcosystemEnum.NuGet, PackageName = "Core", VersionSpec = "1.0", ManifestPath = "App.csproj" };
            await db.FleetDependencies.ReplaceForVesselAsync(tenant, core.VesselId, new List<FleetPackage> { core }, new List<FleetDependency>(), at, ct);
            await db.FleetDependencies.ReplaceForVesselAsync(tenant, uses.VesselId, new List<FleetPackage>(), new List<FleetDependency> { uses }, at, ct);
            AssertEqual(uses.VesselId, (await db.FleetDependencies.ListInternalAsync(tenant, ct)).Single().VesselId);
            AssertEqual(0, (await db.FleetDependencies.ListInternalAsync("ten_other", ct)).Count);
            AssertEqual(at, (await db.FleetDependencies.ReadScannedAsync(tenant, uses.VesselId, ct))!.Value.ToUniversalTime());
            await db.FleetDependencies.ReplaceForVesselAsync(tenant, uses.VesselId, new List<FleetPackage>(), new List<FleetDependency>(), at, ct);
            AssertEqual(0, (await db.FleetDependencies.ListInternalAsync(tenant, ct)).Count);
            AssertEqual(1, (await db.FleetDependencies.ListPackagesAsync(tenant, core.VesselId, ct)).Count);
        }

        private static async Task TenantAsync(CancellationToken ct)
        {
            using TestDatabase fixture = await TestDatabaseHelper.CreateDatabaseAsync();
            DatabaseDriver db = fixture.Driver;
            string tenant = Constants.DefaultTenantId;
            Propagation first = Open(tenant, "rel_a");
            AssertTrue(await db.Propagations.TryCreateAsync(first, ct));
            AssertFalse(await db.Propagations.TryCreateAsync(Open(tenant, "rel_a"), ct), "one per release");
            AssertNull(await db.Propagations.ReadAsync("ten_other", first.Id, ct));
            AssertEqual(0L, (await db.Propagations.EnumerateAsync(new EnumerationQuery(), "ten_other", null, ct)).TotalRecords);
            AssertEqual(1L, (await db.Propagations.EnumerateAsync(new EnumerationQuery { Status = "Open" }, tenant, "rel_a", ct)).TotalRecords);
            ReleaseWorkflow workflow = new ReleaseWorkflow { ReleaseId = "rel_a", TenantId = tenant, VesselId = "vsl_a", Workflow = "w.yml", Version = "1", Commit = "a", TagName = "v1", ApprovalId = "x" };
            AssertTrue(await db.ReleaseWorkflows.TryClaimAsync(workflow, ct));
            AssertFalse(await db.ReleaseWorkflows.TryClaimAsync(workflow, ct), "one per release");
            AssertNull(await db.ReleaseWorkflows.ReadAsync("ten_other", "rel_a", ct));
            OutwardPost post = await db.OutwardPosts.CreateAsync(new OutwardPost { TenantId = tenant, Channel = "github:a/b/issues", Target = "1", Text = "t", UserId = "usr_a" }, ct);
            AssertNull(await db.OutwardPosts.ReadAsync("ten_other", post.Id, ct));
            AssertEqual(0L, (await db.OutwardPosts.EnumerateAsync(new EnumerationQuery(), "ten_other", null, ct)).TotalRecords);
            AssertEqual(0L, (await db.OutwardPosts.EnumerateAsync(new EnumerationQuery { UserId = "usr_b" }, tenant, null, ct)).TotalRecords, "another user's");
        }

        private static Propagation Open(string tenant, string releaseId)
        {
            DateTime at = new DateTime(2026, 12, 2, 9, 0, 0, DateTimeKind.Utc);
            Propagation propagation = new Propagation
            {
                TenantId = tenant, ReleaseId = releaseId, SourceVesselId = "vsl_s", SourceVesselName = "source", Version = "2.0.0", Packages = new List<string> { "Core" }, CauseLineageId = "lin_c", RootLineageId = "lin_r",
                Hop = 1, Depth = 2, BatchWidth = 3, UserId = "usr_a", TargetCount = 1, CreatedUtc = at, LastUpdateUtc = at
            };
            propagation.Targets.Add(new PropagationTarget { PropagationId = propagation.Id, TenantId = tenant, VesselId = "vsl_t", VesselName = "target" });
            return propagation;
        }

        private static void Same<T>(T expected, T? read, string what)
        {
            AssertEqual(System.Text.Json.JsonSerializer.Serialize(expected), System.Text.Json.JsonSerializer.Serialize(read), what);
        }

        private static DbConnection Connection(IsolatedTestDatabase db)
        {
            return db.Type == DatabaseTypeEnum.Sqlite ? new SqliteProviderConnection(db.ConnectionString) : new NpgsqlConnection(db.ConnectionString);
        }

        private static void AddParameter(DbCommand cmd, string name, object value)
        {
            DbParameter parameter = cmd.CreateParameter();
            parameter.ParameterName = name;
            parameter.Value = value;
            cmd.Parameters.Add(parameter);
        }

        private static async Task ExecuteAsync(DbConnection connection, string sql, CancellationToken ct)
        {
            using DbCommand cmd = connection.CreateCommand();
            cmd.CommandText = sql;
            await cmd.ExecuteNonQueryAsync(ct);
        }
    }
}
