namespace Armada.Core.Services
{
    using System;
    using System.Collections.Concurrent;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using SyslogLogging;

    /// <summary>
    /// Owns the durable row of each job delegated to a Harbor. The row is the proof that the Admiral owns the job, so the
    /// writes that prove something (the launch, the stop intent, and the exit) let their errors reach the caller: a launch
    /// whose row cannot be stored is not sent, and an exit whose end cannot be stored is not acknowledged. A refused launch
    /// and a lost job are recorded best-effort: a later link settles a row they leave open. Thread safe.
    /// </summary>
    public class HarborJobRecordService
    {
        #region Public-Members

        /// <summary>
        /// How many times an exit is written before the error reaches the caller. At least 1.
        /// </summary>
        public const int ExitAttempts = 3;

        /// <summary>
        /// How long all attempts to write one exit may take together, and how long a stop waits for its intent to be stored. Must
        /// stay below the time after which a silent link counts as dead. Positive; default 10 seconds.
        /// </summary>
        public TimeSpan ExitDeadline
        {
            get { return _ExitDeadline; }
            set { _ExitDeadline = value > TimeSpan.Zero ? value : throw new ArgumentOutOfRangeException(nameof(ExitDeadline)); }
        }

        /// <summary>
        /// Wait after the first failed attempt to write an exit; the wait after the second is four times as long. Not negative;
        /// default 250 milliseconds.
        /// </summary>
        public TimeSpan ExitRetryDelay
        {
            get { return _ExitRetryDelay; }
            set { _ExitRetryDelay = value >= TimeSpan.Zero ? value : throw new ArgumentOutOfRangeException(nameof(ExitRetryDelay)); }
        }

        #endregion

        #region Private-Members

        private readonly string _Header = "[HarborJobRecordService] ";
        private readonly DatabaseDriver _Database;
        private readonly LoggingModule _Logging;
        private readonly Func<DateTime> _Clock;
        private readonly ConcurrentDictionary<string, DateTime> _FirstOutput = new ConcurrentDictionary<string, DateTime>(StringComparer.Ordinal);
        private readonly ConcurrentDictionary<string, bool> _StopRequested = new ConcurrentDictionary<string, bool>(StringComparer.Ordinal);
        private TimeSpan _ExitDeadline = TimeSpan.FromSeconds(10);
        private TimeSpan _ExitRetryDelay = TimeSpan.FromMilliseconds(250);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="logging">Logging module.</param>
        /// <param name="clock">UTC clock; defaults to <see cref="DateTime.UtcNow"/>.</param>
        /// <exception cref="ArgumentNullException">Thrown when the database or logging is null.</exception>
        public HarborJobRecordService(DatabaseDriver database, LoggingModule logging, Func<DateTime>? clock = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Clock = clock ?? (() => DateTime.UtcNow);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Store the row of a launch. Call it before the launch is sent; when it throws, the launch must not be sent.
        /// </summary>
        /// <param name="harborId">Harbor identifier.</param>
        /// <param name="tenantId">Tenant of the Harbor's link, when known.</param>
        /// <param name="request">The launch request.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The stored row.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the Harbor, the request or its job id is missing.</exception>
        public async Task<HarborJobRecord> StoreLaunchAsync(string harborId, string? tenantId, HarborLaunchRequest request, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(harborId)) throw new ArgumentNullException(nameof(harborId));
            if (request == null || String.IsNullOrWhiteSpace(request.JobId)) throw new ArgumentNullException(nameof(request));
            DateTime now = _Clock();
            return await _Database.HarborJobs.CreateAsync(new HarborJobRecord
            {
                JobId = request.JobId,
                HarborId = harborId,
                TenantId = tenantId,
                Kind = request.JobKindType,
                Runtime = request.Runtime ?? String.Empty,
                Model = String.IsNullOrWhiteSpace(request.Model) ? null : request.Model,
                MissionId = request.MissionId,
                CaptainId = request.CaptainId,
                EmployeeId = request.EmployeeId,
                RevisionId = request.RevisionId,
                ExecutiveId = request.ExecutiveId,
                LineageId = request.LineageId,
                LaunchedUtc = now,
                Outcome = HarborJobOutcomeEnum.Running,
                CreatedUtc = now,
                LastUpdateUtc = now
            }, token).ConfigureAwait(false);
        }

        /// <summary>Check durable job ownership before accepting a lifecycle event after in-memory restoration.</summary>
        /// <param name="harborId">Authenticated sending Harbor.</param>
        /// <param name="jobId">Referenced job.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True only for an existing record owned by this Harbor.</returns>
        public async Task<bool> IsOwnedByHarborAsync(string harborId, string jobId, CancellationToken token = default)
        {
            HarborJobRecord? record = await _Database.HarborJobs.ReadByJobIdAsync(jobId, token).ConfigureAwait(false);
            return record != null && String.Equals(record.HarborId, harborId, StringComparison.Ordinal);
        }

