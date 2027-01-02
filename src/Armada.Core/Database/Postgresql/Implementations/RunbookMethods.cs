namespace Armada.Core.Database.Postgresql.Implementations
{
    using System;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// PostgreSQL runbook reads. The SQL is shared (<see cref="RunbookMethodsBase"/>). This class supplies the dialect.
    /// </summary>
    public class RunbookMethods : RunbookMethodsBase
    {
        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="driver">PostgreSQL database driver.</param>
        /// <param name="settings">Database settings.</param>
        /// <param name="logging">Logging module.</param>
        /// <exception cref="ArgumentNullException">Thrown when any argument is null.</exception>
        public RunbookMethods(PostgresqlDatabaseDriver driver, DatabaseSettings settings, LoggingModule logging) : base(new PostgresqlBlackBoxSqlDialect(driver))
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            if (logging == null) throw new ArgumentNullException(nameof(logging));
        }
    }
}
