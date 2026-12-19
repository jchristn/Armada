namespace Armada.Core.Services
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using SyslogLogging;

    /// <summary>
    /// Which jobs running on a Harbor do work that a freeze holds, so the Harbor can show them as held (AG-7.28). Looked up
    /// on each heartbeat and told with the next one. Thread safe.
    /// </summary>
    public sealed class HarborHeldJobs
    {
        private const string _Header = "[HarborHeldJobs] ";
        private readonly DatabaseDriver _Database;
        private readonly LoggingModule _Logging;
        private readonly FreezeGate _Gate;
        private readonly ConcurrentDictionary<string, HarborJobInfo> _Work = new ConcurrentDictionary<string, HarborJobInfo>(StringComparer.Ordinal);
        private readonly ConcurrentDictionary<string, List<string>> _Held = new ConcurrentDictionary<string, List<string>>(StringComparer.Ordinal);
        private readonly ConcurrentDictionary<string, bool> _AllHeld = new ConcurrentDictionary<string, bool>(StringComparer.Ordinal);

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="logging">Logging.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public HarborHeldJobs(DatabaseDriver database, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Gate = new FreezeGate(database);
        }

        /// <summary>
        /// Remember whose work a job does.
        /// </summary>
        /// <param name="request">The launch.</param>
        /// <exception cref="ArgumentNullException">request is null.</exception>
        public void OnLaunch(HarborLaunchRequest request)
        {
            HarborJobInfo job = HarborJobInfo.FromLaunch(request, DateTime.UtcNow);
            _Work[job.JobId] = job;
        }

        /// <summary>
        /// Forget a job that ended.
        /// </summary>
        /// <param name="jobId">Job.</param>
        public void Forget(string jobId)
        {
            if (!String.IsNullOrEmpty(jobId)) _Work.TryRemove(jobId, out HarborJobInfo? _);
        }

        /// <summary>
        /// The held jobs as of the last lookup.
        /// </summary>
        /// <param name="harborId">Harbor.</param>
        /// <returns>The job ids, or null before the first lookup.</returns>
        public List<string>? Current(string harborId)
        {
            return _Held.TryGetValue(harborId, out List<string>? held) ? held : null;
        }

        /// <summary>
        /// Whether a freeze of its tenant or the server held everything as of the last lookup (AG-9.19), also when nothing runs.
        /// </summary>
        /// <param name="harborId">Harbor.</param>
        /// <returns>The answer, or null before the first lookup.</returns>
        public bool? AllHeld(string harborId)
        {
            return _AllHeld.TryGetValue(harborId, out bool held) ? held : null;
        }

        /// <summary>
        /// Look up which of a Harbor's jobs are held. A lookup that fails keeps the last answer.
        /// </summary>
        /// <param name="harborId">Harbor.</param>
        /// <param name="jobIds">The jobs it runs.</param>
        /// <param name="harborTenantId">The Harbor's tenant, or null when it has none.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">jobIds is null.</exception>
        public async Task RefreshAsync(string harborId, IReadOnlyCollection<string> jobIds, string? harborTenantId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(jobIds);
            List<string> held = new List<string>();
            try
            {
                foreach (string jobId in jobIds)
                {
                    HarborJobInfo? job = await WorkAsync(jobId, token).ConfigureAwait(false);
                    if (job == null || (job.EmployeeId == null && job.LineageId == null)) continue;
                    string? tenantId = (job.LineageId == null ? null : await _Database.Lineages.ReadAsync(job.LineageId, token).ConfigureAwait(false))?.TenantId
                        ?? (job.EmployeeId == null ? null : await _Database.Employees.ReadAsync(job.EmployeeId, token).ConfigureAwait(false))?.TenantId;
                    if (await _Gate.FindHoldAsync(tenantId ?? Constants.DefaultTenantId, job.EmployeeId, job.LineageId, token).ConfigureAwait(false) != null) held.Add(jobId);
                }
                _AllHeld[harborId] = await _Gate.FindHoldAsync(harborTenantId ?? Constants.DefaultTenantId, null, null, token).ConfigureAwait(false) != null;
                _Held[harborId] = held;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _Logging.Warn(_Header + "could not look up the held jobs of " + harborId + ": " + ex.Message);
            }
        }

        // A mission that an earlier Admiral process launched is found through its job record.
        private async Task<HarborJobInfo?> WorkAsync(string jobId, CancellationToken token)
        {
            if (_Work.TryGetValue(jobId, out HarborJobInfo? known)) return known;
            string? missionId = (await _Database.HarborJobs.ReadByJobIdAsync(jobId, token).ConfigureAwait(false))?.MissionId;
            Mission? mission = missionId == null ? null : await _Database.Missions.ReadAsync(missionId, token).ConfigureAwait(false);
            if (mission == null) return null;
            return _Work[jobId] = new HarborJobInfo { JobId = jobId, MissionId = mission.Id, EmployeeId = mission.EmployeeId, LineageId = mission.LineageId };
        }
    }
}