        /// <summary>
        /// Note a job's output. Only the first is kept, in memory, and written when the job ends.
        /// </summary>
        /// <param name="jobId">Job identifier.</param>
        public void NoteOutput(string jobId)
        {
            if (String.IsNullOrWhiteSpace(jobId)) return;
            _FirstOutput.TryAdd(jobId, _Clock());
        }

        /// <summary>
        /// Store that the Admiral asked a Harbor to stop a job, so its exit counts as stopped rather than failed. The intent is
        /// also noted in memory first, so the exit counts as stopped even when this throws.
        /// </summary>
        /// <param name="jobId">Job identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <exception cref="TimeoutException">Thrown when the database did not answer within <see cref="ExitDeadline"/>.</exception>
        public async Task StoreStopIntentAsync(string jobId, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(jobId)) return;
            _StopRequested[jobId] = true;
            using CancellationTokenSource deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
            deadline.CancelAfter(_ExitDeadline);
            CancellationToken limit = deadline.Token;
            try
            {
                await RunWithinAsync(() => WriteStopIntentAsync(jobId, limit), limit).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (!token.IsCancellationRequested)
            {
                throw new TimeoutException("The intent to stop job " + jobId + " could not be stored within " + _ExitDeadline.TotalSeconds + " seconds.");
            }
        }

