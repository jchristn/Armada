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
    /// Kinds of approval lent to credentials, on both providers. Thread safe.
    /// </summary>
    public sealed class CredentialApprovalMethods : ICredentialApprovalMethods
    {
        private readonly BlackBoxSqlDialect _Sql;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="sql">Provider dialect.</param>
        /// <exception cref="ArgumentNullException">Thrown when sql is null.</exception>
        public CredentialApprovalMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public Task<List<LentApproval>> EnumerateAsync(string credentialId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(credentialId)) throw new ArgumentNullException(nameof(credentialId));
            return _Sql.QueryAsync("SELECT * FROM credential_approval_kinds WHERE credential_id = @credential_id ORDER BY approval_kind, vessel_id;",
                cmd => _Sql.Add(cmd, "@credential_id", credentialId), FromReader, token);
        }

        /// <inheritdoc />
        public async Task ReplaceAsync(string tenantId, string credentialId, List<LentApproval> approvals, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(credentialId)) throw new ArgumentNullException(nameof(credentialId));
            if (approvals == null) throw new ArgumentNullException(nameof(approvals));
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                await _Sql.ExecuteAsync(conn, tx, "DELETE FROM credential_approval_kinds WHERE credential_id = @credential_id;", cmd => _Sql.Add(cmd, "@credential_id", credentialId), token).ConfigureAwait(false);
                foreach (LentApproval approval in approvals)
                {
                    await _Sql.ExecuteAsync(conn, tx,
                        "INSERT INTO credential_approval_kinds (credential_id, approval_kind, vessel_id, tenant_id, expires_utc, lent_by_user_id, lent_utc, last_used_utc) "
                        + "VALUES (@credential_id, @approval_kind, @vessel_id, @tenant_id, @expires_utc, @lent_by_user_id, @lent_utc, @last_used_utc);", cmd =>
                        {
                            _Sql.Add(cmd, "@credential_id", credentialId);
                            _Sql.Add(cmd, "@approval_kind", approval.Kind.ToString());
                            _Sql.Add(cmd, "@vessel_id", approval.VesselId ?? String.Empty);
                            _Sql.Add(cmd, "@tenant_id", tenantId);
                            _Sql.AddDate(cmd, "@expires_utc", approval.ExpiresUtc);
                            _Sql.Add(cmd, "@lent_by_user_id", approval.LentByUserId);
                            _Sql.AddDate(cmd, "@lent_utc", approval.LentUtc);
                            _Sql.AddDate(cmd, "@last_used_utc", approval.LastUsedUtc);
                        }, token).ConfigureAwait(false);
                }
            }, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public Task MarkUsedAsync(string credentialId, LendableApprovalEnum kind, DateTime usedUtc, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(credentialId)) throw new ArgumentNullException(nameof(credentialId));
            return _Sql.WriteAsync((DbConnection conn, DbTransaction tx) =>
                _Sql.ExecuteAsync(conn, tx, "UPDATE credential_approval_kinds SET last_used_utc = @now WHERE credential_id = @credential_id AND approval_kind = @approval_kind;", cmd =>
                {
                    _Sql.AddDate(cmd, "@now", usedUtc);
                    _Sql.Add(cmd, "@credential_id", credentialId);
                    _Sql.Add(cmd, "@approval_kind", kind.ToString());
                }, token), token);
        }

        private LentApproval FromReader(DbDataReader reader)
        {
            return new LentApproval
            {
                Kind = Enum.Parse<LendableApprovalEnum>(reader["approval_kind"].ToString()!),
                VesselId = BlackBoxSqlDialect.ReadString(reader["vessel_id"]) is string vessel && vessel.Length > 0 ? vessel : null,
                ExpiresUtc = _Sql.ReadDate(reader["expires_utc"]),
                LentByUserId = BlackBoxSqlDialect.ReadString(reader["lent_by_user_id"]),
                LentUtc = _Sql.ReadDate(reader["lent_utc"]),
                LastUsedUtc = _Sql.ReadDate(reader["last_used_utc"])
            };
        }
    }
}
