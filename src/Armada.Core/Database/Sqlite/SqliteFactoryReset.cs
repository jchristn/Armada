namespace Armada.Core.Database.Sqlite
{
    using System;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Security;
    using Microsoft.Data.Sqlite;
    using SyslogLogging;

    /// <summary>
    /// Turns a live SQLite database into a new one, as a first start would create it, while the Admiral keeps it open. The
    /// file is never deleted: a new database is built in a temporary folder and copied over the live one page by page with
    /// SQLite's online backup, under the live database's write gate, as a restore does. Connections that other components
    /// hold stay valid and see the new database.
    /// </summary>
    public static class SqliteFactoryReset
    {
        #region Public-Methods

        /// <summary>
        /// Replace every table of the live database with those of a new database at the current schema version.
        /// </summary>
        /// <param name="liveFilename">Path of the live database file.</param>
        /// <param name="secrets">The live driver's secret protector, for the schema steps that need one, or null.</param>
        /// <param name="logging">Logging module.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when liveFilename or logging is null or empty.</exception>
        /// <exception cref="FileNotFoundException">Thrown when the live database file does not exist.</exception>
        public static async Task ResetAsync(string liveFilename, ISecretProtector? secrets, LoggingModule logging, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(liveFilename)) throw new ArgumentNullException(nameof(liveFilename));
            if (logging == null) throw new ArgumentNullException(nameof(logging));
            if (!File.Exists(liveFilename)) throw new FileNotFoundException("The database file was not found.", liveFilename);

            string folder = Path.Combine(Path.GetTempPath(), "armada-reset-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            string freshConnection = "Data Source=" + Path.Combine(folder, "armada.db") + ";Pooling=False";
            try
            {
                using (SqliteDatabaseDriver fresh = new SqliteDatabaseDriver(freshConnection, logging) { Secrets = secrets })
                {
                    await fresh.InitializeAsync(token).ConfigureAwait(false);
                }

                string liveConnection = "Data Source=" + liveFilename;
                using (SqliteWriteLease lease = await SqliteWriteGate.ForConnectionString(liveConnection).EnterAsync(token).ConfigureAwait(false))
                using (SqliteConnection source = new SqliteConnection(freshConnection))
                using (SqliteConnection live = new SqliteProviderConnection(liveConnection))
                {
                    await source.OpenAsync(token).ConfigureAwait(false);
                    await live.OpenAsync(token).ConfigureAwait(false);
                    source.BackupDatabase(live);
                    using (SqliteCommand checkpoint = live.CreateCommand())
                    {
                        checkpoint.CommandText = "PRAGMA wal_checkpoint(TRUNCATE);";
                        await checkpoint.ExecuteNonQueryAsync(token).ConfigureAwait(false);
                    }
                }
            }
            finally
            {
                try { Directory.Delete(folder, true); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

        #endregion
    }
}
