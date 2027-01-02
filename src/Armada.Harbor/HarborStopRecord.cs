namespace Armada.Harbor
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Text.Json;
    using Armada.Core.Harbor;
    using SyslogLogging;

    /// <summary>
    /// What a headless Harbor writes to its settings folder when it is told to stop: when, why, and which jobs were running.
    /// The next headless start reads the record once and removes it, so a record left after a crash cannot pass for a clean
    /// stop.
    /// </summary>
    public class HarborStopRecord
    {
        #region Public-Members

        /// <summary>
        /// The record's file name in the Harbor settings folder.
        /// </summary>
        public const string FileName = "last-stop.json";

        /// <summary>
        /// When Harbor was told to stop, UTC.
        /// </summary>
        public DateTime StoppedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// The signal that stopped it, for example SIGTERM.
        /// </summary>
        public string Reason { get; set; } = String.Empty;

        /// <summary>
        /// The jobs that were running, oldest first.
        /// </summary>
        public List<HarborStopJob> Jobs
        {
            get { return _Jobs; }
            set { _Jobs = value ?? new List<HarborStopJob>(); }
        }

        #endregion

        #region Private-Members

        private List<HarborStopJob> _Jobs = new List<HarborStopJob>();
        private const string _Header = "[HarborStopRecord] ";
        private static readonly JsonSerializerOptions _Options = new JsonSerializerOptions { WriteIndented = true };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Describe a stop.
        /// </summary>
        /// <param name="reason">The signal.</param>
        /// <param name="jobs">The running jobs, oldest first.</param>
        /// <param name="stoppedUtc">When Harbor was told to stop, UTC.</param>
        /// <returns>The record.</returns>
        /// <exception cref="ArgumentNullException">reason or jobs is null.</exception>
        public static HarborStopRecord Create(string reason, List<HarborJobInfo> jobs, DateTime stoppedUtc)
        {
            if (jobs == null) throw new ArgumentNullException(nameof(jobs));
            HarborStopRecord record = new HarborStopRecord { Reason = reason ?? throw new ArgumentNullException(nameof(reason)), StoppedUtc = stoppedUtc };
            foreach (HarborJobInfo job in jobs)
            {
                record.Jobs.Add(new HarborStopJob { JobId = job.JobId, Kind = job.Kind, MissionId = job.MissionId, Runtime = job.Runtime, StartedUtc = job.StartedUtc });
            }

            return record;
        }

        /// <summary>
        /// Write the record, replacing an earlier one. A failure is logged and does not hold up the stop.
        /// </summary>
        /// <param name="directory">The Harbor settings folder.</param>
        /// <param name="logging">Harbor log.</param>
        /// <returns>True when it was written.</returns>
        /// <exception cref="ArgumentNullException">directory or logging is null.</exception>
        public bool Save(string directory, LoggingModule logging)
        {
            if (directory == null) throw new ArgumentNullException(nameof(directory));
            if (logging == null) throw new ArgumentNullException(nameof(logging));
            string path = Path.Combine(directory, FileName);
            try
            {
                Directory.CreateDirectory(directory);
                string temp = path + ".tmp";
                File.WriteAllText(temp, JsonSerializer.Serialize(this, _Options));
                File.Move(temp, path, true);
                return true;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                logging.Warn(_Header + "could not write " + path + ": " + ex.Message);
                return false;
            }
        }

        /// <summary>
        /// Read the record of the last stop and remove it.
        /// </summary>
        /// <param name="directory">The Harbor settings folder.</param>
        /// <param name="logging">Harbor log.</param>
        /// <returns>The record, or null when there is none or it cannot be read.</returns>
        /// <exception cref="ArgumentNullException">directory or logging is null.</exception>
        public static HarborStopRecord? Take(string directory, LoggingModule logging)
        {
            if (directory == null) throw new ArgumentNullException(nameof(directory));
            if (logging == null) throw new ArgumentNullException(nameof(logging));
            string path = Path.Combine(directory, FileName);
            try
            {
                if (!File.Exists(path)) return null;
                string json = File.ReadAllText(path);
                File.Delete(path);
                return JsonSerializer.Deserialize<HarborStopRecord>(json);
            }
            catch (Exception ex) when (ex is IOException || ex is JsonException || ex is UnauthorizedAccessException)
            {
                logging.Warn(_Header + "could not read " + path + ": " + ex.Message);
                return null;
            }
        }

        #endregion
    }
}
