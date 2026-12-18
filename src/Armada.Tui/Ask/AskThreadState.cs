namespace Armada.Tui.Ask
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// A thread's detail plus the collections the conversation view needs, each read from its paged enumeration: the
    /// tracked work, the pending proposals, and the pending CLI permission requests. Every page is requested
    /// explicitly until the server's TotalRecords is reached, so nothing is taken from a first page as if it were all.
    /// </summary>
    public class AskThreadState
    {
        #region Public-Members

        /// <summary>
        /// Rows requested per page.
        /// </summary>
        public const int PageSize = 100;

        /// <summary>
        /// The thread detail (counts and running turn).
        /// </summary>
        public ConversationDetail? Detail { get; set; } = null;

        /// <summary>
        /// Every tracked work item, newest first.
        /// </summary>
        public List<TrackedWork> TrackedWork { get; set; } = new List<TrackedWork>();

        /// <summary>
        /// Every pending proposal, oldest first.
        /// </summary>
        public List<Proposal> PendingProposals { get; set; } = new List<Proposal>();

        /// <summary>
        /// Every pending CLI permission request of the thread, newest first.
        /// </summary>
        public List<CliPermissionRequest> PendingCliPermissions { get; set; } = new List<CliPermissionRequest>();

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public AskThreadState()
        {
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Read a thread's detail and its collections.
        /// </summary>
        /// <param name="client">API client.</param>
        /// <param name="conversationId">Thread ID.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The state; Detail is null when the thread was not found.</returns>
        /// <exception cref="ArgumentNullException">Thrown when client or conversationId is null.</exception>
        public static async Task<AskThreadState> ReadAsync(ArmadaClient client, string conversationId, CancellationToken token = default)
        {
            if (client == null) throw new ArgumentNullException(nameof(client));
            if (String.IsNullOrEmpty(conversationId)) throw new ArgumentNullException(nameof(conversationId));
            AskThreadState state = new AskThreadState();
            state.Detail = await client.Conversations.GetAsync(conversationId, token).ConfigureAwait(false);
            if (state.Detail == null) return state;

            if (state.Detail.TrackedWorkCount > 0)
            {
                state.TrackedWork = await ArmadaPaging.ReadAllAsync(Query(null, EnumerationOrderEnum.CreatedDescending), (query, t) => client.Conversations.EnumerateWorkAsync(conversationId, query, t), token: token).ConfigureAwait(false);
            }

            if (state.Detail.PendingProposalCount > 0)
            {
                state.PendingProposals = await ArmadaPaging.ReadAllAsync(Query(ProposalStatusEnum.Pending.ToString(), EnumerationOrderEnum.CreatedAscending), (query, t) => client.Conversations.EnumerateProposalsAsync(conversationId, query, t), token: token).ConfigureAwait(false);
            }

            if (state.Detail.PendingCliPermissionCount > 0)
            {
                CliPermissionRequestEnumerateRequest pending = new CliPermissionRequestEnumerateRequest();
                pending.ConversationId = conversationId;
                pending.Status = CliPermissionRequestStatusEnum.Pending.ToString();
                state.PendingCliPermissions = await ArmadaPaging.ReadAllAsync(pending, (query, t) => client.CliPermissions.ListRequestsAsync(query, t), token: token).ConfigureAwait(false);
            }

            return state;
        }

        #endregion

        #region Private-Methods

        private static EnumerationQuery Query(string? status, EnumerationOrderEnum order)
        {
            EnumerationQuery query = new EnumerationQuery();
            query.Status = status;
            query.Order = order;
            return query;
        }

        #endregion
    }
}
