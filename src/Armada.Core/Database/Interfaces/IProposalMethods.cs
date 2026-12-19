namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for proposals (proposals).
    /// </summary>
    public interface IProposalMethods
    {
        /// <summary>
        /// Create a proposal. One whose OriginKey is stored already is not filed twice.
        /// </summary>
        /// <param name="proposal">Proposal. TenantId is required.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The created proposal, or the stored one with the same OriginKey.</returns>
        Task<Proposal> CreateAsync(Proposal proposal, CancellationToken token = default);

        /// <summary>
        /// Read a proposal.
        /// </summary>
        /// <param name="tenantId">Tenant identifier.</param>
        /// <param name="id">Proposal identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The proposal, or null.</returns>
        Task<Proposal?> ReadAsync(string tenantId, string id, CancellationToken token = default);

        /// <summary>
        /// Update every mutable field of a proposal (message link, status, reason, deadline, result, error, decision, execution time).
        /// </summary>
        /// <param name="proposal">Proposal with updated fields.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The updated proposal.</returns>
        Task<Proposal> UpdateAsync(Proposal proposal, CancellationToken token = default);

        /// <summary>
        /// Atomically move a proposal from one status to another (compare-and-set), recording the decision. Exactly one
        /// of several concurrent callers succeeds, which makes approve, reject, and expire mutually exclusive.
        /// </summary>
        /// <param name="tenantId">Tenant identifier.</param>
        /// <param name="id">Proposal identifier.</param>
        /// <param name="from">Required current status.</param>
        /// <param name="to">New status.</param>
        /// <param name="decidedByUserId">Deciding user, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when this call performed the transition.</returns>
        Task<bool> TryTransitionAsync(string tenantId, string id, ProposalStatusEnum from, ProposalStatusEnum to, string? decidedByUserId, CancellationToken token = default);

        /// <summary>
        /// Answer a pending proposal (compare-and-set), recording who answered, from where and why. Exactly one of several
        /// concurrent callers succeeds.
        /// </summary>
        /// <param name="tenantId">Tenant identifier.</param>
        /// <param name="id">Proposal identifier.</param>
        /// <param name="to">New status.</param>
        /// <param name="answer">Who answered and how.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when this call answered it.</returns>
        Task<bool> TryAnswerAsync(string tenantId, string id, ProposalStatusEnum to, ProposalAnswer answer, CancellationToken token = default);

        /// <summary>
        /// Add a reason, a deadline or both to a pending proposal. What is null is left as it is.
        /// </summary>
        /// <param name="tenantId">Tenant identifier.</param>
        /// <param name="id">Proposal identifier.</param>
        /// <param name="reason">Why the executive asks, or null.</param>
        /// <param name="expiresUtc">When the offer lapses, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when it is no longer pending.</returns>
        Task<bool> TryExplainAsync(string tenantId, string id, string? reason, DateTime? expiresUtc, CancellationToken token = default);

        /// <summary>
        /// Change what a pending proposal asks for: the person's edit before approving it (a hire request, AG-3.1).
        /// </summary>
        /// <param name="tenantId">Tenant identifier.</param>
        /// <param name="id">Proposal identifier.</param>
        /// <param name="argumentsText">The new tool arguments.</param>
        /// <param name="summaryText">The new summary.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when the proposal was pending and changed.</returns>
        Task<bool> TryEditAsync(string tenantId, string id, string argumentsText, string summaryText, CancellationToken token = default);

        /// <summary>
        /// Read a conversation's proposals, oldest first, optionally filtered by status.
        /// </summary>
        /// <param name="tenantId">Tenant identifier.</param>
        /// <param name="conversationId">Conversation identifier.</param>
        /// <param name="status">Status filter, or null for all.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Proposals.</returns>
        Task<List<Proposal>> EnumerateByConversationAsync(string tenantId, string conversationId, ProposalStatusEnum? status, CancellationToken token = default);

        /// <summary>
        /// Read pending proposals of every tenant created before a cutoff (expiry sweep).
        /// </summary>
        /// <param name="cutoffUtc">Creation cutoff.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Pending proposals older than the cutoff.</returns>
        Task<List<Proposal>> EnumeratePendingBeforeAsync(DateTime cutoffUtc, CancellationToken token = default);

        /// <summary>
        /// Read the proposals of every tenant that were approved before a time and have no outcome yet.
        /// </summary>
        /// <param name="cutoffUtc">Time of the approval to read up to.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Approved proposals without an outcome, the oldest approval first.</returns>
        Task<List<Proposal>> EnumerateApprovedBeforeAsync(DateTime cutoffUtc, CancellationToken token = default);

        /// <summary>
        /// Read pending offers of every tenant whose deadline has passed.
        /// </summary>
        /// <param name="nowUtc">The present time.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Lapsed offers, the oldest deadline first, at most 1000.</returns>
        Task<List<Proposal>> EnumerateLapsedAsync(DateTime nowUtc, CancellationToken token = default);

        /// <summary>
        /// Read one page of proposals that match a query, without their diffs. Paged and counted in the database.
        /// </summary>
        /// <param name="query">Filters and paging.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page of proposals.</returns>
        Task<EnumerationResult<Proposal>> EnumerateAsync(ProposalQuery query, CancellationToken token = default);

        /// <summary>
        /// The proposals whose "approve and allow from now on" created the authority items named, by item id.
        /// </summary>
        /// <param name="tenantId">Tenant identifier.</param>
        /// <param name="employeeId">Employee that holds the items.</param>
        /// <param name="itemIds">Authority item ids.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Proposal id by item id; items no proposal created are left out.</returns>
        Task<Dictionary<string, string>> ReadGrantSourcesAsync(string tenantId, string employeeId, IReadOnlyCollection<string> itemIds, CancellationToken token = default);

        /// <summary>
        /// How often an employee's proposals for one tool were approved and denied.
        /// </summary>
        /// <param name="tenantId">Tenant identifier.</param>
        /// <param name="employeeId">Employee that proposed.</param>
        /// <param name="toolName">Tool.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The counts.</returns>
        Task<ProposalTally> CountAnswersAsync(string tenantId, string employeeId, string toolName, CancellationToken token = default);

        /// <summary>
        /// Read one page of a conversation's proposals. CreatedAscending is oldest first, CreatedDescending (the default) newest
        /// first; the id breaks ties. The page is cut in the database and TotalRecords counts every matching row.
        /// </summary>
        /// <param name="tenantId">Tenant identifier.</param>
        /// <param name="conversationId">Conversation identifier.</param>
        /// <param name="status">Only proposals with this status, or null for every status.</param>
        /// <param name="query">Page number, page size (1 to 1000), and order.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page of proposals.</returns>
        Task<EnumerationResult<Proposal>> EnumeratePageByConversationAsync(string tenantId, string conversationId, ProposalStatusEnum? status, EnumerationQuery query, CancellationToken token = default);

        /// <summary>
        /// Count a conversation's proposals.
        /// </summary>
        /// <param name="tenantId">Tenant identifier.</param>
        /// <param name="conversationId">Conversation identifier.</param>
        /// <param name="status">Only proposals with this status, or null for every status.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The number of proposals.</returns>
        Task<long> CountByConversationAsync(string tenantId, string conversationId, ProposalStatusEnum? status, CancellationToken token = default);
    }
}
