namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database.BlackBox;
    using Armada.Core.Database.Interfaces;
    using Armada.Core.Models;

    /// <summary>
    /// Runbook execution persistence shared by both providers (runbook_executions: one row per runbook execution holding
    /// its current state, paged and counted in the database). Thread safe.
    /// </summary>
    public abstract class RunbookExecutionMethodsBase : IRunbookExecutionMethods
    {
        private static readonly string _Insert = @"INSERT INTO runbook_executions
            (id, tenant_id, user_id, runbook_id, deployment_id, incident_id, status, search_text, payload, started_utc, last_update_utc)
            VALUES
            (@id, @tenant_id, @user_id, @runbook_id, @deployment_id, @incident_id, @status, @search_text, @payload, @started_utc, @last_update_utc);";

        private static readonly string _Update = @"UPDATE runbook_executions SET
            tenant_id = @tenant_id, user_id = @user_id, runbook_id = @runbook_id, deployment_id = @deployment_id, incident_id = @incident_id, status = @status, search_text = @search_text, payload = @payload, started_utc = @started_utc, last_update_utc = @last_update_utc
            WHERE id = @id;";

        private readonly BlackBoxSqlDialect _Sql;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="sql">Provider dialect.</param>
        /// <exception cref="ArgumentNullException">Thrown when sql is null.</exception>
        protected RunbookExecutionMethodsBase(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<RunbookExecution> CreateAsync(RunbookExecution execution, CancellationToken token = default)
        {
            if (execution == null) throw new ArgumentNullException(nameof(execution));
            await _Sql.WriteAsync((conn, tx) => _Sql.ExecuteAsync(conn, tx, _Insert, cmd => Bind(cmd, execution), token), token).ConfigureAwait(false);
            return execution;
        }

        /// <inheritdoc />
        public async Task<RunbookExecution> UpdateAsync(RunbookExecution execution, CancellationToken token = default)
        {
            if (execution == null) throw new ArgumentNullException(nameof(execution));
            await _Sql.WriteAsync((conn, tx) => _Sql.ExecuteAsync(conn, tx, _Update, cmd => Bind(cmd, execution), token), token).ConfigureAwait(false);
            return execution;
        }

        /// <inheritdoc />
        public async Task<RunbookExecution?> ReadAsync(string id, RunbookExecutionQuery? scope = null, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(id)) throw new ArgumentNullException(nameof(id));
            List<string> conditions = new List<string> { "id = @id" };
            if (scope != null && !String.IsNullOrWhiteSpace(scope.TenantId)) conditions.Add("tenant_id = @tenant_id");
            if (scope != null && !String.IsNullOrWhiteSpace(scope.UserId)) conditions.Add("user_id = @user_id");
            List<RunbookExecution?> rows = await _Sql.QueryAsync("SELECT id, payload FROM runbook_executions WHERE " + String.Join(" AND ", conditions) + ";",
                cmd =>
                {
                    _Sql.Add(cmd, "@id", id);
                    if (scope != null && !String.IsNullOrWhiteSpace(scope.TenantId)) _Sql.Add(cmd, "@tenant_id", scope.TenantId);
                    if (scope != null && !String.IsNullOrWhiteSpace(scope.UserId)) _Sql.Add(cmd, "@user_id", scope.UserId);
                }, FromReader, token).ConfigureAwait(false);
            return rows.FirstOrDefault(row => row != null);
        }

        /// <inheritdoc />
        public async Task<bool> DeleteAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(id)) throw new ArgumentNullException(nameof(id));
            int deleted = 0;
            await _Sql.WriteAsync(async (conn, tx) =>
            {
                deleted = await _Sql.ExecuteAsync(conn, tx, "DELETE FROM runbook_executions WHERE id = @id;",
                    cmd => _Sql.Add(cmd, "@id", id), token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return deleted > 0;
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<RunbookExecution>> EnumerateAsync(RunbookExecutionQuery query, CancellationToken token = default)
        {
            if (query == null) throw new ArgumentNullException(nameof(query));
            List<string> conditions = new List<string>();
            if (!String.IsNullOrWhiteSpace(query.TenantId)) conditions.Add("tenant_id = @tenant_id");
            if (!String.IsNullOrWhiteSpace(query.UserId)) conditions.Add("user_id = @user_id");
            if (!String.IsNullOrWhiteSpace(query.RunbookId)) conditions.Add("runbook_id = @runbook_id");
            if (!String.IsNullOrWhiteSpace(query.DeploymentId)) conditions.Add("deployment_id = @deployment_id");
            if (!String.IsNullOrWhiteSpace(query.IncidentId)) conditions.Add("incident_id = @incident_id");
            if (query.Status.HasValue) conditions.Add("status = @status");
            if (!String.IsNullOrWhiteSpace(query.Search)) conditions.Add("search_text LIKE @search");
            string where = conditions.Count > 0 ? " WHERE " + String.Join(" AND ", conditions) : String.Empty;
            Action<DbCommand> bind = cmd =>
            {
                if (!String.IsNullOrWhiteSpace(query.TenantId)) _Sql.Add(cmd, "@tenant_id", query.TenantId);
                if (!String.IsNullOrWhiteSpace(query.UserId)) _Sql.Add(cmd, "@user_id", query.UserId);
                if (!String.IsNullOrWhiteSpace(query.RunbookId)) _Sql.Add(cmd, "@runbook_id", query.RunbookId);
                if (!String.IsNullOrWhiteSpace(query.DeploymentId)) _Sql.Add(cmd, "@deployment_id", query.DeploymentId);
                if (!String.IsNullOrWhiteSpace(query.IncidentId)) _Sql.Add(cmd, "@incident_id", query.IncidentId);
                if (query.Status.HasValue) _Sql.Add(cmd, "@status", query.Status.Value.ToString());
                if (!String.IsNullOrWhiteSpace(query.Search)) _Sql.Add(cmd, "@search", "%" + query.Search.Trim().ToLowerInvariant() + "%");
            };

            using (DbConnection conn = _Sql.CreateConnection())
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                long total = await _Sql.ScalarLongAsync(conn, null, "SELECT COUNT(*) FROM runbook_executions" + where + ";", bind, token).ConfigureAwait(false);
                List<RunbookExecution?> rows = await _Sql.QueryAsync(conn, null,
                    "SELECT id, payload FROM runbook_executions" + where + " ORDER BY last_update_utc DESC, id DESC" + _Sql.Page(query.Offset, query.Limit) + ";",
                    bind, FromReader, token).ConfigureAwait(false);

                return EnumerationResult<RunbookExecution>.Create(query, rows.Where(row => row != null).Select(row => row!).ToList(), total);
            }
        }

        /// <inheritdoc />
        public async Task<long> CountAsync(CancellationToken token = default)
        {
            return await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM runbook_executions;", null, token).ConfigureAwait(false);
        }

        private void Bind(DbCommand cmd, RunbookExecution execution)
        {
            _Sql.Add(cmd, "@id", execution.Id);
            _Sql.Add(cmd, "@tenant_id", execution.TenantId);
            _Sql.Add(cmd, "@user_id", execution.UserId);
            _Sql.Add(cmd, "@runbook_id", execution.RunbookId);
            _Sql.Add(cmd, "@deployment_id", execution.DeploymentId);
            _Sql.Add(cmd, "@incident_id", execution.IncidentId);
            _Sql.Add(cmd, "@status", execution.Status.ToString());
            _Sql.Add(cmd, "@search_text", RunbookExecutionRowCodec.SearchText(execution));
            _Sql.Add(cmd, "@payload", RunbookExecutionRowCodec.Serialize(execution));
            _Sql.AddDate(cmd, "@started_utc", execution.StartedUtc);
            _Sql.AddDate(cmd, "@last_update_utc", execution.LastUpdateUtc);
        }

        private static RunbookExecution? FromReader(DbDataReader reader)
        {
            return RunbookExecutionRowCodec.Deserialize(reader["id"].ToString() ?? String.Empty, BlackBoxSqlDialect.ReadString(reader["payload"]));
        }
    }
}
