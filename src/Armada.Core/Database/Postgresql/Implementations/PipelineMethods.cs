namespace Armada.Core.Database.Postgresql.Implementations
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Npgsql;
    using SyslogLogging;
    using Armada.Core.Database.Interfaces;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;

    /// <summary>
    /// PostgreSQL implementation of pipeline and pipeline stage database operations.
    /// </summary>
    public class PipelineMethods : IPipelineMethods
    {
        #region Private-Members

#pragma warning disable CS0414
        private string _Header = "[PipelineMethods] ";
#pragma warning restore CS0414
        private PostgresqlDatabaseDriver _Driver;
        private DatabaseSettings _Settings;
        private LoggingModule _Logging;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="driver">PostgreSQL database driver.</param>
        /// <param name="settings">Database settings.</param>
        /// <param name="logging">Logging module.</param>
        public PipelineMethods(PostgresqlDatabaseDriver driver, DatabaseSettings settings, LoggingModule logging)
        {
            _Driver = driver ?? throw new ArgumentNullException(nameof(driver));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task<Pipeline> CreateAsync(Pipeline pipeline, CancellationToken token = default)
        {
            if (pipeline == null) throw new ArgumentNullException(nameof(pipeline));
            pipeline.LastUpdateUtc = DateTime.UtcNow;

            using (NpgsqlConnection conn = new NpgsqlConnection(_Settings.GetConnectionString()))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                // The parent row and its stages commit together.
                using (NpgsqlTransaction transaction = (NpgsqlTransaction)await conn.BeginTransactionAsync(token).ConfigureAwait(false))
                {
                    using (NpgsqlCommand cmd = new NpgsqlCommand())
                    {
                        cmd.Connection = conn;
                        cmd.Transaction = transaction;
                        cmd.CommandText = @"INSERT INTO pipelines (id, tenant_id, user_id, scope, name, description, is_built_in, active, judge_strength, max_architect_slices, max_parallel_slices, is_composed, composed_by_employee_id, composed_for_voyage_id, created_utc, last_update_utc)
                        VALUES (@id, @tenant_id, @user_id, @scope, @name, @description, @is_built_in, @active, @judge_strength, @max_architect_slices, @max_parallel_slices, @is_composed, @composed_by_employee_id, @composed_for_voyage_id, @created_utc, @last_update_utc);";
                        cmd.Parameters.AddWithValue("@id", pipeline.Id);
                        cmd.Parameters.AddWithValue("@tenant_id", (object?)pipeline.TenantId ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@user_id", (object?)pipeline.UserId ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@scope", pipeline.Scope.ToString());
                        cmd.Parameters.AddWithValue("@name", pipeline.Name);
                        cmd.Parameters.AddWithValue("@description", (object?)pipeline.Description ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@is_built_in", pipeline.IsBuiltIn);
                        cmd.Parameters.AddWithValue("@active", pipeline.Active);
                        cmd.Parameters.AddWithValue("@judge_strength", pipeline.JudgeStrength.HasValue ? (object)pipeline.JudgeStrength.Value.ToString() : DBNull.Value);
                        cmd.Parameters.AddWithValue("@max_architect_slices", pipeline.MaxArchitectSlices.HasValue ? (object)pipeline.MaxArchitectSlices.Value : DBNull.Value);
                        cmd.Parameters.AddWithValue("@max_parallel_slices", pipeline.MaxParallelSlices.HasValue ? (object)pipeline.MaxParallelSlices.Value : DBNull.Value);
                        cmd.Parameters.AddWithValue("@is_composed", pipeline.IsComposed ? 1 : 0);
                        cmd.Parameters.AddWithValue("@composed_by_employee_id", (object?)pipeline.ComposedByEmployeeId ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@composed_for_voyage_id", (object?)pipeline.ComposedForVoyageId ?? DBNull.Value);
                        PostgresqlCommandHelper.AddDate(cmd, "@created_utc", pipeline.CreatedUtc);
                        PostgresqlCommandHelper.AddDate(cmd, "@last_update_utc", pipeline.LastUpdateUtc);
                        await cmd.ExecuteNonQueryAsync(token).ConfigureAwait(false);
                    }

                    foreach (PipelineStage stage in pipeline.Stages)
                    {
                        stage.PipelineId = pipeline.Id;
                        await InsertStageAsync(conn, transaction, stage, token).ConfigureAwait(false);
                    }

                    await transaction.CommitAsync(token).ConfigureAwait(false);
                }
            }

            return pipeline;
        }

        /// <inheritdoc />
        public async Task<Pipeline?> ReadAsync(string id, CancellationToken token = default)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));

            using (NpgsqlConnection conn = new NpgsqlConnection(_Settings.GetConnectionString()))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                Pipeline? pipeline = null;

                using (NpgsqlCommand cmd = new NpgsqlCommand())
                {
                    cmd.Connection = conn;
                    cmd.CommandText = "SELECT * FROM pipelines WHERE id = @id;";
                    cmd.Parameters.AddWithValue("@id", id);
                    using (NpgsqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
                    {
                        if (await reader.ReadAsync(token).ConfigureAwait(false))
                            pipeline = PipelineFromReader(reader);
                    }
                }

                if (pipeline != null)
                    pipeline.Stages = await LoadStagesAsync(conn, pipeline.Id, token).ConfigureAwait(false);

                return pipeline;
            }
        }

        /// <inheritdoc />
        public async Task<Pipeline?> ReadByNameAsync(string name, CancellationToken token = default)
        {
            if (string.IsNullOrEmpty(name)) throw new ArgumentNullException(nameof(name));

            using (NpgsqlConnection conn = new NpgsqlConnection(_Settings.GetConnectionString()))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                Pipeline? pipeline = null;

                using (NpgsqlCommand cmd = new NpgsqlCommand())
                {
                    cmd.Connection = conn;
                    cmd.CommandText = "SELECT * FROM pipelines WHERE name = @name;";
                    cmd.Parameters.AddWithValue("@name", name);
                    using (NpgsqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
                    {
                        if (await reader.ReadAsync(token).ConfigureAwait(false))
                            pipeline = PipelineFromReader(reader);
                    }
                }

                if (pipeline != null)
                    pipeline.Stages = await LoadStagesAsync(conn, pipeline.Id, token).ConfigureAwait(false);

                return pipeline;
            }
        }

        /// <inheritdoc />
        public async Task<Pipeline?> ReadByNameAsync(string tenantId, string name, CancellationToken token = default)
        {
            if (string.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (string.IsNullOrEmpty(name)) throw new ArgumentNullException(nameof(name));

            using (NpgsqlConnection conn = new NpgsqlConnection(_Settings.GetConnectionString()))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                Pipeline? pipeline = null;

                using (NpgsqlCommand cmd = new NpgsqlCommand())
                {
                    cmd.Connection = conn;
                    cmd.CommandText = "SELECT * FROM pipelines WHERE tenant_id = @tenant_id AND name = @name;";
                    cmd.Parameters.AddWithValue("@tenant_id", tenantId);
                    cmd.Parameters.AddWithValue("@name", name);
                    using (NpgsqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
                    {
                        if (await reader.ReadAsync(token).ConfigureAwait(false))
                            pipeline = PipelineFromReader(reader);
                    }
                }

                if (pipeline != null)
                    pipeline.Stages = await LoadStagesAsync(conn, pipeline.Id, token).ConfigureAwait(false);

                return pipeline;
            }
        }

        /// <inheritdoc />
        public async Task<Pipeline> UpdateAsync(Pipeline pipeline, CancellationToken token = default)
        {
            if (pipeline == null) throw new ArgumentNullException(nameof(pipeline));
            pipeline.LastUpdateUtc = DateTime.UtcNow;

            using (NpgsqlConnection conn = new NpgsqlConnection(_Settings.GetConnectionString()))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                // The parent row and its stages commit together.
                using (NpgsqlTransaction transaction = (NpgsqlTransaction)await conn.BeginTransactionAsync(token).ConfigureAwait(false))
                {
                    using (NpgsqlCommand cmd = new NpgsqlCommand())
                    {
                        cmd.Connection = conn;
                        cmd.Transaction = transaction;
                        cmd.CommandText = @"UPDATE pipelines SET
                        tenant_id = @tenant_id,
                        user_id = @user_id,
                        scope = @scope,
                        name = @name,
                        description = @description,
                        is_built_in = @is_built_in,
                        active = @active,
                        judge_strength = @judge_strength, max_architect_slices = @max_architect_slices, max_parallel_slices = @max_parallel_slices,
                            is_composed = @is_composed, composed_by_employee_id = @composed_by_employee_id, composed_for_voyage_id = @composed_for_voyage_id,
                        last_update_utc = @last_update_utc
                        WHERE id = @id;";
                        cmd.Parameters.AddWithValue("@id", pipeline.Id);
                        cmd.Parameters.AddWithValue("@tenant_id", (object?)pipeline.TenantId ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@user_id", (object?)pipeline.UserId ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@scope", pipeline.Scope.ToString());
                        cmd.Parameters.AddWithValue("@name", pipeline.Name);
                        cmd.Parameters.AddWithValue("@description", (object?)pipeline.Description ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@is_built_in", pipeline.IsBuiltIn);
                        cmd.Parameters.AddWithValue("@active", pipeline.Active);
                        cmd.Parameters.AddWithValue("@judge_strength", pipeline.JudgeStrength.HasValue ? (object)pipeline.JudgeStrength.Value.ToString() : DBNull.Value);
                        cmd.Parameters.AddWithValue("@max_architect_slices", pipeline.MaxArchitectSlices.HasValue ? (object)pipeline.MaxArchitectSlices.Value : DBNull.Value);
                        cmd.Parameters.AddWithValue("@max_parallel_slices", pipeline.MaxParallelSlices.HasValue ? (object)pipeline.MaxParallelSlices.Value : DBNull.Value);
                        cmd.Parameters.AddWithValue("@is_composed", pipeline.IsComposed ? 1 : 0);
                        cmd.Parameters.AddWithValue("@composed_by_employee_id", (object?)pipeline.ComposedByEmployeeId ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@composed_for_voyage_id", (object?)pipeline.ComposedForVoyageId ?? DBNull.Value);
                        PostgresqlCommandHelper.AddDate(cmd, "@last_update_utc", pipeline.LastUpdateUtc);
                        await cmd.ExecuteNonQueryAsync(token).ConfigureAwait(false);
                    }

                    // Delete existing stages and reinsert
                    using (NpgsqlCommand cmd = new NpgsqlCommand())
                    {
                        cmd.Connection = conn;
                        cmd.Transaction = transaction;
                        cmd.CommandText = "DELETE FROM pipeline_stages WHERE pipeline_id = @pipeline_id;";
                        cmd.Parameters.AddWithValue("@pipeline_id", pipeline.Id);
                        await cmd.ExecuteNonQueryAsync(token).ConfigureAwait(false);
                    }

                    foreach (PipelineStage stage in pipeline.Stages)
                    {
                        stage.PipelineId = pipeline.Id;
                        await InsertStageAsync(conn, transaction, stage, token).ConfigureAwait(false);
                    }

                    await transaction.CommitAsync(token).ConfigureAwait(false);
                }
            }

            return pipeline;
        }

        /// <inheritdoc />
        public async Task<bool> ClaimComposedAsync(string id, string voyageId, CancellationToken token = default)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            if (string.IsNullOrEmpty(voyageId)) throw new ArgumentNullException(nameof(voyageId));

            using (NpgsqlConnection conn = new NpgsqlConnection(_Settings.GetConnectionString()))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (NpgsqlCommand cmd = new NpgsqlCommand())
                {
                    cmd.Connection = conn;
                    cmd.CommandText = "UPDATE pipelines SET composed_for_voyage_id = @voyage_id, last_update_utc = @now WHERE id = @id AND is_composed = 1 AND composed_for_voyage_id IS NULL;";
                    cmd.Parameters.AddWithValue("@voyage_id", voyageId);
                    cmd.Parameters.AddWithValue("@id", id);
                    PostgresqlCommandHelper.AddDate(cmd, "@now", DateTime.UtcNow);
                    return await cmd.ExecuteNonQueryAsync(token).ConfigureAwait(false) == 1;
                }
            }
        }

        /// <inheritdoc />
        public async Task DeleteAsync(string id, CancellationToken token = default)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));

            using (NpgsqlConnection conn = new NpgsqlConnection(_Settings.GetConnectionString()))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                // The parent row and its stages commit together.
                using (NpgsqlTransaction transaction = (NpgsqlTransaction)await conn.BeginTransactionAsync(token).ConfigureAwait(false))
                {
                    // Delete stages first
                    using (NpgsqlCommand cmd = new NpgsqlCommand())
                    {
                        cmd.Connection = conn;
                        cmd.Transaction = transaction;
                        cmd.CommandText = "DELETE FROM pipeline_stages WHERE pipeline_id = @pipeline_id;";
                        cmd.Parameters.AddWithValue("@pipeline_id", id);
                        await cmd.ExecuteNonQueryAsync(token).ConfigureAwait(false);
                    }

                    // Delete pipeline
                    using (NpgsqlCommand cmd = new NpgsqlCommand())
                    {
                        cmd.Connection = conn;
                        cmd.Transaction = transaction;
                        cmd.CommandText = "DELETE FROM pipelines WHERE id = @id;";
                        cmd.Parameters.AddWithValue("@id", id);
                        await cmd.ExecuteNonQueryAsync(token).ConfigureAwait(false);
                    }

                    await transaction.CommitAsync(token).ConfigureAwait(false);
                }
            }
        }

        /// <inheritdoc />
        public async Task<List<Pipeline>> EnumerateAsync(CancellationToken token = default)
        {
            List<Pipeline> results = new List<Pipeline>();

            using (NpgsqlConnection conn = new NpgsqlConnection(_Settings.GetConnectionString()))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);

                using (NpgsqlCommand cmd = new NpgsqlCommand())
                {
                    cmd.Connection = conn;
                    cmd.CommandText = "SELECT * FROM pipelines ORDER BY name;";
                    using (NpgsqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
                    {
                        while (await reader.ReadAsync(token).ConfigureAwait(false))
                            results.Add(PipelineFromReader(reader));
                    }
                }

                foreach (Pipeline pipeline in results)
                {
                    pipeline.Stages = await LoadStagesAsync(conn, pipeline.Id, token).ConfigureAwait(false);
                }
            }

            return results;
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<Pipeline>> EnumerateAsync(EnumerationQuery query, CancellationToken token = default)
        {
            return await EnumerateInternalAsync(null, null, query, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<Pipeline>> EnumerateVisibleAsync(string tenantId, string? viewerUserId, EnumerationQuery query, CancellationToken token = default)
        {
            if (query == null) throw new ArgumentNullException(nameof(query));
            query.BindTo(tenantId, viewerUserId);
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            return await EnumerateInternalAsync(tenantId, viewerUserId, query, token).ConfigureAwait(false);
        }

        private async Task<EnumerationResult<Pipeline>> EnumerateInternalAsync(string? tenantId, string? viewerUserId, EnumerationQuery query, CancellationToken token)
        {
            if (query == null) query = new EnumerationQuery();

            using (NpgsqlConnection conn = new NpgsqlConnection(_Settings.GetConnectionString()))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);

                List<string> conditions = new List<string>();
                List<NpgsqlParameter> parameters = new List<NpgsqlParameter>();

                if (!String.IsNullOrEmpty(tenantId))
                {
                    conditions.Add("tenant_id = @tenant_id");
                    parameters.Add(new NpgsqlParameter("@tenant_id", tenantId));
                }
                if (!String.IsNullOrEmpty(viewerUserId))
                {
                    // A regular user sees tenant-wide rows plus their own (ScopedVisibility.CanView), counted in the data source.
                    conditions.Add("(scope = @tenant_wide_scope OR user_id = @viewer_user_id)");
                    parameters.Add(new NpgsqlParameter("@tenant_wide_scope", ScopeEnum.TenantWide.ToString()));
                    parameters.Add(new NpgsqlParameter("@viewer_user_id", viewerUserId));
                }

                // AG-6.6: a pipeline composed for one voyage is outside the catalog until a person saves it.
                conditions.Add("is_composed = 0");
                if (query.CreatedAfter.HasValue)
                {
                    conditions.Add("created_utc > @created_after");
                    parameters.Add(PostgresqlCommandHelper.DateParameter("@created_after", query.CreatedAfter.Value));
                }
                if (query.CreatedBefore.HasValue)
                {
                    conditions.Add("created_utc < @created_before");
                    parameters.Add(PostgresqlCommandHelper.DateParameter("@created_before", query.CreatedBefore.Value));
                }

                string whereClause = conditions.Count > 0 ? " WHERE " + string.Join(" AND ", conditions) : "";
                string orderDirection = query.Order == EnumerationOrderEnum.CreatedAscending ? "ASC" : "DESC";

                // Count
                long totalCount = 0;
                using (NpgsqlCommand cmd = new NpgsqlCommand())
                {
                    cmd.Connection = conn;
                    cmd.CommandText = "SELECT COUNT(*) FROM pipelines" + whereClause + ";";
                    foreach (NpgsqlParameter p in parameters) cmd.Parameters.Add(new NpgsqlParameter(p.ParameterName, p.Value));
                    totalCount = (long)(await cmd.ExecuteScalarAsync(token).ConfigureAwait(false))!;
                }

                // Query
                List<Pipeline> results = new List<Pipeline>();
                using (NpgsqlCommand cmd = new NpgsqlCommand())
                {
                    cmd.Connection = conn;
                    cmd.CommandText = "SELECT * FROM pipelines" + whereClause +
                        " ORDER BY created_utc " + orderDirection + ", id " + orderDirection +
                        " LIMIT " + query.Limit + " OFFSET " + query.Offset + ";";
                    foreach (NpgsqlParameter p in parameters) cmd.Parameters.Add(new NpgsqlParameter(p.ParameterName, p.Value));
                    using (NpgsqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
                    {
                        while (await reader.ReadAsync(token).ConfigureAwait(false))
                            results.Add(PipelineFromReader(reader));
                    }
                }

                // Load stages for each pipeline
                foreach (Pipeline pipeline in results)
                {
                    pipeline.Stages = await LoadStagesAsync(conn, pipeline.Id, token).ConfigureAwait(false);
                }

                return EnumerationResult<Pipeline>.Create(query, results, totalCount);
            }
        }

        /// <inheritdoc />
        public async Task<bool> ExistsAsync(string id, CancellationToken token = default)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));

            using (NpgsqlConnection conn = new NpgsqlConnection(_Settings.GetConnectionString()))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (NpgsqlCommand cmd = new NpgsqlCommand())
                {
                    cmd.Connection = conn;
                    cmd.CommandText = "SELECT COUNT(*) FROM pipelines WHERE id = @id;";
                    cmd.Parameters.AddWithValue("@id", id);
                    long count = (long)(await cmd.ExecuteScalarAsync(token).ConfigureAwait(false))!;
                    return count > 0;
                }
            }
        }

        /// <inheritdoc />
        public async Task<bool> ExistsByNameAsync(string name, CancellationToken token = default)
        {
            if (string.IsNullOrEmpty(name)) throw new ArgumentNullException(nameof(name));

            using (NpgsqlConnection conn = new NpgsqlConnection(_Settings.GetConnectionString()))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (NpgsqlCommand cmd = new NpgsqlCommand())
                {
                    cmd.Connection = conn;
                    cmd.CommandText = "SELECT COUNT(*) FROM pipelines WHERE name = @name;";
                    cmd.Parameters.AddWithValue("@name", name);
                    long count = (long)(await cmd.ExecuteScalarAsync(token).ConfigureAwait(false))!;
                    return count > 0;
                }
            }
        }

        #endregion

        #region Private-Methods

        /// <summary>
        /// Insert a single pipeline stage row.
        /// </summary>
        /// <param name="conn">Open PostgreSQL connection.</param>
        /// <param name="transaction">Transaction the insert belongs to.</param>
        /// <param name="stage">Pipeline stage to insert.</param>
        /// <param name="token">Cancellation token.</param>
        private static async Task InsertStageAsync(NpgsqlConnection conn, NpgsqlTransaction transaction, PipelineStage stage, CancellationToken token)
        {
            using (NpgsqlCommand cmd = new NpgsqlCommand())
            {
                cmd.Connection = conn;
                cmd.Transaction = transaction;
                cmd.CommandText = @"INSERT INTO pipeline_stages (id, pipeline_id, stage_order, employee_name, employee_id, duty, is_optional, description, requires_review, review_deny_action, " + Armada.Core.Database.StageTimeColumns.Columns + @")
                    VALUES (@id, @pipeline_id, @stage_order, @employee_name, @employee_id, @duty, @is_optional, @description, @requires_review, @review_deny_action, " + Armada.Core.Database.StageTimeColumns.Values + ");";
                cmd.Parameters.AddWithValue("@id", stage.Id);
                cmd.Parameters.AddWithValue("@pipeline_id", (object?)stage.PipelineId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@stage_order", stage.Order);
                cmd.Parameters.AddWithValue("@employee_name", stage.EmployeeName);
                Armada.Core.Database.EmployeeColumns.Add(cmd, stage.EmployeeId, stage.EmployeeName, stage.Duty);
                cmd.Parameters.AddWithValue("@is_optional", stage.IsOptional);
                cmd.Parameters.AddWithValue("@description", (object?)stage.Description ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@requires_review", stage.RequiresReview);
                cmd.Parameters.AddWithValue("@review_deny_action", stage.ReviewDenyAction.ToString());
                Armada.Core.Database.StageTimeColumns.AddParameters(cmd, stage.FirstResponseTimeoutMs, stage.StageBudgetMinutes, stage.OverrunAction);
                await cmd.ExecuteNonQueryAsync(token).ConfigureAwait(false);
            }
            await Armada.Core.Database.CaptainTargetColumns.InsertStageTargetAsync(conn, transaction, stage, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Load all stages for a pipeline, ordered by stage_order.
        /// </summary>
        /// <param name="conn">Open PostgreSQL connection.</param>
        /// <param name="pipelineId">Pipeline identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>List of pipeline stages ordered by stage_order.</returns>
        private static async Task<List<PipelineStage>> LoadStagesAsync(NpgsqlConnection conn, string pipelineId, CancellationToken token)
        {
            List<PipelineStage> stages = new List<PipelineStage>();

            using (NpgsqlCommand cmd = new NpgsqlCommand())
            {
                cmd.Connection = conn;
                cmd.CommandText = Armada.Core.Database.CaptainTargetColumns.StageSelectSql;
                cmd.Parameters.AddWithValue("@pipeline_id", pipelineId);
                using (NpgsqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
                {
                    while (await reader.ReadAsync(token).ConfigureAwait(false))
                        stages.Add(StageFromReader(reader));
                }
            }

            return stages;
        }

        /// <summary>
        /// Convert a NpgsqlDataReader row to a Pipeline model (without stages).
        /// </summary>
        /// <param name="reader">Data reader positioned on a row.</param>
        /// <returns>Pipeline instance.</returns>
        private static Pipeline PipelineFromReader(NpgsqlDataReader reader)
        {
            Pipeline pipeline = new Pipeline();
            pipeline.Id = reader["id"].ToString()!;
            pipeline.TenantId = NullableString(reader["tenant_id"]);
            pipeline.UserId = NullableString(reader["user_id"]);
            pipeline.Scope = System.Enum.TryParse<Armada.Core.Enums.ScopeEnum>(reader["scope"]?.ToString(), true, out Armada.Core.Enums.ScopeEnum __sc) ? __sc : Armada.Core.Enums.ScopeEnum.TenantWide;
            pipeline.Name = reader["name"].ToString()!;
            pipeline.Description = NullableString(reader["description"]);
            pipeline.IsBuiltIn = Convert.ToBoolean(reader["is_built_in"]);
            pipeline.Active = Convert.ToBoolean(reader["active"]);
            try { pipeline.JudgeStrength = Armada.Core.Services.JudgeStrengthRule.Parse(reader["judge_strength"]); } catch { }
            try { pipeline.MaxArchitectSlices = reader["max_architect_slices"] == DBNull.Value ? null : Convert.ToInt32(reader["max_architect_slices"], System.Globalization.CultureInfo.InvariantCulture); } catch { }
            try { pipeline.MaxParallelSlices = reader["max_parallel_slices"] == DBNull.Value ? null : Convert.ToInt32(reader["max_parallel_slices"], System.Globalization.CultureInfo.InvariantCulture); } catch { }
            pipeline.IsComposed = Armada.Core.Database.CaptainTargetColumns.Text(reader, "is_composed") is string composed && composed != "0" && !String.Equals(composed, "false", StringComparison.OrdinalIgnoreCase);
            pipeline.ComposedByEmployeeId = Armada.Core.Database.CaptainTargetColumns.Text(reader, "composed_by_employee_id");
            pipeline.ComposedForVoyageId = Armada.Core.Database.CaptainTargetColumns.Text(reader, "composed_for_voyage_id");
            pipeline.CreatedUtc = DateTime.SpecifyKind((DateTime)reader["created_utc"], DateTimeKind.Utc);
            pipeline.LastUpdateUtc = DateTime.SpecifyKind((DateTime)reader["last_update_utc"], DateTimeKind.Utc);
            return pipeline;
        }

        /// <summary>
        /// Convert a NpgsqlDataReader row to a PipelineStage model.
        /// </summary>
        /// <param name="reader">Data reader positioned on a row.</param>
        /// <returns>PipelineStage instance.</returns>
        private static PipelineStage StageFromReader(NpgsqlDataReader reader)
        {
            PipelineStage stage = new PipelineStage();
            stage.Id = reader["id"].ToString()!;
            stage.PipelineId = NullableString(reader["pipeline_id"]);
            stage.Order = Convert.ToInt32(reader["stage_order"]);
            stage.EmployeeName = Armada.Core.Database.EmployeeColumns.ReadCurrentName(reader);
            stage.EmployeeId = Armada.Core.Database.EmployeeColumns.ReadId(reader);
            stage.Duty = Armada.Core.Database.EmployeeColumns.ReadDuty(reader);
            stage.IsOptional = Convert.ToBoolean(reader["is_optional"]);
            stage.Description = NullableString(reader["description"]);
            try { stage.RequiresReview = Convert.ToBoolean(reader["requires_review"]); } catch { }
            try
            {
                string? reviewDenyAction = NullableString(reader["review_deny_action"]);
                if (!String.IsNullOrEmpty(reviewDenyAction) && Enum.TryParse(reviewDenyAction, true, out ReviewDenyActionEnum parsed))
                {
                    stage.ReviewDenyAction = parsed;
                }
            }
            catch { }
            stage.CaptainTarget = Armada.Core.Database.CaptainTargetColumns.ReadStageTarget(reader);
            Armada.Core.Database.StageTimeColumns.ReadStage(reader, stage);
            return stage;
        }

        /// <summary>
        /// Return null if the value is DBNull or empty, otherwise return the string.
        /// </summary>
        /// <param name="value">Database value.</param>
        /// <returns>String or null.</returns>
        private static string? NullableString(object value)
        {
            if (value == null || value == DBNull.Value) return null;
            string str = value.ToString()!;
            return string.IsNullOrEmpty(str) ? null : str;
        }

        #endregion
    }
}
