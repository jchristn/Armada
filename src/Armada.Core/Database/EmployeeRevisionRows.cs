namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database.BlackBox;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The employee_revisions rows, shared by both providers. Stateless and thread safe.
    /// </summary>
    internal sealed class EmployeeRevisionRows
    {
        private readonly BlackBoxSqlDialect _Sql;

        internal EmployeeRevisionRows(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <summary>
        /// Give a revision the employee's next number, end the active one and insert the new one as active. The caller holds
        /// the tenant's write lock, so no other writer can take the number.
        /// </summary>
        internal async Task ActivateAsync(DbConnection conn, DbTransaction tx, EmployeeRevision revision, CancellationToken token)
        {
            // A draft that was tried keeps its row and number: it becomes the active revision and the one in use ends.
            long stored = await _Sql.ScalarLongAsync(conn, tx, "SELECT COUNT(*) FROM employee_revisions WHERE id = @id AND employee_id = @employee_id;", cmd =>
            {
                _Sql.Add(cmd, "@id", revision.Id);
                _Sql.Add(cmd, "@employee_id", revision.EmployeeId);
            }, token).ConfigureAwait(false);
            if (stored > 0)
            {
                await _Sql.ExecuteAsync(conn, tx, "UPDATE employee_revisions SET state = @ended WHERE employee_id = @employee_id AND state = @active;", cmd =>
                {
                    _Sql.Add(cmd, "@ended", EmployeeRevisionStateEnum.Superseded.ToString());
                    _Sql.Add(cmd, "@employee_id", revision.EmployeeId);
                    _Sql.Add(cmd, "@active", EmployeeRevisionStateEnum.Active.ToString());
                }, token).ConfigureAwait(false);
                await SetStateAsync(conn, tx, revision.Id, EmployeeRevisionStateEnum.Active, token).ConfigureAwait(false);
                revision.State = EmployeeRevisionStateEnum.Active;
                return;
            }

            await InsertAsync(conn, tx, revision, EmployeeRevisionStateEnum.Active, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Store a revision that is not in use (a draft, or one under trial) with the employee's next number.
        /// </summary>
        internal async Task InsertDraftAsync(DbConnection conn, DbTransaction tx, EmployeeRevision revision, CancellationToken token)
        {
            await InsertAsync(conn, tx, revision, revision.State == EmployeeRevisionStateEnum.Active ? EmployeeRevisionStateEnum.Draft : revision.State, token).ConfigureAwait(false);
        }

        internal Task<int> SetStateAsync(DbConnection conn, DbTransaction tx, string id, EmployeeRevisionStateEnum state, CancellationToken token)
        {
            return _Sql.ExecuteAsync(conn, tx, "UPDATE employee_revisions SET state = @state WHERE id = @id;", cmd =>
            {
                _Sql.Add(cmd, "@state", state.ToString());
                _Sql.Add(cmd, "@id", id);
            }, token);
        }

        private async Task InsertAsync(DbConnection conn, DbTransaction tx, EmployeeRevision revision, EmployeeRevisionStateEnum state, CancellationToken token)
        {
            long last = await _Sql.ScalarLongAsync(conn, tx, "SELECT COALESCE(MAX(revision_number), 0) FROM employee_revisions WHERE employee_id = @employee_id;",
                cmd => _Sql.Add(cmd, "@employee_id", revision.EmployeeId), token).ConfigureAwait(false);
            revision.Number = (int)last + 1;
            revision.State = state;
            if (state == EmployeeRevisionStateEnum.Active)
            {
                EmployeeRevisionStateEnum ended = revision.RestoredRevisionId == null ? EmployeeRevisionStateEnum.Superseded : EmployeeRevisionStateEnum.RolledBack;
                await _Sql.ExecuteAsync(conn, tx, "UPDATE employee_revisions SET state = @ended WHERE employee_id = @employee_id AND state = @active;", cmd =>
                {
                    _Sql.Add(cmd, "@ended", ended.ToString());
                    _Sql.Add(cmd, "@employee_id", revision.EmployeeId);
                    _Sql.Add(cmd, "@active", EmployeeRevisionStateEnum.Active.ToString());
                }, token).ConfigureAwait(false);
            }

            await _Sql.ExecuteAsync(conn, tx,
                "INSERT INTO employee_revisions (id, tenant_id, employee_id, revision_number, state, origin, author_user_id, author_employee_id, directed_by_user_id, reason, evidence_json, "
                + "definition_json, content_hash, prompt_template_hash, restored_revision_id, created_utc) VALUES (@id, @tenant_id, @employee_id, @revision_number, @state, @origin, @author_user_id, "
                + "@author_employee_id, @directed_by_user_id, @reason, @evidence_json, @definition_json, @content_hash, @prompt_template_hash, @restored_revision_id, @created_utc);", cmd =>
                {
                    _Sql.Add(cmd, "@id", revision.Id);
                    _Sql.Add(cmd, "@tenant_id", revision.TenantId);
                    _Sql.Add(cmd, "@employee_id", revision.EmployeeId);
                    _Sql.Add(cmd, "@revision_number", revision.Number);
                    _Sql.Add(cmd, "@state", revision.State.ToString());
                    _Sql.Add(cmd, "@origin", revision.Origin.ToString());
                    _Sql.Add(cmd, "@author_user_id", revision.AuthorUserId);
                    _Sql.Add(cmd, "@author_employee_id", revision.AuthorEmployeeId);
                    _Sql.Add(cmd, "@directed_by_user_id", revision.DirectedByUserId);
                    _Sql.Add(cmd, "@reason", revision.Reason);
                    _Sql.Add(cmd, "@evidence_json", revision.Evidence.Count == 0 ? null : JsonSerializer.Serialize(revision.Evidence));
                    _Sql.Add(cmd, "@definition_json", revision.Definition.ToJson());
                    _Sql.Add(cmd, "@content_hash", revision.ContentHash);
                    _Sql.Add(cmd, "@prompt_template_hash", revision.Definition.PromptTemplateContent == null ? null : EmployeeDefinition.HashText(revision.Definition.PromptTemplateContent));
                    _Sql.Add(cmd, "@restored_revision_id", revision.RestoredRevisionId);
                    _Sql.AddDate(cmd, "@created_utc", revision.CreatedUtc);
                }, token).ConfigureAwait(false);
        }

        internal EmployeeRevision FromReader(DbDataReader reader)
        {
            EmployeeRevision revision = new EmployeeRevision();
            revision.Id = reader["id"].ToString()!;
            revision.TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]);
            revision.EmployeeId = reader["employee_id"].ToString()!;
            revision.Number = (int)BlackBoxSqlDialect.ReadLong(reader["revision_number"], 0);
            revision.State = BlackBoxSqlDialect.ReadEnum(reader["state"], EmployeeRevisionStateEnum.Superseded);
            revision.Origin = BlackBoxSqlDialect.ReadEnum(reader["origin"], EmployeeRevisionOriginEnum.Person);
            revision.AuthorUserId = BlackBoxSqlDialect.ReadString(reader["author_user_id"]);
            revision.AuthorEmployeeId = BlackBoxSqlDialect.ReadString(reader["author_employee_id"]);
            revision.DirectedByUserId = BlackBoxSqlDialect.ReadString(reader["directed_by_user_id"]);
            revision.Reason = BlackBoxSqlDialect.ReadString(reader["reason"]);
            string? evidence = BlackBoxSqlDialect.ReadString(reader["evidence_json"]);
            if (evidence != null) revision.Evidence = JsonSerializer.Deserialize<List<string>>(evidence) ?? new List<string>();
            revision.Definition = EmployeeDefinition.FromJson(reader["definition_json"].ToString()!);
            revision.ContentHash = reader["content_hash"].ToString()!;
            revision.RestoredRevisionId = BlackBoxSqlDialect.ReadString(reader["restored_revision_id"]);
            revision.CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? revision.CreatedUtc;
            return revision;
        }
    }
}
