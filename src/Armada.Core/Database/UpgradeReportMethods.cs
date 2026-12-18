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
    /// Stored upgrade reports on either provider. Thread safe.
    /// </summary>
    internal sealed class UpgradeReportMethods : IUpgradeReportMethods
    {
        private readonly BlackBoxSqlDialect _Sql;
        private readonly DatabaseTypeEnum _Provider;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="sql">Dialect of the provider, which supplies connections and write transactions.</param>
        /// <param name="provider">Provider.</param>
        /// <exception cref="ArgumentNullException">Thrown when sql is null.</exception>
        internal UpgradeReportMethods(BlackBoxSqlDialect sql, DatabaseTypeEnum provider)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
            _Provider = provider;
        }

        /// <inheritdoc />
        public async Task<UpgradeReport?> ReadLatestAsync(CancellationToken token = default)
        {
            using (DbConnection connection = _Sql.CreateConnection())
            {
                await connection.OpenAsync(token).ConfigureAwait(false);
                return await UpgradeReportRows.ReadLatestAsync(new SchemaStepContext(connection, null, _Provider), token).ConfigureAwait(false);
            }
        }

        /// <inheritdoc />
        public async Task<UpgradeReport> ChangeAsync(Action<UpgradeReport> change, CancellationToken token = default)
        {
            if (change == null) throw new ArgumentNullException(nameof(change));
            UpgradeReport? stored = null;
            await _Sql.WriteAsync(async (connection, transaction) =>
            {
                SchemaStepContext context = new SchemaStepContext(connection, transaction, _Provider);
                stored = await UpgradeReportRows.OpenAsync(context, token).ConfigureAwait(false);
                change(stored);
                await UpgradeReportRows.SaveAsync(context, stored, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return stored!;
        }

        /// <inheritdoc />
        public async Task<string?> ReadSeenAsync(string userId, CredentialClientEnum client, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(userId)) throw new ArgumentNullException(nameof(userId));
            List<string> rows = await _Sql.QueryAsync("SELECT report_id FROM " + UpgradeReportViewsSchema.Table + " WHERE user_id = @user_id AND client = @client;", cmd =>
            {
                _Sql.Add(cmd, "@user_id", userId);
                _Sql.Add(cmd, "@client", client.ToString());
            }, reader => reader["report_id"].ToString()!, token).ConfigureAwait(false);
            return rows.Count == 0 ? null : rows[0];
        }

        /// <inheritdoc />
        public Task MarkSeenAsync(string tenantId, string userId, CredentialClientEnum client, string reportId, DateTime seenUtc, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(userId)) throw new ArgumentNullException(nameof(userId));
            if (String.IsNullOrEmpty(reportId)) throw new ArgumentNullException(nameof(reportId));
            return _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx,
                "INSERT INTO " + UpgradeReportViewsSchema.Table + " (user_id, client, tenant_id, report_id, seen_utc) VALUES (@user_id, @client, @tenant_id, @report_id, @seen_utc) "
                + "ON CONFLICT (user_id, client) DO UPDATE SET report_id = excluded.report_id, seen_utc = excluded.seen_utc;", cmd =>
                {
                    _Sql.Add(cmd, "@user_id", userId);
                    _Sql.Add(cmd, "@client", client.ToString());
                    _Sql.Add(cmd, "@tenant_id", tenantId);
                    _Sql.Add(cmd, "@report_id", reportId);
                    _Sql.AddDate(cmd, "@seen_utc", seenUtc);
                }, token), token);
        }
    }
}
