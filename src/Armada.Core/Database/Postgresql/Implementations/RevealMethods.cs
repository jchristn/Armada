namespace Armada.Core.Database.Postgresql.Implementations
{
    using System;

    /// <summary>
    /// PostgreSQL reveal record database operations. The SQL is shared (<see cref="RevealMethodsBase"/>). This class supplies the dialect.
    /// </summary>
    public class RevealMethods : RevealMethodsBase
    {
        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="driver">PostgreSQL driver.</param>
        /// <exception cref="ArgumentNullException">Thrown when the argument is null.</exception>
        public RevealMethods(PostgresqlDatabaseDriver driver) : base(new PostgresqlBlackBoxSqlDialect(driver))
        {
        }
    }
}
