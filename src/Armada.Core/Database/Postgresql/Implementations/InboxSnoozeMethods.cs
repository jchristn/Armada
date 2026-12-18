namespace Armada.Core.Database.Postgresql.Implementations
{
    using System;

    /// <summary>
    /// PostgreSQL inbox snooze database operations. The SQL is shared (<see cref="InboxSnoozeMethodsBase"/>). This class supplies the dialect.
    /// </summary>
    public class InboxSnoozeMethods : InboxSnoozeMethodsBase
    {
        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="driver">PostgreSQL driver.</param>
        /// <exception cref="ArgumentNullException">Thrown when the argument is null.</exception>
        public InboxSnoozeMethods(PostgresqlDatabaseDriver driver) : base(new PostgresqlBlackBoxSqlDialect(driver))
        {
        }
    }
}
