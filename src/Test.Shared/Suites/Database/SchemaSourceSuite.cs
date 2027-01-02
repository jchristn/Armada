namespace Test.Shared.Suites.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Globalization;
    using System.Linq;
    using System.Security.Cryptography;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Database.Sqlite;
    using Armada.Core.Enums;
    using Npgsql;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// R17-7.1: SQLite and PostgreSQL schema from one source. Shipped migrations stay byte for byte as
    /// shipped (hash guard); the migrations after it are generated from one <see cref="SchemaMigrationDefinition"/> per
    /// migration for both providers; and upgrading the last released schema keeps every table, column and index unchanged while
    /// adding what the definitions declare and removing what <see cref="SchemaRemovals"/> lists (introspection, on the
    /// provider under test).
    /// </summary>
    public sealed class SchemaSourceSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Database.SchemaSource";

        private static readonly SchemaMigrationDefinition[] _Definitions = new SchemaMigrationDefinition[]
        {
            HostedTenancySchema.Definition,
            EmployeesSchema.Definition,
            EmployeeRevisionsSchema.Definition,
            EmployeeReferencesSchema.Definition,
            EmployeeOutcomeStatsSchema.Definition,
            CaptainAllowedDutiesSchema.Definition,
            UpgradeReportsSchema.Definition,
            PersonaMoveSchema.Definition,
            MuxDirectorySchema.Definition,
            EmployeeNamesSchema.Definition,
            EmployeeValuesSchema.Definition,
            KeysetPagingSchema.Definition,
            EmployeeTemplatesSchema.Definition,
            RunTokensSchema.Definition,
            TurnsSchema.Definition,
            CredentialHashSchema.Definition,
            RevealsSchema.Definition,
            OneTimeCodesSchema.Definition,
            AuthorityItemsSchema.Definition,
            CredentialApprovalKindsSchema.Definition,
            LineagesSchema.Definition,
            FreezesSchema.Definition,
            GuardEventsSchema.Definition,
            AgentAuditSchema.Definition,
            AttributionSchema.Definition,
            AttentionEventsSchema.Definition,
            IdempotencySchema.Definition,
            UserLocaleSchema.Definition,
            ConversationNamesSchema.Definition,
            OfficesSchema.Definition,
            ConversationValuesSchema.Definition,
            DispatchTermsSchema.Definition,
            AllowedCaptainsSchema.Definition,
            CommandPolicySchema.Definition,
            AutoApproveSchema.Definition,
            HostedLimitsSchema.Definition,
            AccountNoticesSchema.Definition,
            EmployeeInboxSchema.Definition,
            ExecutiveTurnsSchema.Definition,
            LineageTrackingSchema.Definition,
            ProposalDecisionsSchema.Definition,
            InboxSnoozesSchema.Definition,
            ActInsideLimitsSchema.Definition,
            UpgradeReportViewsSchema.Definition,
            ProposalTakenOnSchema.Definition,
            SystemTenantMoveSchema.Definition,
            EmployeeTemplateTableSchema.Definition,
            RetuneTrialsSchema.Definition,
            RetuneLimitsSchema.Definition,
            AgentTasksSchema.Definition,
            DirectorySchema.Definition,
            AgentCardSchema.Definition,
            TeamConnectionsSchema.Definition,
            ManifestAppliesSchema.Definition,
            ConversationCarrySchema.Definition,
            SecretsSchema.Definition,
            VaultAccessSchema.Definition,
            A2ATasksSchema.Definition,
            A2APushSchema.Definition,
            A2ASigningKeysSchema.Definition,
            A2APeersSchema.Definition,
            RemoteEmployeesSchema.Definition,
            EmployeeToolsSchema.Definition,
            EmployeeMemorySchema.Definition,
            SessionContinuitySchema.Definition,
            EmployeeInboxKindsSchema.Definition,
            ReportsSchema.Definition,
            NotificationEndpointsSchema.Definition,
            DeliveryPreferencesSchema.Definition,
            StandingOrdersSchema.Definition,
            WakesSchema.Definition,
            TriggersSchema.Definition,
            PersistenceLimitsSchema.Definition,
            EmployeeEnvelopesSchema.Definition,
            PlanSlicesSchema.Definition,
            RoutingEvidenceSchema.Definition,
            ComposedPipelinesSchema.Definition,
            WorkspaceKindsSchema.Definition,
            ArtifactsSchema.Definition,
            StorageEntitlementsSchema.Definition,
            ToolServersSchema.Definition,
            EmployeeToolGrantsSchema.Definition,
            EmployeeContractsSchema.Definition,
            AgentTaskFanOutsSchema.Definition,
            VesselScaffoldsSchema.Definition,
            FindingsSchema.Definition,
            SignalCarrySchema.Definition,
            ConsultsSchema.Definition,
            AgentMessagesSchema.Definition,
            EscalationsSchema.Definition,
            DisputesSchema.Definition,
            MissionWaitsSchema.Definition,
            GuardLimitsSchema.Definition,
            GuardEventChainSchema.Definition,
            BudgetsSchema.Definition,
            LineageRetrospectivesSchema.Definition,
            FeedbackRetentionSchema.Definition,
            ReviewDetectionsSchema.Definition,
            SecretPlacementSchema.Definition,
            EntitySecretsSchema.Definition,
            VaultEntitlementsSchema.Definition,
            WorkflowInputsSchema.Definition,
            SecretGrantsSchema.Definition,
            SecretUsesSchema.Definition,
            PublishingHostSchema.Definition,
            CheckRunOverrideSchema.Definition,
            RegistriesSchema.Definition,
            PublishIntentsSchema.Definition,
            ReleaseApprovalsSchema.Definition,
            VesselReleaseSettingsSchema.Definition,
            ReleaseRunsSchema.Definition,
            ReleasePackagesSchema.Definition,
            ObjectiveVersionApprovalsSchema.Definition,
            FleetDependenciesSchema.Definition,
            PropagationsSchema.Definition,
            OutwardPostsSchema.Definition,
            ReleaseWorkflowsSchema.Definition,
            HostToolchainsSchema.Definition,
            OutwardAuthoritySchema.Definition,
            ReleaseHostSchema.Definition,
            EmployeeDailyRollupsSchema.Definition,
            OrgDailyRollupsSchema.Definition,
            LineageSummariesSchema.Definition,
            TenantTimeZoneSchema.Definition,
            InsightsIndexesSchema.Definition,
            AttributionBackfillSchema.Definition,
            TraceAndOrgAlertsSchema.Definition,
            SessionCostSchema.Definition,
            OneTimeWakesSchema.Definition,
            ChatConnectionsSchema.Definition,
            ChatLinksSchema.Definition,
            ChatPeopleSchema.Definition,
            ChatThreadsSchema.Definition,
            ChatEventsSchema.Definition,
            ChatPostsSchema.Definition,
            ChatListeningSchema.Definition,
            StandingApprovalsSchema.Definition,
            StandingOrderConversationSchema.Definition,
            ConversationFoldersSchema.Definition,
            ConversationQuestionsSchema.Definition,
            MessageOriginSchema.Definition,
            DispatchWorkerSchema.Definition,
            DockReclaimSchema.Definition
        };

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(SuiteId, "shipped_migrations_unchanged", "Every shipped migration emits the SQL it shipped with, on SQLite and PostgreSQL", ShippedUnchangedAsync, tags: new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "definitions_generate_both_lists", "Every migration after the last release comes from one shared definition and is the same version and description on both providers", DefinitionsAsync, tags: new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "generator_dialects", "The generator maps types, keys, defaults, indexes and applied checks per provider and refuses unsafe definitions", GeneratorAsync, tags: new List<string> { TestTags.Positive, TestTags.Negative }),
                new TestCaseDescriptor(SuiteId, "upgrade_keeps_v170_schema", "Upgrading the last released schema keeps every table, column and index unchanged, adds exactly what the definitions declare and removes exactly what SchemaRemovals lists", UpgradeKeepsSchemaAsync, tags: new List<string> { TestTags.Positive })
            };
            return new TestSuiteDescriptor(SuiteId, "Schema from one source (R17-7.1)", cases);
        }

        /// <summary>
        /// Canonical text of a migration, the form <see cref="ShippedMigrationHashes"/> hashes.
        /// </summary>
        /// <param name="migration">Migration.</param>
        /// <returns>Version, description, statements and the already-applied check, with CRLF read as LF.</returns>
        /// <exception cref="ArgumentNullException">The migration is null.</exception>
        public static string Canonical(SchemaMigration migration)
        {
            ArgumentNullException.ThrowIfNull(migration);
            StringBuilder sb = new StringBuilder();
            sb.Append("=== VERSION ").Append(migration.Version.ToString(CultureInfo.InvariantCulture)).Append('\n');
            sb.Append("DESC: ").Append(migration.Description).Append('\n');
            foreach (string statement in migration.Statements) sb.Append("--- STMT\n").Append(statement).Append('\n');
            sb.Append("--- CHECK\n").Append(migration.AlreadyAppliedCheckSql ?? "<null>").Append('\n');
            return sb.ToString().Replace("\r\n", "\n", StringComparison.Ordinal);
        }

        private static Task ShippedUnchangedAsync(CancellationToken ct)
        {
            CheckShipped("Sqlite", Armada.Core.Database.Sqlite.Queries.TableQueries.GetMigrations(), ShippedMigrationHashes.Sqlite);
            CheckShipped("Postgresql", Armada.Core.Database.Postgresql.Queries.TableQueries.GetMigrations(), ShippedMigrationHashes.Postgresql);
            return Task.CompletedTask;
        }

        private static void CheckShipped(string provider, List<SchemaMigration> migrations, IReadOnlyDictionary<int, string> expected)
        {
            List<SchemaMigration> shipped = migrations.Where(m => m.Version <= ShippedMigrationHashes.LastShippedVersion).ToList();
            List<int> versions = shipped.Select(m => m.Version).ToList();
            AssertEqual(versions.Count, versions.Distinct().Count(), provider + ": no shipped version appears twice");
            List<int> missing = expected.Keys.Except(versions).OrderBy(v => v).ToList();
            List<int> added = versions.Except(expected.Keys).OrderBy(v => v).ToList();
            AssertTrue(missing.Count == 0, provider + ": shipped migrations removed: " + string.Join(", ", missing));
            AssertTrue(added.Count == 0, provider + ": migrations inserted at or below " + ShippedMigrationHashes.LastShippedVersion + ": " + string.Join(", ", added));
            List<int> changed = new List<int>();
            foreach (SchemaMigration migration in shipped)
            {
                string hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Canonical(migration)))).ToLowerInvariant();
                if (hash != expected[migration.Version]) changed.Add(migration.Version);
            }

            AssertTrue(changed.Count == 0, provider + ": shipped migrations whose SQL changed since they shipped: " + string.Join(", ", changed));
        }

        private static Task DefinitionsAsync(CancellationToken ct)
        {
            List<SchemaMigration> sqlite = Armada.Core.Database.Sqlite.Queries.TableQueries.GetMigrations();
            List<SchemaMigration> postgres = Armada.Core.Database.Postgresql.Queries.TableQueries.GetMigrations();
            List<int> sqliteNew = sqlite.Where(m => m.Version > ShippedMigrationHashes.LastShippedVersion).Select(m => m.Version).ToList();
            List<int> postgresNew = postgres.Where(m => m.Version > ShippedMigrationHashes.LastShippedVersion).Select(m => m.Version).ToList();
            AssertTrue(sqliteNew.SequenceEqual(postgresNew), "both providers carry the same migrations after the last release: SQLite " + string.Join(",", sqliteNew) + ", PostgreSQL " + string.Join(",", postgresNew));
            List<int> defined = _Definitions.Where(d => d.Version > ShippedMigrationHashes.LastShippedVersion).Select(d => d.Version).ToList();
            AssertTrue(sqliteNew.SequenceEqual(defined), "every migration after the last release has a shared definition in this suite: lists " + string.Join(",", sqliteNew) + ", definitions " + string.Join(",", defined));

            foreach (SchemaMigrationDefinition definition in _Definitions)
            {
                SchemaMigration s = sqlite.Single(m => m.Version == definition.Version);
                SchemaMigration p = postgres.Single(m => m.Version == definition.Version);
                AssertEqual(Canonical(definition.Build(DatabaseTypeEnum.Sqlite)), Canonical(s), "SQLite migration " + definition.Version + " is generated from its definition");
                AssertEqual(Canonical(definition.Build(DatabaseTypeEnum.Postgresql)), Canonical(p), "PostgreSQL migration " + definition.Version + " is generated from its definition");
                AssertEqual(s.Description, p.Description, "migration " + definition.Version + " description");
                AssertEqual(s.Statements.Count, p.Statements.Count, "migration " + definition.Version + " statement count");
            }

            return Task.CompletedTask;
        }

        private static Task GeneratorAsync(CancellationToken ct)
        {
            AssertEqual("TEXT", SchemaSqlGenerator.ColumnType(DatabaseTypeEnum.Sqlite, SchemaColumnTypeEnum.Timestamp), "SQLite timestamp");
            AssertEqual("TIMESTAMP", SchemaSqlGenerator.ColumnType(DatabaseTypeEnum.Postgresql, SchemaColumnTypeEnum.Timestamp), "PostgreSQL timestamp");
            AssertEqual("INTEGER", SchemaSqlGenerator.ColumnType(DatabaseTypeEnum.Sqlite, SchemaColumnTypeEnum.BigInteger), "SQLite big integer");
            AssertEqual("BIGINT", SchemaSqlGenerator.ColumnType(DatabaseTypeEnum.Postgresql, SchemaColumnTypeEnum.BigInteger), "PostgreSQL big integer");
            AssertEqual("REAL", SchemaSqlGenerator.ColumnType(DatabaseTypeEnum.Sqlite, SchemaColumnTypeEnum.Decimal), "SQLite decimal");
            AssertEqual("DECIMAL(18,6)", SchemaSqlGenerator.ColumnType(DatabaseTypeEnum.Postgresql, SchemaColumnTypeEnum.Decimal), "PostgreSQL decimal");

            SchemaColumn mode = new SchemaColumn("mode", SchemaColumnTypeEnum.Text, nullable: false, defaultSql: "'Off'");
            AssertEqual("ALTER TABLE t ADD COLUMN mode TEXT NOT NULL DEFAULT 'Off';", SchemaSqlGenerator.AddColumn(DatabaseTypeEnum.Sqlite, "t", mode), "SQLite add column");
            AssertEqual("ALTER TABLE t ADD COLUMN IF NOT EXISTS mode TEXT NOT NULL DEFAULT 'Off';", SchemaSqlGenerator.AddColumn(DatabaseTypeEnum.Postgresql, "t", mode), "PostgreSQL add column");

            SchemaTable pair = new SchemaTable("pairs", new[]
            {
                new SchemaColumn("a", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("b", SchemaColumnTypeEnum.Integer, nullable: false),
                new SchemaColumn("at_utc", SchemaColumnTypeEnum.Timestamp)
            }, "a", "b");
            AssertEqual("CREATE TABLE IF NOT EXISTS pairs (a TEXT NOT NULL, b INTEGER NOT NULL, at_utc TIMESTAMP NULL, PRIMARY KEY (a, b));", SchemaSqlGenerator.CreateTable(DatabaseTypeEnum.Postgresql, pair), "composite key table");
            SchemaIndex index = new SchemaIndex("idx_pairs_at", "pairs", false, "at_utc", "a");
            AssertEqual("CREATE INDEX IF NOT EXISTS idx_pairs_at ON pairs (at_utc, a);", SchemaSqlGenerator.CreateIndex(DatabaseTypeEnum.Sqlite, index), "index");
            AssertEqual("CREATE UNIQUE INDEX IF NOT EXISTS u ON pairs (a);", SchemaSqlGenerator.CreateIndex(DatabaseTypeEnum.Postgresql, new SchemaIndex("u", "pairs", true, "a")), "unique index");

            SchemaMigration built = new SchemaMigrationDefinition(999, "test").CreateTable(pair).CreateIndex(index).Build(DatabaseTypeEnum.Sqlite);
            AssertEqual("SELECT COUNT(*) FROM sqlite_master WHERE type = 'index' AND name = 'idx_pairs_at'", built.AlreadyAppliedCheckSql, "the check is the last step's");
            AssertEqual(2, built.Statements.Count, "statements in order");

            AssertThrows<InvalidOperationException>(() => new SchemaMigrationDefinition(999, "test").AddColumn("t", new SchemaColumn("x", SchemaColumnTypeEnum.Integer, nullable: false)));
            AssertThrows<InvalidOperationException>(() => new SchemaMigrationDefinition(999, "test").Build(DatabaseTypeEnum.Sqlite));
            AssertThrows<InvalidOperationException>(() => new SchemaColumn("id", SchemaColumnTypeEnum.Text, primaryKey: true));
            AssertThrows<ArgumentException>(() => new SchemaColumn("Bad Name", SchemaColumnTypeEnum.Text));
            AssertThrows<ArgumentException>(() => new SchemaTable("t", new[] { new SchemaColumn("a", SchemaColumnTypeEnum.Text, nullable: false) }, "a", "missing"));
            AssertThrows<ArgumentException>(() => new SchemaTable("t", new[] { new SchemaColumn("a", SchemaColumnTypeEnum.Text), new SchemaColumn("a", SchemaColumnTypeEnum.Text) }));
            return Task.CompletedTask;
        }

        private static async Task UpgradeKeepsSchemaAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase isolated = await IsolatedTestDatabase.CreateAsync("schemasource", token: ct);
            LoggingModule log = LocalLogging.Create();
            using DatabaseDriver db = DatabaseDriverFactory.Create(isolated.Settings, log);
            string provider = isolated.Type.ToString();
            HashSet<string> before;
            using (DbConnection connection = Connection(isolated))
            {
                await connection.OpenAsync(ct);
                using (IDisposable? lease = isolated.Type == DatabaseTypeEnum.Sqlite ? await SqliteWriteGate.ForConnectionString(isolated.ConnectionString).EnterAsync(ct) : null)
                {
                    string ddl = isolated.Type == DatabaseTypeEnum.Sqlite
                        ? "CREATE TABLE IF NOT EXISTS schema_migrations(version INTEGER NOT NULL PRIMARY KEY,description TEXT NOT NULL,applied_utc TEXT NOT NULL);"
                        : "CREATE TABLE IF NOT EXISTS schema_migrations(version INTEGER NOT NULL PRIMARY KEY,description TEXT NOT NULL,applied_utc TIMESTAMP NOT NULL);";
                    await ExecuteAsync(connection, ddl, ct);
                    foreach (SchemaMigration migration in db.GetMigrationsForVerification().Where(m => m.Version <= ShippedMigrationHashes.LastShippedVersion))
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
                }

                before = await SnapshotAsync(connection, isolated.Type, ct);
            }

            AssertEqual(ShippedMigrationHashes.LastShippedVersion, await db.GetSchemaVersionAsync(ct), provider + " at the last released schema");
            AssertTrue(before.Count > 500, provider + " last released snapshot has the full schema (" + before.Count + " items)");
            await db.InitializeAsync(ct);
            AssertTrue(await db.GetSchemaVersionAsync(ct) >= _Definitions[_Definitions.Length - 1].Version, provider + " reaches the last defined migration");

            HashSet<string> after;
            using (DbConnection connection = Connection(isolated))
            {
                await connection.OpenAsync(ct);
                after = await SnapshotAsync(connection, isolated.Type, ct);
            }

            // The last released schema with every definition applied, less the declared removals (AG-1.4).
            HashSet<string> expected = new SchemaExpectation(isolated.Type, before)
                .Apply(_Definitions.SelectMany(d => d.Operations))
                .Apply(SchemaRemovals.All.Select(r => r.Operation))
                .Items.Select(item => SchemaRemovals.Loosened.Any(c => item.StartsWith("column|" + c + "|", StringComparison.Ordinal)) ? item.Replace("|NOT NULL|", "|NULL|", StringComparison.Ordinal) : item)
                .ToHashSet(StringComparer.Ordinal);
            List<string> missing = expected.Where(item => !after.Contains(item)).OrderBy(item => item, StringComparer.Ordinal).ToList();
            AssertTrue(missing.Count == 0, provider + ": schema items changed or removed by the upgrade and not in SchemaRemovals, or declared by a definition and not there: " + string.Join("; ", missing.Take(20)));
            List<string> undeclared = after.Where(item => !expected.Contains(item) && !item.StartsWith("index", StringComparison.Ordinal)).OrderBy(item => item, StringComparer.Ordinal).ToList();
            AssertTrue(undeclared.Count == 0, provider + ": added by the upgrade without a definition, or still there although SchemaRemovals lists it: " + string.Join("; ", undeclared));
        }

        /// <summary>
        /// Every table, column and index of a schema as comparable lines.
        /// </summary>
        /// <param name="connection">Open connection.</param>
        /// <param name="provider">Database provider.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>The lines.</returns>
        internal static async Task<HashSet<string>> SnapshotAsync(DbConnection connection, DatabaseTypeEnum provider, CancellationToken ct)
        {
            HashSet<string> items = new HashSet<string>(StringComparer.Ordinal);
            if (provider == DatabaseTypeEnum.Sqlite)
            {
                foreach (List<string> row in await QueryAsync(connection, "SELECT name FROM sqlite_master WHERE type='table' AND name NOT LIKE 'sqlite_%' ORDER BY name;", ct))
                    items.Add("table|" + row[0]);
                foreach (List<string> row in await QueryAsync(connection, "SELECT m.name, p.name, p.type, p.\"notnull\", COALESCE(p.dflt_value,''), p.pk FROM sqlite_master m JOIN pragma_table_info(m.name) p WHERE m.type='table' AND m.name NOT LIKE 'sqlite_%';", ct))
                {
                    bool notNull = row[3] == "1" || row[5] != "0";
                    items.Add("column|" + row[0] + "." + row[1] + "|" + row[2].ToUpperInvariant() + "|" + (notNull ? "NOT NULL" : "NULL") + "|" + row[4]);
                }

                foreach (List<string> row in await QueryAsync(connection, "SELECT name, tbl_name, COALESCE(sql,'') FROM sqlite_master WHERE type='index' AND name NOT LIKE 'sqlite_%';", ct))
                {
                    items.Add("index|" + row[0] + "|" + row[1]);
                    items.Add("indexdef|" + row[0] + "|" + row[2]);
                }
            }
            else
            {
                foreach (List<string> row in await QueryAsync(connection, "SELECT table_name FROM information_schema.tables WHERE table_schema = current_schema() AND table_type = 'BASE TABLE';", ct))
                    items.Add("table|" + row[0]);
                foreach (List<string> row in await QueryAsync(connection, "SELECT table_name, column_name, data_type, is_nullable, COALESCE(column_default,'') FROM information_schema.columns WHERE table_schema = current_schema();", ct))
                    items.Add("column|" + row[0] + "." + row[1] + "|" + row[2].ToUpperInvariant() + "|" + (row[3] == "YES" ? "NULL" : "NOT NULL") + "|" + row[4]);
                foreach (List<string> row in await QueryAsync(connection, "SELECT indexname, tablename, indexdef FROM pg_indexes WHERE schemaname = current_schema();", ct))
                {
                    items.Add("index|" + row[0] + "|" + row[1]);
                    items.Add("indexdef|" + row[0] + "|" + row[2]);
                }
            }

            return items;
        }

        private static async Task<List<List<string>>> QueryAsync(DbConnection connection, string sql, CancellationToken ct)
        {
            List<List<string>> rows = new List<List<string>>();
            using DbCommand cmd = connection.CreateCommand();
            cmd.CommandText = sql;
            using DbDataReader reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                List<string> row = new List<string>();
                for (int i = 0; i < reader.FieldCount; i++)
                    row.Add(reader.IsDBNull(i) ? "" : Convert.ToString(reader.GetValue(i), CultureInfo.InvariantCulture) ?? "");
                rows.Add(row);
            }

            return rows;
        }

        internal static DbConnection Connection(IsolatedTestDatabase db)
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
