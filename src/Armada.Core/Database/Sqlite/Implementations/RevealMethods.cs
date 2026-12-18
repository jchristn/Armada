namespace Armada.Core.Database.Sqlite.Implementations
{
    using System;

    /// <summary>
    /// SQLite reveal record database operations. The SQL is shared (<see cref="RevealMethodsBase"/>). This class supplies the dialect.
    /// </summary>
    public class RevealMethods : RevealMethodsBase
    {
        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="driver">SQLite driver.</param>
        /// <exception cref="ArgumentNullException">Thrown when the argument is null.</exception>
        public RevealMethods(SqliteDatabaseDriver driver) : base(new SqliteBlackBoxSqlDialect(driver))
        {
        }
    }
}
