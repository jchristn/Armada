namespace Armada.Core.Database.Postgresql.Implementations
{
    using System;

    /// <summary>
    /// PostgreSQL proposal database operations. The SQL is shared (<see cref="ProposalMethodsBase"/>). This class supplies the dialect.
    /// </summary>
    public class ProposalMethods : ProposalMethodsBase
    {
        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="driver">PostgreSQL driver.</param>
        /// <exception cref="ArgumentNullException">Thrown when the argument is null.</exception>
        public ProposalMethods(PostgresqlDatabaseDriver driver) : base(new PostgresqlBlackBoxSqlDialect(driver))
        {
        }
    }
}
