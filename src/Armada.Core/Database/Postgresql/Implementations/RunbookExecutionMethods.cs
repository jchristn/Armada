namespace Armada.Core.Database.Postgresql.Implementations
{
    using System;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// PostgreSQL runbook execution persistence. The SQL is shared (<see cref="RunbookExecutionMethodsBase"/>). This class supplies the dialect.
    /// </summary>
    public class RunbookExecutionMethods : RunbookExecutionMethodsBase
    {
        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="driver">PostgreSQL database driver.</param>
        /// <param name="settings">Database settings.</param>
        /// <param name="logging">Logging module.</param>
        /// <exception cref="ArgumentNullException">Thrown when any argument is null.</exception>
        public RunbookExecutionMethods(PostgresqlDatabaseDriver driver, DatabaseSettings settings, LoggingModule logging) : base(new PostgresqlBlackBoxSqlDialect(driver))
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            if (logging == null) throw new ArgumentNullException(nameof(logging));
        }
    }
}
