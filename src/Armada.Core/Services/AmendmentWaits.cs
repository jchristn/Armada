namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using SyslogLogging;

    /// <summary>
    /// Ends the run of a builder that raised a blocking finding about the plan of its own slice, and starts it again when the
    /// finding is answered. Slices that have not started are held by <see cref="PlanAmendmentService"/>.
    /// Thread safety: safe to call from any thread.
    /// </summary>
    public sealed class AmendmentWaits
    {
        private const string _Header = "[AmendmentWaits] ";
        private const int _MaxSweep = 200;
        private readonly DatabaseDriver _Database;
        private readonly IMissionWaiting _Waiting;
        private readonly LoggingModule _Logging;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="waiting">Parks missions and starts them again.</param>
        /// <param name="logging">Logging.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public AmendmentWaits(DatabaseDriver database, IMissionWaiting waiting, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Waiting = waiting ?? throw new ArgumentNullException(nameof(waiting));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        /// <summary>
        /// Park the author of a finding beside the caller: the tool call that raised it returns first.
        /// </summary>
        /// <param name="finding">The finding.</param>
        /// <exception cref="ArgumentNullException">finding is null.</exception>
        public void Start(Finding finding)
        {
            ArgumentNullException.ThrowIfNull(finding);
            _ = Task.Run(async () =>
            {
                try { await ParkAsync(finding).ConfigureAwait(false); }
                catch (Exception ex) { _Logging.Warn(_Header + "could not park mission " + finding.AuthorMissionId + " on " + finding.Id + ": " + ex.Message); }
            });
        }

        /// <summary>
        /// End the run of the finding's author when the finding holds its slice.
        /// </summary>
        /// <param name="finding">The finding.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when the run was ended.</returns>
        /// <exception cref="ArgumentNullException">finding is null.</exception>
        public async Task<bool> ParkAsync(Finding finding, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(finding);
            if (finding.SubjectKind != FindingSubjectKindEnum.Plan || finding.Severity != HandoffFindingSeverityEnum.Blocking || String.IsNullOrEmpty(finding.AuthorMissionId) || String.IsNullOrEmpty(finding.VoyageId)) return false;
            List<Mission> missions = await _Database.Missions.EnumerateByVoyageAsync(finding.VoyageId, token).ConfigureAwait(false);
            Mission? author = missions.FirstOrDefault(m => m.Id == finding.AuthorMissionId);
            if (author?.ArchitectPlanIndex == null || DutyResolver.Of(author) != DutyEnum.Build || author.ArchitectSourceMissionId != finding.SubjectMissionId) return false;
            if (finding.SubjectSlice != null && !PlanAmendmentService.BuildsOn(author, missions).Contains(finding.SubjectSlice.Value)) return false;
            if (!await _Waiting.ParkAsync(author.Id, MissionStatusEnum.AwaitingAmendment, finding.Id, "the plan to be changed (" + finding.Id + ")", token).ConfigureAwait(false)) return false;
            await ResumeAsync(author.Id, finding.Id, token).ConfigureAwait(false);
            return true;
        }

        /// <summary>
        /// Start every mission again whose finding was answered.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many started.</returns>
        public async Task<int> SweepAsync(CancellationToken token = default)
        {
            int resumed = 0;
            foreach (MissionWait wait in (await _Database.MissionWaits.EnumerateAsync(_MaxSweep, token).ConfigureAwait(false)).Where(w => w.Status == MissionStatusEnum.AwaitingAmendment))
            {
                try
                {
                    if (await ResumeAsync(wait.MissionId, wait.ReferenceId, token).ConfigureAwait(false)) resumed++;
                }
                catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
                {
                    _Logging.Warn(_Header + "mission " + wait.MissionId + " still waits for " + wait.ReferenceId + ": " + ex.Message);
                }
            }

            return resumed;
        }

        private async Task<bool> ResumeAsync(string missionId, string? findingId, CancellationToken token)
        {
            Finding? finding = String.IsNullOrEmpty(findingId) ? null : await _Database.Findings.ReadAsync(findingId, token).ConfigureAwait(false);
            if (finding != null && finding.State != FindingStateEnum.Answered && finding.State != FindingStateEnum.Closed) return false;
            string note = "Your previous run ended while the plan was looked at again. Its committed work is on this branch; continue from it, and follow the task as it is written now.";
            if (finding != null)
                note += "\n- You raised (" + finding.Id + "): " + finding.Scenario + "\n  The answer: " + (finding.Disposition?.ToString() ?? finding.State.ToString()) + (finding.DispositionReason == null ? "." : ". " + finding.DispositionReason);
            return await _Waiting.ResumeAsync(missionId, MissionStatusEnum.AwaitingAmendment, note, token).ConfigureAwait(false);
        }
    }
}
