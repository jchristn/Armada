namespace Armada.Core.Database.Postgresql.Implementations
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Npgsql;
    using Armada.Core.Database.Interfaces;
    using Armada.Core.Models;

    /// <summary>
    /// PostgreSQL implementation of token-usage database operations.
    /// </summary>
    public class TokenUsageMethods : ITokenUsageMethods
    {
        #region Private-Members

        private readonly NpgsqlDataSource _DataSource;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public TokenUsageMethods(NpgsqlDataSource dataSource)
        {
            _DataSource = dataSource ?? throw new ArgumentNullException(nameof(dataSource));
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task<TokenUsageRecord> CreateAsync(TokenUsageRecord record, CancellationToken token = default)
        {
            if (record == null) throw new ArgumentNullException(nameof(record));

            using (NpgsqlConnection conn = await _DataSource.OpenConnectionAsync(token).ConfigureAwait(false))
            {
                using (NpgsqlCommand cmd = new NpgsqlCommand())
                {
                    cmd.Connection = conn;
                    cmd.CommandText = @"INSERT INTO token_usage (
                            id, tenant_id, user_id, model, runtime, source, source_id, vessel_id, captain_id, harbor_id,
                            input_tokens, output_tokens, cached_tokens, total_tokens, estimated, created_utc,
                            provider, account_key, host_id, membership_id, reported_cost, cost_currency" + AttributionColumns.Names(AttributionColumns.All) + @"
                        ) VALUES (
                            @id, @tenant_id, @user_id, @model, @runtime, @source, @source_id, @vessel_id, @captain_id, @harbor_id,
                            @input_tokens, @output_tokens, @cached_tokens, @total_tokens, @estimated, @created_utc,
                            @provider, @account_key, @host_id, @membership_id, @reported_cost, @cost_currency" + AttributionColumns.Values(AttributionColumns.All) + @"
                        );";
                    BindRecord(cmd, record);
                    await cmd.ExecuteNonQueryAsync(token).ConfigureAwait(false);
                }
            }

            return record;
        }

        /// <inheritdoc />
        public async Task<TokenUsageRecord?> ReadAsync(string id, TokenUsageQuery? query = null, CancellationToken token = default)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentNullException(nameof(id));

            using (NpgsqlConnection conn = await _DataSource.OpenConnectionAsync(token).ConfigureAwait(false))
            {
                List<string> conditions = new List<string> { "id = @id" };
                List<NpgsqlParameter> parameters = new List<NpgsqlParameter> { new NpgsqlParameter("@id", id) };
                ApplyQueryFilters(query, conditions, parameters);

                using (NpgsqlCommand cmd = new NpgsqlCommand())
                {
                    cmd.Connection = conn;
                    cmd.CommandText = "SELECT * FROM token_usage WHERE " + string.Join(" AND ", conditions) + " LIMIT 1;";
                    foreach (NpgsqlParameter parameter in parameters) cmd.Parameters.Add(parameter);
                    using (NpgsqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
                    {
                        if (await reader.ReadAsync(token).ConfigureAwait(false))
                            return RecordFromReader(reader);
                    }
                }

                return null;
            }
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<TokenUsageRecord>> EnumerateAsync(TokenUsageQuery query, CancellationToken token = default)
        {
            query ??= new TokenUsageQuery();

            using (NpgsqlConnection conn = await _DataSource.OpenConnectionAsync(token).ConfigureAwait(false))
            {
                List<string> conditions = new List<string>();
                List<NpgsqlParameter> parameters = new List<NpgsqlParameter>();
                ApplyQueryFilters(query, conditions, parameters);
                string whereClause = conditions.Count > 0 ? " WHERE " + string.Join(" AND ", conditions) : string.Empty;
                KeysetPage page = new KeysetPage("token_usage", query, QueryBinding.Of(query), "created_utc", false);

                long totalCount;
                using (NpgsqlCommand cmd = new NpgsqlCommand())
                {
                    cmd.Connection = conn;
                    cmd.CommandText = "SELECT COUNT(*) FROM token_usage" + whereClause + ";";
                    foreach (NpgsqlParameter parameter in parameters) cmd.Parameters.Add(new NpgsqlParameter(parameter.ParameterName, parameter.Value));
                    totalCount = Convert.ToInt64(await cmd.ExecuteScalarAsync(token).ConfigureAwait(false));
                }

                List<TokenUsageRecord> results = new List<TokenUsageRecord>();
                using (NpgsqlCommand cmd = new NpgsqlCommand())
                {
                    cmd.Connection = conn;
                    cmd.CommandText = "SELECT * FROM token_usage" + page.Where(whereClause) + page.Tail + ";";
                    foreach (NpgsqlParameter parameter in parameters) cmd.Parameters.Add(new NpgsqlParameter(parameter.ParameterName, parameter.Value));
                    PostgresqlCommandHelper.Bind(cmd, page.Parameters);
                    using (NpgsqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
                    {
                        while (await reader.ReadAsync(token).ConfigureAwait(false))
                            results.Add(RecordFromReader(reader));
                    }
                }

                return page.Result(results, totalCount, row => row.CreatedUtc, row => row.Id);
            }
        }

        /// <inheritdoc />
        public async Task<List<TokenUsageRecord>> EnumerateForSummaryAsync(TokenUsageQuery query, CancellationToken token = default)
        {
            query ??= new TokenUsageQuery();

            using (NpgsqlConnection conn = await _DataSource.OpenConnectionAsync(token).ConfigureAwait(false))
            {
                List<string> conditions = new List<string>();
                List<NpgsqlParameter> parameters = new List<NpgsqlParameter>();
                ApplyQueryFilters(query, conditions, parameters);
                string whereClause = conditions.Count > 0 ? " WHERE " + string.Join(" AND ", conditions) : string.Empty;

                List<TokenUsageRecord> results = new List<TokenUsageRecord>();
                using (NpgsqlCommand cmd = new NpgsqlCommand())
                {
                    cmd.Connection = conn;
                    cmd.CommandText = "SELECT * FROM token_usage" + whereClause + " ORDER BY created_utc DESC;";
                    foreach (NpgsqlParameter parameter in parameters) cmd.Parameters.Add(new NpgsqlParameter(parameter.ParameterName, parameter.Value));
                    using (NpgsqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
                    {
                        while (await reader.ReadAsync(token).ConfigureAwait(false))
                            results.Add(RecordFromReader(reader));
                    }
                }

                return results;
            }
        }

        /// <inheritdoc />
        public async Task<int> DeleteByFilterAsync(TokenUsageQuery query, CancellationToken token = default)
        {
            query ??= new TokenUsageQuery();

            using (NpgsqlConnection conn = await _DataSource.OpenConnectionAsync(token).ConfigureAwait(false))
            {
                List<string> conditions = new List<string>();
                List<NpgsqlParameter> parameters = new List<NpgsqlParameter>();
                ApplyQueryFilters(query, conditions, parameters);
                string whereClause = conditions.Count > 0 ? " WHERE " + string.Join(" AND ", conditions) : string.Empty;

                using (NpgsqlCommand cmd = new NpgsqlCommand())
                {
                    cmd.Connection = conn;
                    cmd.CommandText = "DELETE FROM token_usage" + whereClause + ";";
                    foreach (NpgsqlParameter parameter in parameters) cmd.Parameters.Add(parameter);
                    return await cmd.ExecuteNonQueryAsync(token).ConfigureAwait(false);
                }
            }
        }

        #endregion

        #region Private-Methods

        private static void BindRecord(NpgsqlCommand cmd, TokenUsageRecord record)
        {
            cmd.Parameters.AddWithValue("@id", record.Id);
            cmd.Parameters.AddWithValue("@tenant_id", (object?)record.TenantId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@user_id", (object?)record.UserId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@model", record.Model ?? string.Empty);
            cmd.Parameters.AddWithValue("@runtime", (object?)record.Runtime ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@source", record.Source ?? string.Empty);
            cmd.Parameters.AddWithValue("@source_id", (object?)record.SourceId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@vessel_id", (object?)record.VesselId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@captain_id", (object?)record.CaptainId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@harbor_id", (object?)record.HarborId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@input_tokens", record.InputTokens);
            cmd.Parameters.AddWithValue("@output_tokens", record.OutputTokens);
            cmd.Parameters.AddWithValue("@cached_tokens", record.CachedTokens);
            cmd.Parameters.AddWithValue("@total_tokens", record.TotalTokens);
            cmd.Parameters.AddWithValue("@estimated", record.Estimated);
            PostgresqlCommandHelper.AddDate(cmd, "@created_utc", record.CreatedUtc);
            cmd.Parameters.AddWithValue("@provider", (object?)record.Provider ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@account_key", (object?)record.AccountKey ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@host_id", (object?)record.HostId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@membership_id", (object?)record.MembershipId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@reported_cost", record.ReportedCost.HasValue ? (object)record.ReportedCost.Value : DBNull.Value);
            cmd.Parameters.AddWithValue("@cost_currency", (object?)record.CostCurrency ?? DBNull.Value);
            AttributionColumns.Bind(cmd, AttributionColumns.All, record, String.Equals(record.Source, "mission", StringComparison.Ordinal) ? record.SourceId : null, record.CaptainId);
        }

        private static TokenUsageRecord RecordFromReader(NpgsqlDataReader reader)
        {
            TokenUsageRecord record = new TokenUsageRecord
            {
                Id = reader["id"].ToString()!,
                TenantId = NullableString(reader["tenant_id"]),
                UserId = NullableString(reader["user_id"]),
                Model = reader["model"].ToString() ?? string.Empty,
                Runtime = NullableString(reader["runtime"]),
                Source = reader["source"].ToString() ?? string.Empty,
                SourceId = NullableString(reader["source_id"]),
                VesselId = NullableString(reader["vessel_id"]),
                CaptainId = NullableString(reader["captain_id"]),
                HarborId = NullableString(reader["harbor_id"]),
                InputTokens = Convert.ToInt64(reader["input_tokens"]),
                OutputTokens = Convert.ToInt64(reader["output_tokens"]),
                CachedTokens = Convert.ToInt64(reader["cached_tokens"]),
                TotalTokens = Convert.ToInt64(reader["total_tokens"]),
                Estimated = Convert.ToBoolean(reader["estimated"]),
                CreatedUtc = DateTime.SpecifyKind(Convert.ToDateTime(reader["created_utc"]), DateTimeKind.Utc)
            };

            try { record.Provider = NullableString(reader["provider"]); } catch { }
            try { record.AccountKey = NullableString(reader["account_key"]); } catch { }
            try { record.HostId = NullableString(reader["host_id"]); } catch { }
            try { record.MembershipId = NullableString(reader["membership_id"]); } catch { }
            try { record.ReportedCost = NullableDouble(reader["reported_cost"]); } catch { }
            try { record.CostCurrency = NullableString(reader["cost_currency"]); } catch { }
            AttributionColumns.Read(reader, AttributionColumns.All, record);

            return record;
        }

        private static double? NullableDouble(object value)
        {
            if (value == null || value == DBNull.Value) return null;
            return Convert.ToDouble(value);
        }

        private static string? NullableString(object value)
        {
            if (value == null || value == DBNull.Value) return null;
            string str = value.ToString()!;
            return string.IsNullOrEmpty(str) ? null : str;
        }

        private static void ApplyQueryFilters(TokenUsageQuery? query, List<string> conditions, List<NpgsqlParameter> parameters)
        {
            if (query == null) return;

            if (!string.IsNullOrWhiteSpace(query.TenantId))
            {
                conditions.Add("tenant_id = @tenant_id");
                parameters.Add(new NpgsqlParameter("@tenant_id", query.TenantId));
            }
            if (!string.IsNullOrWhiteSpace(query.UserId))
            {
                conditions.Add("user_id = @user_id");
                parameters.Add(new NpgsqlParameter("@user_id", query.UserId));
            }
            if (!string.IsNullOrWhiteSpace(query.Model))
            {
                conditions.Add("model = @model");
                parameters.Add(new NpgsqlParameter("@model", query.Model));
            }
            if (!string.IsNullOrWhiteSpace(query.Runtime))
            {
                conditions.Add("runtime = @runtime");
                parameters.Add(new NpgsqlParameter("@runtime", query.Runtime));
            }
            if (!string.IsNullOrWhiteSpace(query.Source))
            {
                conditions.Add("source = @source");
                parameters.Add(new NpgsqlParameter("@source", query.Source));
            }
            if (!string.IsNullOrWhiteSpace(query.SourceId))
            {
                conditions.Add("source_id = @source_id");
                parameters.Add(new NpgsqlParameter("@source_id", query.SourceId));
            }
            if (!string.IsNullOrWhiteSpace(query.VesselId))
            {
                conditions.Add("vessel_id = @vessel_id");
                parameters.Add(new NpgsqlParameter("@vessel_id", query.VesselId));
            }
            if (!string.IsNullOrWhiteSpace(query.CaptainId))
            {
                conditions.Add("captain_id = @captain_id");
                parameters.Add(new NpgsqlParameter("@captain_id", query.CaptainId));
            }
            if (!string.IsNullOrWhiteSpace(query.HarborId))
            {
                conditions.Add("harbor_id = @harbor_id");
                parameters.Add(new NpgsqlParameter("@harbor_id", query.HarborId));
            }
            if (query.FromUtc.HasValue)
            {
                conditions.Add("created_utc >= @from_utc");
                parameters.Add(PostgresqlCommandHelper.DateParameter("@from_utc", query.FromUtc.Value));
            }
            if (query.ToUtc.HasValue)
            {
                conditions.Add("created_utc <= @to_utc");
                parameters.Add(PostgresqlCommandHelper.DateParameter("@to_utc", query.ToUtc.Value));
            }
        }

        #endregion
    }
}
