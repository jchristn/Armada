namespace Armada.Core.Services
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Reads who answered an item of Needs You, what and when, from the record behind it. The caller checks first that the
    /// person may see the item. Thread safe.
    /// </summary>
    public sealed class GivenAnswerReader
    {
        private readonly DatabaseDriver _Database;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public GivenAnswerReader(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        /// <summary>
        /// Read the answer an item got.
        /// </summary>
        /// <param name="tenantId">Tenant of the person who asks, for a proposal.</param>
        /// <param name="itemId">Id of the item.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The answer, or null when nobody answered it: it still waits, lapsed or was called off.</returns>
        public async Task<AlreadyAnsweredDetail?> ReadAsync(string? tenantId, string? itemId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(itemId)) return null;
            AlreadyAnsweredDetail? given = await ReadRecordAsync(tenantId, itemId, token).ConfigureAwait(false);
            if (given?.Code == AlreadyAnsweredDetail.StaleCode) return given;
            if (given == null || given.AnsweredByUserId == null && given.AnsweredByEmployeeId == null && given.AnsweredByKind != AnswererKindEnum.Server) return null;
            if (given.AnsweredByEmployeeId != null) given.AnsweredByName = (await _Database.Employees.ReadAsync(given.AnsweredByEmployeeId, token).ConfigureAwait(false))?.Name;
            if (given.AnsweredByName == null && given.AnsweredByUserId != null)
            {
                UserMaster? user = await _Database.Users.ReadByIdAsync(given.AnsweredByUserId, token).ConfigureAwait(false);
                string name = (user?.FirstName + " " + user?.LastName).Trim();
                given.AnsweredByName = name.Length > 0 ? name : user?.Email;
            }

            return given;
        }

        private async Task<AlreadyAnsweredDetail?> ReadRecordAsync(string? tenantId, string itemId, CancellationToken token)
        {
            if (itemId.StartsWith(Constants.EscalationIdPrefix, StringComparison.Ordinal))
            {
                Escalation? escalation = await _Database.Escalations.ReadAsync(itemId, token).ConfigureAwait(false);
                return escalation?.State != EscalationStateEnum.Answered ? null : Given(AnswerOf(escalation), escalation.AnsweredByUserId, escalation.AnsweredByEmployeeId, escalation.AnsweredUtc);
            }

            if (itemId.StartsWith(Constants.FindingIdPrefix, StringComparison.Ordinal))
            {
                Dispute? dispute = await _Database.Disputes.ReadAsync(itemId, token).ConfigureAwait(false);
                return dispute?.State != DisputeStateEnum.Decided ? null : Given(DecisionOf(dispute.Decision), dispute.DecidedByUserId, dispute.DecidedByEmployeeId, dispute.DecidedUtc);
            }

            if (itemId.StartsWith(Constants.AskActionProposalIdPrefix, StringComparison.Ordinal))
            {
                Proposal? proposal = String.IsNullOrEmpty(tenantId) ? null : await _Database.Proposals.ReadAsync(tenantId, itemId, token).ConfigureAwait(false);
                if (proposal == null || proposal.Status == ProposalStatusEnum.Pending || proposal.Status == ProposalStatusEnum.Expired) return null;
                if (proposal.Status == ProposalStatusEnum.Stale) return Outdated(proposal.DecisionReason, proposal.DecidedUtc);
                return Given(proposal.Status == ProposalStatusEnum.Rejected ? "Denied" : "Approved", proposal.DecidedByUserId, proposal.DecidedByEmployeeId, proposal.DecidedUtc);
            }

            if (itemId.StartsWith(Constants.CliPermissionRequestIdPrefix, StringComparison.Ordinal))
            {
                CliPermissionRequest? request = await _Database.CliPermissionRequests.ReadAsync(itemId, token).ConfigureAwait(false);
                if (request == null || request.Status != CliPermissionRequestStatusEnum.Allowed && request.Status != CliPermissionRequestStatusEnum.Denied) return null;
                return Given(request.Status.ToString(), request.DecidedByUserId, null, request.DecidedUtc);
            }

            if (itemId.StartsWith(Constants.ReleaseApprovalIdPrefix, StringComparison.Ordinal))
            {
                ReleaseApproval? card = await _Database.ReleaseApprovals.ReadAsync(null, itemId, token).ConfigureAwait(false);
                if (card?.State == ReleaseApprovalStateEnum.Stale) return Outdated("More changes landed since it was asked.", card.AnsweredUtc);
                if (card == null || card.State != ReleaseApprovalStateEnum.Approved && card.State != ReleaseApprovalStateEnum.Rejected) return null;
                return Given(card.State == ReleaseApprovalStateEnum.Rejected ? "Denied" : "Approved", card.AnsweredByUserId, null, card.AnsweredUtc);
            }

            if (itemId.StartsWith(Constants.DeploymentIdPrefix, StringComparison.Ordinal))
            {
                Deployment? deployment = await _Database.Deployments.ReadAsync(itemId, null, token).ConfigureAwait(false);
                if (deployment == null || deployment.Status == DeploymentStatusEnum.PendingApproval) return null;
                return Given(deployment.Status == DeploymentStatusEnum.Denied ? "Denied" : "Approved", deployment.ApprovedByUserId, null, deployment.ApprovedUtc);
            }

            if (itemId.StartsWith(Constants.FreezeIdPrefix, StringComparison.Ordinal))
            {
                // A freeze is answered by releasing it (or by raising the limit that released it); who did is kept. With no person
                // recorded, the server or a credential that names no person released it, and that is what it says.
                Freeze? freeze = await _Database.Freezes.ReadAsync(itemId, token).ConfigureAwait(false);
                if (freeze == null || freeze.ReleasedUtc == null || !String.IsNullOrEmpty(tenantId) && !String.Equals(freeze.TenantId, tenantId, StringComparison.Ordinal)) return null;
                AlreadyAnsweredDetail released = Given("Released", freeze.ReleasedByUserId, null, freeze.ReleasedUtc);
                if (freeze.ReleasedByUserId == null) released.AnsweredByKind = AnswererKindEnum.Server;
                return released;
            }

            if (itemId.StartsWith(Constants.MissionIdPrefix, StringComparison.Ordinal))
            {
                // A review does not keep the verdict, only who gave it. A mission that waits again has a new question.
                Mission? mission = await _Database.Missions.ReadAsync(itemId, token).ConfigureAwait(false);
                return mission == null || mission.Status == MissionStatusEnum.Review || mission.ReviewedUtc == null ? null : Given(null, mission.ReviewedByUserId, null, mission.ReviewedUtc);
            }

            return null;
        }

        private static string AnswerOf(Escalation escalation)
        {
            string choice = escalation.AnswerOption is int number && number >= 1 && number <= escalation.Options.Count ? escalation.Options[number - 1].Label : String.Empty;
            if (String.IsNullOrWhiteSpace(escalation.AnswerText)) return choice;
            return choice.Length == 0 ? escalation.AnswerText.Trim() : choice + ". " + escalation.AnswerText.Trim();
        }

        // The words the clients show for a decision.
        private static string? DecisionOf(DisputeDecisionEnum? decision)
        {
            switch (decision)
            {
                case DisputeDecisionEnum.Uphold: return "The finding stands";
                case DisputeDecisionEnum.Overrule: return "The finding is dropped";
                case DisputeDecisionEnum.AmendPlan: return "Change the plan";
                case DisputeDecisionEnum.AmendSpecification: return "Change the specification";
                default: return null;
            }
        }

        private static AlreadyAnsweredDetail Outdated(string? moved, DateTime? utc)
        {
            return new AlreadyAnsweredDetail { Code = AlreadyAnsweredDetail.StaleCode, Moved = moved, AnsweredUtc = utc };
        }

        private static AlreadyAnsweredDetail Given(string? answer, string? userId, string? employeeId, DateTime? utc)
        {
            AnswererKindEnum? kind = userId != null ? AnswererKindEnum.Person : employeeId != null ? AnswererKindEnum.Employee : null;
            return new AlreadyAnsweredDetail { Answer = answer, AnsweredByUserId = userId, AnsweredByEmployeeId = employeeId, AnsweredByKind = kind, AnsweredUtc = utc };
        }
    }
}
