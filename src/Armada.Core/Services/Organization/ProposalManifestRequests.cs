namespace Armada.Core.Services.Organization
{
    using System;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Ask;
    using Armada.Core.Services.Authority;

    /// <summary>
    /// Files the steps of a manifest apply that a run of an employee may not do itself as one pending apply_manifest proposal
    /// in Needs You. Approving it applies the manifest, limited to the employees whose steps wait, as the person who approves.
    /// The same request asked twice is one question.
    /// </summary>
    public sealed class ProposalManifestRequests : IManifestRequests
    {
        #region Public-Members

        /// <summary>
        /// Name of the tool the proposal runs when it is approved.
        /// </summary>
        public const string ToolName = "apply_manifest";

        #endregion

        #region Private-Members

        private static readonly JsonSerializerOptions _Json = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        private readonly DatabaseDriver _Database;
        private readonly ConversationService _Conversations;
        private readonly ProposalRules _Rules;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="conversations">Conversation service, which files proposals.</param>
        /// <param name="authority">Authority service.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public ProposalManifestRequests(DatabaseDriver database, ConversationService conversations, AuthorityService authority)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Conversations = conversations ?? throw new ArgumentNullException(nameof(conversations));
            ArgumentNullException.ThrowIfNull(authority);
            _Rules = new ProposalRules(database, authority);
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task<string?> FileAsync(AuthContext caller, ManifestApplyRequest request, string summary, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            if (String.IsNullOrEmpty(caller.EmployeeId)) return null;
            string tenantId = String.IsNullOrEmpty(caller.TenantId) ? Constants.DefaultTenantId : caller.TenantId;
            Proposal proposal = new Proposal
            {
                TenantId = tenantId,
                UserId = caller.UserId,
                ToolName = ToolName,
                ArgumentsText = JsonSerializer.Serialize(new ManifestApplyRequest { Manifest = request.Manifest, Reason = request.Reason, Only = request.Only }, _Json),
                SummaryText = summary,
                Source = ProposalSourceEnum.Captain,
                Status = ProposalStatusEnum.Pending,
                EmployeeId = caller.EmployeeId,
                TurnId = caller.TurnId,
                LineageId = caller.LineageId,
                MissionId = caller.MissionId,
                Reason = AuthorityReasonEnum.NotGranted,
                ReasonText = request.Reason
            };

            ProposalQuery open = new ProposalQuery { TenantId = tenantId, EmployeeId = caller.EmployeeId, ToolName = ToolName, Status = ProposalStatusEnum.Pending, OpenAtUtc = DateTime.UtcNow };
            Proposal? same = (await _Database.Proposals.EnumerateAsync(open, token).ConfigureAwait(false)).Objects.FirstOrDefault(p => p.ArgumentsText == proposal.ArgumentsText);
            if (same != null) return same.Id;
            proposal.ExecutiveId = await _Rules.FindExecutiveAsync(tenantId, caller.EmployeeId, token).ConfigureAwait(false);
            Conversation? conversation = String.IsNullOrEmpty(caller.ConversationId) ? null : await _Conversations.ReadConversationInternalAsync(caller.ConversationId, token).ConfigureAwait(false);
            Proposal filed = await _Conversations.CreateProposalAsync(conversation, proposal, true, token).ConfigureAwait(false);
            return filed.Id;
        }

        #endregion
    }
}
