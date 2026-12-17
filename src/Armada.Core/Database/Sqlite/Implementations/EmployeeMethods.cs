namespace Armada.Core.Database.Sqlite.Implementations
{
    using System;
    using System.Data.Common;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// SQLite employee persistence. The SQL is shared (<see cref="EmployeeMethodsBase"/>). This class supplies the dialect
    /// and the write lock.
    /// </summary>
    public class EmployeeMethods : EmployeeMethodsBase
    {
        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="driver">SQLite driver.</param>
        /// <exception cref="ArgumentNullException">Thrown when the argument is null.</exception>
        public EmployeeMethods(SqliteDatabaseDriver driver) : base(new SqliteBlackBoxSqlDialect(driver))
        {
        }

        /// <inheritdoc />
        protected override Task LockTenantAsync(DbConnection connection, DbTransaction transaction, string tenantId, CancellationToken token)
        {
            // The write gate and BEGIN IMMEDIATE already leave room for one writer.
            return Task.CompletedTask;
        }
    }
}
