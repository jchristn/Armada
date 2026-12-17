namespace Armada.Core.Database.Postgresql.Implementations
{
    using System;

    /// <summary>
    /// PostgreSQL employee revision reads. The SQL is shared (<see cref="EmployeeRevisionMethodsBase"/>). This class supplies the
    /// dialect.
    /// </summary>
    public class EmployeeRevisionMethods : EmployeeRevisionMethodsBase
    {
        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="driver">PostgreSQL driver.</param>
        /// <exception cref="ArgumentNullException">Thrown when the argument is null.</exception>
        public EmployeeRevisionMethods(PostgresqlDatabaseDriver driver) : base(new PostgresqlBlackBoxSqlDialect(driver))
        {
        }
    }
}
