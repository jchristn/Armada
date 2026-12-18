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
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Stored run tokens on either provider. Thread safe.
    /// </summary>
    internal sealed class RunTokenMethods : IRunTokenMethods
    {
        private const string Columns = "id, tenant_id, user_id, employee_id, scope, mission_id, turn_id, captain_id, lineage_id, token_hash, expires_utc, revoked_utc, revoked_reason, created_utc";
        private readonly BlackBoxSqlDialect _Sql;

        internal RunTokenMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<RunToken> CreateAsync(RunToken runToken, CancellationToken token = default)
        {
            if (runToken == null) throw new ArgumentNullException(nameof(runToken));
            if (String.IsNullOrEmpty(runToken.TokenHash)) throw new ArgumentException("A run token needs the hash of its value.", nameof(runToken));
            await _Sql.WriteAsync((connection, transaction) => _Sql.ExecuteAsync(connection, transaction,
                "INSERT INTO run_tokens (" + Columns + ") VALUES (@id, @tenant, @user, @employee, @scope, @mission, @turn, @captain, @lineage, @hash, @expires, @revoked, @reason, @created);",
                cmd =>
                {
                    _Sql.Add(cmd, "@id", runToken.Id);
                    _Sql.Add(cmd, "@tenant", runToken.TenantId);
                    _Sql.Add(cmd, "@user", runToken.UserId);
                    _Sql.Add(cmd, "@employee", runToken.EmployeeId);
                    _Sql.Add(cmd, "@scope", runToken.Scope.ToString());
                    _Sql.Add(cmd, "@mission", runToken.MissionId);
                    _Sql.Add(cmd, "@turn", runToken.TurnId);
                    _Sql.Add(cmd, "@captain", runToken.CaptainId);
                    _Sql.Add(cmd, "@lineage", runToken.LineageId);
                    _Sql.Add(cmd, "@hash", runToken.TokenHash);
                    _Sql.AddDate(cmd, "@expires", runToken.ExpiresUtc);
                    _Sql.AddDate(cmd, "@revoked", runToken.RevokedUtc);
                    _Sql.Add(cmd, "@reason", runToken.RevokedReason);
                    _Sql.AddDate(cmd, "@created", runToken.CreatedUtc);
                }, token), token).ConfigureAwait(false);
            return runToken;
        }

        /// <inheritdoc />
        public async Task<RunToken?> ReadByHashAsync(string tokenHash, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tokenHash)) return null;
            List<RunToken> rows = await _Sql.QueryAsync("SELECT " + Columns + " FROM run_tokens WHERE token_hash=@hash;", cmd => _Sql.Add(cmd, "@hash", tokenHash), Map, token).ConfigureAwait(false);
            return rows.FirstOrDefault();
        }

        /// <inheritdoc />
        public Task<int> RevokeForMissionAsync(string missionId, string? captainId, string reason, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(missionId)) throw new ArgumentNullException(nameof(missionId));
            string where = "mission_id=@key" + (String.IsNullOrEmpty(captainId) ? String.Empty : " AND captain_id=@captain");
            return RevokeWhereAsync(where, missionId, captainId, reason, token);
        }

        /// <inheritdoc />
        public async Task<bool> RevokeAsync(string id, string reason, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            return await RevokeWhereAsync("id=@key", id, null, reason, token).ConfigureAwait(false) == 1;
        }

        /// <inheritdoc />
        public Task<int> RevokeForTurnAsync(string turnId, string reason, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(turnId)) throw new ArgumentNullException(nameof(turnId));
            return RevokeWhereAsync("turn_id=@key", turnId, null, reason, token);
        }

        /// <inheritdoc />
        public async Task<int> DeleteExpiredAsync(DateTime beforeUtc, CancellationToken token = default)
        {
            int deleted = 0;
            await _Sql.WriteAsync(async (connection, transaction) =>
            {
                deleted = await _Sql.ExecuteAsync(connection, transaction, "DELETE FROM run_tokens WHERE expires_utc < @before;", cmd => _Sql.AddDate(cmd, "@before", beforeUtc), token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return deleted;
        }

        private async Task<int> RevokeWhereAsync(string where, string key, string? captainId, string reason, CancellationToken token)
        {
            int revoked = 0;
            await _Sql.WriteAsync(async (connection, transaction) =>
            {
                revoked = await _Sql.ExecuteAsync(connection, transaction, "UPDATE run_tokens SET revoked_utc=@now, revoked_reason=@reason WHERE revoked_utc IS NULL AND " + where + ";",
                    cmd =>
                    {
                        _Sql.AddDate(cmd, "@now", DateTime.UtcNow);
                        _Sql.Add(cmd, "@reason", reason);
                        _Sql.Add(cmd, "@key", key);
                        if (!String.IsNullOrEmpty(captainId)) _Sql.Add(cmd, "@captain", captainId);
                    }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return revoked;
        }

        private RunToken Map(DbDataReader reader)
        {
            return new RunToken
            {
                Id = BlackBoxSqlDialect.ReadString(reader["id"])!,
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]) ?? String.Empty,
                UserId = BlackBoxSqlDialect.ReadString(reader["user_id"]) ?? String.Empty,
                EmployeeId = BlackBoxSqlDialect.ReadString(reader["employee_id"]),
                Scope = BlackBoxSqlDialect.ReadEnum(reader["scope"], RunTokenScopeEnum.Mission),
                MissionId = BlackBoxSqlDialect.ReadString(reader["mission_id"]),
                TurnId = BlackBoxSqlDialect.ReadString(reader["turn_id"]),
                CaptainId = BlackBoxSqlDialect.ReadString(reader["captain_id"]),
                LineageId = BlackBoxSqlDialect.ReadString(reader["lineage_id"]),
                TokenHash = BlackBoxSqlDialect.ReadString(reader["token_hash"]) ?? String.Empty,
                ExpiresUtc = _Sql.ReadDate(reader["expires_utc"]) ?? DateTime.MinValue,
                RevokedUtc = _Sql.ReadDate(reader["revoked_utc"]),
                RevokedReason = BlackBoxSqlDialect.ReadString(reader["revoked_reason"]),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.MinValue
            };
        }
    }
}
