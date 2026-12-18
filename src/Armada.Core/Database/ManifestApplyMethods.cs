namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database.BlackBox;
    using Armada.Core.Database.Interfaces;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Manifest apply persistence, the same SQL for both providers.
    /// </summary>
    internal sealed class ManifestApplyMethods : IManifestApplyMethods
    {
        private readonly BlackBoxSqlDialect _Sql;

        internal ManifestApplyMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<ManifestApply> CreateAsync(ManifestApply apply, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(apply);
            await _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "INSERT INTO manifest_applies (id, tenant_id, user_id, employee_id, lineage_id, manifest_name, api_version, manifest_hash, reason, status, steps_json, checklist_json, proposal_id, created_utc, reverted_utc, reverted_by_user_id, revert_reason) "
                + "VALUES (@id, @tenant_id, @user_id, @employee_id, @lineage_id, @manifest_name, @api_version, @manifest_hash, @reason, @status, @steps_json, @checklist_json, @proposal_id, @created_utc, @reverted_utc, @reverted_by_user_id, @revert_reason);", cmd =>
            {
                _Sql.Add(cmd, "@id", apply.Id);
                _Sql.Add(cmd, "@tenant_id", apply.TenantId);
                _Sql.Add(cmd, "@user_id", apply.UserId);
                _Sql.Add(cmd, "@employee_id", apply.EmployeeId);
                _Sql.Add(cmd, "@lineage_id", apply.LineageId);
                _Sql.Add(cmd, "@manifest_name", apply.ManifestName);
                _Sql.Add(cmd, "@api_version", apply.ApiVersion);
                _Sql.Add(cmd, "@manifest_hash", apply.ManifestHash);
                _Sql.Add(cmd, "@reason", apply.Reason);
                BindChanging(cmd, apply);
                _Sql.AddDate(cmd, "@created_utc", apply.CreatedUtc);
            }, token), token).ConfigureAwait(false);
            return apply;
        }

        /// <inheritdoc />
        public async Task<ManifestApply?> ReadAsync(string tenantId, string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(id)) return null;
            return (await _Sql.QueryAsync("SELECT * FROM manifest_applies WHERE id = @id AND tenant_id = @tenant_id;", cmd =>
            {
                _Sql.Add(cmd, "@id", id);
                _Sql.Add(cmd, "@tenant_id", tenantId);
            }, FromReader, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<bool> UpdateAsync(ManifestApply apply, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(apply);
            int changed = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                changed = await _Sql.ExecuteAsync(conn, tx, "UPDATE manifest_applies SET status = @status, steps_json = @steps_json, checklist_json = @checklist_json, proposal_id = @proposal_id, "
                    + "reverted_utc = @reverted_utc, reverted_by_user_id = @reverted_by_user_id, revert_reason = @revert_reason WHERE id = @id AND tenant_id = @tenant_id;", cmd =>
                {
                    _Sql.Add(cmd, "@id", apply.Id);
                    _Sql.Add(cmd, "@tenant_id", apply.TenantId);
                    BindChanging(cmd, apply);
                }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return changed > 0;
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<ManifestApply>> EnumeratePageAsync(EnumerationQuery query, string tenantId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(query);
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            ScopedEnumerationFilter filter = ScopedEnumerationFilter.ForTenant(tenantId);
            query.BindTo(filter);
            List<string> conditions = new List<string> { "tenant_id = @tenant_id" };
            ScopedEnumerationSqlQuery sql = ScopedEnumerationQueryBuilder.Build(query, new ScopedEnumerationFilter(), false, conditions);
            sql.Parameters.Add(new QueryParameter("@tenant_id", tenantId));
            long total = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM manifest_applies" + sql.Where + ";", cmd => SqlParameterBinder.Bind(_Sql, cmd, sql.Parameters), token).ConfigureAwait(false);
            List<ManifestApply> page = await _Sql.QueryAsync("SELECT * FROM manifest_applies" + sql.Where + sql.OrderBy + _Sql.Page(query.Offset, query.Limit) + ";", cmd => SqlParameterBinder.Bind(_Sql, cmd, sql.Parameters), FromReader, token).ConfigureAwait(false);
            return EnumerationResult<ManifestApply>.Create(query, page, total);
        }

        private void BindChanging(DbCommand cmd, ManifestApply apply)
        {
            _Sql.Add(cmd, "@status", apply.Status.ToString());
            _Sql.Add(cmd, "@steps_json", JsonSerializer.Serialize(apply.Steps));
            _Sql.Add(cmd, "@checklist_json", JsonSerializer.Serialize(apply.Checklist));
            _Sql.Add(cmd, "@proposal_id", apply.ProposalId);
            _Sql.AddDate(cmd, "@reverted_utc", apply.RevertedUtc);
            _Sql.Add(cmd, "@reverted_by_user_id", apply.RevertedByUserId);
            _Sql.Add(cmd, "@revert_reason", apply.RevertReason);
        }

        private ManifestApply FromReader(DbDataReader reader)
        {
            return new ManifestApply
            {
                Id = reader["id"].ToString()!,
                TenantId = reader["tenant_id"].ToString() ?? "",
                UserId = BlackBoxSqlDialect.ReadString(reader["user_id"]),
                EmployeeId = BlackBoxSqlDialect.ReadString(reader["employee_id"]),
                LineageId = BlackBoxSqlDialect.ReadString(reader["lineage_id"]),
                ManifestName = BlackBoxSqlDialect.ReadString(reader["manifest_name"]),
                ApiVersion = reader["api_version"].ToString() ?? "",
                ManifestHash = reader["manifest_hash"].ToString() ?? "",
                Reason = BlackBoxSqlDialect.ReadString(reader["reason"]),
                Status = BlackBoxSqlDialect.ReadEnum(reader["status"], ManifestApplyStatusEnum.Applied),
                Steps = ReadList<ManifestStep>(reader["steps_json"]),
                Checklist = ReadList<ManifestChecklistItem>(reader["checklist_json"]),
                ProposalId = BlackBoxSqlDialect.ReadString(reader["proposal_id"]),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UtcNow,
                RevertedUtc = _Sql.ReadDate(reader["reverted_utc"]),
                RevertedByUserId = BlackBoxSqlDialect.ReadString(reader["reverted_by_user_id"]),
                RevertReason = BlackBoxSqlDialect.ReadString(reader["revert_reason"])
            };
        }

        private static List<T> ReadList<T>(object? value)
        {
            string? text = BlackBoxSqlDialect.ReadString(value);
            if (String.IsNullOrWhiteSpace(text)) return new List<T>();
            return JsonSerializer.Deserialize<List<T>>(text) ?? new List<T>();
        }
    }
}
