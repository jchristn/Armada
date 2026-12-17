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
        public AskThreadDetail? Detail { get; set; } = null;

        /// <summary>
        /// Every tracked work item, newest first.
        /// </summary>
        public List<AskTrackedWork> TrackedWork { get; set; } = new List<AskTrackedWork>();

        /// <summary>
        /// Every pending proposal, oldest first.
        /// </summary>
        public List<AskActionProposal> PendingProposals { get; set; } = new List<AskActionProposal>();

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
        /// <param name="threadId">Thread ID.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The state; Detail is null when the thread was not found.</returns>
        /// <exception cref="ArgumentNullException">Thrown when client or threadId is null.</exception>
        public static async Task<AskThreadState> ReadAsync(ArmadaClient client, string threadId, CancellationToken token = default)
        {
            if (client == null) throw new ArgumentNullException(nameof(client));
            if (String.IsNullOrEmpty(threadId)) throw new ArgumentNullException(nameof(threadId));
            AskThreadState state = new AskThreadState();
            state.Detail = await client.Ask.GetThreadAsync(threadId, token).ConfigureAwait(false);
            if (state.Detail == null) return state;

            if (state.Detail.TrackedWorkCount > 0)
            {
                state.TrackedWork = await ArmadaPaging.ReadAllAsync(Query(null, EnumerationOrderEnum.CreatedDescending), (query, t) => client.Ask.EnumerateWorkAsync(threadId, query, t), token: token).ConfigureAwait(false);
            }

            if (state.Detail.PendingProposalCount > 0)
            {
                state.PendingProposals = await ArmadaPaging.ReadAllAsync(Query(AskProposalStatusEnum.Pending.ToString(), EnumerationOrderEnum.CreatedAscending), (query, t) => client.Ask.EnumerateProposalsAsync(threadId, query, t), token: token).ConfigureAwait(false);
            }

            if (state.Detail.PendingCliPermissionCount > 0)
            {
                CliPermissionRequestEnumerateRequest pending = new CliPermissionRequestEnumerateRequest();
                pending.ThreadId = threadId;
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
