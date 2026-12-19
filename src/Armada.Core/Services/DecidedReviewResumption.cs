namespace Armada.Core.Services
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Goes on with work whose review failed over findings that are decided now.
    /// </summary>
    internal sealed class DecidedReviewResumption : IReviewResumption
    {
        private const string _Header = "[DecidedReviewResumption] ";
        private readonly MissionServiceContext _Context;
        private readonly ConcurrentDictionary<string, string> _DecidedEarly = new ConcurrentDictionary<string, string>(StringComparer.Ordinal);
        private readonly SemaphoreSlim _Gate = new SemaphoreSlim(1, 1);

        internal DecidedReviewResumption(MissionServiceContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
        }

        /// <inheritdoc />
        public async Task<bool> ResumeAsync(string findingId, CancellationToken token = default)
        {
            await _Gate.WaitAsync(token).ConfigureAwait(false);
            try
            {
                return await ResumeCoreAsync(findingId, token).ConfigureAwait(false);
            }
            finally
            {
                _Gate.Release();
            }
        }

        /// <summary>
        /// Go on with a review whose finding was decided while its completion still ran. Call it when the completion ended.
        /// </summary>
        /// <param name="missionId">The mission that completed.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        internal async Task OnCompletionEndedAsync(string missionId, CancellationToken token)
        {
            if (_DecidedEarly.TryRemove(missionId, out string? findingId)) await ResumeAsync(findingId, token).ConfigureAwait(false);
        }

        private async Task<bool> ResumeCoreAsync(string findingId, CancellationToken token)
        {
            Finding? finding = await _Context.Database.Findings.ReadAsync(findingId, token).ConfigureAwait(false);
            if (finding == null || finding.SubjectKind != FindingSubjectKindEnum.Change || String.IsNullOrEmpty(finding.VoyageId) || String.IsNullOrEmpty(finding.AuthorMissionId)) return false;
            Voyage? voyage = await _Context.Database.Voyages.ReadAsync(finding.VoyageId, token).ConfigureAwait(false);
            if (voyage == null || voyage.Status == VoyageStatusEnum.Cancelled) return false;
            List<Mission> missions = await _Context.Database.Missions.EnumerateByVoyageAsync(finding.VoyageId, token).ConfigureAwait(false);

            // A dispute opens while the review that raised it is still completing. The rest of that completion fails the review
            // and the voyage, so a decision this fast waits for its end.
            Mission? completing = missions.FirstOrDefault(m => FindingContract.Reviews(DutyResolver.Of(m)) && _Context.CompletionRuns.IsInFlight(m.Id)
                && (m.Id == finding.AuthorMissionId || FindingContract.UpstreamIds(m, missions).Contains(finding.AuthorMissionId)));
            if (completing != null)
            {
                _DecidedEarly[completing.Id] = findingId;
                if (_Context.CompletionRuns.IsInFlight(completing.Id) || !_DecidedEarly.TryRemove(completing.Id, out string? _)) return false;
                missions = await _Context.Database.Missions.EnumerateByVoyageAsync(finding.VoyageId, token).ConfigureAwait(false);
            }

            Mission? review = missions.Where(m => m.Status == MissionStatusEnum.Failed && m.FailureKind == MissionFailureKindEnum.JudgeRejected && FindingContract.Reviews(DutyResolver.Of(m))
                && (m.Id == finding.AuthorMissionId || FindingContract.UpstreamIds(m, missions).Contains(finding.AuthorMissionId))).OrderByDescending(m => m.CreatedUtc).FirstOrDefault();
            if (review == null) return false;
            List<Finding> open = (await _Context.Findings.Contract.RaisedAboutSameWorkAsync(review, token).ConfigureAwait(false)).Where(f => f.Severity == HandoffFindingSeverityEnum.Blocking).ToList();
            if (open.Any(f => f.State == FindingStateEnum.Disputed)) return false;
            bool rework = open.Any(f => FindingStates.AwaitsAnswer(f.State));
            _Context.Logging.Info(_Header + "the disputes of review " + review.Id + " are decided: " + (rework ? "its work goes back to the builder" : "it runs again"));
            await _Context.MissionReviewService.ResumeAfterDecisionAsync(review, rework, token).ConfigureAwait(false);
            return true;
        }
    }
}
