namespace Armada.Core.Database.Sqlite.Implementations
{
    using System;

    /// <summary>
    /// SQLite one-time code database operations. The SQL is shared (<see cref="OneTimeCodeMethodsBase"/>). This class supplies the dialect.
    /// </summary>
    public class OneTimeCodeMethods : OneTimeCodeMethodsBase
    {
        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="driver">SQLite driver.</param>
        /// <exception cref="ArgumentNullException">Thrown when the argument is null.</exception>
        public OneTimeCodeMethods(SqliteDatabaseDriver driver) : base(new SqliteBlackBoxSqlDialect(driver))
        {
        }
    }
}
