namespace Armada.Core.Services
{
    using System;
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

        internal DecidedReviewResumption(MissionServiceContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
        }

        /// <inheritdoc />
        public async Task<bool> ResumeAsync(string findingId, CancellationToken token = default)
        {
            Finding? finding = await _Context.Database.Findings.ReadAsync(findingId, token).ConfigureAwait(false);
            if (finding == null || finding.SubjectKind != FindingSubjectKindEnum.Change || String.IsNullOrEmpty(finding.VoyageId) || String.IsNullOrEmpty(finding.AuthorMissionId)) return false;
            Voyage? voyage = await _Context.Database.Voyages.ReadAsync(finding.VoyageId, token).ConfigureAwait(false);
            if (voyage == null || voyage.Status == VoyageStatusEnum.Cancelled) return false;
            List<Mission> missions = await _Context.Database.Missions.EnumerateByVoyageAsync(finding.VoyageId, token).ConfigureAwait(false);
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
