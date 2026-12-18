namespace Armada.Core.Database.Postgresql.Implementations
{
    using System;

    /// <summary>
    /// PostgreSQL account notice database operations. The SQL is shared (<see cref="AccountNoticeMethodsBase"/>). This class supplies the dialect.
    /// </summary>
    public class AccountNoticeMethods : AccountNoticeMethodsBase
    {
        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="driver">PostgreSQL driver.</param>
        /// <exception cref="ArgumentNullException">Thrown when the argument is null.</exception>
        public AccountNoticeMethods(PostgresqlDatabaseDriver driver) : base(new PostgresqlBlackBoxSqlDialect(driver))
        {
        }
    }
}
