namespace Armada.Server
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Database.Sqlite;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using Armada.Server.Responses;
    using SyslogLogging;

    /// <summary>
    /// Factory reset of the Admiral (<c>POST /api/v1/server/reset</c>): a new SQLite database, and the docks, repos and logs
    /// directories deleted, with the settings file kept. It is refused on PostgreSQL, where Armada does not own the
    /// database, and while a captain works in a dock. It never reports a step it did not finish.
    /// </summary>
    public sealed class FactoryResetService
    {
        #region Private-Members

        private static readonly CaptainStateEnum[] _BusyStates = { CaptainStateEnum.Working, CaptainStateEnum.Stopping, CaptainStateEnum.Analyzing };
        private readonly string _Header = "[FactoryResetService] ";
        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;
        private readonly LoggingModule _Logging;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">The live database driver.</param>
        /// <param name="settings">Settings.</param>
        /// <param name="logging">Logging module.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public FactoryResetService(DatabaseDriver database, ArmadaSettings settings, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Reset the Admiral. The database goes first, then docks, repos and logs.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What was deleted.</returns>
        /// <exception cref="FactoryResetRefusedException">Thrown when the database is not SQLite (400), a captain works
        /// (409), or a step failed (500, with what was done before it).</exception>
        public async Task<ServerResetResult> ResetAsync(CancellationToken token = default)
        {
            if (_Settings.Database.Type != DatabaseTypeEnum.Sqlite)
            {
                throw new FactoryResetRefusedException(400, new FactoryResetErrorDetail { Code = FactoryResetErrorDetail.SqliteOnlyCode },
                    "Factory reset works on a SQLite database only, and nothing was deleted. On " + _Settings.Database.Type
                    + ", stop Armada, drop and create the database with its own tools, delete the docks and repos directories, then start Armada.");
            }

            int busy = 0;
            foreach (CaptainStateEnum state in _BusyStates)
                busy += (await _Database.Captains.EnumerateByStateAsync(state, token).ConfigureAwait(false)).Count;
            if (busy > 0)
            {
                throw new FactoryResetRefusedException(409, new FactoryResetErrorDetail { Code = FactoryResetErrorDetail.WorkRunningCode },
                    busy + " captain" + (busy == 1 ? " is" : "s are") + " working, and nothing was deleted. Stop all captains, then reset again.");
            }

            List<string> deleted = new List<string>();
            await StepAsync(deleted, "database", () => SqliteFactoryReset.ResetAsync(_Settings.Database.Filename, _Database.Secrets, _Logging, token)).ConfigureAwait(false);
            await StepAsync(deleted, "docks", () => DeleteDirectory(_Settings.DocksDirectory)).ConfigureAwait(false);
            await StepAsync(deleted, "repos", () => DeleteDirectory(_Settings.ReposDirectory)).ConfigureAwait(false);
            await StepAsync(deleted, "logs", () => DeleteDirectory(_Settings.LogDirectory)).ConfigureAwait(false);
            _Settings.InitializeDirectories();

            _Logging.Warn(_Header + "factory reset finished: " + String.Join(", ", deleted));
            return new ServerResetResult
            {
                Status = "reset_complete",
                Message = "Factory reset complete. Reset: " + String.Join(", ", deleted) + ". Settings file preserved. Restart Armada to create the default administrator again.",
                Deleted = deleted
            };
        }

        #endregion

        #region Private-Methods

        private async Task StepAsync(List<string> deleted, string name, Func<Task> step)
        {
            try
            {
                await step().ConfigureAwait(false);
                deleted.Add(name);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is Microsoft.Data.Sqlite.SqliteException)
            {
                _Logging.Warn(_Header + "factory reset stopped at " + name + ": " + e.Message);
                string done = deleted.Count == 0 ? "Nothing was deleted" : "Already reset: " + String.Join(", ", deleted);
                throw new FactoryResetRefusedException(500, new FactoryResetErrorDetail { Code = FactoryResetErrorDetail.IncompleteCode, Deleted = new List<string>(deleted), Failed = name },
                    "Factory reset stopped: " + name + " could not be reset (" + e.Message + "). " + done + ". Stop Armada, delete what is left by hand, then start Armada.", e);
            }
        }

        private static Task DeleteDirectory(string path)
        {
            if (Directory.Exists(path)) Directory.Delete(path, true);
            return Task.CompletedTask;
        }

        #endregion
    }
}
