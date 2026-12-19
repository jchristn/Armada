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
    /// Reveal record database operations shared by both providers. Thread safe.
    /// </summary>
    public abstract class RevealMethodsBase : IRevealMethods
    {
        private readonly BlackBoxSqlDialect _Sql;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="sql">Provider dialect.</param>
        /// <exception cref="ArgumentNullException">Thrown when sql is null.</exception>
        protected RevealMethodsBase(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<Reveal> CreateAsync(Reveal reveal, CancellationToken token = default)
        {
            if (reveal == null) throw new ArgumentNullException(nameof(reveal));
            await _Sql.WriteAsync((conn, tx) => _Sql.ExecuteAsync(conn, tx,
                "INSERT INTO reveals (id, tenant_id, revealed_by_user_id, subject_kind, subject_id, owner_user_id, reason, client, address, created_utc, token_id, scoped_by_user_id, harbor_id) "
                + "VALUES (@id, @tenant_id, @revealed_by_user_id, @subject_kind, @subject_id, @owner_user_id, @reason, @client, @address, @created_utc, @token_id, @scoped_by_user_id, @harbor_id);", cmd =>
                {
                    _Sql.Add(cmd, "@id", reveal.Id);
                    _Sql.Add(cmd, "@tenant_id", reveal.TenantId);
                    _Sql.Add(cmd, "@revealed_by_user_id", reveal.RevealedByUserId);
                    _Sql.Add(cmd, "@subject_kind", reveal.SubjectKind);
                    _Sql.Add(cmd, "@subject_id", reveal.SubjectId);
                    _Sql.Add(cmd, "@owner_user_id", reveal.OwnerUserId);
                    _Sql.Add(cmd, "@reason", reveal.Reason);
                    _Sql.Add(cmd, "@client", reveal.Client);
                    _Sql.Add(cmd, "@address", reveal.Address);
                    _Sql.AddDate(cmd, "@created_utc", reveal.CreatedUtc);
                    _Sql.Add(cmd, "@token_id", reveal.TokenId);
                    _Sql.Add(cmd, "@scoped_by_user_id", reveal.ScopedByUserId);
                    _Sql.Add(cmd, "@harbor_id", reveal.HarborId);
                }, token), token).ConfigureAwait(false);
            return reveal;
        }

        /// <inheritdoc />
        public async Task<bool> ExistsAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(id)) throw new ArgumentNullException(nameof(id));
            return await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM reveals WHERE id = @id;", cmd => _Sql.Add(cmd, "@id", id), token).ConfigureAwait(false) > 0;
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<Reveal>> EnumerateAsync(string? tenantId, string? ownerUserId, EnumerationQuery query, CancellationToken token = default)
        {
            if (query == null) throw new ArgumentNullException(nameof(query));
            List<string> conditions = new List<string>();
            if (tenantId != null) conditions.Add("tenant_id = @tenant_id");
            if (ownerUserId != null) conditions.Add("(owner_user_id = @owner_user_id OR revealed_by_user_id = @owner_user_id)");
            if (query.CreatedAfter.HasValue) conditions.Add("created_utc > @created_after");
            if (query.CreatedBefore.HasValue) conditions.Add("created_utc < @created_before");
            string where = conditions.Count > 0 ? " WHERE " + String.Join(" AND ", conditions) : "";
            string direction = query.Order == EnumerationOrderEnum.CreatedAscending ? "ASC" : "DESC";
            Action<DbCommand> bind = cmd =>
            {
                if (tenantId != null) _Sql.Add(cmd, "@tenant_id", tenantId);
                if (ownerUserId != null) _Sql.Add(cmd, "@owner_user_id", ownerUserId);
                if (query.CreatedAfter.HasValue) _Sql.AddDate(cmd, "@created_after", query.CreatedAfter);
                if (query.CreatedBefore.HasValue) _Sql.AddDate(cmd, "@created_before", query.CreatedBefore);
            };
            long total = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM reveals" + where + ";", bind, token).ConfigureAwait(false);
            List<Reveal> page = await _Sql.QueryAsync("SELECT * FROM reveals" + where + " ORDER BY created_utc " + direction + ", id " + direction + _Sql.Page(query.Offset, query.Limit) + ";", bind, FromReader, token).ConfigureAwait(false);
            return EnumerationResult<Reveal>.Create(query, page, total);
        }

        private Reveal FromReader(DbDataReader reader)
        {
            return new Reveal
            {
                Id = BlackBoxSqlDialect.ReadString(reader["id"])!,
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"])!,
                RevealedByUserId = BlackBoxSqlDialect.ReadString(reader["revealed_by_user_id"])!,
                SubjectKind = BlackBoxSqlDialect.ReadString(reader["subject_kind"])!,
                SubjectId = BlackBoxSqlDialect.ReadString(reader["subject_id"])!,
                OwnerUserId = BlackBoxSqlDialect.ReadString(reader["owner_user_id"]),
                Reason = BlackBoxSqlDialect.ReadString(reader["reason"]) ?? "",
                Client = BlackBoxSqlDialect.ReadString(reader["client"]),
                Address = BlackBoxSqlDialect.ReadString(reader["address"]),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UtcNow,
                TokenId = BlackBoxSqlDialect.ReadString(reader["token_id"]),
                ScopedByUserId = BlackBoxSqlDialect.ReadString(reader["scoped_by_user_id"]),
                HarborId = BlackBoxSqlDialect.ReadString(reader["harbor_id"])
            };
        }
    }
}
