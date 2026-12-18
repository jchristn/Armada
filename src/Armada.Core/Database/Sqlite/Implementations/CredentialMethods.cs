namespace Armada.Core.Database.Sqlite.Implementations
{
    using System;

    /// <summary>
    /// SQLite credential database operations. The SQL is shared (<see cref="CredentialMethodsBase"/>). This class supplies the dialect.
    /// </summary>
    public class CredentialMethods : CredentialMethodsBase
    {
        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="driver">SQLite driver.</param>
        /// <exception cref="ArgumentNullException">Thrown when the argument is null.</exception>
        public CredentialMethods(SqliteDatabaseDriver driver) : base(new SqliteBlackBoxSqlDialect(driver))
        {
        }
    }
}
