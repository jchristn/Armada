namespace Armada.Core.Database.Postgresql
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database.Postgresql.Implementations;
    using Armada.Core.Database.Postgresql.Queries;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using Npgsql;
    using SyslogLogging;

    /// <summary>
    /// PostgreSQL implementation of the Armada database driver.
    /// </summary>
    public class PostgresqlDatabaseDriver : DatabaseDriver
    {
        #region Public-Members

        /// <summary>
        /// Connection string for the PostgreSQL database.
        /// </summary>
        internal string ConnectionString
        {
            get { return _ConnectionString; }
        }

        #endregion

        #region Private-Members

        private string _Header = "[PostgresqlDatabaseDriver] ";
        private DatabaseSettings _Settings;
        private string _ConnectionString;
        private LoggingModule _Logging;
        private NpgsqlDataSource _DataSource;
        private bool _Disposed = false;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate the PostgreSQL database driver.
        /// </summary>
        /// <param name="settings">Database settings.</param>
        /// <param name="logging">Logging module.</param>
        public PostgresqlDatabaseDriver(DatabaseSettings settings, LoggingModule logging)
        {
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _ConnectionString = settings.GetConnectionString();
            Storage = new StorageMethods(_ConnectionString);
            _DataSource = NpgsqlDataSource.Create(_ConnectionString);

            InitializeImplementations();
        }

        /// <summary>
        /// Instantiate the PostgreSQL database driver with a raw connection string.
        /// </summary>
        /// <param name="connectionString">PostgreSQL connection string.</param>
        /// <param name="logging">Logging module.</param>
        public PostgresqlDatabaseDriver(string connectionString, LoggingModule logging)
        {
            _ConnectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
            Storage = new StorageMethods(_ConnectionString);
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Settings = new DatabaseSettings();
            _DataSource = NpgsqlDataSource.Create(_ConnectionString);

            InitializeImplementations();
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Get the current schema version (the highest applied migration), or 0 when the database has not
        /// been migrated yet.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The current schema version.</returns>
        public override async Task<int> GetSchemaVersionAsync(CancellationToken token = default)
        {
            using (NpgsqlConnection conn = new NpgsqlConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);

                using (NpgsqlCommand cmd = new NpgsqlCommand())
                {
                    cmd.Connection = conn;
                    cmd.CommandText = "SELECT to_regclass('public.schema_migrations') IS NOT NULL;";
                    object? exists = await cmd.ExecuteScalarAsync(token).ConfigureAwait(false);
                    if (exists == null || exists == DBNull.Value || !(bool)exists) return 0;
                }

                using (NpgsqlCommand cmd = new NpgsqlCommand())
                {
                    cmd.Connection = conn;
                    cmd.CommandText = "SELECT COALESCE(MAX(version), 0) FROM schema_migrations;";
                    object? result = await cmd.ExecuteScalarAsync(token).ConfigureAwait(false);
                    if (result != null && result != DBNull.Value) return Convert.ToInt32(result);
                    return 0;
                }
            }
        }

        /// <summary>
        /// Initialize the database, running any pending schema migrations.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        public override async Task InitializeAsync(CancellationToken token = default)
        {
            _Logging.Debug(_Header + "initializing database");

            using (NpgsqlConnection conn = new NpgsqlConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);

                // Create migration tracking table
                using (NpgsqlCommand cmd = new NpgsqlCommand())
                {
                    cmd.Connection = conn;
                    cmd.CommandText = @"CREATE TABLE IF NOT EXISTS schema_migrations (
                        version INTEGER PRIMARY KEY,
                        description TEXT NOT NULL,
                        applied_utc TIMESTAMP NOT NULL
                    );";
                    await cmd.ExecuteNonQueryAsync(token).ConfigureAwait(false);
                }

                // Read every applied version. The maximum remains the current schema version.
                List<int> appliedVersions = new List<int>();
                int currentVersion = 0;
                using (NpgsqlCommand cmd = new NpgsqlCommand())
                {
                    cmd.Connection = conn;
                    cmd.CommandText = "SELECT version FROM schema_migrations;";
                    using (NpgsqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
                    {
                        while (await reader.ReadAsync(token).ConfigureAwait(false))
                        {
                            int version = Convert.ToInt32(reader.GetValue(0));
                            appliedVersions.Add(version);
                            if (version > currentVersion) currentVersion = version;
                        }
                    }
                }

                // Apply pending migrations
                List<SchemaMigration> migrations = Migrations();
                RecordMigrationLedger("PostgreSQL", migrations, appliedVersions, _Logging, _Header);
                int applied = 0;

                foreach (SchemaMigration migration in migrations)
                {
                    if (migration.Version <= currentVersion) continue;

                    _Logging.Info(_Header + "applying migration v" + migration.Version + ": " + migration.Description);

                    using (NpgsqlTransaction tx = await conn.BeginTransactionAsync(token).ConfigureAwait(false))
                    {
                        await ExecuteMigrationAsync(conn, tx, migration, token).ConfigureAwait(false);

                        // Record migration
                        using (NpgsqlCommand cmd = new NpgsqlCommand())
                        {
                            cmd.Connection = conn;
                            cmd.Transaction = tx;
                            cmd.CommandText = "INSERT INTO schema_migrations (version, description, applied_utc) VALUES (@v, @d, @t);";
                            cmd.Parameters.AddWithValue("@v", migration.Version);
                            cmd.Parameters.AddWithValue("@d", migration.Description);
                            PostgresqlCommandHelper.AddDate(cmd, "@t", DateTime.UtcNow);
                            await cmd.ExecuteNonQueryAsync(token).ConfigureAwait(false);
                        }

                        await tx.CommitAsync(token).ConfigureAwait(false);
                        applied++;
                    }
                }

                // The end of the upgrade (AG-1.6): verify, then drop what SchemaRemovals lists, all of it or nothing. A
                // database that a newer build migrated is left alone.
                if (currentVersion <= migrations[migrations.Count - 1].Version
                    && (await SchemaClosingPhase.FindPendingAsync(new SchemaStepContext(conn, null, DatabaseTypeEnum.Postgresql) { Secrets = Secrets }, SchemaPlan.Removals, token).ConfigureAwait(false)).Count > 0)
                {
                    using (NpgsqlTransaction tx = await conn.BeginTransactionAsync(token).ConfigureAwait(false))
                    {
                        List<SchemaRemoval> dropped = await SchemaClosingPhase.RunAsync(new SchemaStepContext(conn, tx, DatabaseTypeEnum.Postgresql) { Secrets = Secrets }, SchemaPlan.Removals, token).ConfigureAwait(false);
                        await tx.CommitAsync(token).ConfigureAwait(false);
                        _Logging.Info(_Header + "upgrade verified, dropped: " + String.Join(", ", dropped.Select(r => r.Label)));
                    }
                }

                if (applied > 0)
                    _Logging.Info(_Header + "applied " + applied + " migration(s), schema now at v" + migrations[migrations.Count - 1].Version);
                else
                    _Logging.Debug(_Header + "schema is up to date at v" + currentVersion);
            }

            _Logging.Debug(_Header + "database initialized successfully");

            // Seed default data on first boot (or after migration that created tenant but not user)
            bool anyTenants = await Tenants.ExistsAnyAsync(token).ConfigureAwait(false);
            if (!anyTenants)
            {
                _Logging.Info(_Header + "first boot detected, seeding the default tenant and its administrator");

                TenantMetadata defaultTenant = new TenantMetadata();
                defaultTenant.Id = Constants.DefaultTenantId;
                defaultTenant.Name = Constants.DefaultTenantName;
                defaultTenant.IsProtected = true;
                await Tenants.CreateAsync(defaultTenant, token).ConfigureAwait(false);
            }

            // Ensure the default user exists (migration may have seeded tenant without user)
            UserMaster? existingUser = await Users.ReadByIdAsync(Constants.DefaultUserId, token).ConfigureAwait(false);
            if (existingUser == null)
            {
                _Logging.Info(_Header + "seeding the default administrator");

                UserMaster defaultUser = new UserMaster();
                defaultUser.Id = Constants.DefaultUserId;
                defaultUser.TenantId = Constants.DefaultTenantId;
                defaultUser.Email = Constants.DefaultUserEmail;
                // Nobody can sign in with this; the Admiral gives the account its first password (FirstCredentialService).
                defaultUser.PasswordSha256 = UserMaster.PasswordNeverSet;
                defaultUser.IsAdmin = true;
                defaultUser.IsTenantAdmin = true;
                defaultUser.IsProtected = true;
                await Users.CreateAsync(defaultUser, token).ConfigureAwait(false);

                _Logging.Info(_Header + "default data seeded successfully");
            }
        }

        /// <summary>
        /// Dispose of the database driver.
        /// </summary>
        public override void Dispose()
        {
            if (_Disposed) return;
            _Disposed = true;
            _DataSource?.Dispose();
        }

        /// <summary>
        /// Create a new NpgsqlConnection using the connection string.
        /// </summary>
        /// <returns>An unopened NpgsqlConnection.</returns>
        internal NpgsqlConnection CreateConnection()
        {
            return new NpgsqlConnection(_ConnectionString);
        }

        /// <inheritdoc />
        public override int GetLatestSchemaVersion()
        {
            List<SchemaMigration> migrations = Migrations();
            return migrations.Count == 0 ? 0 : migrations[migrations.Count - 1].Version;
        }

        #endregion

        #region Internal-Methods

        /// <inheritdoc />
        internal override IReadOnlyList<SchemaMigration> GetMigrationsForVerification()
        {
            return Migrations();
        }

        /// <inheritdoc />
        internal override Task ApplyMigrationAsync(System.Data.Common.DbConnection connection, System.Data.Common.DbTransaction transaction, SchemaMigration migration, CancellationToken token)
        {
            return ExecuteMigrationAsync((NpgsqlConnection)connection, (NpgsqlTransaction)transaction, migration, token);
        }

        /// <inheritdoc />
        internal override async Task<List<SchemaRemoval>> GetPendingRemovalsAsync(CancellationToken token = default)
        {
            if (SchemaPlan.Removals.Count == 0) return new List<SchemaRemoval>();
            int version = await GetSchemaVersionAsync(token).ConfigureAwait(false);
            if (version <= 0 || version > GetLatestSchemaVersion()) return new List<SchemaRemoval>();
            using (NpgsqlConnection conn = new NpgsqlConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                return await SchemaClosingPhase.FindPendingAsync(new SchemaStepContext(conn, null, DatabaseTypeEnum.Postgresql) { Secrets = Secrets }, SchemaPlan.Removals, token).ConfigureAwait(false);
            }
        }

        /// <inheritdoc />
        internal override async Task ReplayMigrationsAsync(CancellationToken token = default)
        {
            int version = await GetSchemaVersionAsync(token).ConfigureAwait(false);
            using (NpgsqlConnection conn = new NpgsqlConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                List<SchemaMigration> migrations = Migrations();
                SchemaReplayFilter filter = await SchemaReplayFilter.CreateAsync(new SchemaStepContext(conn, null, DatabaseTypeEnum.Postgresql), migrations, SchemaPlan.Removals, token).ConfigureAwait(false);
                foreach (SchemaMigration migration in migrations)
                {
                    if (filter.Skips(migration)) continue;

                    // v121 is a destructive boundary: verify historical migrations on an upgrade fixture, never recreate removed columns.
                    if (version >= 121 && migration.Version < 119) continue;
                    using (NpgsqlTransaction tx = await conn.BeginTransactionAsync(token).ConfigureAwait(false))
                    {
                        await ExecuteMigrationAsync(conn, tx, migration, token).ConfigureAwait(false);
                        await tx.CommitAsync(token).ConfigureAwait(false);
                    }
                }
            }
        }

        #endregion

        #region Private-Methods

        private List<SchemaMigration> Migrations()
        {
            return SchemaPlan.Extend(DatabaseTypeEnum.Postgresql, TableQueries.GetMigrations());
        }

        private async Task ExecuteMigrationAsync(NpgsqlConnection conn, NpgsqlTransaction tx, SchemaMigration migration, CancellationToken token)
        {
            if (!String.IsNullOrEmpty(migration.AlreadyAppliedCheckSql))
            {
                using (NpgsqlCommand check = new NpgsqlCommand())
                {
                    check.Connection = conn;
                    check.Transaction = tx;
                    check.CommandText = migration.AlreadyAppliedCheckSql;
                    object? found = await check.ExecuteScalarAsync(token).ConfigureAwait(false);
                    if (found != null && found != DBNull.Value && Convert.ToInt64(found) != 0) return;
                }
            }

            SchemaStepContext context = new SchemaStepContext(conn, tx, DatabaseTypeEnum.Postgresql) { Secrets = Secrets };
            for (int i = 0; i < migration.Statements.Count; i++)
            {
                if (await SchemaStepRunner.TryRunAsync(context, migration, i, token).ConfigureAwait(false)) continue;

                string sql = migration.Statements[i];
                using (NpgsqlCommand cmd = new NpgsqlCommand())
                {
                    cmd.Connection = conn;
                    cmd.Transaction = tx;
                    cmd.CommandText = sql;
                    // Rewriting a large table takes longer than the default of 30 seconds, after which the upgrade would fail every time.
                    cmd.CommandTimeout = 0;
                    await cmd.ExecuteNonQueryAsync(token).ConfigureAwait(false);
                }
            }
        }

        private void InitializeImplementations()
        {
            Fleets = new FleetMethods(this, _Settings, _Logging);
            Vessels = new VesselMethods(this, _Settings, _Logging);
            Captains = new CaptainMethods(this, _Settings, _Logging);
            MissionWaitIntervals = new Armada.Core.Database.MissionWaitIntervalMethods(() => new Npgsql.NpgsqlConnection(_ConnectionString));
            CaptainSelections = new Armada.Core.Database.CaptainSelectionMethods(() => new Npgsql.NpgsqlConnection(_ConnectionString));
            Missions = new MissionMethods(this, _Settings, _Logging);
            Voyages = new VoyageMethods(this, _Settings, _Logging);
            Objectives = new ObjectiveMethods(this, _Settings, _Logging);
            Jobs = new JobMethods(this, _Settings, _Logging);
            ModelEndpoints = new ModelEndpointMethods(this, _Settings, _Logging);
            Harbors = new HarborMethods(this, _Settings, _Logging);
            RuntimeLogins = new RuntimeLoginMethods(this, _Settings, _Logging);
            Memories = new MemoryMethods(this, _Settings, _Logging);
            VesselImportBatches = new VesselImportBatchMethods(this, _Settings, _Logging);
            VesselImportItems = new VesselImportItemMethods(this, _Settings, _Logging);
            VesselImportFleetRecommendations = new VesselImportFleetRecommendationMethods(this, _Settings, _Logging);
            Conversations = new ConversationMethods(this, _Settings, _Logging);
            ConversationFolders = new ConversationFolderMethods(new PostgresqlBlackBoxSqlDialect(this));
            ConversationQuestions = new ConversationQuestionMethods(new PostgresqlBlackBoxSqlDialect(this));
            ConversationMessages = new ConversationMessageMethods(this, _Settings, _Logging);
            ConversationToolCalls = new ConversationToolCallMethods(this, _Settings, _Logging);
            Proposals = new ProposalMethods(this);
            TrackedWork = new TrackedWorkMethods(this, _Settings, _Logging);
            CliPermissionRequests = new CliPermissionRequestMethods(this, _Settings, _Logging);
            CliPermissionRules = new CliPermissionRuleMethods(this, _Settings, _Logging);
            StageOutcomes = new StageOutcomeMethods(this, _Settings, _Logging);
            BlackBoxEntries = new BlackBoxEntryMethods(this);
            BlackBoxObjects = new BlackBoxObjectMethods(this);
            BlackBoxFiles = new BlackBoxFileMethods(this);
            BlackBoxLinks = new BlackBoxLinkMethods(this);
            BlackBoxNotes = new BlackBoxNoteMethods(this);
            RecoveryState = new RecoveryStateMethods(this);
            Lineages = new LineageMethods(new PostgresqlBlackBoxSqlDialect(this));
            Freezes = new FreezeMethods(new PostgresqlBlackBoxSqlDialect(this));
            EmployeeSkills = new EmployeeSkillMethods(new PostgresqlBlackBoxSqlDialect(this));
            AgentCardOverrides = new AgentCardOverrideMethods(new PostgresqlBlackBoxSqlDialect(this));
            TeamConnections = new TeamConnectionMethods(new PostgresqlBlackBoxSqlDialect(this));
            EmployeeEnvelopes = new EmployeeEnvelopeMethods(new PostgresqlBlackBoxSqlDialect(this));
            PlanSlices = new PlanSliceMethods(new PostgresqlBlackBoxSqlDialect(this));
            Budgets = new BudgetMethods(new PostgresqlBlackBoxSqlDialect(this));
            OrgAlerts = new OrgAlertMethods(new PostgresqlBlackBoxSqlDialect(this));
            LineageRetrospectives = new LineageRetrospectiveMethods(new PostgresqlBlackBoxSqlDialect(this));
            ReviewDetections = new ReviewDetectionMethods(new PostgresqlBlackBoxSqlDialect(this));
            VaultSecrets = new SecretMethods(new PostgresqlBlackBoxSqlDialect(this));
            Registries = new RegistryMethods(new PostgresqlBlackBoxSqlDialect(this));
            PublishIntents = new PublishIntentMethods(new PostgresqlBlackBoxSqlDialect(this));
            ReleaseApprovals = new ReleaseApprovalMethods(new PostgresqlBlackBoxSqlDialect(this));
            ReleaseRuns = new ReleaseRunMethods(new PostgresqlBlackBoxSqlDialect(this));
            VesselReleaseSettings = new VesselReleaseSettingsMethods(new PostgresqlBlackBoxSqlDialect(this));
            Triggers = new TriggerMethods(new PostgresqlBlackBoxSqlDialect(this));
            TriggerFires = new TriggerFireMethods(new PostgresqlBlackBoxSqlDialect(this));
            SecretRevealScopes = new SecretRevealScopeMethods(new PostgresqlBlackBoxSqlDialect(this));
            ScratchWorkspaces = new ScratchWorkspaceMethods(new PostgresqlBlackBoxSqlDialect(this));
            Artifacts = new ArtifactMethods(new PostgresqlBlackBoxSqlDialect(this));
            OutboundAllowedNetworks = new OutboundAllowedNetworkMethods(new PostgresqlBlackBoxSqlDialect(this));
            ToolServers = new ToolServerMethods(new PostgresqlBlackBoxSqlDialect(this));
            SecretGrants = new SecretGrantMethods(new PostgresqlBlackBoxSqlDialect(this));
            SecretUses = new SecretUseMethods(new PostgresqlBlackBoxSqlDialect(this));

            FleetDependencies = new FleetDependencyMethods(new PostgresqlBlackBoxSqlDialect(this));
            Propagations = new PropagationMethods(new PostgresqlBlackBoxSqlDialect(this));
            OutwardPosts = new OutwardPostMethods(new PostgresqlBlackBoxSqlDialect(this));
            ReleaseWorkflows = new ReleaseWorkflowMethods(new PostgresqlBlackBoxSqlDialect(this));
            HostToolchains = new HostToolchainMethods(new PostgresqlBlackBoxSqlDialect(this));
            EmployeeToolGrants = new EmployeeToolGrantMethods(new PostgresqlBlackBoxSqlDialect(this));
            ManifestApplies = new ManifestApplyMethods(new PostgresqlBlackBoxSqlDialect(this));
            Organization = new OrganizationReadMethods(new PostgresqlBlackBoxSqlDialect(this));
            EmployeeTemplates = new EmployeeTemplateMethods(new PostgresqlBlackBoxSqlDialect(this));
            A2APeers = new A2APeerMethods(new PostgresqlBlackBoxSqlDialect(this));
            ChatConnections = new ChatConnectionMethods(new PostgresqlBlackBoxSqlDialect(this));
            ChatLinks = new ChatLinkMethods(new PostgresqlBlackBoxSqlDialect(this));
            ChatPeople = new ChatPersonMethods(new PostgresqlBlackBoxSqlDialect(this));
            ChatThreads = new ChatThreadMethods(new PostgresqlBlackBoxSqlDialect(this));
            ChatEvents = new ChatEventMethods(new PostgresqlBlackBoxSqlDialect(this));
            ChatPosts = new ChatPostMethods(new PostgresqlBlackBoxSqlDialect(this));
            RemoteAgents = new RemoteAgentMethods(new PostgresqlBlackBoxSqlDialect(this));
            EmployeeTools = new EmployeeToolMethods(new PostgresqlBlackBoxSqlDialect(this));
            DispatchTerms = new DispatchTermsMethods(new PostgresqlBlackBoxSqlDialect(this));
            GuardEvents = new GuardEventMethods(new PostgresqlBlackBoxSqlDialect(this));
            GuardLimits = new GuardLimitMethods(new PostgresqlBlackBoxSqlDialect(this));
            AuthorityItems = new AuthorityItemMethods(new PostgresqlBlackBoxSqlDialect(this));
            RetuneTrials = new RetuneTrialMethods(new PostgresqlBlackBoxSqlDialect(this));
            EmployeeLocks = new EmployeeLockMethods(new PostgresqlBlackBoxSqlDialect(this));
            CredentialApprovals = new CredentialApprovalMethods(new PostgresqlBlackBoxSqlDialect(this));
            StandingApprovals = new StandingApprovalMethods(new PostgresqlBlackBoxSqlDialect(this));
            OfficeMembers = new OfficeMemberMethods(new PostgresqlBlackBoxSqlDialect(this));
            EmployeeTrackRecords = new EmployeeTrackRecordMethods(new PostgresqlBlackBoxSqlDialect(this));
            AgentActs = new AgentActMethods(new PostgresqlBlackBoxSqlDialect(this));
            AttentionEvents = new AttentionEventMethods(new PostgresqlBlackBoxSqlDialect(this));
            Insights = new InsightsMethods(new PostgresqlBlackBoxSqlDialect(this));
            IdempotencyKeys = new IdempotencyMethods(new PostgresqlBlackBoxSqlDialect(this));
            StageSubmissions = new StageSubmissionMethods(this);
            BlackBoxMigrations = new BlackBoxMigrationMethods(this);
            BlackBoxSuccesses = new BlackBoxSuccessMethods(this);
            BlackBoxRecoveryOutcomes = new BlackBoxRecoveryOutcomeMethods(this);
            HandoffArtifacts = new HandoffArtifactMethods(this, _Settings, _Logging);
            FailureCauseRules = new FailureCauseRuleMethods(this, _Settings, _Logging);
            ModelProbeRuns = new ModelProbeRunMethods(this, _Settings, _Logging);
            ModelProfiles = new ModelProfileMethods(this, _Settings, _Logging);
            ModelAlerts = new ModelAlertMethods(this, _Settings, _Logging);
            ModelProbeResults = new ModelProbeResultMethods(this, _Settings, _Logging);
            BatteryRuns = new BatteryRunMethods(this, _Settings, _Logging);
            BatteryTaskResults = new BatteryTaskResultMethods(this, _Settings, _Logging);
            PushDevices = new PushDeviceMethods(this, _Settings, _Logging);
            Incidents = new IncidentMethods(this, _Settings, _Logging);
            RunbookExecutions = new RunbookExecutionMethods(this, _Settings, _Logging);
            Runbooks = new RunbookMethods(this, _Settings, _Logging);
            HarborJobs = new HarborJobMethods(this, _Settings, _Logging);
            HarborLinkSamples = new HarborLinkSampleMethods(this, _Settings, _Logging);
            HarborLinkEvents = new HarborLinkEventMethods(this, _Settings, _Logging);
            FleetActions = new FleetActionMethods(this, _Settings, _Logging);
            FleetActionRuns = new FleetActionRunMethods(this, _Settings, _Logging);
            FleetActionRunTargets = new FleetActionRunTargetMethods(this, _Settings, _Logging);
            VesselHealth = new VesselHealthMethods(this, _Settings, _Logging);
            VesselHealthFindings = new VesselHealthFindingMethods(this, _Settings, _Logging);
            VesselDependencies = new VesselDependencyMethods(this, _Settings, _Logging);
            VesselHealthOverrides = new VesselHealthOverrideMethods(this, _Settings, _Logging);
            UsageSnapshots = new UsageSnapshotMethods(this, _Settings, _Logging);
            UsageMemberships = new UsageAccountMembershipMethods(this, _Settings, _Logging);
            UsageRollups = new UsageHourlyRollupMethods(this, _Settings, _Logging);
            Docks = new DockMethods(this, _Settings, _Logging);
            Events = new EventMethods(_DataSource);
            RequestHistory = new RequestHistoryMethods(_DataSource);
            TokenUsage = new TokenUsageMethods(_DataSource);
            MergeEntries = new MergeEntryMethods(_DataSource);
            Tenants = new TenantMethods(this, _Settings, _Logging);
            Users = new UserMethods(this, _Settings, _Logging);
            Credentials = new CredentialMethods(this);
            OneTimeCodes = new OneTimeCodeMethods(this);
            Reveals = new RevealMethods(this);
            AccountNotices = new AccountNoticeMethods(this);
            InboxSnoozes = new InboxSnoozeMethods(this);
            PromptTemplates = new PromptTemplateMethods(this, _Settings, _Logging);
            Playbooks = new PlaybookMethods(this, _Settings, _Logging);
            Employees = new EmployeeMethods(this);
            EmployeeRevisions = new EmployeeRevisionMethods(this);
            UpgradeReports = new UpgradeReportMethods(new PostgresqlBlackBoxSqlDialect(this), DatabaseTypeEnum.Postgresql);
            RunTokens = new RunTokenMethods(new PostgresqlBlackBoxSqlDialect(this));
            Turns = new TurnMethods(new PostgresqlBlackBoxSqlDialect(this));
            EmployeeInbox = new EmployeeInboxMethods(new PostgresqlBlackBoxSqlDialect(this));
            AgentTasks = new AgentTaskMethods(new PostgresqlBlackBoxSqlDialect(this));
            Consults = new ConsultMethods(new PostgresqlBlackBoxSqlDialect(this));
            AgentMessages = new AgentMessageMethods(new PostgresqlBlackBoxSqlDialect(this));
            Escalations = new EscalationMethods(new PostgresqlBlackBoxSqlDialect(this));
            Disputes = new DisputeMethods(new PostgresqlBlackBoxSqlDialect(this));
            MissionWaits = new MissionWaitMethods(new PostgresqlBlackBoxSqlDialect(this));
            Findings = new FindingMethods(new PostgresqlBlackBoxSqlDialect(this));
            A2A = new A2AMethods(new PostgresqlBlackBoxSqlDialect(this));
            AgentTaskFanOuts = new AgentTaskFanOutMethods(new PostgresqlBlackBoxSqlDialect(this));
            VesselScaffolds = new VesselScaffoldMethods(new PostgresqlBlackBoxSqlDialect(this));
            RunSessions = new RunSessionMethods(new PostgresqlBlackBoxSqlDialect(this));
            AttachDeskTables(new PostgresqlBlackBoxSqlDialect(this));
            StandingOrders = new StandingOrderMethods(new PostgresqlBlackBoxSqlDialect(this));
            Wakes = new WakeMethods(new PostgresqlBlackBoxSqlDialect(this));
            Pipelines = new PipelineMethods(this, _Settings, _Logging);
            WorkflowProfiles = new WorkflowProfileMethods(this);
            ProjectProfiles = new ProjectProfileMethods(this);
            Skills = new SkillMethods(this);
            Environments = new DeploymentEnvironmentMethods(this);
            CheckRuns = new CheckRunMethods(this);
            Releases = new ReleaseMethods(this);
            Deployments = new DeploymentMethods(this);
            CoordinationLeases = new CoordinationLeaseMethods(this, _Settings, _Logging);
        }

        #endregion
    }
}

