namespace Test.Shared.Infrastructure
{
    using System.Collections.Concurrent;
    using System.Linq;
    using Armada.Core.Database.Sqlite;
    using SyslogLogging;

    /// <summary>
    /// A SQLite driver whose vessel and employee tables count their calls, for tests that guard a page against one read for
    /// each row.
    /// </summary>
    public class CallCountingSqliteDriver : SqliteDatabaseDriver
    {
        /// <summary>
        /// Calls by "Interface.Method".
        /// </summary>
        public ConcurrentDictionary<string, int> Calls { get; } = new ConcurrentDictionary<string, int>();

        /// <summary>
        /// Instantiate over a database file that already has its schema.
        /// </summary>
        /// <param name="connectionString">Connection string.</param>
        /// <param name="logging">Logging module.</param>
        public CallCountingSqliteDriver(string connectionString, LoggingModule logging) : base(connectionString, logging)
        {
            Vessels = CallCountProxy.Wrap(Vessels, Calls);
            Employees = CallCountProxy.Wrap(Employees, Calls);
        }

        /// <summary>
        /// Calls to the vessel and employee tables since the last <see cref="Reset"/>.
        /// </summary>
        public int Total
        {
            get { return Calls.Values.Sum(); }
        }

        /// <summary>
        /// Forget the counts.
        /// </summary>
        public void Reset()
        {
            Calls.Clear();
        }
    }
}
