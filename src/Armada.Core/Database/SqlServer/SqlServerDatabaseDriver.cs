namespace Armada.Core.Database.SqlServer
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Microsoft.Data.SqlClient;
    using Armada.Core.Database.Interfaces;
    using Armada.Core.Database.SqlServer.Implementations;
    using Armada.Core.Database.SqlServer.Queries;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// SQL Server implementation of the Armada database driver.
    /// </summary>
    public class SqlServerDatabaseDriver : DatabaseDriver
    {
        #region Public-Members

        /// <summary>
        /// Connection string for the SQL Server database.
        /// </summary>
        internal string ConnectionString
        {
            get { return _ConnectionString; }
        }

        #endregion

        #region Private-Members

        private string _Header = "[SqlServerDatabaseDriver] ";
        private DatabaseSettings _Settings;
        private string _ConnectionString;
        private LoggingModule _Logging;
        private bool _Disposed = false;

        private static readonly string _Iso8601Format = "yyyy-MM-ddTHH:mm:ss.fffffffZ";

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate the SQL Server database driver.
        /// </summary>
        /// <param name="settings">Database settings.</param>
        /// <param name="logging">Logging module.</param>
        public SqlServerDatabaseDriver(DatabaseSettings settings, LoggingModule logging)
        {
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _ConnectionString = settings.GetConnectionString();
            Storage = new StorageMethods(_ConnectionString);

            Fleets = new FleetMethods(this, _Settings, _Logging);
            Vessels = new VesselMethods(this, _Settings, _Logging);
            Captains = new CaptainMethods(this, _Settings, _Logging);
            MissionWaitIntervals = new Armada.Core.Database.MissionWaitIntervalMethods(() => new Microsoft.Data.SqlClient.SqlConnection(_ConnectionString));
            CaptainSelections = new Armada.Core.Database.CaptainSelectionMethods(() => new Microsoft.Data.SqlClient.SqlConnection(_ConnectionString));
            Missions = new MissionMethods(this, _Settings, _Logging);
            Voyages = new VoyageMethods(this, _Settings, _Logging);
            PlanningSessions = new PlanningSessionMethods(this, _Settings, _Logging);
            PlanningSessionMessages = new PlanningSessionMessageMethods(this, _Settings, _Logging);
            Objectives = new ObjectiveMethods(this, _Settings, _Logging);
            Jobs = new JobMethods(this, _Settings, _Logging);
            ModelEndpoints = new ModelEndpointMethods(this, _Settings, _Logging);
            Harbors = new HarborMethods(this, _Settings, _Logging);
            RuntimeLogins = new RuntimeLoginMethods(this, _Settings, _Logging);
            Memories = new MemoryMethods(this, _Settings, _Logging);
            VesselImportBatches = new VesselImportBatchMethods(this, _Settings, _Logging);
            VesselImportItems = new VesselImportItemMethods(this, _Settings, _Logging);
            VesselImportFleetRecommendations = new VesselImportFleetRecommendationMethods(this, _Settings, _Logging);
            AskThreads = new AskThreadMethods(this, _Settings, _Logging);
            AskMessages = new AskMessageMethods(this, _Settings, _Logging);
            AskMessageToolCalls = new AskMessageToolCallMethods(this, _Settings, _Logging);
            AskActionProposals = new AskActionProposalMethods(this, _Settings, _Logging);
            AskTrackedWork = new AskTrackedWorkMethods(this, _Settings, _Logging);
            CliPermissionRequests = new CliPermissionRequestMethods(this, _Settings, _Logging);
            CliPermissionRules = new CliPermissionRuleMethods(this, _Settings, _Logging);
            StageOutcomes = new StageOutcomeMethods(this, _Settings, _Logging);
            BlackBoxEntries = new BlackBoxEntryMethods(this);
            BlackBoxObjects = new BlackBoxObjectMethods(this);
            BlackBoxFiles = new BlackBoxFileMethods(this);
            BlackBoxLinks = new BlackBoxLinkMethods(this);
            BlackBoxNotes = new BlackBoxNoteMethods(this);
            RecoveryState = new RecoveryStateMethods(this);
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
            ObjectiveRefinementSessions = new ObjectiveRefinementSessionMethods(this, _Settings, _Logging);
            ObjectiveRefinementMessages = new ObjectiveRefinementMessageMethods(this, _Settings, _Logging);
            Docks = new DockMethods(this, _Settings, _Logging);
            Signals = new SignalMethods(this, _Settings, _Logging);
            Events = new EventMethods(this, _Settings, _Logging);
            RequestHistory = new RequestHistoryMethods(this);
            TokenUsage = new TokenUsageMethods(this);
            MergeEntries = new MergeEntryMethods(this, _Settings, _Logging);
            CoordinationLeases = new CoordinationLeaseMethods(this, _Settings, _Logging);
            Tenants = new TenantMethods(this, _Settings, _Logging);
            Users = new UserMethods(this, _Settings, _Logging);
            Credentials = new CredentialMethods(this, _Settings, _Logging);
            PromptTemplates = new PromptTemplateMethods(this, _Settings, _Logging);
            Playbooks = new PlaybookMethods(this, _Settings, _Logging);
            Personas = new PersonaMethods(this, _Settings, _Logging);
            Pipelines = new PipelineMethods(this, _Settings, _Logging);
            WorkflowProfiles = new WorkflowProfileMethods(this);
            ProjectProfiles = new ProjectProfileMethods(this);
            Skills = new SkillMethods(this);
            Environments = new DeploymentEnvironmentMethods(this);
            CheckRuns = new CheckRunMethods(this);
            Releases = new ReleaseMethods(this);
            Deployments = new DeploymentMethods(this);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Initialize the database, running any pending schema migrations.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        public override async Task InitializeAsync(CancellationToken token = default)
        {
            _Logging.Debug(_Header + "initializing database");

            using (SqlConnection conn = new SqlConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);

                // Create migration tracking table
                using (SqlCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = TableQueries.SchemaMigrations;
                    await cmd.ExecuteNonQueryAsync(token).ConfigureAwait(false);
                }

                // Read every applied version. The maximum remains the current schema version.
                List<int> appliedVersions = new List<int>();
                int currentVersion = 0;
                using (SqlCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT version FROM schema_migrations;";
                    using (SqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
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
                List<SchemaMigration> migrations = TableQueries.GetMigrations();
                RecordMigrationLedger("SQL Server", migrations, appliedVersions, _Logging, _Header);
                int applied = 0;

                foreach (SchemaMigration migration in migrations)
                {
                    if (migration.Version <= currentVersion) continue;

                    _Logging.Info(_Header + "applying migration v" + migration.Version + ": " + migration.Description);

                    using (SqlTransaction tx = (SqlTransaction)await conn.BeginTransactionAsync(token).ConfigureAwait(false))
                    {
                        await ExecuteMigrationAsync(conn, tx, migration, token).ConfigureAwait(false);

                        // Record migration
                        using (SqlCommand cmd = conn.CreateCommand())
                        {
                            cmd.Transaction = tx;
                            cmd.CommandText = "INSERT INTO schema_migrations (version, description, applied_utc) VALUES (@v, @d, @t);";
                            cmd.Parameters.AddWithValue("@v", migration.Version);
                            cmd.Parameters.AddWithValue("@d", migration.Description);
                            cmd.Parameters.AddWithValue("@t", DateTime.UtcNow);
                            await cmd.ExecuteNonQueryAsync(token).ConfigureAwait(false);
                        }

                        await tx.CommitAsync(token).ConfigureAwait(false);
                        applied++;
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
                _Logging.Info(_Header + "first boot detected, seeding default tenant, user, and credential");

                TenantMetadata defaultTenant = new TenantMetadata();
                defaultTenant.Id = Constants.DefaultTenantId;
                defaultTenant.Name = Constants.DefaultTenantName;
                defaultTenant.IsProtected = true;
                await Tenants.CreateAsync(defaultTenant, token).ConfigureAwait(false);
            }

            // Ensure default user and credential exist (migration may have seeded tenant without user)
            UserMaster? existingUser = await Users.ReadByIdAsync(Constants.DefaultUserId, token).ConfigureAwait(false);
            if (existingUser == null)
            {
                _Logging.Info(_Header + "seeding default user and credential");

                UserMaster defaultUser = new UserMaster();
                defaultUser.Id = Constants.DefaultUserId;
                defaultUser.TenantId = Constants.DefaultTenantId;
                defaultUser.Email = Constants.DefaultUserEmail;
                defaultUser.PasswordSha256 = UserMaster.ComputePasswordHash(Constants.DefaultUserPassword);
                defaultUser.IsAdmin = true;
                defaultUser.IsTenantAdmin = true;
                defaultUser.IsProtected = true;
                await Users.CreateAsync(defaultUser, token).ConfigureAwait(false);

                Credential defaultCred = new Credential();
                defaultCred.Id = Constants.DefaultCredentialId;
                defaultCred.Name = Constants.DefaultCredentialName;
                defaultCred.TenantId = Constants.DefaultTenantId;
                defaultCred.UserId = Constants.DefaultUserId;
                defaultCred.BearerToken = Constants.DefaultBearerToken;
                defaultCred.IsProtected = true;
                await Credentials.CreateAsync(defaultCred, token).ConfigureAwait(false);

                _Logging.Info(_Header + "default data seeded successfully");
            }
        }

        /// <summary>
        /// Get the current schema version.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Current schema version number, or 0 if no migrations have been applied.</returns>
        public override async Task<int> GetSchemaVersionAsync(CancellationToken token = default)
        {
            using (SqlConnection conn = new SqlConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);

                // Check if schema_migrations table exists
                using (SqlCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES
                        WHERE TABLE_NAME = 'schema_migrations';";
                    object? result = await cmd.ExecuteScalarAsync(token).ConfigureAwait(false);
                    if (result == null || Convert.ToInt32(result) == 0) return 0;
                }

                using (SqlCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT COALESCE(MAX(version), 0) FROM schema_migrations;";
                    object? result = await cmd.ExecuteScalarAsync(token).ConfigureAwait(false);
                    if (result != null && result != DBNull.Value) return Convert.ToInt32(result);
                    return 0;
                }
            }
        }

        /// <summary>
        /// Dispose of resources.
        /// </summary>
        public override void Dispose()
        {
            if (_Disposed) return;
            _Disposed = true;
            _Logging.Debug(_Header + "disposed");
        }

        /// <inheritdoc />
        public override int GetLatestSchemaVersion()
        {
            List<SchemaMigration> migrations = TableQueries.GetMigrations();
            return migrations.Count == 0 ? 0 : migrations[migrations.Count - 1].Version;
        }

        #endregion

        #region Internal-Methods

        /// <inheritdoc />
        internal override IReadOnlyList<SchemaMigration> GetMigrationsForVerification()
        {
            return TableQueries.GetMigrations();
        }

        /// <inheritdoc />
        internal override async Task ReplayMigrationsAsync(CancellationToken token = default)
        {
            int version = await GetSchemaVersionAsync(token).ConfigureAwait(false);
            using (SqlConnection conn = new SqlConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                foreach (SchemaMigration migration in TableQueries.GetMigrations())
                {
                    // v121 is a destructive boundary: verify historical migrations on an upgrade fixture, never recreate removed columns.
                    if (version >= 121 && migration.Version < 119) continue;
                    using (SqlTransaction tx = (SqlTransaction)await conn.BeginTransactionAsync(token).ConfigureAwait(false))
                    {
                        await ExecuteMigrationAsync(conn, tx, migration, token).ConfigureAwait(false);
                        await tx.CommitAsync(token).ConfigureAwait(false);
                    }
                }
            }
        }

        private static async Task ExecuteMigrationAsync(SqlConnection conn, SqlTransaction tx, SchemaMigration migration, CancellationToken token)
        {
            if (!String.IsNullOrEmpty(migration.AlreadyAppliedCheckSql))
            {
                using (SqlCommand check = conn.CreateCommand())
                {
                    check.Transaction = tx;
                    check.CommandText = migration.AlreadyAppliedCheckSql;
                    object? found = await check.ExecuteScalarAsync(token).ConfigureAwait(false);
                    if (found != null && found != DBNull.Value && Convert.ToInt64(found) != 0) return;
                }
            }

            foreach (string sql in migration.Statements)
            {
                using (SqlCommand cmd = conn.CreateCommand())
                {
                    cmd.Transaction = tx;
                    cmd.CommandText = sql;
                    await cmd.ExecuteNonQueryAsync(token).ConfigureAwait(false);
                }
            }
        }

        /// <summary>
        /// Convert a DateTime to an ISO 8601 UTC string.
        /// A value with no kind keeps its clock and is written as UTC.
        /// A local value is converted to UTC. A UTC value is unchanged.
        /// </summary>
        /// <param name="dt">DateTime value.</param>
        /// <returns>ISO 8601 formatted string.</returns>
        internal static string ToIso8601(DateTime dt)
        {
            return UtcClock.Format(dt, _Iso8601Format);
        }

        /// <summary>
        /// Parse an ISO 8601 string to DateTime.
        /// </summary>
        /// <param name="value">ISO 8601 string.</param>
        /// <returns>DateTime value.</returns>
        internal static DateTime FromIso8601(string value)
        {
            return UtcClock.Parse(value);
        }

        /// <summary>
        /// Parse an ISO 8601 string to nullable DateTime.
        /// </summary>
        /// <param name="value">Object value to parse.</param>
        /// <returns>Nullable DateTime value.</returns>
        internal static DateTime? FromIso8601Nullable(object value)
        {
            if (value == null || value == DBNull.Value) return null;
            if (value is DateTime timestamp) return DateTime.SpecifyKind(timestamp, DateTimeKind.Utc);
            string str = value.ToString()!;
            if (string.IsNullOrEmpty(str)) return null;
            return FromIso8601(str);
        }

        /// <summary>
        /// Convert an object value to a nullable string, handling DBNull.
        /// </summary>
        /// <param name="value">Object value.</param>
        /// <returns>String value or null.</returns>
        internal static string? NullableString(object value)
        {
            if (value == null || value == DBNull.Value) return null;
            string str = value.ToString()!;
            return string.IsNullOrEmpty(str) ? null : str;
        }

        /// <summary>
        /// Read a nullable boolean from a SqlDataReader column.
        /// </summary>
        /// <param name="reader">Data reader.</param>
        /// <param name="column">Column name.</param>
        /// <returns>Nullable boolean value.</returns>
        internal static bool? NullableBool(SqlDataReader reader, string column)
        {
            try
            {
                object value = reader[column];
                if (value == null || value == DBNull.Value) return null;
                return Convert.ToBoolean(value);
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Convert an object value to a nullable int, handling DBNull.
        /// </summary>
        /// <param name="value">Object value.</param>
        /// <returns>Nullable int value.</returns>
        internal static int? NullableInt(object value)
        {
            if (value == null || value == DBNull.Value) return null;
            return Convert.ToInt32(value);
        }

        /// <summary>
        /// Convert a native DATETIME2 column value to a nullable UTC DateTime, handling DBNull.
        /// SQL Server returns DATETIME2 values with an unspecified kind; they are stamped as UTC
        /// here because all Armada timestamps are stored and compared in UTC.
        /// </summary>
        /// <param name="value">Object value.</param>
        /// <returns>Nullable UTC DateTime value.</returns>
        internal static DateTime? NullableDateTime(object value)
        {
            if (value == null || value == DBNull.Value) return null;
            if (value is DateTime dt) return DateTime.SpecifyKind(dt, DateTimeKind.Utc);
            return DateTime.SpecifyKind(Convert.ToDateTime(value, CultureInfo.InvariantCulture), DateTimeKind.Utc);
        }

        /// <summary>
        /// Convert a SqlDataReader row to a Fleet model.
        /// </summary>
        /// <param name="reader">Data reader positioned on a row.</param>
        /// <returns>Fleet instance.</returns>
        internal static Fleet FleetFromReader(SqlDataReader reader)
        {
            Fleet fleet = new Fleet();
            fleet.Id = reader["id"].ToString()!;
            fleet.TenantId = NullableString(reader["tenant_id"]);
            fleet.UserId = NullableString(reader["user_id"]);
            fleet.Name = reader["name"].ToString()!;
            fleet.Description = NullableString(reader["description"]);
            try { fleet.DefaultPipelineId = NullableString(reader["default_pipeline_id"]); } catch { }
            fleet.Active = Convert.ToBoolean(reader["active"]);
            fleet.CreatedUtc = FromIso8601(reader["created_utc"].ToString()!);
            fleet.LastUpdateUtc = FromIso8601(reader["last_update_utc"].ToString()!);
            return fleet;
        }

        /// <summary>
        /// Convert a SqlDataReader row to a Vessel model.
        /// </summary>
        /// <param name="reader">Data reader positioned on a row.</param>
        /// <returns>Vessel instance.</returns>
        internal static Vessel VesselFromReader(SqlDataReader reader)
        {
            Vessel vessel = new Vessel();
            vessel.Id = reader["id"].ToString()!;
            vessel.TenantId = NullableString(reader["tenant_id"]);
            vessel.UserId = NullableString(reader["user_id"]);
            vessel.FleetId = NullableString(reader["fleet_id"]);
            vessel.Name = reader["name"].ToString()!;
            vessel.RepoUrl = NullableString(reader["repo_url"]);
            vessel.LocalPath = NullableString(reader["local_path"]);
            vessel.WorkingDirectory = NullableString(reader["working_directory"]);
            vessel.PreferredHarborId = NullableString(reader["preferred_harbor_id"]);
            vessel.RequiredCapabilities = NullableString(reader["required_capabilities"]);
            vessel.ProjectContext = NullableString(reader["project_context"]);
            vessel.StyleGuide = NullableString(reader["style_guide"]);
            try { vessel.EnableModelContext = Convert.ToBoolean(reader["enable_model_context"]); }
            catch { vessel.EnableModelContext = true; }
            vessel.ModelContext = NullableString(reader["model_context"]);
            vessel.GitHubTokenOverride = NullableString(reader["github_token_override"]);
            vessel.NormalizeGitHubTokenOverride();
            string? landingModeStr = NullableString(reader["landing_mode"]);
            if (!String.IsNullOrEmpty(landingModeStr) && Enum.TryParse<LandingModeEnum>(landingModeStr, out LandingModeEnum lm))
                vessel.LandingMode = lm;
            string? branchCleanupStr = NullableString(reader["branch_cleanup_policy"]);
            if (!String.IsNullOrEmpty(branchCleanupStr) && Enum.TryParse<BranchCleanupPolicyEnum>(branchCleanupStr, out BranchCleanupPolicyEnum bcp))
                vessel.BranchCleanupPolicy = bcp;
            try { vessel.RequirePassingChecksToLand = Convert.ToBoolean(reader["require_passing_checks_to_land"]); }
            catch { vessel.RequirePassingChecksToLand = false; }
            try { object autoApproveValue = reader["auto_approve"]; vessel.AutoApprove = autoApproveValue == null || autoApproveValue == DBNull.Value ? (bool?)null : Convert.ToBoolean(autoApproveValue); }
            catch { vessel.AutoApprove = null; }
            vessel.MaxParallelVoyages = Convert.ToInt32(reader["max_parallel_voyages"]);
            vessel.MaxParallelMissionsPerVoyage = Convert.ToInt32(reader["max_parallel_missions_per_voyage"]);
            try { vessel.DefaultPipelineId = NullableString(reader["default_pipeline_id"]); } catch { }
            try
            {
                string? protectedPatternsJson = NullableString(reader["protected_branch_patterns_json"]);
                if (!String.IsNullOrWhiteSpace(protectedPatternsJson))
                    vessel.ProtectedBranchPatterns = JsonSerializer.Deserialize<List<string>>(protectedPatternsJson) ?? new List<string>();
            }
            catch (JsonException exception) { throw new InvalidOperationException("Invalid JSON in protected_branch_patterns_json for vessel " + vessel.Id + ".", exception); }
            catch { }
            try { vessel.SecretScanEnabled = Convert.ToBoolean(reader["secret_scan_enabled"]); }
            catch { vessel.SecretScanEnabled = false; }
            try
            {
                string? protectedPathPatternsJson = NullableString(reader["protected_path_patterns_json"]);
                if (!String.IsNullOrWhiteSpace(protectedPathPatternsJson))
                    vessel.ProtectedPathPatterns = JsonSerializer.Deserialize<List<string>>(protectedPathPatternsJson) ?? new List<string>();
            }
            catch (JsonException exception) { throw new InvalidOperationException("Invalid JSON in protected_path_patterns_json for vessel " + vessel.Id + ".", exception); }
            catch { }
            try
            {
                string? privateIdentifierDenylistJson = NullableString(reader["private_identifier_denylist_json"]);
                if (!String.IsNullOrWhiteSpace(privateIdentifierDenylistJson))
                    vessel.PrivateIdentifierDenylist = JsonSerializer.Deserialize<List<string>>(privateIdentifierDenylistJson) ?? new List<string>();
            }
            catch (JsonException exception) { throw new InvalidOperationException("Invalid JSON in private_identifier_denylist_json for vessel " + vessel.Id + ".", exception); }
            catch { }
            try { vessel.ReleaseBranchPrefix = NullableString(reader["release_branch_prefix"]) ?? "release/"; } catch { vessel.ReleaseBranchPrefix = "release/"; }
            try { vessel.HotfixBranchPrefix = NullableString(reader["hotfix_branch_prefix"]) ?? "hotfix/"; } catch { vessel.HotfixBranchPrefix = "hotfix/"; }
            try { vessel.RequirePullRequestForProtectedBranches = Convert.ToBoolean(reader["require_pull_request_for_protected_branches"]); }
            catch { vessel.RequirePullRequestForProtectedBranches = false; }
            try { vessel.RequireMergeQueueForReleaseBranches = Convert.ToBoolean(reader["require_merge_queue_for_release_branches"]); }
            catch { vessel.RequireMergeQueueForReleaseBranches = false; }
            try { vessel.AutoLandEnabled = Convert.ToBoolean(reader["auto_land_enabled"]); }
            catch { vessel.AutoLandEnabled = false; }
            try { vessel.AutoLandMaxFiles = Convert.ToInt32(reader["auto_land_max_files"]); }
            catch { vessel.AutoLandMaxFiles = 0; }
            try { vessel.AutoLandMaxLines = Convert.ToInt32(reader["auto_land_max_lines"]); }
            catch { vessel.AutoLandMaxLines = 0; }
            try
            {
                string? autoLandPathAllowGlobsJson = NullableString(reader["auto_land_path_allow_globs_json"]);
                if (!String.IsNullOrWhiteSpace(autoLandPathAllowGlobsJson))
                    vessel.AutoLandPathAllowGlobs = JsonSerializer.Deserialize<List<string>>(autoLandPathAllowGlobsJson) ?? new List<string>();
            }
            catch (JsonException exception) { throw new InvalidOperationException("Invalid JSON in auto_land_path_allow_globs_json for vessel " + vessel.Id + ".", exception); }
            catch { }
            try
            {
                string? autoLandPathDenyGlobsJson = NullableString(reader["auto_land_path_deny_globs_json"]);
                if (!String.IsNullOrWhiteSpace(autoLandPathDenyGlobsJson))
                    vessel.AutoLandPathDenyGlobs = JsonSerializer.Deserialize<List<string>>(autoLandPathDenyGlobsJson) ?? new List<string>();
            }
            catch (JsonException exception) { throw new InvalidOperationException("Invalid JSON in auto_land_path_deny_globs_json for vessel " + vessel.Id + ".", exception); }
            catch { }
            try { vessel.DefinitionOfDoneEnabled = Convert.ToBoolean(reader["definition_of_done_enabled"]); }
            catch { vessel.DefinitionOfDoneEnabled = false; }
            try { vessel.DefinitionOfDoneBuildCommand = NullableString(reader["definition_of_done_build_command"]); }
            catch { vessel.DefinitionOfDoneBuildCommand = null; }
            try { vessel.DefinitionOfDoneTestCommand = NullableString(reader["definition_of_done_test_command"]); }
            catch { vessel.DefinitionOfDoneTestCommand = null; }
            try { vessel.TestCommand = NullableString(reader["test_command"]); }
            catch { vessel.TestCommand = null; }
            try { vessel.LintCommand = NullableString(reader["lint_command"]); }
            catch { vessel.LintCommand = null; }
            try { vessel.AuditCommand = NullableString(reader["audit_command"]); }
            catch { vessel.AuditCommand = null; }
            try { vessel.WorkerEnvelope = Armada.Core.Services.WorkerEnvelopeRules.FromJson(NullableString(reader["worker_envelope_json"])); } catch { }
            try { vessel.BlackBoxRetentionDays = reader["blackbox_retention_days"] == DBNull.Value ? null : Convert.ToInt32(reader["blackbox_retention_days"]); } catch { }
            try { vessel.SerializeOverlappingMissions = Convert.ToBoolean(reader["serialize_overlapping_missions"]); } catch { vessel.SerializeOverlappingMissions = false; }
            try { vessel.DefinitionOfDoneTimeoutSeconds = Convert.ToInt32(reader["definition_of_done_timeout_seconds"]); }
            catch { vessel.DefinitionOfDoneTimeoutSeconds = 1800; }
            vessel.DefaultBranch = reader["default_branch"].ToString()!;
            vessel.Active = Convert.ToBoolean(reader["active"]);
            vessel.CreatedUtc = FromIso8601(reader["created_utc"].ToString()!);
            vessel.LastUpdateUtc = FromIso8601(reader["last_update_utc"].ToString()!);
            return vessel;
        }

        /// <summary>
        /// Convert a SqlDataReader row to a Captain model.
        /// </summary>
        /// <param name="reader">Data reader positioned on a row.</param>
        /// <returns>Captain instance.</returns>
        internal static Captain CaptainFromReader(SqlDataReader reader)
        {
            Captain captain = new Captain();
            captain.Id = reader["id"].ToString()!;
            captain.TenantId = NullableString(reader["tenant_id"]);
            captain.UserId = NullableString(reader["user_id"]);
            captain.Name = reader["name"].ToString()!;
            captain.Runtime = Enum.Parse<AgentRuntimeEnum>(reader["runtime"].ToString()!);
            captain.MaxConcurrency = Convert.ToInt32(reader["max_concurrency"]);
            captain.ActiveMissionCount = Convert.ToInt32(reader["active_mission_count"]);
            captain.CurrentSessionId = reader["current_session_id"] == DBNull.Value ? null : reader["current_session_id"].ToString();
            try { captain.ActiveMissionIds = System.Text.Json.JsonSerializer.Deserialize<List<string>>(reader["active_mission_ids"].ToString() ?? "[]") ?? new List<string>(); } catch (IndexOutOfRangeException) { }

            try { captain.Model = NullableString(reader["model"]); } catch { }
            try { captain.ModelEndpointId = NullableString(reader["model_endpoint_id"]); } catch { }
            try { captain.LoginId = NullableString(reader["login_id"]); } catch { }
            try { captain.ModelProfileId = NullableString(reader["model_profile_id"]); } catch { }
            captain.SystemInstructions = NullableString(reader["system_instructions"]);
            captain.State = Enum.Parse<CaptainStateEnum>(reader["state"].ToString()!);
            captain.ProcessId = NullableInt(reader["process_id"]);
            captain.RecoveryAttempts = Convert.ToInt32(reader["recovery_attempts"]);
            captain.LastHeartbeatUtc = FromIso8601Nullable(reader["last_heartbeat_utc"]);
            try { captain.LastProcessAliveUtc = NullableDateTime(reader["last_process_alive_utc"]); } catch { }
            try { captain.QuarantineUntilUtc = FromIso8601Nullable(reader["quarantine_until_utc"]); } catch { }
            try { captain.QuarantineReason = NullableString(reader["quarantine_reason"]); } catch { }
            captain.CreatedUtc = FromIso8601(reader["created_utc"].ToString()!);
            captain.LastUpdateUtc = FromIso8601(reader["last_update_utc"].ToString()!);
            try { captain.AllowedPersonas = NullableString(reader["allowed_personas"]); } catch { }
            try { captain.PreferredPersona = NullableString(reader["preferred_persona"]); } catch { }
            try { captain.RuntimeOptionsJson = NullableString(reader["runtime_options_json"]); } catch { }
            try
            {
                string? cliPolicy = NullableString(reader["cli_permission_policy"]);
                captain.CliPermissionPolicy = !String.IsNullOrEmpty(cliPolicy) && Enum.TryParse<CliPermissionPolicyEnum>(cliPolicy, out CliPermissionPolicyEnum parsedPolicy) ? parsedPolicy : (CliPermissionPolicyEnum?)null;
            }
            catch { captain.CliPermissionPolicy = null; }
            try
            {
                string? reasoningEffortStr = NullableString(reader["reasoning_effort"]);
                if (!String.IsNullOrEmpty(reasoningEffortStr) && Enum.TryParse<ReasoningEffortEnum>(reasoningEffortStr, out ReasoningEffortEnum reasoningEffort))
                    captain.ReasoningEffort = reasoningEffort;
            }
            catch { }
            try
            {
                string? tierStr = NullableString(reader["tier"]);
                if (!String.IsNullOrEmpty(tierStr) && Enum.TryParse<CaptainTierEnum>(tierStr, out CaptainTierEnum tier))
                    captain.Tier = tier;
            }
            catch { }
            try
            {
                object enabled = reader["usage_capture_enabled"];
                if (enabled != DBNull.Value) captain.UsageCaptureEnabled = Convert.ToBoolean(enabled);
            }
            catch { }
            try { captain.UsageCaptureIntervalSeconds = Convert.ToInt32(reader["usage_capture_interval_seconds"]); } catch { }
            try
            {
                string? captureMode = NullableString(reader["usage_capture_mode"]);
                if (!String.IsNullOrEmpty(captureMode) && Enum.TryParse<UsageCaptureModeEnum>(captureMode, out UsageCaptureModeEnum parsedMode))
                    captain.UsageCaptureMode = parsedMode;
            }
            catch { }
            try { captain.UsageCaptureCommand = NullableString(reader["usage_capture_command"]); } catch { }
            captain.UsageCaptureHarborId = NullableString(reader["usage_capture_harbor_id"]);
            try { captain.Active = Convert.ToBoolean(reader["active"]); } catch { }
            return captain;
        }

        /// <summary>
        /// Convert a SqlDataReader row to a Mission model.
        /// </summary>
        /// <param name="reader">Data reader positioned on a row.</param>
        /// <returns>Mission instance.</returns>
        internal static Mission MissionFromReader(SqlDataReader reader)
        {
            Mission mission = new Mission();
            mission.Id = reader["id"].ToString()!;
            try { mission.UsageAdmissionExecutionKey = NullableString(reader["usage_execution_key"]); } catch (IndexOutOfRangeException) { }
            Armada.Core.Database.ProcessLaunchSchema.Read(reader, mission);
            mission.TenantId = NullableString(reader["tenant_id"]);
            mission.UserId = NullableString(reader["user_id"]);
            mission.VoyageId = NullableString(reader["voyage_id"]);
            mission.VesselId = NullableString(reader["vessel_id"]);
            mission.CaptainId = NullableString(reader["captain_id"]);
            try { mission.RequestedCaptainId = NullableString(reader["requested_captain_id"]); } catch { }
            Armada.Core.Database.CaptainTargetColumns.ReadMission(reader, mission);
            try { mission.AssignedHarborId = NullableString(reader["assigned_harbor_id"]); } catch { }
            mission.Title = reader["title"].ToString()!;
            mission.Description = NullableString(reader["description"]);
            mission.Status = Enum.Parse<MissionStatusEnum>(reader["status"].ToString()!);
            try
            {
                string? missionMode = NullableString(reader["mode"]);
                if (!String.IsNullOrEmpty(missionMode) && Enum.TryParse<MissionModeEnum>(missionMode, out MissionModeEnum parsedMissionMode))
                    mission.Mode = parsedMissionMode;
            }
            catch { }
            mission.Priority = Convert.ToInt32(reader["priority"]);
            try { mission.RedispatchAttempts = Convert.ToInt32(reader["redispatch_attempts"]); } catch { }
            try { mission.OutputRepairAttempts = Convert.ToInt32(reader["output_repair_attempts"]); } catch { }
            try { mission.NoOpRedispatchAttempts = Convert.ToInt32(reader["noop_redispatch_attempts"]); } catch { }
            try { mission.IsRescue = reader["is_rescue"] != DBNull.Value && Convert.ToBoolean(reader["is_rescue"]); } catch { }
            try { mission.IsEvaluation = reader["is_evaluation"] != DBNull.Value && Convert.ToBoolean(reader["is_evaluation"]); } catch { }
            try { mission.WorkerEnvelope = Armada.Core.Services.WorkerEnvelopeRules.FromJson(NullableString(reader["worker_envelope_json"])); } catch { }
            try { mission.ReworkRound = reader["rework_round"] != DBNull.Value ? Convert.ToInt32(reader["rework_round"]) : 0; } catch { }
            try { mission.ReworkEscalated = reader["rework_escalated"] != DBNull.Value && Convert.ToBoolean(reader["rework_escalated"]); } catch { }
            try
            {
                string? tierStr = NullableString(reader["tier"]);
                if (!String.IsNullOrEmpty(tierStr) && Enum.TryParse<CaptainTierEnum>(tierStr, out CaptainTierEnum tier))
                    mission.Tier = tier;
            }
            catch { }
            mission.ParentMissionId = NullableString(reader["parent_mission_id"]);
            mission.BranchName = NullableString(reader["branch_name"]);
            mission.DockId = NullableString(reader["dock_id"]);
            mission.ProcessId = NullableInt(reader["process_id"]);
            mission.PrUrl = NullableString(reader["pr_url"]);
            mission.CommitHash = NullableString(reader["commit_hash"]);
            mission.DiffSnapshot = NullableString(reader["diff_snapshot"]);
            try { mission.AgentOutput = NullableString(reader["agent_output"]); } catch { }
            mission.CreatedUtc = FromIso8601(reader["created_utc"].ToString()!);
            mission.StartedUtc = FromIso8601Nullable(reader["started_utc"]);
            mission.RescueOfMissionId = reader["rescue_of_mission_id"] == DBNull.Value ? null : reader["rescue_of_mission_id"].ToString();
            mission.EscalationCount = reader["escalation_count"] == DBNull.Value ? 0 : Convert.ToInt32(reader["escalation_count"]);
            mission.EscalatedFromCaptainId = reader["escalated_from_captain_id"] == DBNull.Value ? null : reader["escalated_from_captain_id"].ToString();
            mission.EscalatedFromModel = reader["escalated_from_model"] == DBNull.Value ? null : reader["escalated_from_model"].ToString();
            mission.FanOutCompletedUtc = FromIso8601Nullable(reader["fan_out_completed_utc"]);
            mission.ArchitectSourceMissionId = reader["architect_source_mission_id"] == DBNull.Value ? null : reader["architect_source_mission_id"].ToString();
            mission.ArchitectPlanIndex = reader["architect_plan_index"] == DBNull.Value ? null : Convert.ToInt32(reader["architect_plan_index"]);
            mission.LaunchIntentUtc = FromIso8601Nullable(reader["launch_intent_utc"]);
            mission.LaunchJobId = reader["launch_job_id"] == DBNull.Value ? null : reader["launch_job_id"].ToString();
            mission.Notes = Armada.Core.Services.MissionNotes.FromJson(reader["notes_json"] == DBNull.Value ? null : reader["notes_json"].ToString());
            mission.BaseBranchName = reader["base_branch_name"] == DBNull.Value ? null : reader["base_branch_name"].ToString();
            mission.OwnedPathsJson = reader["owned_paths_json"] == DBNull.Value ? null : reader["owned_paths_json"].ToString();
            mission.ReadsPathsJson = reader["reads_paths_json"] == DBNull.Value ? null : reader["reads_paths_json"].ToString();
            mission.Depth = Math.Clamp(Convert.ToInt32(reader["depth"]), 0, 16);
            mission.BranchStrategy = Enum.TryParse(reader["branch_strategy"].ToString(), out MissionBranchStrategyEnum strategy) ? strategy : MissionBranchStrategyEnum.New;
            mission.ReadyUtc = FromIso8601Nullable(reader["ready_utc"]);
            mission.AssignedUtc = FromIso8601Nullable(reader["assigned_utc"]);
            mission.CompletedUtc = FromIso8601Nullable(reader["completed_utc"]);
            try { mission.TotalRuntimeMs = reader["total_runtime_ms"] == DBNull.Value ? null : Convert.ToInt64(reader["total_runtime_ms"]); } catch { }
            mission.LastUpdateUtc = FromIso8601(reader["last_update_utc"].ToString()!);
            mission.StallRecoveryAttempts = Convert.ToInt32(reader["stall_recovery_attempts"]);
            try { mission.LastHeartbeatUtc = reader["last_heartbeat_utc"] == DBNull.Value ? null : FromIso8601(reader["last_heartbeat_utc"].ToString()!); } catch (IndexOutOfRangeException) { }
            try { mission.Persona = NullableString(reader["persona"]); } catch { }
            try { mission.DependsOnMissionId = NullableString(reader["depends_on_mission_id"]); } catch { }
            try { mission.FailureReason = NullableString(reader["failure_reason"]); } catch { }
            try { mission.FailureKind = MissionFailureKindColumn.FromDbValue(reader["failure_kind"]); } catch { }
            try { mission.LastBlackBoxEntryId = NullableString(reader["last_blackbox_entry_id"]); } catch { }
            try { mission.StartCommit = NullableString(reader["start_commit"]); } catch { }
            try { mission.WaitForVoyageWorkers = reader["wait_for_voyage_workers"] != DBNull.Value && Convert.ToBoolean(reader["wait_for_voyage_workers"]); } catch { }
            try { mission.RequiresReview = reader["requires_review"] != DBNull.Value && Convert.ToBoolean(reader["requires_review"]); } catch { }
            try
            {
                string? reviewDenyAction = NullableString(reader["review_deny_action"]);
                if (!String.IsNullOrEmpty(reviewDenyAction) && Enum.TryParse(reviewDenyAction, true, out ReviewDenyActionEnum parsed))
                {
                    mission.ReviewDenyAction = parsed;
                }
            }
            catch { }
            try { mission.ReviewComment = NullableString(reader["review_comment"]); } catch { }
            try { mission.ReviewedByUserId = NullableString(reader["reviewed_by_user_id"]); } catch { }
            try { mission.ReviewRequestedUtc = FromIso8601Nullable(reader["review_requested_utc"]); } catch { }
            try { mission.ReviewedUtc = FromIso8601Nullable(reader["reviewed_utc"]); } catch { }
            try { mission.ReviewDeadlineUtc = NullableDateTime(reader["review_deadline_utc"]); } catch { }
            return mission;
        }

        /// <summary>
        /// Convert a SqlDataReader row to a Voyage model.
        /// </summary>
        /// <param name="reader">Data reader positioned on a row.</param>
        /// <returns>Voyage instance.</returns>
        internal static Voyage VoyageFromReader(SqlDataReader reader)
        {
            Voyage voyage = new Voyage();
            voyage.Id = reader["id"].ToString()!;
            voyage.TenantId = NullableString(reader["tenant_id"]);
            voyage.UserId = NullableString(reader["user_id"]);
            voyage.Title = reader["title"].ToString()!;
            voyage.Description = NullableString(reader["description"]);
            voyage.Status = Enum.Parse<VoyageStatusEnum>(reader["status"].ToString()!);
            voyage.CreatedUtc = FromIso8601(reader["created_utc"].ToString()!);
            voyage.CompletedUtc = FromIso8601Nullable(reader["completed_utc"]);
            voyage.LastUpdateUtc = FromIso8601(reader["last_update_utc"].ToString()!);
            voyage.AutoPush = NullableBool(reader, "auto_push");
            voyage.AutoCreatePullRequests = NullableBool(reader, "auto_create_pull_requests");
            voyage.AutoMergePullRequests = NullableBool(reader, "auto_merge_pull_requests");
            string? voyageLandingModeStr = NullableString(reader["landing_mode"]);
            if (!String.IsNullOrEmpty(voyageLandingModeStr) && Enum.TryParse<LandingModeEnum>(voyageLandingModeStr, out LandingModeEnum vlm))
                voyage.LandingMode = vlm;
            try { voyage.CaptainOverridesJson = NullableString(reader["captain_overrides_json"]); } catch { }
            voyage.ApprovalOptions = RunApprovalOptions.FromJson(NullableString(reader["approval_options_json"]));
            try { voyage.IsEvaluation = reader["is_evaluation"] != DBNull.Value && Convert.ToBoolean(reader["is_evaluation"]); } catch { }
            try { voyage.JudgeStrength = Armada.Core.Services.JudgeStrengthRule.Parse(reader["judge_strength"]); } catch { }
            try { voyage.LastBlackBoxEntryId = NullableString(reader["last_blackbox_entry_id"]); } catch { }
            return voyage;
        }

        /// <summary>
        /// Convert a SqlDataReader row to a Dock model.
        /// </summary>
        /// <param name="reader">Data reader positioned on a row.</param>
        /// <returns>Dock instance.</returns>
        internal static Dock DockFromReader(SqlDataReader reader)
        {
            Dock dock = new Dock();
            dock.Id = reader["id"].ToString()!;
            dock.TenantId = NullableString(reader["tenant_id"]);
            dock.UserId = NullableString(reader["user_id"]);
            dock.VesselId = reader["vessel_id"].ToString()!;
            dock.CaptainId = NullableString(reader["captain_id"]);
            dock.WorktreePath = NullableString(reader["worktree_path"]);
            dock.HarborId = NullableString(reader["harbor_id"]);
            dock.BranchName = NullableString(reader["branch_name"]);
            dock.Active = Convert.ToBoolean(reader["active"]);
            try
            {
                string? dockStateStr = NullableString(reader["state"]);
                if (!String.IsNullOrEmpty(dockStateStr) && Enum.TryParse<DockStateEnum>(dockStateStr, out DockStateEnum dockState))
                    dock.State = dockState;
            }
            catch { }
            try { dock.LeaseExpiresUtc = NullableDateTime(reader["lease_expires_utc"]); } catch { }
            try { dock.OwnerToken = NullableString(reader["owner_token"]); } catch { }
            try { dock.GitAnchorsJson = NullableString(reader["git_anchors_json"]); } catch { }
            try { dock.RepositoryPath = NullableString(reader["repository_path"]); } catch { }
            try { dock.CheckoutPath = NullableString(reader["checkout_path"]); } catch { }
            dock.CreatedUtc = FromIso8601(reader["created_utc"].ToString()!);
            dock.LastUpdateUtc = FromIso8601(reader["last_update_utc"].ToString()!);
            return dock;
        }

        /// <summary>
        /// Convert a SqlDataReader row to a Signal model.
        /// </summary>
        /// <param name="reader">Data reader positioned on a row.</param>
        /// <returns>Signal instance.</returns>
        internal static Signal SignalFromReader(SqlDataReader reader)
        {
            Signal signal = new Signal();
            signal.Id = reader["id"].ToString()!;
            signal.TenantId = NullableString(reader["tenant_id"]);
            signal.UserId = NullableString(reader["user_id"]);
            signal.FromCaptainId = NullableString(reader["from_captain_id"]);
            signal.ToCaptainId = NullableString(reader["to_captain_id"]);
            signal.Type = Enum.Parse<SignalTypeEnum>(reader["type"].ToString()!);
            signal.Payload = NullableString(reader["payload"]);
            signal.Read = Convert.ToBoolean(reader["read"]);
            signal.CreatedUtc = FromIso8601(reader["created_utc"].ToString()!);
            return signal;
        }

        /// <summary>
        /// Convert a SqlDataReader row to an ArmadaEvent model.
        /// </summary>
        /// <param name="reader">Data reader positioned on a row.</param>
        /// <returns>ArmadaEvent instance.</returns>
        internal static ArmadaEvent EventFromReader(SqlDataReader reader)
        {
            ArmadaEvent evt = new ArmadaEvent();
            evt.Id = reader["id"].ToString()!;
            evt.TenantId = NullableString(reader["tenant_id"]);
            evt.UserId = NullableString(reader["user_id"]);
            evt.EventType = reader["event_type"].ToString()!;
            evt.EntityType = NullableString(reader["entity_type"]);
            evt.EntityId = NullableString(reader["entity_id"]);
            evt.CaptainId = NullableString(reader["captain_id"]);
            evt.MissionId = NullableString(reader["mission_id"]);
            evt.VesselId = NullableString(reader["vessel_id"]);
            evt.VoyageId = NullableString(reader["voyage_id"]);
            evt.Message = reader["message"].ToString()!;
            evt.Payload = NullableString(reader["payload"]);
            evt.CreatedUtc = FromIso8601(reader["created_utc"].ToString()!);
            return evt;
        }

        /// <summary>
        /// Convert a SqlDataReader row to a MergeEntry model.
        /// </summary>
        /// <param name="reader">Data reader positioned on a row.</param>
        /// <returns>MergeEntry instance.</returns>
        internal static MergeEntry MergeEntryFromReader(SqlDataReader reader)
        {
            MergeEntry entry = new MergeEntry();
            entry.Id = reader["id"].ToString()!;
            entry.TenantId = NullableString(reader["tenant_id"]);
            entry.UserId = NullableString(reader["user_id"]);
            entry.MissionId = NullableString(reader["mission_id"]);
            entry.VesselId = NullableString(reader["vessel_id"]);
            entry.BranchName = reader["branch_name"].ToString()!;
            entry.TargetBranch = reader["target_branch"].ToString()!;
            entry.Status = Enum.Parse<MergeStatusEnum>(reader["status"].ToString()!);
            entry.Priority = Convert.ToInt32(reader["priority"]);
            entry.BatchId = NullableString(reader["batch_id"]);
            entry.TestCommand = NullableString(reader["test_command"]);
            entry.TestOutput = NullableString(reader["test_output"]);
            entry.TestExitCode = NullableInt(reader["test_exit_code"]);
            try { entry.RetryCount = Convert.ToInt32(reader["retry_count"]); } catch { }
            try { entry.LeaseExpiresUtc = NullableDateTime(reader["lease_expires_utc"]); } catch { }
            entry.CreatedUtc = FromIso8601(reader["created_utc"].ToString()!);
            entry.LastUpdateUtc = FromIso8601(reader["last_update_utc"].ToString()!);
            entry.TestStartedUtc = FromIso8601Nullable(reader["test_started_utc"]);
            entry.CompletedUtc = FromIso8601Nullable(reader["completed_utc"]);
            return entry;
        }

        internal static TenantMetadata TenantFromReader(SqlDataReader reader)
        {
            TenantMetadata tenant = new TenantMetadata();
            tenant.Id = reader["id"].ToString()!;
            tenant.Name = reader["name"].ToString()!;
            tenant.Active = Convert.ToBoolean(reader["active"]);
            tenant.IsProtected = Convert.ToBoolean(reader["is_protected"]);
            tenant.CreatedUtc = FromIso8601(reader["created_utc"].ToString()!);
            tenant.LastUpdateUtc = FromIso8601(reader["last_update_utc"].ToString()!);
            return tenant;
        }

        internal static UserMaster UserFromReader(SqlDataReader reader)
        {
            UserMaster user = new UserMaster();
            user.Id = reader["id"].ToString()!;
            user.TenantId = reader["tenant_id"].ToString()!;
            user.Email = reader["email"].ToString()!;
            user.PasswordSha256 = reader["password_sha256"].ToString()!;
            user.FirstName = NullableString(reader["first_name"]);
            user.LastName = NullableString(reader["last_name"]);
            user.IsAdmin = Convert.ToBoolean(reader["is_admin"]);
            user.IsTenantAdmin = Convert.ToBoolean(reader["is_tenant_admin"]);
            user.IsProtected = Convert.ToBoolean(reader["is_protected"]);
            user.Active = Convert.ToBoolean(reader["active"]);
            user.CreatedUtc = FromIso8601(reader["created_utc"].ToString()!);
            user.LastUpdateUtc = FromIso8601(reader["last_update_utc"].ToString()!);
            return user;
        }

        internal static Credential CredentialFromReader(SqlDataReader reader)
        {
            Credential cred = new Credential();
            cred.Id = reader["id"].ToString()!;
            cred.TenantId = reader["tenant_id"].ToString()!;
            cred.UserId = reader["user_id"].ToString()!;
            cred.Name = NullableString(reader["name"]);
            cred.BearerToken = reader["bearer_token"].ToString()!;
            cred.Active = Convert.ToBoolean(reader["active"]);
            cred.IsProtected = Convert.ToBoolean(reader["is_protected"]);
            cred.CreatedUtc = FromIso8601(reader["created_utc"].ToString()!);
            cred.LastUpdateUtc = FromIso8601(reader["last_update_utc"].ToString()!);
            return cred;
        }

        #endregion
    }
}
