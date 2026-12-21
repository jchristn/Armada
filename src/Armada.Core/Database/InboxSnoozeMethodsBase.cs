namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database.BlackBox;
    using Armada.Core.Database.Interfaces;
    using Armada.Core.Models;

    /// <summary>
    /// Inbox snooze database operations shared by both providers. Thread safe.
    /// </summary>
    public abstract class InboxSnoozeMethodsBase : IInboxSnoozeMethods
    {
        private const int _MaxIds = 1000;
        private readonly BlackBoxSqlDialect _Sql;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="sql">Provider dialect.</param>
        /// <exception cref="ArgumentNullException">Thrown when sql is null.</exception>
        protected InboxSnoozeMethodsBase(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task SetAsync(InboxSnooze snooze, CancellationToken token = default)
        {
            if (snooze == null) throw new ArgumentNullException(nameof(snooze));
            await ExecuteAsync("INSERT INTO inbox_snoozes (user_id, entity_id, kind, tenant_id, until_utc, created_utc) VALUES (@user_id, @entity_id, @kind, @tenant_id, @until_utc, @created_utc) "
                + "ON CONFLICT (user_id, entity_id, kind) DO UPDATE SET until_utc = excluded.until_utc, created_utc = excluded.created_utc;", cmd =>
                {
                    Key(cmd, snooze.UserId, snooze.EntityId, snooze.Kind);
                    _Sql.Add(cmd, "@tenant_id", snooze.TenantId);
                    _Sql.AddDate(cmd, "@until_utc", snooze.UntilUtc);
                    _Sql.AddDate(cmd, "@created_utc", snooze.CreatedUtc);
                }, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<bool> DeleteAsync(string userId, string entityId, string kind, CancellationToken token = default)
        {
            return await ExecuteAsync("DELETE FROM inbox_snoozes WHERE user_id = @user_id AND entity_id = @entity_id AND kind = @kind;", cmd => Key(cmd, userId, entityId, kind), token).ConfigureAwait(false) > 0;
        }

        /// <inheritdoc />
        public Task<HashSet<string>> ReadActiveIdsAsync(string userId, string kind, DateTime nowUtc, CancellationToken token = default)
        {
            return ReadIdsAsync(userId, kind, nowUtc, false, token);
        }

        /// <inheritdoc />
        public Task<HashSet<string>> ReadAsideIdsAsync(string userId, string kind, DateTime nowUtc, CancellationToken token = default)
        {
            return ReadIdsAsync(userId, kind, nowUtc, true, token);
        }

        /// <inheritdoc />
        public async Task<HashSet<string>> ReadActiveKindsAsync(string userId, DateTime nowUtc, CancellationToken token = default)
        {
            List<string> kinds = await _Sql.QueryAsync("SELECT DISTINCT kind FROM inbox_snoozes WHERE user_id = @user_id AND until_utc > @now;", cmd =>
            {
                _Sql.Add(cmd, "@user_id", userId);
                _Sql.AddDate(cmd, "@now", nowUtc);
            }, reader => reader.GetString(0), token).ConfigureAwait(false);
            return new HashSet<string>(kinds, StringComparer.Ordinal);
        }

        /// <inheritdoc />
        public Task<int> DeletePastAsync(DateTime nowUtc, CancellationToken token = default)
        {
            // A dismissal has no time of its own to pass, so it goes with its job.
            return ExecuteAsync("DELETE FROM inbox_snoozes WHERE until_utc <= @now OR (kind = @kind AND until_utc >= @never AND entity_id NOT IN (SELECT id FROM jobs));", cmd =>
            {
                _Sql.AddDate(cmd, "@now", nowUtc);
                _Sql.AddDate(cmd, "@never", InboxSnooze.Never);
                _Sql.Add(cmd, "@kind", InboxItemKinds.BackgroundJobFailed);
            }, token);
        }

        private async Task<HashSet<string>> ReadIdsAsync(string userId, string kind, DateTime nowUtc, bool comesBack, CancellationToken token)
        {
            List<string> ids = await _Sql.QueryAsync("SELECT entity_id FROM inbox_snoozes WHERE user_id = @user_id AND kind = @kind AND until_utc > @now" + (comesBack ? " AND until_utc < @never" : "")
                + " ORDER BY until_utc, entity_id" + _Sql.Page(0, _MaxIds) + ";", cmd =>
            {
                _Sql.Add(cmd, "@user_id", userId);
                _Sql.Add(cmd, "@kind", kind);
                _Sql.AddDate(cmd, "@now", nowUtc);
                if (comesBack) _Sql.AddDate(cmd, "@never", InboxSnooze.Never);
            }, reader => reader.GetString(0), token).ConfigureAwait(false);
            return new HashSet<string>(ids, StringComparer.Ordinal);
        }

        private void Key(DbCommand cmd, string userId, string entityId, string kind)
        {
            _Sql.Add(cmd, "@user_id", userId);
            _Sql.Add(cmd, "@entity_id", entityId);
            _Sql.Add(cmd, "@kind", kind);
        }

        private async Task<int> ExecuteAsync(string sql, Action<DbCommand> bind, CancellationToken token)
        {
            int changed = 0;
            await _Sql.WriteAsync(async (conn, tx) => changed = await _Sql.ExecuteAsync(conn, tx, sql, bind, token).ConfigureAwait(false), token).ConfigureAwait(false);
            return changed;
        }
    }
}
