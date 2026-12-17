namespace Armada.Core.Database.Postgresql.Implementations
{
    using System;
    using System.Data.Common;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// PostgreSQL employee persistence. The SQL is shared (<see cref="EmployeeMethodsBase"/>). This class supplies the dialect
    /// and the write lock.
    /// </summary>
    public class EmployeeMethods : EmployeeMethodsBase
    {
        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="driver">PostgreSQL driver.</param>
        /// <exception cref="ArgumentNullException">Thrown when the argument is null.</exception>
        public EmployeeMethods(PostgresqlDatabaseDriver driver) : base(new PostgresqlBlackBoxSqlDialect(driver))
        {
        }

        /// <inheritdoc />
        protected override async Task LockTenantAsync(DbConnection connection, DbTransaction transaction, string tenantId, CancellationToken token)
        {
            using (DbCommand command = connection.CreateCommand())
            {
                command.Transaction = transaction;
                command.CommandText = "SELECT pg_advisory_xact_lock(hashtextextended(@key, 0));";
                DbParameter key = command.CreateParameter();
                key.ParameterName = "@key";
                key.Value = "armada.employees." + tenantId;
                command.Parameters.Add(key);
                await command.ExecuteNonQueryAsync(token).ConfigureAwait(false);
            }
        }
    }
}
