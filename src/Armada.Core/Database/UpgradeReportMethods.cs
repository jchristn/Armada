namespace Armada.Core.Database
{
    using System;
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
    }
}
