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
    /// Account notice database operations shared by both providers. Thread safe.
    /// </summary>
    public abstract class AccountNoticeMethodsBase : IAccountNoticeMethods
    {
        private readonly BlackBoxSqlDialect _Sql;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="sql">Provider dialect.</param>
        /// <exception cref="ArgumentNullException">Thrown when sql is null.</exception>
        protected AccountNoticeMethodsBase(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<AccountNotice> CreateAsync(AccountNotice notice, CancellationToken token = default)
        {
            if (notice == null) throw new ArgumentNullException(nameof(notice));
            await ExecuteAsync("INSERT INTO account_notices (id, tenant_id, user_id, email, change, changed_by_user_id, by_sign_up_service, recipients, held_until_utc, sent_utc, created_utc) "
                + "VALUES (@id, @tenant_id, @user_id, @email, @change, @changed_by_user_id, @by_sign_up_service, @recipients, @held_until_utc, @sent_utc, @created_utc);", cmd =>
                {
                    _Sql.Add(cmd, "@id", notice.Id);
                    _Sql.Add(cmd, "@tenant_id", notice.TenantId);
                    _Sql.Add(cmd, "@user_id", notice.UserId);
                    _Sql.Add(cmd, "@email", notice.Email);
                    _Sql.Add(cmd, "@change", notice.Change.ToString());
                    _Sql.Add(cmd, "@changed_by_user_id", notice.ChangedByUserId);
                    _Sql.Add(cmd, "@by_sign_up_service", notice.BySignUpService ? 1 : 0);
                    _Sql.Add(cmd, "@recipients", JsonSerializer.Serialize(notice.Recipients));
                    _Sql.AddDate(cmd, "@held_until_utc", notice.HeldUntilUtc);
                    _Sql.AddDate(cmd, "@sent_utc", notice.SentUtc);
                    _Sql.AddDate(cmd, "@created_utc", notice.CreatedUtc);
                }, token).ConfigureAwait(false);
            return notice;
        }

        /// <inheritdoc />
        public async Task<AccountNotice?> ReadAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            return (await _Sql.QueryAsync("SELECT * FROM account_notices WHERE id = @id;", cmd => _Sql.Add(cmd, "@id", id), FromReader, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task DeleteAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            await ExecuteAsync("DELETE FROM account_notices WHERE id = @id;", cmd => _Sql.Add(cmd, "@id", id), token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task MarkSentAsync(string id, DateTime sentUtc, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            await ExecuteAsync("UPDATE account_notices SET sent_utc = @sent_utc WHERE id = @id AND sent_utc IS NULL;", cmd =>
            {
                _Sql.Add(cmd, "@id", id);
                _Sql.AddDate(cmd, "@sent_utc", sentUtc);
            }, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<AccountNotice?> ReadHoldAsync(string userId, DateTime nowUtc, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(userId)) throw new ArgumentNullException(nameof(userId));
            return (await _Sql.QueryAsync("SELECT * FROM account_notices WHERE user_id = @user_id AND held_until_utc > @now ORDER BY held_until_utc DESC, id DESC" + _Sql.Page(0, 1) + ";", cmd =>
            {
                _Sql.Add(cmd, "@user_id", userId);
                _Sql.AddDate(cmd, "@now", nowUtc);
            }, FromReader, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<AccountNotice>> EnumerateAsync(string? tenantId, string? userId, bool unsentOnly, EnumerationQuery query, CancellationToken token = default)
        {
            if (query == null) throw new ArgumentNullException(nameof(query));
            List<string> conditions = new List<string>();
            if (tenantId != null) conditions.Add("tenant_id = @tenant_id");
            if (userId != null) conditions.Add("user_id = @user_id");
            if (unsentOnly) conditions.Add("sent_utc IS NULL");
            if (query.CreatedAfter.HasValue) conditions.Add("created_utc > @created_after");
            if (query.CreatedBefore.HasValue) conditions.Add("created_utc < @created_before");
            string where = conditions.Count > 0 ? " WHERE " + String.Join(" AND ", conditions) : "";
            string direction = query.Order == EnumerationOrderEnum.CreatedAscending ? "ASC" : "DESC";
            Action<DbCommand> bind = cmd =>
            {
                if (tenantId != null) _Sql.Add(cmd, "@tenant_id", tenantId);
                if (userId != null) _Sql.Add(cmd, "@user_id", userId);
                if (query.CreatedAfter.HasValue) _Sql.AddDate(cmd, "@created_after", query.CreatedAfter);
                if (query.CreatedBefore.HasValue) _Sql.AddDate(cmd, "@created_before", query.CreatedBefore);
            };
            long total = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM account_notices" + where + ";", bind, token).ConfigureAwait(false);
            List<AccountNotice> page = await _Sql.QueryAsync("SELECT * FROM account_notices" + where + " ORDER BY created_utc " + direction + ", id " + direction + _Sql.Page(query.Offset, query.Limit) + ";", bind, FromReader, token).ConfigureAwait(false);
            return EnumerationResult<AccountNotice>.Create(query, page, total);
        }

        private Task ExecuteAsync(string sql, Action<DbCommand> bind, CancellationToken token)
        {
            return _Sql.WriteAsync((conn, tx) => _Sql.ExecuteAsync(conn, tx, sql, bind, token), token);
        }

        private AccountNotice FromReader(DbDataReader reader)
        {
            return new AccountNotice
            {
                Id = BlackBoxSqlDialect.ReadString(reader["id"])!,
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"])!,
                UserId = BlackBoxSqlDialect.ReadString(reader["user_id"])!,
                Email = BlackBoxSqlDialect.ReadString(reader["email"]) ?? "",
                Change = BlackBoxSqlDialect.ReadEnum(reader["change"], AccountChangeEnum.Created),
                ChangedByUserId = BlackBoxSqlDialect.ReadString(reader["changed_by_user_id"]),
                BySignUpService = BlackBoxSqlDialect.ReadLong(reader["by_sign_up_service"], 0) == 1,
                Recipients = JsonSerializer.Deserialize<List<string>>(BlackBoxSqlDialect.ReadString(reader["recipients"]) ?? "[]") ?? new List<string>(),
                HeldUntilUtc = _Sql.ReadDate(reader["held_until_utc"]),
                SentUtc = _Sql.ReadDate(reader["sent_utc"]),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UtcNow
            };
        }
    }
}