        /// <summary>
        /// Store that a job's process exited, with up to <see cref="ExitAttempts"/> tries within <see cref="ExitDeadline"/>. An
        /// exit always wins over an earlier "lost" verdict, and a job without a row gets one. The caller must have checked that
        /// the job belongs to the Harbor.
        /// </summary>
        /// <param name="harborId">Harbor that ran the job.</param>
        /// <param name="tenantId">Tenant of the Harbor's link, when known; used only for a job without a row.</param>
        /// <param name="exited">The exit message.</param>
        /// <param name="token">Cancellation token.</param>
        /// <exception cref="ArgumentNullException">Thrown when the Harbor, the message or its job id is missing.</exception>
        /// <exception cref="TimeoutException">Thrown when the database did not answer within <see cref="ExitDeadline"/>.</exception>
        public async Task StoreExitAsync(string harborId, string? tenantId, HarborExited exited, CancellationToken token = default)
        {
            await WriteExitWithTriesAsync(harborId, tenantId, exited, ExitAttempts, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Store that a job's process exited, with one try: for a caller that repeats the write itself.
        /// </summary>
        /// <param name="harborId">Harbor that ran the job.</param>
        /// <param name="tenantId">Tenant of the Harbor's link, when known; used only for a job without a row.</param>
        /// <param name="exited">The exit message.</param>
        /// <param name="token">Cancellation token.</param>
        /// <exception cref="ArgumentNullException">Thrown when the Harbor, the message or its job id is missing.</exception>
        /// <exception cref="TimeoutException">Thrown when the database did not answer within <see cref="ExitDeadline"/>.</exception>
        public async Task StoreExitOnceAsync(string harborId, string? tenantId, HarborExited exited, CancellationToken token = default)
        {
            await WriteExitWithTriesAsync(harborId, tenantId, exited, 1, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Record that a job was lost: its Harbor stopped listing it and its exit never arrived, so the Admiral gave up on
        /// it. A job already ended keeps its outcome; an exit reported later still wins. Best-effort.
        /// </summary>
        /// <param name="jobId">Job identifier.</param>
        /// <param name="token">Cancellation token.</param>
        public async Task RecordLostAsync(string jobId, CancellationToken token = default)
        {
            await RecordEndWithoutExitAsync(jobId, HarborJobOutcomeEnum.Lost, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Record that a job never started: the launch could not be sent, or the Harbor reported an error for it. Best-effort.
        /// </summary>
        /// <param name="jobId">Job identifier.</param>
        /// <param name="token">Cancellation token.</param>
        public async Task RecordLaunchFailedAsync(string jobId, CancellationToken token = default)
        {
            await RecordEndWithoutExitAsync(jobId, HarborJobOutcomeEnum.Failed, token).ConfigureAwait(false);
        }

        #endregion

        #region Private-Methods

        // Runs a write on another thread and stops waiting for it when the token is cancelled. A provider may not watch its token
        // while it waits for a lock, and SQLite blocks the thread that calls it while another process holds the file's write lock.
        // A write given up this way sees the cancelled token at its next step, so it rolls back instead of committing late.
        private static Task RunWithinAsync(Func<Task> write, CancellationToken token)
        {
            return Task.Run(write, token).WaitAsync(token);
        }

        private async Task WriteStopIntentAsync(string jobId, CancellationToken token)
        {
            HarborJobRecord? record = await _Database.HarborJobs.ReadByJobIdAsync(jobId, token).ConfigureAwait(false);
            if (record == null || record.EndedUtc.HasValue) return;
            record.StopRequested = true;
            await _Database.HarborJobs.UpdateAsync(record, token).ConfigureAwait(false);
        }

        private async Task WriteExitWithTriesAsync(string harborId, string? tenantId, HarborExited exited, int attempts, CancellationToken token)
        {
            if (String.IsNullOrWhiteSpace(harborId)) throw new ArgumentNullException(nameof(harborId));
            if (exited == null || String.IsNullOrWhiteSpace(exited.JobId)) throw new ArgumentNullException(nameof(exited));
            DateTime endedUtc = _Clock();
            using CancellationTokenSource deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
            deadline.CancelAfter(_ExitDeadline);
            CancellationToken limit = deadline.Token;
            TimeSpan wait = _ExitRetryDelay;
            Exception? last = null;
            for (int attempt = 1; ; attempt++)
            {
                try
                {
                    await RunWithinAsync(() => WriteExitAsync(harborId, tenantId, exited, endedUtc, limit), limit).ConfigureAwait(false);
                    _StopRequested.TryRemove(exited.JobId, out bool _);
                    _FirstOutput.TryRemove(exited.JobId, out DateTime _);
                    return;
                }
                catch (OperationCanceledException) when (deadline.IsCancellationRequested && !token.IsCancellationRequested)
                {
                    throw new TimeoutException("The exit of job " + exited.JobId + " could not be stored within " + _ExitDeadline.TotalSeconds + " seconds.", last);
                }
                catch (Exception e) when (!(e is OperationCanceledException) && attempt < attempts)
                {
                    last = e;
                    _Logging.Warn(_Header + "attempt " + attempt + " of " + attempts + " to store the exit of job " + exited.JobId + " failed: " + e.Message);
                }

                try
                {
                    await Task.Delay(wait, limit).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (!token.IsCancellationRequested)
                {
                    throw new TimeoutException("The exit of job " + exited.JobId + " could not be stored within " + _ExitDeadline.TotalSeconds + " seconds.", last);
                }

                wait = wait * 4;
            }
        }

        private async Task WriteExitAsync(string harborId, string? tenantId, HarborExited exited, DateTime endedUtc, CancellationToken token)
        {
            HarborJobRecord? record = await _Database.HarborJobs.ReadByJobIdAsync(exited.JobId, token).ConfigureAwait(false);
            bool missing = record == null;
            if (record == null)
            {
                DateTime launchedUtc = exited.DurationMs.HasValue && exited.DurationMs.Value > 0 ? endedUtc.AddMilliseconds(-exited.DurationMs.Value) : endedUtc;
                record = new HarborJobRecord { JobId = exited.JobId, HarborId = harborId, TenantId = tenantId, LaunchedUtc = launchedUtc, CreatedUtc = endedUtc, LastUpdateUtc = endedUtc };
            }

            record.EndedUtc = endedUtc;
            record.ExitCode = exited.ExitCode;
            record.StopRequested = record.StopRequested || _StopRequested.ContainsKey(exited.JobId);
            if (_FirstOutput.TryGetValue(exited.JobId, out DateTime firstOutput) && !record.FirstOutputUtc.HasValue) record.FirstOutputUtc = firstOutput;
            record.DurationMs = exited.DurationMs ?? (long)(endedUtc - record.LaunchedUtc).TotalMilliseconds;
            record.TimeToFirstOutputMs = exited.TimeToFirstTokenMs
                ?? (record.FirstOutputUtc.HasValue ? (long?)(long)(record.FirstOutputUtc.Value - record.LaunchedUtc).TotalMilliseconds : null);
            if (exited.ExitCode == 0) record.Outcome = HarborJobOutcomeEnum.Succeeded;
            else if (record.StopRequested) record.Outcome = HarborJobOutcomeEnum.Stopped;
            else record.Outcome = HarborJobOutcomeEnum.Failed;

            if (missing)
            {
                await _Database.HarborJobs.CreateAsync(record, token).ConfigureAwait(false);
                _Logging.Warn(_Header + "job " + exited.JobId + " of harbor " + harborId + " had no row; stored one with its exit");
            }
            else
            {
                await _Database.HarborJobs.UpdateAsync(record, token).ConfigureAwait(false);
            }
        }

        private async Task RecordEndWithoutExitAsync(string jobId, HarborJobOutcomeEnum outcome, CancellationToken token)
        {
            if (String.IsNullOrWhiteSpace(jobId)) return;
            DateTime now = _Clock();
            _StopRequested.TryRemove(jobId, out bool _);
            _FirstOutput.TryRemove(jobId, out DateTime _);
            try
            {
                HarborJobRecord? record = await _Database.HarborJobs.ReadByJobIdAsync(jobId, token).ConfigureAwait(false);
                if (record == null || record.EndedUtc.HasValue) return;
                record.EndedUtc = now;
                record.DurationMs = (long)(now - record.LaunchedUtc).TotalMilliseconds;
                record.Outcome = outcome;
                await _Database.HarborJobs.UpdateAsync(record, token).ConfigureAwait(false);
            }
            catch (Exception e) when (!(e is OperationCanceledException))
            {
                _Logging.Warn(_Header + "could not record job " + jobId + " as " + outcome + ": " + e.Message);
            }
        }

        #endregion
    }
}
