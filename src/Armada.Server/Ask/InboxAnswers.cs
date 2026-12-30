namespace Armada.Server.Ask
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Releases;
    using Armada.Core.Services.Peers;
    using Armada.Server.Mcp.Tools;
    using SyslogLogging;

    /// <summary>
    /// Answers and snoozes inbox items of every kind (AG-2.21). An answer is one of the options its kind declares in
    /// <see cref="InboxKindCatalog"/> and is carried out by the tool of that option as the caller, so the check, the rules and
    /// the result are those of the route and tool the kind already has. Nothing a run sends is an answer. Thread safe.
    /// </summary>
    public sealed class InboxAnswers
    {
        #region Public-Members

        /// <summary>
        /// Longest time an item can be snoozed, in minutes.
        /// </summary>
        public const int MaxSnoozeMinutes = 43200;

        #endregion

        #region Private-Members

        private readonly DatabaseDriver _Database;
        private readonly AskActionService _Actions;
        private readonly LoggingModule _Logging;
        private readonly AttentionService _Attention;
        private readonly ManagerLine _Line;
        private readonly GivenAnswerReader _Given;
        private readonly WaitingPeerReader _WaitingPeers;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="actions">Runs the tool of an answer.</param>
        /// <param name="logging">Logging module.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public InboxAnswers(DatabaseDriver database, AskActionService actions, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Actions = actions ?? throw new ArgumentNullException(nameof(actions));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Given = new GivenAnswerReader(database);
            _Line = new ManagerLine(database);
            _Attention = new AttentionService(database, logging);
            _WaitingPeers = new WaitingPeerReader(database);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Read what a person needs to know before answering an item.
        /// </summary>
        /// <param name="auth">Caller.</param>
        /// <param name="itemId">Item id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The detail, 404 when there is no such item for the caller, or 409 when it waits no longer.</returns>
        /// <exception cref="ArgumentNullException">Thrown when auth is null.</exception>
        public async Task<InboxAnswerResult<InboxItemDetail>> ReadAsync(AuthContext auth, string itemId, CancellationToken token = default)
        {
            InboxAnswerResult<InboxKind> found = await FindKindAsync(auth, itemId, token).ConfigureAwait(false);
            if (found.Value == null) return await SecondAsync(auth, itemId, Refuse<InboxItemDetail>(found.StatusCode, found.Message!, found.Code), false, token).ConfigureAwait(false);
            InboxItemDetail detail = new InboxItemDetail { Id = itemId, Kind = found.Value.Name, Options = found.Value.Options.ToList(), Answered = await _Given.ReadAsync(auth.TenantId, itemId, token).ConfigureAwait(false) };
            if (found.Value.Name == InboxItemKinds.Dispute) detail.Dispute = await _Database.Disputes.ReadAsync(itemId, token).ConfigureAwait(false);
            if (found.Value.Name == InboxItemKinds.Question) detail.QuestionSet = await _Database.ConversationQuestions.ReadAsync(auth.TenantId!, itemId, token).ConfigureAwait(false);
            if (found.Value.Name == InboxItemKinds.Escalation)
            {
                detail.Escalation = await _Database.Escalations.ReadAsync(itemId, token).ConfigureAwait(false);
                detail.Options = InboxKindCatalog.ForEscalation(detail.Escalation?.Options.Count ?? 0);
            }

            if (found.Value.Name == InboxItemKinds.GuardFreeze || found.Value.Name == InboxItemKinds.LineageRenewal)
            {
                Freeze? held = await _Database.Freezes.ReadAsync(itemId, token).ConfigureAwait(false);
                if (held != null) detail.Options = InboxKindCatalog.ForGuardFreeze(held);
            }

            if (found.Value.Name != InboxItemKinds.Proposal) return new InboxAnswerResult<InboxItemDetail> { Value = detail };
            detail.Proposal = await _Actions.Decisions.ReadAsync(auth, itemId, token).ConfigureAwait(false);
            detail.Options = InboxKindCatalog.ForProposal(detail.Proposal?.ToolName, detail.Proposal?.StandingAllow != null);
            if (detail.Proposal != null) detail.WaitingPeerName = await _WaitingPeers.ReadNameAsync(detail.Proposal, token).ConfigureAwait(false);
            return new InboxAnswerResult<InboxItemDetail> { Value = detail };
        }

        /// <summary>
        /// Answer an item.
        /// </summary>
        /// <param name="auth">Caller.</param>
        /// <param name="itemId">Item id.</param>
        /// <param name="answer">The answer.</param>
        /// <param name="signals">Where the answer came from.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What became of it, or why it was refused.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<InboxAnswerResult<InboxAnswer>> AnswerAsync(AuthContext auth, string itemId, InboxAnswerRequest answer, AttentionSignals signals, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(answer);
            ArgumentNullException.ThrowIfNull(signals);
            InboxAnswerResult<InboxKind> found = await FindKindAsync(auth, itemId, token).ConfigureAwait(false);
            if (found.Value == null) return await SecondAsync(auth, itemId, Refuse<InboxAnswer>(found.StatusCode, found.Message!, found.Code), true, token).ConfigureAwait(false);
            InboxOption? option = found.Value.Find(answer.Option);
            if (option == null)
                return Refuse<InboxAnswer>(400, found.Value.Options.Count == 0 ? "This item takes no answer here. Settle it where the problem is." : "Option must be one of " + String.Join(", ", found.Value.Options.Select(o => o.Name)) + ".");
            if (option.ChoiceArgument != null && option.ChoiceValue == null && String.IsNullOrWhiteSpace(answer.Choice)) return Refuse<InboxAnswer>(400, option.Name + " needs a Choice.");

            AttentionRule? rule = AttentionRules.FindTool(option.Tool);
            AttentionEvent? attention = rule == null ? null : await _Attention.BeginAsync(auth, rule, itemId, signals, token).ConfigureAwait(false);
            InboxAnswerResult<InboxAnswer> result = option.Name == InboxKindCatalog.ApproveAndAllow
                ? await AllowAsync(auth, itemId, answer, token).ConfigureAwait(false)
                : await CarryOutAsync(auth, itemId, option, answer).ConfigureAwait(false);
            if (result.Value == null) return await SecondAsync(auth, itemId, result, true, token).ConfigureAwait(false);
            result.Value.ItemId = itemId;
            result.Value.Kind = found.Value.Name;
            result.Value.Option = option.Name;
            await _Attention.CommitAsync(attention).ConfigureAwait(false);
            return result;
        }

        /// <summary>
        /// Hide an item from the caller for a while. The others who see it keep seeing it.
        /// </summary>
        /// <param name="auth">Caller.</param>
        /// <param name="itemId">Item id.</param>
        /// <param name="minutes">Minutes, or 0 to show it again.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The snooze, or why it was refused.</returns>
        /// <exception cref="ArgumentNullException">Thrown when auth is null.</exception>
        public async Task<InboxAnswerResult<InboxSnooze>> SnoozeAsync(AuthContext auth, string itemId, int minutes, CancellationToken token = default)
        {
            if (minutes < 0 || minutes > MaxSnoozeMinutes) return Refuse<InboxSnooze>(400, "Minutes must be 0 to " + MaxSnoozeMinutes + ".");
            InboxAnswerResult<InboxKind> found = await FindKindAsync(auth, itemId, token).ConfigureAwait(false);
            if (found.Value == null) return Refuse<InboxSnooze>(found.StatusCode, found.Message!, found.Code);
            DateTime now = DateTime.UtcNow;
            InboxSnooze snooze = new InboxSnooze { TenantId = auth.TenantId!, UserId = auth.UserId!, EntityId = itemId, Kind = found.Value.Name, CreatedUtc = now, UntilUtc = now.AddMinutes(minutes) };
            if (minutes == 0) await _Database.InboxSnoozes.DeleteAsync(snooze.UserId, itemId, snooze.Kind, token).ConfigureAwait(false);
            else await _Database.InboxSnoozes.SetAsync(snooze, token).ConfigureAwait(false);
            return new InboxAnswerResult<InboxSnooze> { Value = snooze };
        }

        /// <summary>
        /// Dismiss items together. A notice that takes "ignore" is ignored, any other is hidden from the caller for the longest
        /// snooze. A failure of another dismissible kind (a background task, merge entry, landing, mission or deployment) goes
        /// only when it is named, and is hidden from the caller until it fails again. Nothing changes on the entity itself.
        /// Nothing that needs an answer can be dismissed, and neither can a live condition such as a merge that waits for an
        /// unreachable remote or a release tag held back.
        /// </summary>
        /// <param name="auth">Caller.</param>
        /// <param name="inbox">Reads the notices when none is named.</param>
        /// <param name="request">Which ones.</param>
        /// <param name="signals">Where the act came from.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What was dismissed and what stays, or why it was refused.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<InboxAnswerResult<InboxDismissResult>> DismissAsync(AuthContext auth, InboxService inbox, InboxDismissRequest request, AttentionSignals signals, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(auth);
            ArgumentNullException.ThrowIfNull(inbox);
            ArgumentNullException.ThrowIfNull(request);
            ArgumentNullException.ThrowIfNull(signals);
            if (CallerKinds.IsRun(auth) || String.IsNullOrEmpty(auth.TenantId) || String.IsNullOrEmpty(auth.UserId))
                return Refuse<InboxDismissResult>(403, "The inbox belongs to people. A run cannot answer it.", AuthorityDecisionTable.PersonOnlyCode);
            List<string> ids = request.Ids.Where(i => !String.IsNullOrWhiteSpace(i)).Select(i => i.Trim()).Distinct(StringComparer.Ordinal).ToList();
            if (ids.Count > CollectionLimits.MaxPageSize) return Refuse<InboxDismissResult>(400, "Name at most " + CollectionLimits.MaxPageSize + " items.");
            if (ids.Count == 0)
            {
                EnumerationResult<InboxItem> page = await inbox.EnumerateAsync(auth, new EnumerationQuery { MaxResults = CollectionLimits.MaxPageSize }, InboxKindCatalog.All.Where(k => k.Tier == InboxTierEnum.Notice).Select(k => k.Name), token).ConfigureAwait(false);
                ids = page.Objects.Select(i => i.Id).ToList();
            }

            InboxDismissResult result = new InboxDismissResult();
            foreach (string id in ids)
            {
                InboxAnswerResult<InboxKind> found = await FindKindAsync(auth, id, token).ConfigureAwait(false);
                bool dismissed = false;
                if (found.Value?.Dismissible == true && found.Value.Tier != InboxTierEnum.Notice && await IsFailureAsync(found.Value.Name, id, token).ConfigureAwait(false))
                {
                    await _Database.InboxSnoozes.SetAsync(new InboxSnooze { TenantId = auth.TenantId, UserId = auth.UserId, EntityId = id, Kind = found.Value.Name, UntilUtc = InboxSnooze.Never }, token).ConfigureAwait(false);
                    dismissed = true;
                }
                else if (found.Value?.Tier == InboxTierEnum.Notice)
                {
                    dismissed = found.Value.Find("ignore") != null
                        ? (await AnswerAsync(auth, id, new InboxAnswerRequest { Option = "ignore" }, signals, token).ConfigureAwait(false)).Value != null
                        : (await SnoozeAsync(auth, id, MaxSnoozeMinutes, token).ConfigureAwait(false)).Value != null;
                }

                (dismissed ? result.Dismissed : result.Kept).Add(id);
            }

            return new InboxAnswerResult<InboxDismissResult> { Value = result };
        }

        #endregion

        #region Private-Methods

        private async Task<InboxAnswerResult<InboxAnswer>> AllowAsync(AuthContext auth, string itemId, InboxAnswerRequest answer, CancellationToken token)
        {
            AskProposalDecision decision = await _Actions.Decisions.ApproveAndAllowAsync(auth, itemId, answer.Confirm, answer.ExpiresUtc, answer.Reason, answer.ArgumentsBasis, token).ConfigureAwait(false);
            if (decision.StatusCode != 200) return Refuse<InboxAnswer>(decision.StatusCode, decision.Message ?? "Request failed", decision.Code);
            return new InboxAnswerResult<InboxAnswer> { Value = new InboxAnswer { Message = decision.Message, Proposal = decision.Proposal } };
        }

        private async Task<InboxAnswerResult<InboxAnswer>> CarryOutAsync(AuthContext auth, string itemId, InboxOption option, InboxAnswerRequest answer)
        {
            Dictionary<string, string> arguments = new Dictionary<string, string> { [option.ItemArgument] = itemId };
            if (option.ReasonArgument != null && !String.IsNullOrWhiteSpace(answer.Reason)) arguments[option.ReasonArgument] = answer.Reason;
            if (option.SeenArgument != null && answer.SeenUtc != null) arguments[option.SeenArgument] = answer.SeenUtc.Value.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture);
            if (option.BasisArgument != null && !String.IsNullOrWhiteSpace(answer.ArgumentsBasis)) arguments[option.BasisArgument] = answer.ArgumentsBasis;
            if (option.ChoiceArgument != null) arguments[option.ChoiceArgument] = option.ChoiceValue ?? answer.Choice!;
            if (!_Actions.HasTool(option.Tool)) return Refuse<InboxAnswer>(503, "This server cannot carry the answer out.");
            AskExecutionOutcome outcome = await _Actions.ExecuteAsync(option.Tool, JsonSerializer.Serialize(arguments), auth).ConfigureAwait(false);
            if (outcome.Ok) return new InboxAnswerResult<InboxAnswer> { Value = new InboxAnswer { Proposal = outcome.Result as Proposal } };
            McpToolError? error = outcome.Result as McpToolError;
            return Refuse<InboxAnswer>(StatusOf(outcome.ErrorCode), outcome.ErrorText ?? "Request failed", error?.Code);
        }

        // A merge_failed item is also a merge that waits for an unreachable remote: a live condition, not a failure to dismiss.
        private async Task<bool> IsFailureAsync(string kind, string itemId, CancellationToken token)
        {
            if (kind != InboxItemKinds.MergeFailed) return true;
            MergeEntry? entry = await _Database.MergeEntries.ReadAsync(itemId, token).ConfigureAwait(false);
            return entry?.Status == MergeStatusEnum.Failed;
        }

        private async Task<InboxAnswerResult<InboxKind>> FindKindAsync(AuthContext auth, string itemId, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(auth);
            if (CallerKinds.IsRun(auth) || String.IsNullOrEmpty(auth.TenantId) || String.IsNullOrEmpty(auth.UserId))
                return Refuse<InboxKind>(403, "The inbox belongs to people. A run cannot answer it.", AuthorityDecisionTable.PersonOnlyCode);
            IReadOnlyList<InboxKind> kinds = InboxKindCatalog.ForId(itemId);
            string? kind = null;
            bool exists = false;
            if (kinds.Count > 0)
            {
                switch (kinds[0].Name)
                {
                    case InboxItemKinds.Proposal:
                        Proposal? proposal = await _Actions.Decisions.ReadAsync(auth, itemId, token).ConfigureAwait(false);
                        exists = proposal != null;
                        kind = InboxItemKinds.Proposal;
                        break;
                    case InboxItemKinds.CliPermission:
                        CliPermissionRequest? request = await _Database.CliPermissionRequests.ReadAsync(itemId, token).ConfigureAwait(false);
                        exists = request != null && CliPermissionAccess.CanView(auth, request);
                        kind = InboxItemKinds.CliPermission;
                        break;
                    case InboxItemKinds.DeploymentApproval:
                    case InboxItemKinds.DeploymentFailed:
                        DeploymentQuery scope = new DeploymentQuery { TenantId = auth.IsAdmin ? null : auth.TenantId, UserId = auth.IsAdmin || auth.IsTenantAdmin ? null : auth.UserId };
                        Deployment? deployment = await _Database.Deployments.ReadAsync(itemId, scope, token).ConfigureAwait(false);
                        exists = deployment != null;
                        if (deployment?.Status == DeploymentStatusEnum.PendingApproval) kind = InboxItemKinds.DeploymentApproval;
                        else if (deployment?.Status == DeploymentStatusEnum.Failed || deployment?.Status == DeploymentStatusEnum.VerificationFailed) kind = InboxItemKinds.DeploymentFailed;
                        break;
                    case InboxItemKinds.ModelAlert:
                        ModelAlert? alert = await _Database.ModelAlerts.ReadAsync(itemId, token).ConfigureAwait(false);
                        exists = alert != null && (auth.IsAdmin || auth.IsTenantAdmin && alert.TenantId == auth.TenantId);
                        kind = alert?.Status == ModelAlertStatusEnum.Open ? InboxItemKinds.ModelAlert : null;
                        break;
                    case InboxItemKinds.Question:
                        ConversationQuestionSet? questions = await _Database.ConversationQuestions.ReadAsync(auth.TenantId, itemId, token).ConfigureAwait(false);
                        Conversation? conversation = questions == null ? null : await _Database.Conversations.ReadByIdAsync(questions.ConversationId, token).ConfigureAwait(false);
                        exists = conversation != null && (conversation.UserId == auth.UserId || await new OfficeService(_Database).CanReadSharedAsync(auth.UserId, conversation, token).ConfigureAwait(false));
                        kind = questions?.State == ConversationQuestionStateEnum.Open ? InboxItemKinds.Question : null;
                        break;
                    case InboxItemKinds.Escalation:
                        Escalation? escalation = await _Database.Escalations.ReadAsync(itemId, token).ConfigureAwait(false);
                        exists = escalation != null && await _Line.CoversAsync(auth, escalation.TenantId, escalation.UserId, escalation.LineageId, escalation.ExecutiveId, true, token).ConfigureAwait(false);
                        kind = escalation?.State == EscalationStateEnum.Open ? InboxItemKinds.Escalation : null;
                        break;
                    case InboxItemKinds.Dispute:
                        Dispute? dispute = await _Database.Disputes.ReadAsync(itemId, token).ConfigureAwait(false);
                        exists = dispute != null && await _Line.CoversAsync(auth, dispute.TenantId, dispute.UserId, dispute.LineageId, dispute.ExecutiveId, true, token).ConfigureAwait(false);
                        kind = dispute?.State == DisputeStateEnum.Open ? InboxItemKinds.Dispute : null;
                        break;
                    case InboxItemKinds.GuardFreeze:
                        Freeze? freeze = await _Database.Freezes.ReadAsync(itemId, token).ConfigureAwait(false);
                        exists = freeze != null && freeze.PlacedBy == FreezePlacerEnum.Guard && (auth.IsAdmin || freeze.TenantId == auth.TenantId)
                            && await new FreezeApprovers(_Database).WhyNotAsync(auth, freeze, token).ConfigureAwait(false) == null;
                        kind = freeze?.State == FreezeStateEnum.Active ? InboxKindCatalog.ForGuard(freeze.Guard) : null;
                        break;
                    case InboxItemKinds.ReleaseApproval:
                        ReleaseApproval? card = await _Database.ReleaseApprovals.ReadAsync(auth.IsAdmin ? null : auth.TenantId ?? "", itemId, token).ConfigureAwait(false);
                        exists = card != null && (auth.IsAdmin || auth.IsTenantAdmin || card.RequestedByUserId == auth.UserId);
                        kind = card?.State == ReleaseApprovalStateEnum.Open ? InboxItemKinds.ReleaseApproval : null;
                        break;
                    case InboxItemKinds.PropagationLeft:
                        Propagation? updates = auth.TenantId == null ? null : await _Database.Propagations.ReadAsync(auth.TenantId, itemId, token).ConfigureAwait(false);
                        exists = updates != null && Sees(auth, updates.TenantId, updates.UserId);
                        kind = updates?.LeftForPersonCount > 0 ? InboxItemKinds.PropagationLeft : null;
                        break;
                    case InboxItemKinds.KeyExpiry:
                        exists = (auth.IsAdmin || auth.IsTenantAdmin) && !String.IsNullOrEmpty(auth.TenantId) && await _Database.VaultSecrets.ReadAsync(auth.TenantId, itemId, token).ConfigureAwait(false) != null;
                        kind = exists && (await new RegistryKeyReader(_Database).KeysNeedingAttentionAsync(auth.TenantId!, token).ConfigureAwait(false)).Any(k => k.SecretId == itemId) ? InboxItemKinds.KeyExpiry : null;
                        break;
                    case InboxItemKinds.MergeFailed:
                        MergeEntry? entry = await _Database.MergeEntries.ReadAsync(itemId, token).ConfigureAwait(false);
                        exists = entry != null && Sees(auth, entry.TenantId, entry.UserId);
                        kind = entry?.Status == MergeStatusEnum.Failed || (exists && await new InboxService(_Database, _Logging).WaitsForRemoteAsync(itemId, token).ConfigureAwait(false)) ? InboxItemKinds.MergeFailed : null;
                        break;
                    case InboxItemKinds.StalledCaptain:
                        Captain? captain = await _Database.Captains.ReadAsync(itemId, token).ConfigureAwait(false);
                        exists = captain != null && Sees(auth, captain.TenantId, captain.UserId);
                        kind = captain?.State == CaptainStateEnum.Stalled ? InboxItemKinds.StalledCaptain : null;
                        break;
                    case InboxItemKinds.CardChanged:
                        Employee? outside = await _Database.Employees.ReadAsync(itemId, token).ConfigureAwait(false);
                        exists = outside != null && Sees(auth, outside.TenantId, outside.UserId);
                        RemoteAgent? agent = exists ? await _Database.RemoteAgents.ReadAsync(itemId, token).ConfigureAwait(false) : null;
                        kind = agent?.PendingCardJson != null && outside!.Status != EmployeeStatusEnum.Retired ? InboxItemKinds.CardChanged : null;
                        break;
                    case InboxItemKinds.BackgroundJobFailed:
                        Job? job = await _Database.Jobs.ReadAsync(itemId, token).ConfigureAwait(false);
                        exists = job != null && Sees(auth, job.TenantId, job.UserId);
                        kind = job?.Status == JobStatusEnum.Failed ? InboxItemKinds.BackgroundJobFailed : null;
                        break;
                    case InboxItemKinds.TurnWaiting:
                        Turn? turn = await _Database.Turns.ReadAsync(itemId, token).ConfigureAwait(false);
                        exists = turn != null && WaitingTurnInbox.Asks(auth, turn);
                        kind = turn?.State == TurnStateEnum.Queued && WaitingTurnInbox.NeedsAdministrator(turn.WaitReason) ? InboxItemKinds.TurnWaiting : null;
                        break;
                    case InboxItemKinds.WakeAttention:
                        Wake? wake = await _Database.Wakes.ReadAsync(itemId, token).ConfigureAwait(false);
                        StandingOrder? order = wake == null ? null : await _Database.StandingOrders.ReadAsync(wake.StandingOrderId, token).ConfigureAwait(false);
                        Employee? employee = order == null ? null : await _Database.Employees.ReadAsync(order.EmployeeId, token).ConfigureAwait(false);
                        exists = order != null && (auth.IsAdmin || String.Equals(auth.TenantId, order.TenantId, StringComparison.Ordinal)) && StandingOrderService.MayAnswer(auth, order, employee);
                        kind = order != null && order.IsHeld && String.Equals(order.HeldItemId, itemId, StringComparison.Ordinal) ? InboxItemKinds.WakeAttention : null;
                        break;
                    default:
                        Mission? mission = await McpCallerScope.ReadMissionAsync(_Database, auth, itemId).ConfigureAwait(false);
                        exists = mission != null;
                        if (mission?.Status == MissionStatusEnum.Review) kind = InboxItemKinds.Review;
                        else if (mission?.Status == MissionStatusEnum.LandingFailed) kind = InboxItemKinds.LandingFailed;
                        else if (mission?.Status == MissionStatusEnum.Failed) kind = InboxItemKinds.Failed;
                        else if (mission?.Status == MissionStatusEnum.Pending) kind = InboxItemKinds.SelectionBlocked;
                        break;
                }
            }

            if (!exists) return Refuse<InboxKind>(404, "Inbox item not found");
            if (kind == null) return Refuse<InboxKind>(409, "It no longer waits for an answer.");
            return new InboxAnswerResult<InboxKind> { Value = InboxKindCatalog.Find(kind) };
        }

        // A refusal because the item no longer waits says who answered it first. Any other refusal stays as it is.
        private async Task<InboxAnswerResult<T>> SecondAsync<T>(AuthContext auth, string itemId, InboxAnswerResult<T> refused, bool answering, CancellationToken token) where T : class
        {
            if (refused.StatusCode != 409) return refused;
            AlreadyAnsweredDetail? given = await _Given.ReadAsync(auth.TenantId, itemId, token).ConfigureAwait(false);
            if (given == null) return refused;
            return new InboxAnswerResult<T> { StatusCode = 409, Message = given.ToMessage(auth.UserId) + (answering ? " Your answer was not saved." : String.Empty), Code = given.Code, Answered = given };
        }

        private static bool Sees(AuthContext auth, string? tenantId, string? userId)
        {
            return auth.IsAdmin || String.Equals(auth.TenantId, tenantId, StringComparison.Ordinal) && (auth.IsTenantAdmin || String.Equals(auth.UserId, userId, StringComparison.Ordinal));
        }

        private static int StatusOf(McpToolErrorCodeEnum? code)
        {
            switch (code)
            {
                case McpToolErrorCodeEnum.InvalidArgument: return 400;
                case McpToolErrorCodeEnum.Forbidden: return 403;
                case McpToolErrorCodeEnum.NotFound: return 404;
                case McpToolErrorCodeEnum.Unavailable: return 503;
                default: return 409;
            }
        }

        private static InboxAnswerResult<T> Refuse<T>(int status, string message, string? code = null) where T : class
        {
            return new InboxAnswerResult<T> { StatusCode = status, Message = message, Code = code };
        }

        #endregion
    }
}
