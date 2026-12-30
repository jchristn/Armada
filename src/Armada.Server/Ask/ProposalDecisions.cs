namespace Armada.Server.Ask
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Ask;
    using Armada.Core.Services.Authority;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Organization;
    using Armada.Server.Mcp;
    using SyslogLogging;

    /// <summary>
    /// The one place that answers a proposal, whichever client, route, tool or command the answer came from (AG-2.21). An answer
    /// is a person's, or that of a token its owner lent the approval of one act. An approved act runs as the person who approved
    /// it, through the same check as a direct call, so its arguments are judged again. Thread safe: the answer is a
    /// compare-and-set, so a proposal runs at most once.
    /// </summary>
    public sealed class ProposalDecisions
    {
        #region Public-Members

        /// <summary>
        /// Longest reason of an answer.
        /// </summary>
        public const int MaxReasonLength = 2000;

        /// <summary>
        /// Code of an approval refused because the proposal asks for something else than the person read.
        /// </summary>
        public const string ProposalChangedCode = "ProposalChanged";

        /// <summary>
        /// What a person reads when the proposal changed after they read it.
        /// </summary>
        public const string ChangedText = "This proposal changed after you read it, so nothing ran. Read it again, and approve or deny what it asks now.";

        /// <summary>
        /// Starts a turn of the executive that asked. Null wakes nobody.
        /// </summary>
        public IExecutiveWake? Wake { get; set; } = null;

        /// <summary>
        /// Parks and resumes the missions that wait for an answer. Null parks none.
        /// </summary>
        public IProposalParking? Parking { get; set; } = null;

        /// <summary>
        /// Lands the work of an approved landing. Null runs it through the landing tool.
        /// </summary>
        public ILandingService? Landing { get; set; } = null;

        /// <summary>
        /// Stops the missions that build on work whose landing was denied, or null when this process runs no missions.
        /// </summary>
        public IAdmiralService? Admiral { get; set; } = null;

        /// <summary>
        /// The service that stores authority. Setting it also changes what managers pass down through.
        /// </summary>
        /// <exception cref="ArgumentNullException">Thrown when set to null.</exception>
        public AuthorityGrantService Grants
        {
            get { return _Grants; }
            set
            {
                _Grants = value ?? throw new ArgumentNullException(nameof(Grants));
                _Delegation = new AuthorityDelegation(_Database, _Authority, _Grants);
            }
        }

        /// <summary>
        /// What employees do with authority themselves.
        /// </summary>
        public AuthorityDelegation Delegation
        {
            get { return _Delegation; }
        }

        #endregion

        #region Private-Members

        private const string _Header = "[ProposalDecisions] ";
        private const string _NotFound = "Proposal not found";
        private const string _Interrupted = "Armada stopped while this ran, so its outcome is not known. Check whether it happened before you ask again.";
        private readonly DateTime _StartedUtc = DateTime.UtcNow;
        private bool _InterruptedSettled = false;
        private readonly AskActionService _Actions;
        private readonly DatabaseDriver _Database;
        private readonly ConversationService _Conversations;
        private AuthorityService _Authority;
        private ProposalRules _Rules;
        private AuthorityGrantService _Grants;
        private AuthorityDelegation _Delegation;
        private readonly LoggingModule _Logging;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="actions">Runs the approved act.</param>
        /// <param name="database">Database driver.</param>
        /// <param name="conversations">Conversation service.</param>
        /// <param name="authority">Authority service.</param>
        /// <param name="logging">Logging module.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public ProposalDecisions(AskActionService actions, DatabaseDriver database, ConversationService conversations, AuthorityService authority, LoggingModule logging)
        {
            _Actions = actions ?? throw new ArgumentNullException(nameof(actions));
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Conversations = conversations ?? throw new ArgumentNullException(nameof(conversations));
            _Authority = authority ?? throw new ArgumentNullException(nameof(authority));
            _Rules = new ProposalRules(database, authority);
            _Grants = new AuthorityGrantService(database, authority);
            _Delegation = new AuthorityDelegation(database, authority, _Grants);
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Read a proposal that is the caller's to answer, with who may approve it and the authority that would have allowed it.
        /// </summary>
        /// <param name="auth">Caller.</param>
        /// <param name="proposalId">Proposal id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The proposal, or null when there is none the caller may answer.</returns>
        /// <exception cref="ArgumentNullException">Thrown when auth is null.</exception>
        public async Task<Proposal?> ReadAsync(AuthContext auth, string proposalId, CancellationToken token = default)
        {
            Proposal? proposal = await FindAsync(auth, null, proposalId, token).ConfigureAwait(false);
            if (proposal == null || proposal.Status != ProposalStatusEnum.Pending) return proposal;
            proposal.Approvers = await _Rules.ListApproversAsync(proposal, false, token).ConfigureAwait(false);
            proposal.StandingAllow = await _Rules.PreviewAllowAsync(proposal, token).ConfigureAwait(false);
            proposal.MissingPlace = await _Rules.NameMissingPlaceAsync(proposal, proposal.StandingAllow, token).ConfigureAwait(false);
            return proposal;
        }

        /// <summary>
        /// Name who may approve each pending proposal of a page that the caller reads, so that a reader who may not answer one
        /// is told who can, and name the place a permission does not reach (MissingPlace).
        /// </summary>
        /// <param name="proposals">Proposals the caller may read.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when proposals is null.</exception>
        public async Task NameApproversAsync(IEnumerable<Proposal> proposals, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(proposals);
            foreach (Proposal proposal in proposals.Where(p => p.Status == ProposalStatusEnum.Pending))
            {
                if (proposal.Approvers == null || proposal.Approvers.Count == 0) proposal.Approvers = await _Rules.ListApproversAsync(proposal, false, token).ConfigureAwait(false);
                // The place a permission does not reach comes named, so that no client looks it up (Why it asks).
                proposal.MissingPlace ??= await _Rules.NameMissingPlaceAsync(proposal, proposal.StandingAllow, token).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// Approve a proposal for this one act, and run it.
        /// </summary>
        /// <param name="auth">Caller.</param>
        /// <param name="conversationId">Conversation the proposal must belong to, or null for any.</param>
        /// <param name="proposalId">Proposal id.</param>
        /// <param name="reason">Why, or null.</param>
        /// <param name="argumentsBasis">The ArgumentsBasis of the proposal as the person read it, or null to approve what it asks now.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>200 with the executed or failed proposal, 404 when it is not the caller's to answer, 403 when the caller's role
        /// does not cover the act, 409 when it is answered, lapsed or stale, or (code ProposalChanged) asks for something else
        /// than the basis says.</returns>
        /// <exception cref="ArgumentNullException">Thrown when auth is null.</exception>
        public async Task<AskProposalDecision> ApproveAsync(AuthContext auth, string? conversationId, string proposalId, string? reason = null, string? argumentsBasis = null, CancellationToken token = default)
        {
            return await ApproveCoreAsync(auth, conversationId, proposalId, reason, null, argumentsBasis, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Approve a proposal, run it, and give its employee the authority to do the same without asking.
        /// </summary>
        /// <param name="auth">Caller: a signed-in person with an elevated session.</param>
        /// <param name="proposalId">Proposal id.</param>
        /// <param name="confirm">Whether the person confirmed the authority that Proposal.StandingAllow states.</param>
        /// <param name="expiresUtc">When the authority ends, or null for no end.</param>
        /// <param name="reason">Why, or null.</param>
        /// <param name="argumentsBasis">The ArgumentsBasis of the proposal as the person read it, or null to approve what it asks now.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The decision, as for an approval. 400 without the confirmation, 403 without the right or the elevation.</returns>
        /// <exception cref="ArgumentNullException">Thrown when auth is null.</exception>
        public async Task<AskProposalDecision> ApproveAndAllowAsync(AuthContext auth, string proposalId, bool confirm, DateTime? expiresUtc, string? reason = null, string? argumentsBasis = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(auth);
            if (!CallerKinds.IsPerson(auth)) return Fail(null, 403, "Only a signed-in person may allow this from now on.");
            if (!CallerKinds.IsElevated(auth, DateTime.UtcNow)) return new AskProposalDecision(null, 403, "Confirm your identity first.") { Code = AuthorityDecisionTable.ElevationRequiredCode };
            Proposal? proposal = await FindAsync(auth, null, proposalId, token).ConfigureAwait(false);
            if (proposal == null) return Fail(null, 404, _NotFound);
            StandingAllowPreview? allow = await _Rules.PreviewAllowAsync(proposal, token).ConfigureAwait(false);
            if (allow == null) return Fail(proposal, 409, "No authority would let the employee do this without asking. Approve it once instead.");
            if (!confirm) return Fail(proposal, 400, "Confirm the authority this creates: " + allow.EmployeeName + " may " + allow.KindText + " without asking.");
            if (expiresUtc.HasValue && expiresUtc.Value.ToUniversalTime() <= DateTime.UtcNow) return Fail(proposal, 400, "ExpiresUtc has passed.");
            AuthorityGrantRequest grant = new AuthorityGrantRequest { Kind = allow.Kind, Scopes = allow.Scopes, ExpiresUtc = expiresUtc, Reason = "Allowed from now on when " + proposal.Id + " was approved." };
            return await ApproveCoreAsync(auth, null, proposalId, reason, grant, argumentsBasis, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Deny a proposal. It never runs, and its reason goes back to the executive.
        /// </summary>
        /// <param name="auth">Caller.</param>
        /// <param name="conversationId">Conversation the proposal must belong to, or null for any.</param>
        /// <param name="proposalId">Proposal id.</param>
        /// <param name="reason">Why, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>200 with the denied proposal, 404 when it is not the caller's to answer, 409 when it is not pending.</returns>
        /// <exception cref="ArgumentNullException">Thrown when auth is null.</exception>
        public async Task<AskProposalDecision> DenyAsync(AuthContext auth, string? conversationId, string proposalId, string? reason = null, CancellationToken token = default)
        {
            Proposal? proposal = await FindAsync(auth, conversationId, proposalId, token).ConfigureAwait(false);
            if (proposal == null) return Fail(null, 404, _NotFound);
            if (reason?.Length > MaxReasonLength) return Fail(proposal, 400, "Reason is longer than " + MaxReasonLength + " characters.");
            if (await LapseAsync(proposal, token).ConfigureAwait(false)) return await LostAsync(proposal, token).ConfigureAwait(false);
            if (!await _Database.Proposals.TryAnswerAsync(proposal.TenantId!, proposal.Id, ProposalStatusEnum.Rejected, AnswerOf(auth, reason), token).ConfigureAwait(false))
                return await LostAsync(proposal, token).ConfigureAwait(false);

            proposal = await AnnounceAsync(proposal, token).ConfigureAwait(false);
            await StopChildrenAsync(proposal).ConfigureAwait(false);
            string because = String.IsNullOrEmpty(proposal.DecisionReason) ? " They gave no reason." : " Their reason: " + proposal.DecisionReason;
            await GoOnAsync(proposal, proposal.Id + " (" + proposal.SummaryText + ") was denied, so it did not run." + because
                + " Do not propose the same thing again. Go on without it, or say what you need instead.", token).ConfigureAwait(false);
            return new AskProposalDecision(proposal, 200, null);
        }

        /// <summary>
        /// Add the executive's reason, and a deadline if it wants one, to a proposal it made.
        /// </summary>
        /// <param name="caller">The run that made the proposal.</param>
        /// <param name="proposalId">Proposal id.</param>
        /// <param name="reason">Why the executive asks.</param>
        /// <param name="expiresInMinutes">Minutes until the offer lapses, or null for no deadline.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>200 with the proposal, 400 for a wrong value, 404 when the run did not make it, 409 when it is answered.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        public async Task<AskProposalDecision> ExplainAsync(AuthContext caller, string proposalId, string? reason, int? expiresInMinutes, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            if (String.IsNullOrWhiteSpace(reason) && !expiresInMinutes.HasValue) return Fail(null, 400, "Send a reason, a deadline, or both.");
            if (reason?.Length > MaxReasonLength) return Fail(null, 400, "Reason is longer than " + MaxReasonLength + " characters.");
            if (expiresInMinutes.HasValue && (expiresInMinutes.Value < 1 || expiresInMinutes.Value > 525600)) return Fail(null, 400, "ExpiresInMinutes must be 1 to 525600.");
            Proposal? proposal = String.IsNullOrEmpty(proposalId) || String.IsNullOrEmpty(caller.TenantId) ? null : await _Database.Proposals.ReadAsync(caller.TenantId, proposalId, token).ConfigureAwait(false);
            bool isOwn = proposal != null && (caller.EmployeeId != null && caller.EmployeeId == proposal.EmployeeId || caller.ConversationId != null && caller.ConversationId == proposal.ConversationId);
            if (!isOwn) return Fail(null, 404, _NotFound);
            if (proposal!.Status != ProposalStatusEnum.Pending) return Fail(proposal, 409, "It was already answered (" + proposal.Status + ").");
            DateTime? expires = expiresInMinutes.HasValue ? DateTime.UtcNow.AddMinutes(expiresInMinutes.Value) : null;
            if (!await _Database.Proposals.TryExplainAsync(proposal.TenantId!, proposal.Id, String.IsNullOrWhiteSpace(reason) ? null : reason.Trim(), expires, token).ConfigureAwait(false))
                return await LostAsync(proposal, token).ConfigureAwait(false);
            return new AskProposalDecision(await AnnounceAsync(proposal, token).ConfigureAwait(false), 200, null);
        }

        /// <summary>
        /// Take a request of an employee below the caller on: the act runs as the caller's own, in the lineage of the request,
        /// and the proposal names both employees.
        /// </summary>
        /// <param name="caller">The run of the manager.</param>
        /// <param name="proposalId">Proposal identifier.</param>
        /// <param name="reason">Why, for the employee that asked.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The decision: 200 with the executed or failed proposal; 400, 403, 404 or 409 otherwise.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="caller"/> is null.</exception>
        public async Task<AskProposalDecision> TakeOnAsync(AuthContext caller, string proposalId, string? reason, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            if (!CallerKinds.IsRun(caller) || String.IsNullOrEmpty(caller.TenantId)) return Fail(null, 403, "Only the run of a manager takes a request on.");
            if (reason?.Length > MaxReasonLength) return Fail(null, 400, "Reason is longer than " + MaxReasonLength + " characters.");
            Proposal? proposal = String.IsNullOrWhiteSpace(proposalId) ? null : await _Database.Proposals.ReadAsync(caller.TenantId, proposalId, token).ConfigureAwait(false);
            if (proposal == null) return Fail(null, 404, _NotFound);
            AuthorityResult<Employee> manager = await _Delegation.CheckTakeOnAsync(caller, proposal, token).ConfigureAwait(false);
            if (manager.Value == null) return new AskProposalDecision(null, manager.Status == EmployeeWriteStatusEnum.NotFound ? 404 : 403, manager.Message) { Code = manager.Code };
            if (proposal.Status != ProposalStatusEnum.Pending || await LapseAsync(proposal, token).ConfigureAwait(false)) return await LostAsync(proposal, token).ConfigureAwait(false);
            string? stale = _Actions.HasTool(proposal.ToolName) ? await _Rules.FindStaleAsync(proposal, token).ConfigureAwait(false) : "This version of Armada has no tool named " + proposal.ToolName + ".";
            if (stale != null) return await MarkStaleAsync(proposal, stale, token).ConfigureAwait(false);

            string? waits = await FindLandingRefusalAsync(proposal, token).ConfigureAwait(false);
            if (waits != null) return Fail(proposal, 409, waits);

            ProposalAnswer answer = new ProposalAnswer { EmployeeId = manager.Value.Id, Reason = String.IsNullOrWhiteSpace(reason) ? null : reason.Trim() };
            if (!await _Database.Proposals.TryAnswerAsync(proposal.TenantId!, proposal.Id, ProposalStatusEnum.Approved, answer, token).ConfigureAwait(false))
                return await LostAsync(proposal, token).ConfigureAwait(false);
            // The answer is stored: the act runs to its end even when the caller goes away.
            token = CancellationToken.None;
            DecisionTelemetry.TakenOn(McpToolAuthorizationRegistry.GetOrDefault(proposal.ToolName).ActionClass, proposal.CreatedUtc, DateTime.UtcNow);
            proposal = await AnnounceAsync(proposal, token).ConfigureAwait(false);

            // The call passes the authority check again as the manager's, with the people of the request behind it.
            AuthContext acting = McpCallerClaims.Read(McpCallerClaims.From(caller), caller.PrincipalDisplay)!;
            acting.EmployeeId = manager.Value.Id;
            acting.ConversationId = null;
            acting.MissionId = null;
            acting.LineageId = proposal.LineageId;
            return new AskProposalDecision(await CarryOutAsync(acting, proposal, "Your manager " + manager.Value.Name + " took on", token).ConfigureAwait(false), 200, null);
        }

        /// <summary>
        /// File an employee's request for an authority. It grants nothing; a person answers it.
        /// </summary>
        /// <param name="caller">The run of the employee.</param>
        /// <param name="request">The kind, its scopes and why.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The open proposal, or why not.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<AuthorityResult<Proposal>> RequestAuthorityAsync(AuthContext caller, AuthorityGrantRequest request, CancellationToken token = default)
        {
            AuthorityResult<Proposal> draft = await _Delegation.DraftRequestAsync(caller, request, token).ConfigureAwait(false);
            if (draft.Value == null) return draft;
            Proposal proposal = draft.Value;

            // The same request asked twice is one question to the person.
            ProposalQuery open = new ProposalQuery { TenantId = proposal.TenantId, EmployeeId = proposal.EmployeeId, ToolName = proposal.ToolName, Status = ProposalStatusEnum.Pending, OpenAtUtc = DateTime.UtcNow };
            Proposal? same = (await _Database.Proposals.EnumerateAsync(open, token).ConfigureAwait(false)).Objects.FirstOrDefault(p => p.ArgumentsText == proposal.ArgumentsText);
            if (same == null)
            {
                proposal.ExecutiveId = await _Rules.FindExecutiveAsync(proposal.TenantId!, proposal.EmployeeId, token).ConfigureAwait(false);
                Conversation? conversation = String.IsNullOrEmpty(caller.ConversationId) ? null : await _Conversations.ReadConversationInternalAsync(caller.ConversationId, token).ConfigureAwait(false);
                same = await _Conversations.CreateProposalAsync(conversation, proposal, true, token).ConfigureAwait(false);
            }

            AgentActScope.Proposed(same.Id);
            return AuthorityResult<Proposal>.Success(same);
        }

        /// <summary>
        /// Approve at once a proposal for a command on a host (O-26) that a person's standing approval reaches, in that person's
        /// name, and run it; null when none answers it, so that it waits in Needs You as before. The standing approval stands for
        /// the person and the elevation they gave when they turned it on, so every check of their own approval applies: the
        /// person is still an admin of the tenant and may approve the act, their account is not held, and on the Admiral's own
        /// host of more than one tenant they are a server admin. It answers nothing while a freeze holds the employee, its team,
        /// its lineage, the tenant or the server, nor a proposal raised through the remote-access Proxy. The proposal names the
        /// standing approval and the person, and an event records it.
        /// </summary>
        /// <param name="raisedBy">The run whose call raised the proposal.</param>
        /// <param name="proposal">The proposal, just filed and pending.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The executed or failed proposal, or null when it still waits.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<Proposal?> AutoApproveAsync(AuthContext raisedBy, Proposal proposal, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(raisedBy);
            ArgumentNullException.ThrowIfNull(proposal);
            if (proposal.Status != ProposalStatusEnum.Pending || proposal.Source != ProposalSourceEnum.Captain || proposal.OriginKey != null || String.IsNullOrEmpty(proposal.TenantId)) return null;
            if (raisedBy.IsRelayed) return null;
            HostCommandActKindEnum? kind = await HostCommandRule.KindOfAsync(_Database, proposal, token).ConfigureAwait(false);
            if (kind == null) return null;
            List<StandingApproval> reaching = await _Authority.Standing.FindReachingAsync(proposal.TenantId, proposal.EmployeeId, kind.Value, token).ConfigureAwait(false);
            if (reaching.Count == 0) return null;
            if (await new FreezeGate(_Database).FindHoldAsync(proposal.TenantId, proposal.EmployeeId, proposal.LineageId, token).ConfigureAwait(false) != null) return null;
            if (!_Actions.HasTool(proposal.ToolName) || await _Rules.FindStaleAsync(proposal, token).ConfigureAwait(false) != null) return null;

            foreach (StandingApproval approval in reaching)
            {
                AuthContext? grantor = await _Authority.Standing.ReadGrantorAsync(approval, token).ConfigureAwait(false);
                if (grantor == null || !await _Rules.MayApproveAsync(grantor, proposal, token).ConfigureAwait(false)) continue;
                if (await SecretDestinationRule.CheckApprovalAsync(_Database, grantor, proposal, token).ConfigureAwait(false) != null) continue;
                ActRefusal? refused = await HostCommandRule.CheckApprovalAsync(_Database, grantor, proposal, HostedMode, token).ConfigureAwait(false);
                if (refused != null)
                {
                    _Logging.Info(_Header + proposal.Id + " waits: standing approval " + approval.Id + " does not answer it (" + refused.Code + ")");
                    continue;
                }

                ProposalAnswer answer = AnswerOf(grantor, "Approved at once by the standing approval " + approval.Id + ".");
                answer.Client = null;
                answer.StandingApprovalId = approval.Id;
                if (!await _Database.Proposals.TryAnswerAsync(proposal.TenantId, proposal.Id, ProposalStatusEnum.Approved, answer, token).ConfigureAwait(false)) return null;
                // The answer is stored: the act runs to its end even when the caller goes away.
                token = CancellationToken.None;
                await _Authority.Standing.RecordUseAsync(approval, proposal, token).ConfigureAwait(false);
                _Logging.Info(_Header + proposal.Id + " (" + proposal.ToolName + ") approved at once by standing approval " + approval.Id + " of " + approval.GrantedByUserId);
                proposal = await AnnounceAsync(proposal, token).ConfigureAwait(false);
                return await _Actions.ExecuteProposalAsync(await ConversationOfAsync(proposal, token).ConfigureAwait(false), proposal, grantor, token).ConfigureAwait(false);
            }

            return null;
        }

        /// <summary>
        /// Close the offers whose deadline has passed. Nothing else lapses on its own.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The number that lapsed.</returns>
        public async Task<int> LapseDueAsync(CancellationToken token = default)
        {
            if (!_InterruptedSettled)
            {
                await SettleInterruptedAsync(_StartedUtc, token).ConfigureAwait(false);
                _InterruptedSettled = true;
            }

            int lapsed = 0;
            foreach (Proposal proposal in await _Database.Proposals.EnumerateLapsedAsync(DateTime.UtcNow, token).ConfigureAwait(false))
            {
                token.ThrowIfCancellationRequested();
                if (await LapseAsync(proposal, token).ConfigureAwait(false)) lapsed++;
            }

            return lapsed;
        }

        #endregion

        #region Internal-Methods

        // An act that was approved before this Admiral started runs no more. Left Approved, its mission would wait for ever.
        internal async Task<int> SettleInterruptedAsync(DateTime beforeUtc, CancellationToken token)
        {
            int settled = 0;
            foreach (Proposal listed in await _Database.Proposals.EnumerateApprovedBeforeAsync(beforeUtc, token).ConfigureAwait(false))
            {
                token.ThrowIfCancellationRequested();
                Proposal? proposal = await _Database.Proposals.ReadAsync(listed.TenantId!, listed.Id, token).ConfigureAwait(false);
                if (proposal == null || proposal.Status != ProposalStatusEnum.Approved) continue;
                AskExecutionOutcome outcome = new AskExecutionOutcome { Ok = false, ErrorText = _Interrupted };
                proposal = await _Actions.RecordOutcomeAsync(await ConversationOfAsync(proposal, token).ConfigureAwait(false), proposal, outcome, token).ConfigureAwait(false);
                _Logging.Warn(_Header + proposal.Id + " (" + proposal.ToolName + ") was approved and its act was cut short by a restart; it is now Failed");
                await GoOnAsync(proposal, proposal.Id + " (" + proposal.SummaryText + ") was approved, but " + _Interrupted, token).ConfigureAwait(false);
                if (proposal.OriginKey != null) await AskAgainAsync(proposal, token, true).ConfigureAwait(false);
                settled++;
            }

            return settled;
        }

        internal void UseAuthority(AuthorityService authority)
        {
            _Authority = authority;
            _Rules = new ProposalRules(_Database, authority);
            _Grants = new AuthorityGrantService(_Database, authority);
            _Delegation = new AuthorityDelegation(_Database, authority, _Grants);
        }

        #endregion

        #region Private-Methods

        private bool HostedMode
        {
            get { return _Authority.Settings?.HostedMode == true; }
        }

        // A person who may not approve is told who can, so the request does not stall with them.
        private async Task<string> CannotApproveAsync(AuthContext auth, Proposal proposal, CancellationToken token)
        {
            List<string> others = (await _Rules.ListApproversAsync(proposal, false, token).ConfigureAwait(false))
                .Where(a => a.Kind == AuthorityApproverKindEnum.Person && !String.Equals(a.Id, auth.UserId, StringComparison.Ordinal))
                .Select(a => a.Name).Distinct(StringComparer.Ordinal).Take(5).ToList();
            string who = others.Count == 0 ? "a tenant admin" : String.Join(", ", others);
            return "Your role does not cover this act, so you cannot approve it. You can deny it. Who can approve: " + who + ".";
        }

        private async Task<AskProposalDecision> ApproveCoreAsync(AuthContext auth, string? conversationId, string proposalId, string? reason, AuthorityGrantRequest? grant, string? argumentsBasis, CancellationToken token)
        {
            Proposal? proposal = await FindAsync(auth, conversationId, proposalId, token).ConfigureAwait(false);
            if (proposal == null) return Fail(null, 404, _NotFound);
            if (reason?.Length > MaxReasonLength) return Fail(proposal, 400, "Reason is longer than " + MaxReasonLength + " characters.");
            if (proposal.Status != ProposalStatusEnum.Pending) return await LostAsync(proposal, token).ConfigureAwait(false);
            if (await LapseAsync(proposal, token).ConfigureAwait(false)) return await LostAsync(proposal, token).ConfigureAwait(false);
            // The person approves what their client showed: a proposal that asks for something else by now waits for them again.
            string read = proposal.ArgumentsBasis;
            if (!String.IsNullOrWhiteSpace(argumentsBasis) && !String.Equals(argumentsBasis.Trim(), read, StringComparison.OrdinalIgnoreCase)) return Changed(proposal);
            string? stale = _Actions.HasTool(proposal.ToolName) ? await _Rules.FindStaleAsync(proposal, token).ConfigureAwait(false) : "This version of Armada has no tool named " + proposal.ToolName + ".";
            if (stale != null) return await MarkStaleAsync(proposal, stale, token).ConfigureAwait(false);
            if (!await _Rules.MayApproveAsync(auth, proposal, token).ConfigureAwait(false)) return Fail(proposal, 403, await CannotApproveAsync(auth, proposal, token).ConfigureAwait(false));
            string? relayRefusal = auth.IsRelayed ? RelayedTrafficGuard.RefuseCommand(proposal.ToolName) : null;
            if (relayRefusal != null) return Fail(proposal, 403, relayRefusal);
            ActRefusal? destination = await SecretDestinationRule.CheckApprovalAsync(_Database, auth, proposal, token).ConfigureAwait(false);
            if (destination != null) return new AskProposalDecision(proposal, 403, destination.Message) { Code = destination.Code };
            // A proposal that runs or stores a command on a host waits for the password, and stays pending until then (O-26).
            ActRefusal? hostCommand = await HostCommandRule.CheckApprovalAsync(_Database, auth, proposal, HostedMode, token).ConfigureAwait(false);
            if (hostCommand != null) return new AskProposalDecision(proposal, 403, hostCommand.Message) { Code = hostCommand.Code };
            ActRefusal? reorganization = await CompanyReorganizationService.CheckApprovalAsync(_Database, auth, proposal, token).ConfigureAwait(false);
            if (reorganization != null) return new AskProposalDecision(proposal, 403, reorganization.Message) { Code = reorganization.Code };
            string? waits = await FindLandingRefusalAsync(proposal, token).ConfigureAwait(false);
            if (waits != null) return Fail(proposal, 409, waits);
            bool asksAuthority = proposal.ToolName == AuthorityDelegation.RequestTool;
            if (asksAuthority)
            {
                if (grant == null) return Fail(proposal, 400, "This asks for an authority, so there is nothing to approve once. Use approve and allow, or deny it.");
                AuthorityResult<AuthorityItem> check = await _Grants.CheckGrantAsync(auth, proposal.EmployeeId!, grant, token).ConfigureAwait(false);
                if (check.Value == null) return Fail(proposal, check.Status == EmployeeWriteStatusEnum.Invalid ? 409 : 403, check.Message);
            }

            if (!await _Database.Proposals.TryAnswerAsync(proposal.TenantId!, proposal.Id, ProposalStatusEnum.Approved, AnswerOf(auth, reason), token).ConfigureAwait(false))
                return await LostAsync(proposal, token).ConfigureAwait(false);
            // The answer is stored: the act runs to its end even when the caller goes away.
            token = CancellationToken.None;
            proposal = await AnnounceAsync(proposal, token).ConfigureAwait(false);
            // An edit that landed between the check and the answer is not run: nothing runs that was not checked.
            if (!String.Equals(proposal.ArgumentsBasis, read, StringComparison.Ordinal))
            {
                AskExecutionOutcome moved = new AskExecutionOutcome { Ok = false, ErrorText = ChangedText };
                proposal = await _Actions.RecordOutcomeAsync(await ConversationOfAsync(proposal, token).ConfigureAwait(false), proposal, moved, token).ConfigureAwait(false);
                return new AskProposalDecision(proposal, 409, ChangedText) { Code = ProposalChangedCode };
            }

            string? notGranted = null;
            if (grant != null)
            {
                AuthorityResult<AuthorityItem> granted = await _Grants.GrantAsync(auth, proposal.EmployeeId!, grant, token).ConfigureAwait(false);
                proposal.GrantedItemId = granted.Value?.Id;
                if (granted.Value == null) notGranted = "Approved once. The authority was not created: " + granted.Message;
            }

            if (asksAuthority)
            {
                AskExecutionOutcome granted = new AskExecutionOutcome { Ok = proposal.GrantedItemId != null, ResultText = proposal.GrantedItemId == null ? null : "Granted as " + proposal.GrantedItemId + ".", ErrorText = notGranted };
                proposal = await _Actions.RecordOutcomeAsync(await ConversationOfAsync(proposal, token).ConfigureAwait(false), proposal, granted, token).ConfigureAwait(false);
                await GoOnAsync(proposal, proposal.Id + " (" + proposal.SummaryText + ") was answered. " + (granted.Ok ? "You hold the authority now. Go on with the work that needed it." : notGranted), token).ConfigureAwait(false);
                return new AskProposalDecision(proposal, 200, notGranted);
            }

            proposal = await CarryOutAsync(auth, proposal, "The user approved", token).ConfigureAwait(false);
            return new AskProposalDecision(proposal, 200, notGranted);
        }

        private async Task<Proposal> CarryOutAsync(AuthContext auth, Proposal proposal, string who, CancellationToken token)
        {
            Conversation? conversation = await ConversationOfAsync(proposal, token).ConfigureAwait(false);
            AskExecutionOutcome? landed = await FindLandedAsync(proposal, token).ConfigureAwait(false);
            if (landed == null && proposal.OriginKey != null && Landing != null) landed = await LandAsync(auth, proposal, token).ConfigureAwait(false);
            proposal = landed != null
                ? await _Actions.RecordOutcomeAsync(conversation, proposal, landed, token).ConfigureAwait(false)
                : await _Actions.ExecuteProposalAsync(conversation, proposal, auth, token).ConfigureAwait(false);

            string outcome = proposal.Status == ProposalStatusEnum.Executed
                ? "It ran successfully. Result: " + Clip(proposal.ResultText, 2000)
                : "It failed: " + Clip(proposal.ErrorText ?? proposal.ResultText, 1000);
            await GoOnAsync(proposal, who + " " + proposal.Id + " (" + proposal.SummaryText + "). " + outcome
                + (String.IsNullOrEmpty(proposal.DecisionReason) ? String.Empty : " They wrote: " + proposal.DecisionReason)
                + " Continue the conversation: tell the user in one or two sentences what happened and what to expect next. Do not repeat the action.", token).ConfigureAwait(false);
            return proposal;
        }

        private async Task<Proposal?> FindAsync(AuthContext auth, string? conversationId, string proposalId, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(auth);
            if (String.IsNullOrWhiteSpace(proposalId) || String.IsNullOrEmpty(auth.TenantId)) return null;
            Proposal? proposal = await _Database.Proposals.ReadAsync(auth.TenantId, proposalId, token).ConfigureAwait(false);
            if (proposal == null || conversationId != null && !String.Equals(proposal.ConversationId, conversationId, StringComparison.Ordinal)) return null;
            if (!await _Rules.MayDenyAsync(auth, proposal, token).ConfigureAwait(false)) return null;
            _Conversations.Decorate(proposal);
            return proposal;
        }

        // Work that builds on another piece lands after it. The card stays open until then.
        private async Task<string?> FindLandingRefusalAsync(Proposal proposal, CancellationToken token)
        {
            if (proposal.OriginKey == null || proposal.MissionId == null) return null;
            Mission? mission = await ProposalRules.ReadMissionAsync(_Database, proposal, proposal.MissionId, token).ConfigureAwait(false);
            return mission == null ? null : await new HeldLandingTree(_Database).FindRefusalAsync(mission, token).ConfigureAwait(false);
        }

        // A denied piece never lands, so what builds on it stops, and nobody is asked about it any more.
        private async Task StopChildrenAsync(Proposal denied)
        {
            if (Admiral == null || denied.OriginKey == null || denied.MissionId == null) return;
            // The answer is stored: this runs to its end even when the caller goes away.
            CancellationToken token = CancellationToken.None;
            try
            {
                Mission? mission = await ProposalRules.ReadMissionAsync(_Database, denied, denied.MissionId, token).ConfigureAwait(false);
                if (mission == null) return;
                foreach (Mission child in await new HeldLandingTree(_Database).StopChildrenAsync(Admiral, mission, token).ConfigureAwait(false))
                {
                    ProposalQuery open = new ProposalQuery { TenantId = denied.TenantId, MissionId = child.Id, Status = ProposalStatusEnum.Pending };
                    foreach (Proposal card in (await _Database.Proposals.EnumerateAsync(open, token).ConfigureAwait(false)).Objects)
                    {
                        ProposalAnswer closed = new ProposalAnswer { Reason = "\"" + mission.Title + "\", which it builds on, was denied." };
                        if (await _Database.Proposals.TryAnswerAsync(card.TenantId!, card.Id, ProposalStatusEnum.Stale, closed, token).ConfigureAwait(false)) await AnnounceAsync(card, token).ConfigureAwait(false);
                    }
                }
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "could not stop everything that builds on denied mission " + denied.MissionId + ": " + ex.Message);
            }
        }

        // What the approver of a landing asked for happens already or has happened, because somebody allowed it elsewhere. That is
        // not a failure, and nothing is run. Null when there is something to land.
        private async Task<AskExecutionOutcome?> FindLandedAsync(Proposal proposal, CancellationToken token)
        {
            if (Landing == null || proposal.BasisReference == null || !String.Equals(proposal.ToolName, HeldLandingDenials.LandingToolName, StringComparison.Ordinal)) return null;
            Mission? mission = await ProposalRules.ReadMissionAsync(_Database, proposal, proposal.BasisReference, token).ConfigureAwait(false);
            if (mission == null) return null;
            string? text = null;
            if (Landing.IsLanding(mission.Id)) text = LandingService.InProgressText;
            else if (mission.Status == MissionStatusEnum.Complete) text = "This mission is already complete, so nothing was left to land.";
            else if (mission.Status == MissionStatusEnum.PullRequestOpen) text = "The pull request of this mission is already open, so nothing was left to land.";
            return text == null ? null : new AskExecutionOutcome { Ok = true, ResultText = text };
        }

        // Runs the landing the approver allowed. The release is recorded first, so a landing that fails can be retried without asking.
        private async Task<AskExecutionOutcome> LandAsync(AuthContext auth, Proposal proposal, CancellationToken token)
        {
            AskExecutionOutcome outcome = new AskExecutionOutcome { Ok = false };
            Mission? mission = await ProposalRules.ReadMissionAsync(_Database, proposal, proposal.MissionId, token).ConfigureAwait(false);
            if (mission == null)
            {
                outcome.ErrorText = "The mission no longer exists.";
                return outcome;
            }

            try
            {
                await HeldLandings.ReleaseAsync(_Database, auth, mission, token).ConfigureAwait(false);
                outcome.Ok = await Landing!.RetryLandingAsync(mission.Id, mission.TenantId, token).ConfigureAwait(false);
                Mission? after = await _Database.Missions.ReadAsync(mission.Id, token).ConfigureAwait(false);
                outcome.ResultText = "Mission status: " + after?.Status;
                if (!outcome.Ok) outcome.ErrorText = String.IsNullOrWhiteSpace(after?.FailureReason) ? "The landing did not complete. " + outcome.ResultText : after.FailureReason;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                outcome.Ok = false;
                outcome.ErrorText = ex.Message;
            }

            return outcome;
        }

        private static AskProposalDecision Changed(Proposal proposal)
        {
            return new AskProposalDecision(proposal, 409, ChangedText) { Code = ProposalChangedCode };
        }

        private async Task<AskProposalDecision> MarkStaleAsync(Proposal proposal, string reason, CancellationToken token)
        {
            if (!await _Database.Proposals.TryAnswerAsync(proposal.TenantId!, proposal.Id, ProposalStatusEnum.Stale, new ProposalAnswer { Reason = reason }, token).ConfigureAwait(false))
                return await LostAsync(proposal, token).ConfigureAwait(false);
            // The answer is stored: asking again runs to its end even when the caller goes away, because nothing asks later.
            token = CancellationToken.None;
            DecisionTelemetry.ProposalStale(proposal.CreatedUtc, DateTime.UtcNow);
            proposal = await AnnounceAsync(proposal, token).ConfigureAwait(false);
            await GoOnAsync(proposal, proposal.Id + " (" + proposal.SummaryText + ") was approved too late and did not run. " + reason + " Look at how things are now, and ask again if it is still needed.", token).ConfigureAwait(false);
            if (proposal.OriginKey != null) await AskAgainAsync(proposal, token).ConfigureAwait(false);
            return new AskProposalDecision(proposal, 409, "This ask is out of date, so nothing ran. " + reason) { Code = "Stale" };
        }

        // A held landing has no employee waiting that could ask again, so the Admiral asks about the work as it is now.
        // After a restart the work may be unchanged, so the new question names the old one to be a question of its own.
        private async Task AskAgainAsync(Proposal old, CancellationToken token, bool interrupted = false)
        {
            Mission? mission = await ProposalRules.ReadMissionAsync(_Database, old, old.MissionId, token).ConfigureAwait(false);
            if (mission == null || !EffectiveLanding.IsHeld(mission)) return;
            List<DiffStatEntry> files = DiffStatReader.Read(mission.DiffSnapshot);
            Proposal next = new Proposal
            {
                TenantId = old.TenantId, UserId = old.UserId, EmployeeId = old.EmployeeId, ExecutiveId = old.ExecutiveId, LineageId = old.LineageId, MissionId = old.MissionId,
                ToolName = old.ToolName, ArgumentsText = old.ArgumentsText, SummaryText = old.SummaryText, Source = old.Source, Status = ProposalStatusEnum.Pending,
                Reason = old.Reason, MissingKind = old.MissingKind, OriginKey = LandingProposalService.OriginOf(mission.Id, mission.StartedUtc, mission.CommitHash) + (interrupted ? ":" + old.Id : ""),
                BasisKind = ProposalBasisEnum.BranchHead, BasisReference = mission.Id, BasisValue = mission.CommitHash, DiffText = LandingProposalService.Cut(mission.DiffSnapshot),
                FilesChanged = files.Count, LinesAdded = files.Sum(f => f.Added), LinesRemoved = files.Sum(f => f.Removed)
            };
            await LandingProposalService.FileAsync(_Database, _Conversations, await ConversationOfAsync(old, token).ConfigureAwait(false), next, token).ConfigureAwait(false);
        }

        private async Task<bool> LapseAsync(Proposal proposal, CancellationToken token)
        {
            if (proposal.Status != ProposalStatusEnum.Pending || !proposal.ExpiresUtc.HasValue || proposal.ExpiresUtc.Value > DateTime.UtcNow) return false;
            if (!await _Database.Proposals.TryAnswerAsync(proposal.TenantId!, proposal.Id, ProposalStatusEnum.Expired, new ProposalAnswer(), token).ConfigureAwait(false)) return false;
            proposal = await AnnounceAsync(proposal, token).ConfigureAwait(false);
            if (Parking != null && proposal.MissionId != null && proposal.OriginKey == null) await Parking.ResumeAsync(proposal, token).ConfigureAwait(false);
            return true;
        }

        private async Task<AskProposalDecision> LostAsync(Proposal proposal, CancellationToken token)
        {
            Proposal now = await _Database.Proposals.ReadAsync(proposal.TenantId!, proposal.Id, token).ConfigureAwait(false) ?? proposal;
            _Conversations.Decorate(now);
            if (now.Status == ProposalStatusEnum.Expired) return Fail(now, 409, "The offer has lapsed. It was never answered.");
            AlreadyAnsweredDetail? given = await new GivenAnswerReader(_Database).ReadAsync(now.TenantId, now.Id, token).ConfigureAwait(false);
            if (given != null) return new AskProposalDecision(now, 409, given.ToMessage(null) + " Your answer was not saved.") { Code = given.Code };
            return Fail(now, 409, "Proposal is not pending (status " + now.Status + ")");
        }

        private async Task<Proposal> AnnounceAsync(Proposal proposal, CancellationToken token)
        {
            Proposal stored = await _Database.Proposals.ReadAsync(proposal.TenantId!, proposal.Id, token).ConfigureAwait(false) ?? proposal;
            Conversation? conversation = await ConversationOfAsync(stored, token).ConfigureAwait(false);
            _Conversations.AnnounceProposal(conversation, stored);
            if (conversation != null) await _Actions.PostCardUpdateAsync(conversation, stored, token).ConfigureAwait(false);
            return stored;
        }

        private async Task GoOnAsync(Proposal proposal, string note, CancellationToken token)
        {
            if (proposal.Source != ProposalSourceEnum.Captain) return;
            try
            {
                if (Parking != null && proposal.MissionId != null && proposal.OriginKey == null) await Parking.ResumeAsync(proposal, token).ConfigureAwait(false);
                if (Wake != null && proposal.ConversationId.Length > 0) await Wake.WakeAsync(proposal.ConversationId, note, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // The answer stands and is stored; the executive reads it in its next turn.
                _Logging.Warn(_Header + "could not wake the executive after " + proposal.Id + ": " + ex.Message);
            }
        }

        private async Task<Conversation?> ConversationOfAsync(Proposal proposal, CancellationToken token)
        {
            return proposal.ConversationId.Length == 0 ? null : await _Conversations.ReadConversationInternalAsync(proposal.ConversationId, token).ConfigureAwait(false);
        }

        private static ProposalAnswer AnswerOf(AuthContext auth, string? reason)
        {
            return new ProposalAnswer
            {
                UserId = auth.UserId,
                Client = auth.CredentialClient,
                CredentialId = CallerKinds.IsPerson(auth) ? null : auth.CredentialId,
                Reason = String.IsNullOrWhiteSpace(reason) ? null : reason.Trim()
            };
        }

        private static AskProposalDecision Fail(Proposal? proposal, int status, string message)
        {
            return new AskProposalDecision(proposal, status, message);
        }

        private static string Clip(string? text, int length)
        {
            if (String.IsNullOrEmpty(text)) return "(none)";
            return text.Length <= length ? text : text.Substring(0, length) + "...";
        }

        #endregion
    }
}
