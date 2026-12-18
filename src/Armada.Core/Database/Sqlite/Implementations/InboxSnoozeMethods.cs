namespace Armada.Core.Database.Sqlite.Implementations
{
    using System;

    /// <summary>
    /// SQLite inbox snooze database operations. The SQL is shared (<see cref="InboxSnoozeMethodsBase"/>). This class supplies the dialect.
    /// </summary>
    public class InboxSnoozeMethods : InboxSnoozeMethodsBase
    {
        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="driver">SQLite driver.</param>
        /// <exception cref="ArgumentNullException">Thrown when the argument is null.</exception>
        public InboxSnoozeMethods(SqliteDatabaseDriver driver) : base(new SqliteBlackBoxSqlDialect(driver))
        {
        }
    }
}
