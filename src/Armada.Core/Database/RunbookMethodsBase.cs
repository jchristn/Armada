namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database.BlackBox;
    using Armada.Core.Database.Interfaces;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Runbook reads shared by both providers: runbooks are playbook rows, so they are filtered, paged, and counted in
    /// the playbooks table. Thread safe.
    /// </summary>
    public abstract class RunbookMethodsBase : IRunbookMethods
    {
        private const string _MetadataMarker = "<!-- armada:runbook";
        private readonly BlackBoxSqlDialect _Sql;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="sql">Provider dialect.</param>
        /// <exception cref="ArgumentNullException">Thrown when sql is null.</exception>
        protected RunbookMethodsBase(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<Playbook>> EnumerateAsync(RunbookQuery query, CancellationToken token = default)
        {
            if (query == null) throw new ArgumentNullException(nameof(query));
            List<string> conditions = new List<string>();
            conditions.Add("content LIKE @metadata_prefix ESCAPE '!'");
            if (!String.IsNullOrWhiteSpace(query.TenantId)) conditions.Add("tenant_id = @tenant_id");
            if (!String.IsNullOrWhiteSpace(query.VisibleToUserId)) conditions.Add("(scope = @tenant_wide OR user_id = @visible_user_id)");
            if (query.Active.HasValue) conditions.Add("active = @active");
            if (!String.IsNullOrWhiteSpace(query.WorkflowProfileId)) conditions.Add("content LIKE @metadata_prefix ESCAPE '!' AND content LIKE @workflow_profile ESCAPE '!'");
            if (!String.IsNullOrWhiteSpace(query.EnvironmentId)) conditions.Add("content LIKE @metadata_prefix ESCAPE '!' AND content LIKE @environment ESCAPE '!'");
            if (query.DefaultCheckType.HasValue) conditions.Add("content LIKE @metadata_prefix ESCAPE '!' AND content LIKE @check_type ESCAPE '!'");
            if (!String.IsNullOrWhiteSpace(query.Search)) conditions.Add("(LOWER(file_name) LIKE @search ESCAPE '!' OR LOWER(COALESCE(description, '')) LIKE @search ESCAPE '!' OR LOWER(content) LIKE @search ESCAPE '!')");
            string where = " WHERE " + String.Join(" AND ", conditions);
            Action<DbCommand> bind = cmd =>
            {
                if (!String.IsNullOrWhiteSpace(query.TenantId)) _Sql.Add(cmd, "@tenant_id", query.TenantId);
                if (!String.IsNullOrWhiteSpace(query.VisibleToUserId))
                {
                    _Sql.Add(cmd, "@tenant_wide", ScopeEnum.TenantWide.ToString());
                    _Sql.Add(cmd, "@visible_user_id", query.VisibleToUserId);
                }
                if (query.Active.HasValue) _Sql.Add(cmd, "@active", query.Active.Value);
                _Sql.Add(cmd, "@metadata_prefix", BlackBoxSqlDialect.EscapeLike(_MetadataMarker) + "%");
                if (!String.IsNullOrWhiteSpace(query.WorkflowProfileId)) _Sql.Add(cmd, "@workflow_profile", "%" + BlackBoxSqlDialect.EscapeLike("\"WorkflowProfileId\":\"" + query.WorkflowProfileId.Trim() + "\"") + "%");
                if (!String.IsNullOrWhiteSpace(query.EnvironmentId)) _Sql.Add(cmd, "@environment", "%" + BlackBoxSqlDialect.EscapeLike("\"EnvironmentId\":\"" + query.EnvironmentId.Trim() + "\"") + "%");
                if (query.DefaultCheckType.HasValue) _Sql.Add(cmd, "@check_type", "%" + BlackBoxSqlDialect.EscapeLike("\"DefaultCheckType\":\"" + query.DefaultCheckType.Value.ToString() + "\"") + "%");
                if (!String.IsNullOrWhiteSpace(query.Search)) _Sql.Add(cmd, "@search", "%" + BlackBoxSqlDialect.EscapeLike(query.Search.Trim().ToLowerInvariant()) + "%");
            };

            return await BlackBoxSqlPaging.PageAsync(_Sql, "SELECT COUNT(*) FROM playbooks" + where,
                "SELECT * FROM playbooks" + where + " ORDER BY file_name ASC, id ASC", bind, query, FromReader, token).ConfigureAwait(false);
        }

        private Playbook FromReader(DbDataReader reader)
        {
            return new Playbook
            {
                Id = reader["id"].ToString() ?? String.Empty,
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]),
                UserId = BlackBoxSqlDialect.ReadString(reader["user_id"]),
                Scope = Enum.TryParse(reader["scope"]?.ToString(), true, out ScopeEnum scope) ? scope : ScopeEnum.TenantWide,
                FileName = reader["file_name"].ToString() ?? String.Empty,
                Description = BlackBoxSqlDialect.ReadString(reader["description"]),
                Content = reader["content"].ToString() ?? String.Empty,
                Active = BlackBoxSqlDialect.ReadBool(reader["active"], true),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UtcNow,
                LastUpdateUtc = _Sql.ReadDate(reader["last_update_utc"]) ?? DateTime.UtcNow
            };
        }
    }
}
