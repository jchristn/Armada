namespace Armada.Core.Database.Sqlite.Implementations
{
    using System;

    /// <summary>
    /// SQLite employee revision reads. The SQL is shared (<see cref="EmployeeRevisionMethodsBase"/>). This class supplies the
    /// dialect.
    /// </summary>
    public class EmployeeRevisionMethods : EmployeeRevisionMethodsBase
    {
        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="driver">SQLite driver.</param>
        /// <exception cref="ArgumentNullException">Thrown when the argument is null.</exception>
        public EmployeeRevisionMethods(SqliteDatabaseDriver driver) : base(new SqliteBlackBoxSqlDialect(driver))
        {
        }
    }
}
