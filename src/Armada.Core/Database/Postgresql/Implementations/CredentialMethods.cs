namespace Armada.Core.Database.Postgresql.Implementations
{
    using System;

    /// <summary>
    /// PostgreSQL credential database operations. The SQL is shared (<see cref="CredentialMethodsBase"/>). This class supplies the dialect.
    /// </summary>
    public class CredentialMethods : CredentialMethodsBase
    {
        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="driver">PostgreSQL driver.</param>
        /// <exception cref="ArgumentNullException">Thrown when the argument is null.</exception>
        public CredentialMethods(PostgresqlDatabaseDriver driver) : base(new PostgresqlBlackBoxSqlDialect(driver))
        {
        }
    }
}
