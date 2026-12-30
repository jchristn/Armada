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
    using SyslogLogging;

    /// <summary>
    /// Writes the attention ledger: one row per act of a person, as it happens. <see cref="BeginAsync"/> looks at the item
    /// before the act changes it, and <see cref="CommitAsync"/> writes the row once the act has succeeded. A failure here is
    /// logged and never fails the act.
    /// </summary>
    public sealed class AttentionService
    {
        #region Public-Members

        /// <summary>
        /// Called with each row after it is written, or null. The Admiral withdraws the pushes of the answered item (AG-5.12).
        /// </summary>
        public Action<AttentionEvent>? OnCommitted { get; set; } = null;

        #endregion

        #region Private-Members

        private const string _Header = "[AttentionService] ";
        private readonly DatabaseDriver _Database;
        private readonly LoggingModule _Logging;
        private readonly Func<DateTime> _Clock;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="logging">Logging.</param>
        /// <param name="clock">Clock, or null for the system's.</param>
        /// <exception cref="ArgumentNullException">A required argument is null.</exception>
        public AttentionService(DatabaseDriver database, LoggingModule logging, Func<DateTime>? clock = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Clock = clock ?? (() => DateTime.UtcNow);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Whether a caller is a person, or a person's own client. Runs, captains, conversations and machines are not.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <returns>True for a person.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="caller"/> is null.</exception>
        public static bool IsPerson(AuthContext caller)
        {
            ArgumentNullException.ThrowIfNull(caller);
            return caller.IsAuthenticated
                && !String.IsNullOrEmpty(caller.TenantId)
                && !String.IsNullOrEmpty(caller.UserId)
                && String.IsNullOrEmpty(caller.EmployeeId)
                && String.IsNullOrEmpty(caller.RunTokenId)
                && String.IsNullOrEmpty(caller.MissionId)
                && String.IsNullOrEmpty(caller.ConversationId)
                && caller.CredentialKind != CredentialKindEnum.Harbor
                && caller.CredentialKind != CredentialKindEnum.Provisioning;
        }

        /// <summary>
        /// Look at an item just before a person acts on it.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="rule">What the caller is about to do.</param>
        /// <param name="itemId">Item.</param>
        /// <param name="signals">What the client told.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The row to commit when the act succeeds, or null when the act is not one the ledger counts.</returns>
        /// <exception cref="ArgumentNullException">A required argument is null.</exception>
        public async Task<AttentionEvent?> BeginAsync(AuthContext caller, AttentionRule rule, string? itemId, AttentionSignals signals, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(rule);
            ArgumentNullException.ThrowIfNull(signals);
            if (!IsPerson(caller) || String.IsNullOrEmpty(itemId)) return null;
            AttentionEvent attention = new AttentionEvent
            {
                TenantId = caller.TenantId,
                UserId = caller.UserId,
                Class = rule.Class,
                Act = rule.Act,
                ItemKind = rule.ItemKind,
                ItemId = itemId,
                OpenMs = signals.OpenMs,
                FollowedLink = signals.FollowedLink,
                Client = signals.Client,
                CredentialKind = caller.CredentialKind,
                CredentialId = caller.CredentialId,
                CountsAsAttention = caller.CredentialKind != CredentialKindEnum.Harness && signals.Client != AttentionClientEnum.Mcp
            };

            try
            {
                return await DescribeAsync(attention, token).ConfigureAwait(false) ? attention : null;
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                _Logging.Warn(_Header + "could not read " + rule.ItemKind + " " + itemId + " before it was answered: " + ex.Message);
                return null;
            }
        }

        /// <summary>
        /// Write the row of an act that has succeeded.
        /// </summary>
        /// <param name="attention">Row from <see cref="BeginAsync"/>, or null to do nothing.</param>
        public async Task CommitAsync(AttentionEvent? attention)
        {
            if (attention == null) return;
            try
            {
                // One route takes both answers to a permission request, so the stored answer says which it was.
                if (attention.ItemKind == AttentionItemKindEnum.CliPermission)
                {
                    CliPermissionRequest? request = await _Database.CliPermissionRequests.ReadAsync(attention.ItemId).ConfigureAwait(false);
                    if (request != null && request.Status == CliPermissionRequestStatusEnum.Denied) attention.Act = AttentionActEnum.Rejected;
                }

                DecisionTelemetry.Answered(attention);
                await _Database.AttentionEvents.CreateAsync(attention).ConfigureAwait(false);
                OnCommitted?.Invoke(attention);
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "the act on " + attention.ItemKind + " " + attention.ItemId + " was not recorded: " + ex.Message);
            }
        }

        #endregion

        #region Private-Methods

        private async Task<bool> DescribeAsync(AttentionEvent attention, CancellationToken token)
        {
            string tenantId = attention.TenantId!;
            switch (attention.ItemKind)
            {
                case AttentionItemKindEnum.Proposal:
                    Proposal? proposal = await _Database.Proposals.ReadAsync(tenantId, attention.ItemId, token).ConfigureAwait(false);
                    if (proposal == null || proposal.Status != ProposalStatusEnum.Pending) return false;
                    Waited(attention, proposal.CreatedUtc);
                    return true;
                case AttentionItemKindEnum.CliPermission:
                    CliPermissionRequest? request = await _Database.CliPermissionRequests.ReadAsync(attention.ItemId, token).ConfigureAwait(false);
                    if (request == null || request.Status != CliPermissionRequestStatusEnum.Pending) return false;
                    Waited(attention, request.CreatedUtc);
                    attention.MissionId = request.MissionId;
                    return true;
                case AttentionItemKindEnum.MissionReview:
                    Mission? reviewed = await _Database.Missions.ReadAsync(attention.ItemId, token).ConfigureAwait(false);
                    if (reviewed == null || reviewed.Status != MissionStatusEnum.Review) return false;
                    Waited(attention, reviewed.ReviewRequestedUtc ?? reviewed.LastUpdateUtc);
                    attention.MissionId = reviewed.Id;
                    return true;
                case AttentionItemKindEnum.Deployment:
                    Deployment? deployment = await _Database.Deployments.ReadAsync(attention.ItemId, null, token).ConfigureAwait(false);
                    if (deployment == null || deployment.Status != DeploymentStatusEnum.PendingApproval) return false;
                    Waited(attention, deployment.CreatedUtc);
                    attention.MissionId = deployment.MissionId;
                    return true;
                case AttentionItemKindEnum.ModelAlert:
                    ModelAlert? alert = await _Database.ModelAlerts.ReadAsync(attention.ItemId, token).ConfigureAwait(false);
                    if (alert == null || alert.Status != ModelAlertStatusEnum.Open) return false;
                    Waited(attention, alert.LastRaisedUtc);
                    attention.EmployeeId = alert.EmployeeId;
                    return true;
                case AttentionItemKindEnum.StandingOrder:
                    // Answered by the order or by the wake that holds it. Pausing or resuming one that nothing holds answers nothing.
                    Wake? raised = attention.ItemId.StartsWith(Constants.WakeIdPrefix, StringComparison.Ordinal) ? await _Database.Wakes.ReadAsync(attention.ItemId, token).ConfigureAwait(false) : null;
                    StandingOrder? order = await _Database.StandingOrders.ReadAsync(raised?.StandingOrderId ?? attention.ItemId, token).ConfigureAwait(false);
                    if (order == null || String.IsNullOrEmpty(order.HeldItemId) || raised != null && raised.Id != order.HeldItemId) return false;
                    raised ??= await _Database.Wakes.ReadAsync(order.HeldItemId, token).ConfigureAwait(false);
                    attention.ItemId = order.HeldItemId;
                    Waited(attention, raised?.EndedUtc ?? order.LastUpdateUtc);
                    attention.EmployeeId = order.EmployeeId;
                    return true;
                case AttentionItemKindEnum.Escalation:
                    Escalation? escalation = await _Database.Escalations.ReadAsync(attention.ItemId, token).ConfigureAwait(false);
                    if (escalation == null || escalation.State != EscalationStateEnum.Open) return false;
                    Waited(attention, escalation.HeldSinceUtc);
                    attention.EmployeeId = escalation.EmployeeId;
                    attention.MissionId = escalation.MissionId;
                    return true;
                case AttentionItemKindEnum.Question:
                    ConversationQuestionSet? questions = await _Database.ConversationQuestions.ReadAsync(tenantId, attention.ItemId, token).ConfigureAwait(false);
                    if (questions == null || questions.State != ConversationQuestionStateEnum.Open) return false;
                    Waited(attention, questions.CreatedUtc);
                    attention.EmployeeId = questions.EmployeeId;
                    return true;
                case AttentionItemKindEnum.Dispute:
                    Dispute? dispute = await _Database.Disputes.ReadAsync(attention.ItemId, token).ConfigureAwait(false);
                    if (dispute == null || dispute.State != DisputeStateEnum.Open) return false;
                    Waited(attention, dispute.HeldSinceUtc);
                    attention.EmployeeId = dispute.Author.EmployeeId;
                    attention.MissionId = dispute.MissionId;
                    return true;
                case AttentionItemKindEnum.Freeze:
                    Freeze? freeze = await _Database.Freezes.ReadAsync(attention.ItemId, token).ConfigureAwait(false);
                    if (freeze == null || freeze.State != FreezeStateEnum.Active || freeze.PlacedBy != FreezePlacerEnum.Guard) return false;
                    Waited(attention, freeze.CreatedUtc);
                    if (freeze.Scope == FreezeScopeEnum.Employee || freeze.Scope == FreezeScopeEnum.Subtree) attention.EmployeeId = freeze.ScopeId;
                    return true;
                case AttentionItemKindEnum.Mission:
                    Mission? mission = await _Database.Missions.ReadAsync(attention.ItemId, token).ConfigureAwait(false);
                    if (mission == null) return false;
                    attention.MissionId = mission.Id;
                    // A change before the first dispatch is still giving direction, and one after the end changes no open work.
                    if (attention.Act == AttentionActEnum.Retried) return true;
                    if (MissionStateMachine.IsTerminal(mission.Status)) return false;
                    return attention.Act == AttentionActEnum.Cancelled || mission.AssignedUtc.HasValue || mission.StartedUtc.HasValue;
                case AttentionItemKindEnum.Voyage:
                    Voyage? voyage = await _Database.Voyages.ReadAsync(attention.ItemId, token).ConfigureAwait(false);
                    return voyage != null && voyage.Status != VoyageStatusEnum.Complete && voyage.Status != VoyageStatusEnum.Failed && voyage.Status != VoyageStatusEnum.Cancelled;
                case AttentionItemKindEnum.MergeEntry:
                    MergeEntry? entry = await _Database.MergeEntries.ReadAsync(attention.ItemId, token).ConfigureAwait(false);
                    if (entry == null) return false;
                    attention.MissionId = entry.MissionId;
                    return true;
                case AttentionItemKindEnum.Conversation:
                    // A message counts when work the conversation started is still open. Otherwise it gives new direction.
                    List<TrackedWork> work = await _Database.TrackedWork.EnumerateByConversationAsync(tenantId, attention.ItemId, token).ConfigureAwait(false);
                    return work.Any(item => item.State == TrackedWorkStateEnum.Active);
                case AttentionItemKindEnum.Employee:
                    attention.EmployeeId = attention.ItemId;
                    return true;
                default:
                    return false;
            }
        }

        private void Waited(AttentionEvent attention, DateTime askedUtc)
        {
            attention.WaitedMs = Math.Max(0, (long)(_Clock() - UtcClock.ToUtc(askedUtc)).TotalMilliseconds);
        }

        #endregion
    }
}
