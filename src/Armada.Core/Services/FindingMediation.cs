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
    /// Takes over what the two sides of a finding cannot settle (AG-7.6, AG-7.7): opens the dispute, carries its decision out on
    /// the finding and the work, and asks about a plan that nobody amends any more.
    /// </summary>
    public sealed class FindingMediation : IFindingEscalations, IDisputeOutcomes, IEscalationOutcomes, IGuardEscalations
    {
        #region Public-Members

        /// <summary>
        /// Starts work again that stopped over findings a decision has settled, or null.
        /// </summary>
        public IReviewResumption? Reviews { get; set; } = null;

        #endregion

        #region Private-Members

        private const string _Header = "[FindingMediation] ";
        private const int _MaxSweep = 200;
        private readonly DatabaseDriver _Database;
        private readonly FindingService _Findings;
        private readonly DisputeService _Disputes;
        private readonly ManagerEscalationService _Escalations;
        private readonly LoggingModule _Logging;
        private readonly RecoveryStateStore _Unfinished;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="findings">Findings.</param>
        /// <param name="disputes">Disputes.</param>
        /// <param name="escalations">Escalations.</param>
        /// <param name="logging">Logging.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public FindingMediation(DatabaseDriver database, FindingService findings, DisputeService disputes, ManagerEscalationService escalations, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Findings = findings ?? throw new ArgumentNullException(nameof(findings));
            _Disputes = disputes ?? throw new ArgumentNullException(nameof(disputes));
            _Escalations = escalations ?? throw new ArgumentNullException(nameof(escalations));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Unfinished = new RecoveryStateStore(database, logging);
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task DisputedAsync(Finding finding, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(finding);
            bool answered = finding.Disposition != null;
            await _Disputes.OpenAsync(new DisputeOpening
            {
                FindingId = finding.Id,
                TenantId = finding.TenantId,
                LineageId = finding.LineageId,
                MissionId = finding.SubjectMissionId,
                VoyageId = finding.VoyageId,
                UserId = finding.AuthorUserId,
                Subject = finding.Scenario.Replace('\r', ' ').Replace('\n', ' '),
                Blocking = finding.Severity == HandoffFindingSeverityEnum.Blocking,
                FindingKey = FindingIdentity.KeyOf(finding),
                Author = new DisputePosition { EmployeeId = finding.AuthorEmployeeId, Text = finding.VerificationEvidence == null ? finding.Scenario : finding.Scenario + "\n\n" + finding.VerificationEvidence, Evidence = finding.Evidence },
                Addressee = new DisputePosition
                {
                    EmployeeId = finding.AddresseeEmployeeId,
                    Text = !answered ? "The work had every review round it gets, and the review still rejects it." : finding.Disposition + ": " + (finding.DispositionReason ?? "no reason was given."),
                    Evidence = finding.CommitHash
                }
            }, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task AmendmentRefusedAsync(Finding finding, string reason, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(finding);
            await _Escalations.RaiseAsync(finding, reason, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<string?> RaiseAsync(GuardEvent trip, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(trip);
            // Spent review rounds are a dispute over what the review still finds. Without findings there is only the question.
            if ((trip.Guard == GuardEnum.ReviewRounds || trip.Guard == GuardEnum.NoProgress) && await _Findings.DisputeReviewAsync(trip.Subject, trip.Detail, token).ConfigureAwait(false) > 0) return null;
            return await _Escalations.RaiseAsync(trip, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public Task<string?> ProblemWithAsync(Dispute dispute, DisputeDecisionEnum decision, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(dispute);
            return decision == DisputeDecisionEnum.AmendPlan ? _Findings.ProblemWithRedirectAsync(dispute.Id, FindingSubjectKindEnum.Plan, token)
                : decision == DisputeDecisionEnum.AmendSpecification ? _Findings.ProblemWithRedirectAsync(dispute.Id, FindingSubjectKindEnum.Specification, token)
                : Task.FromResult<string?>(null);
        }

        /// <inheritdoc />
        public async Task ApplyAsync(Dispute dispute, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(dispute);
            Finding? finding = await _Database.Findings.ReadAsync(dispute.Id, token).ConfigureAwait(false);
            if (finding == null || finding.State != FindingStateEnum.Disputed || dispute.Decision == null) return;
            FindingActor actor = new FindingActor { EmployeeId = dispute.DecidedByEmployeeId, UserId = dispute.DecidedByUserId };
            switch (dispute.Decision.Value)
            {
                case DisputeDecisionEnum.Uphold:
                case DisputeDecisionEnum.Overrule:
                    // Stored first: a decided finding is in dispute no more, so nothing else says that its review has to go on.
                    if (Reviews != null) await _Unfinished.SaveAsync(RecoveryStateKinds.DecidedReview, finding.Id, new DecidedReviewMark { DisputeId = dispute.Id }, DateTime.UtcNow.AddYears(10), token).ConfigureAwait(false);
                    await _Findings.DecideAsync(finding.Id, dispute.Decision == DisputeDecisionEnum.Uphold, dispute.DecisionReason, actor, token).ConfigureAwait(false);
                    await GoOnAsync(finding.Id, token).ConfigureAwait(false);
                    break;
                case DisputeDecisionEnum.AmendPlan:
                case DisputeDecisionEnum.AmendSpecification:
                    // The finding about the plan or the specification takes its place and no longer holds the change: a review that
                    // waited for this decision runs again (one that failed over it before reviews waited stays as it was).
                    if (Reviews != null) await _Unfinished.SaveAsync(RecoveryStateKinds.DecidedReview, finding.Id, new DecidedReviewMark { DisputeId = dispute.Id }, DateTime.UtcNow.AddYears(10), token).ConfigureAwait(false);
                    await _Findings.RedirectAsync(finding.Id, dispute.Decision == DisputeDecisionEnum.AmendPlan ? FindingSubjectKindEnum.Plan : FindingSubjectKindEnum.Specification, dispute.DecisionReason, actor, token).ConfigureAwait(false);
                    await GoOnAsync(finding.Id, token).ConfigureAwait(false);
                    break;
            }
        }

        /// <inheritdoc />
        public async Task AnsweredAsync(Escalation escalation, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(escalation);
            string? findingId = ManagerEscalationService.FindingIdOf(escalation);
            Finding? finding = findingId == null ? null : await _Database.Findings.ReadAsync(findingId, token).ConfigureAwait(false);
            if (finding == null || !FindingStates.AwaitsAnswer(finding.State) || escalation.AnswerOption is not int number || number < 1 || number > escalation.Options.Count) return;
            // By its label: a manager that passes the question up may offer other options.
            string chosen = escalation.Options[number - 1].Label;
            if (chosen == ManagerEscalationService.AmendOnceMore && _Findings.Amendments != null)
                await _Findings.Amendments.StartAsync(finding, true, token).ConfigureAwait(false);
            else if (chosen == ManagerEscalationService.KeepPlan)
                await _Findings.AnswerAsync(finding, new FindingDisposeRequest { Disposition = FindingDispositionEnum.Rejected, Reason = "Escalation " + escalation.Id + ": " + ManagerEscalationService.AnswerOf(escalation) },
                    new FindingActor { EmployeeId = escalation.AnsweredByEmployeeId, UserId = escalation.AnsweredByUserId }, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Finish what stopped halfway: disputes that were never opened, and decisions that were not carried out.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many were finished.</returns>
        public async Task<int> SweepAsync(CancellationToken token = default)
        {
            int finished = 0;
            foreach (string decided in (await _Unfinished.LoadAsync<DecidedReviewMark>(RecoveryStateKinds.DecidedReview, token).ConfigureAwait(false)).Keys)
            {
                try
                {
                    Finding? finding = await _Database.Findings.ReadAsync(decided, token).ConfigureAwait(false);
                    if (finding?.State == FindingStateEnum.Disputed) continue;
                    if (await GoOnAsync(decided, token).ConfigureAwait(false)) finished++;
                }
                catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
                {
                    _Logging.Warn(_Header + "the review of decided finding " + decided + " does not go on: " + ex.Message);
                }
            }

            foreach (Finding finding in await _Database.Findings.EnumerateStrandedDisputesAsync(_MaxSweep, token).ConfigureAwait(false))
            {
                try
                {
                    Dispute? dispute = await _Database.Disputes.ReadAsync(finding.Id, token).ConfigureAwait(false);
                    if (dispute == null) await DisputedAsync(finding, token).ConfigureAwait(false);
                    else await ApplyAsync(dispute, token).ConfigureAwait(false);
                    finished++;
                }
                catch (Exception ex) when (!(ex is OperationCanceledException))
                {
                    _Logging.Warn(_Header + "finding " + finding.Id + " stays in dispute: " + ex.Message);
                }
            }

            return finished;
        }

        #endregion

        #region Private-Methods

        // Returns false when the decision has yet to be carried out.
        private async Task<bool> GoOnAsync(string findingId, CancellationToken token)
        {
            if (Reviews == null) return false;
            try
            {
                // The mark stays while the review still completes: after a stop of the Admiral nothing else knows of the decision.
                if (!await Reviews.ResumeAsync(findingId, token).ConfigureAwait(false) && Reviews.IsDeferred(findingId)) return false;
            }
            catch (InvalidOperationException)
            {
                // The review cannot go on at all, and the next sweep would find the same.
                await _Unfinished.DeleteAsync(RecoveryStateKinds.DecidedReview, findingId, CancellationToken.None).ConfigureAwait(false);
                throw;
            }

            await _Unfinished.DeleteAsync(RecoveryStateKinds.DecidedReview, findingId, CancellationToken.None).ConfigureAwait(false);
            return true;
        }

        #endregion
    }
}
