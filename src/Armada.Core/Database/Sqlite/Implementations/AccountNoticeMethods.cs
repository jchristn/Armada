namespace Armada.Core.Database.Sqlite.Implementations
{
    using System;

    /// <summary>
    /// SQLite account notice database operations. The SQL is shared (<see cref="AccountNoticeMethodsBase"/>). This class supplies the dialect.
    /// </summary>
    public class AccountNoticeMethods : AccountNoticeMethodsBase
    {
        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="driver">SQLite driver.</param>
        /// <exception cref="ArgumentNullException">Thrown when the argument is null.</exception>
        public AccountNoticeMethods(SqliteDatabaseDriver driver) : base(new SqliteBlackBoxSqlDialect(driver))
        {
        }
    }
}
