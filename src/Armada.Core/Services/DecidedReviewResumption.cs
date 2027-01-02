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
    /// The one owner of a review whose blocking findings are in dispute: the review waits (AwaitingAnswer) instead of failing,
    /// and goes on when the findings are decided: upheld sends the work back to its builder, overruled runs the review again.
    /// </summary>
    internal sealed class DecidedReviewResumption : IReviewResumption
    {
        private const string _Header = "[DecidedReviewResumption] ";
        private readonly MissionService _Service;
        private readonly MissionServiceContext _Context;
        // Decided finding to the mission whose completion still runs.
        private readonly ConcurrentDictionary<string, string> _DecidedEarly = new ConcurrentDictionary<string, string>(StringComparer.Ordinal);
        private readonly SemaphoreSlim _Gate = new SemaphoreSlim(1, 1);
        private readonly RecoveryStateStore _Unfinished;

        internal DecidedReviewResumption(MissionService service, MissionServiceContext context)
        {
            _Service = service ?? throw new ArgumentNullException(nameof(service));
            _Context = context ?? throw new ArgumentNullException(nameof(context));
            _Unfinished = new RecoveryStateStore(context.Database, context.Logging);
        }

        /// <summary>
        /// Let a finished review wait for the decision of its disputes instead of failing, when a blocking finding about its work
        /// is in dispute. It holds no captain, and the voyage stays open.
        /// </summary>
        /// <param name="review">The review, WorkProduced, whose verdict blocks.</param>
        /// <param name="captainId">The captain that ran it, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it waits now.</returns>
        internal async Task<bool> HoldAsync(Mission review, string? captainId, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(review);
            if (review.Status != MissionStatusEnum.WorkProduced || String.IsNullOrEmpty(review.VoyageId) || !FindingContract.Reviews(DutyResolver.Of(review))) return false;
            List<Finding> blocking = (await _Context.Findings.Contract.RaisedAboutSameWorkAsync(review, token).ConfigureAwait(false)).Where(f => f.Severity == HandoffFindingSeverityEnum.Blocking).ToList();
            Finding? disputed = blocking.Where(f => f.State == FindingStateEnum.Disputed).OrderBy(f => f.Id, StringComparer.Ordinal).FirstOrDefault();
            if (disputed == null) return false;

            // The completion gives the dock back as it would for a failed stage; the next run builds its own from the branch.
            DateTime now = DateTime.UtcNow;
            MissionWait wait = new MissionWait { MissionId = review.Id, TenantId = review.TenantId, Status = MissionStatusEnum.AwaitingAnswer, ReferenceId = disputed.Id, CaptainId = captainId, SinceUtc = now, DockReclaimedUtc = now };
            await _Context.Database.MissionWaits.SetAsync(wait, token).ConfigureAwait(false);
            review.FailureReason = null;
            review.FailureKind = null;
            review.CaptainId = null;
            review.ProcessId = null;
            if (!await _Service.Transitions.TryTransitionAsync(review, new[] { MissionStatusEnum.WorkProduced }, MissionStatusEnum.AwaitingAnswer, null, token).ConfigureAwait(false))
            {
                await _Context.Database.MissionWaits.DeleteAsync(review.Id, token).ConfigureAwait(false);
                return false;
            }

            _Context.Logging.Info(_Header + "review " + review.Id + " waits for the decision of the dispute over " + disputed.Id
                + (blocking.Count(f => f.State == FindingStateEnum.Disputed) > 1 ? " and the others of its review" : ""));
            return true;
        }

        /// <inheritdoc />
        public async Task<bool> ResumeAsync(string findingId, CancellationToken token = default)
        {
            await _Gate.WaitAsync(token).ConfigureAwait(false);
            bool? resumed = false;
            try
            {
                resumed = await ResumeCoreAsync(findingId, token).ConfigureAwait(false);
                return resumed == true;
            }
            finally
            {
                // Only now: until the work went on, the decision is still to be carried out.
                if (resumed != null) _DecidedEarly.TryRemove(findingId, out string? _);
                _Gate.Release();
            }
        }

        /// <inheritdoc />
        public bool IsDeferred(string findingId)
        {
            return _DecidedEarly.ContainsKey(findingId);
        }

        /// <summary>
        /// Go on with a review whose finding was decided while its completion still ran. Call it when the completion ended.
        /// </summary>
        /// <param name="missionId">The mission that completed.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        internal async Task OnCompletionEndedAsync(string missionId, CancellationToken token)
        {
            foreach (string findingId in _DecidedEarly.Where(d => d.Value == missionId).Select(d => d.Key).ToList())
            {
                await ResumeAsync(findingId, token).ConfigureAwait(false);
                // A mark left behind would start a later attempt of the review again over this old decision.
                if (!IsDeferred(findingId)) await _Unfinished.DeleteAsync(RecoveryStateKinds.DecidedReview, findingId, CancellationToken.None).ConfigureAwait(false);
            }
        }

        // Null when it has to wait for the end of a completion.
        private async Task<bool?> ResumeCoreAsync(string findingId, CancellationToken token)
        {
            Finding? finding = await _Context.Database.Findings.ReadAsync(findingId, token).ConfigureAwait(false);
            if (finding == null || finding.SubjectKind != FindingSubjectKindEnum.Change || String.IsNullOrEmpty(finding.VoyageId) || String.IsNullOrEmpty(finding.AuthorMissionId)) return false;
            Voyage? voyage = await _Context.Database.Voyages.ReadAsync(finding.VoyageId, token).ConfigureAwait(false);
            if (voyage == null || voyage.Status == VoyageStatusEnum.Cancelled) return false;
            List<Mission> missions = await _Context.Database.Missions.EnumerateByVoyageAsync(finding.VoyageId, token).ConfigureAwait(false);

            // A dispute opens while the review that raised it is still completing. The rest of that completion lets the review
            // wait, so a decision this fast waits for its end.
            Mission? completing = missions.FirstOrDefault(m => FindingContract.Reviews(DutyResolver.Of(m)) && _Context.CompletionRuns.IsInFlight(m.Id)
                && (m.Id == finding.AuthorMissionId || FindingContract.UpstreamIds(m, missions).Contains(finding.AuthorMissionId)));
            if (completing != null)
            {
                _DecidedEarly[findingId] = completing.Id;
                if (_Context.CompletionRuns.IsInFlight(completing.Id)) return null;
                missions = await _Context.Database.Missions.EnumerateByVoyageAsync(finding.VoyageId, token).ConfigureAwait(false);
            }

            Mission? review = FindingContract.StoppedReview(finding, missions, await DisputeWaits.ReadAsync(_Context.Database, missions, token).ConfigureAwait(false));
            if (review == null) return false;
            // A finding the decision turned into one about the plan or the specification (AmendPlan, AmendSpecification) starts
            // only a review that waited; one that failed over it before reviews waited stays failed while the plan is amended.
            if (finding.DuplicateOfFindingId != null && finding.Upheld == null && review.Status != MissionStatusEnum.AwaitingAnswer) return false;
            List<Finding> open = (await _Context.Findings.Contract.RaisedAboutSameWorkAsync(review, token).ConfigureAwait(false)).Where(f => f.Severity == HandoffFindingSeverityEnum.Blocking).ToList();
            if (open.Any(f => f.State == FindingStateEnum.Disputed)) return false;
            bool rework = open.Any(f => FindingStates.AwaitsAnswer(f.State));
            _Context.Logging.Info(_Header + "the disputes of review " + review.Id + " are decided: " + (rework ? "its work goes back to the builder" : "it runs again"));
            await _Context.MissionReviewService.ResumeAfterDecisionAsync(review, rework, token).ConfigureAwait(false);
            return true;
        }
    }
}
