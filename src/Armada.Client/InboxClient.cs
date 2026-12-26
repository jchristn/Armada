namespace Armada.Client
{
    using System;
    using System.Collections.Generic;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Http;
    using Armada.Client.Models;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Inbox API calls (dashboard <c>api/client.ts</c> parity).
    /// </summary>
    public sealed class InboxClient
    {
        #region Private-Members

        private readonly ArmadaTransport _Transport;

        #endregion

        #region Constructors-and-Factories

        internal InboxClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Dashboard <c>getInbox</c>: GET '/api/v1/inbox'.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getInbox")]
        public Task<List<InboxItem>?> GetAsync(CancellationToken token = default)
        {
            return _Transport.EnumerateAllAsync<InboxItem>("/api/v1/inbox/enumerate", null, token);
        }

        /// <summary>
        /// POST /api/v1/inbox/enumerate with the status Snoozed: what the caller put aside and did not come back yet.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The items.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getSnoozedInbox")]
        public Task<List<InboxItem>?> GetSnoozedAsync(CancellationToken token = default)
        {
            return _Transport.EnumerateAllAsync<InboxItem>("/api/v1/inbox/enumerate", new Dictionary<string, object?> { ["Status"] = nameof(InboxStatusEnum.Snoozed) }, token);
        }

        /// <summary>
        /// Dashboard <c>getInboxItem</c>: GET `/api/v1/inbox/${id}`. The answers an item takes, and for a proposal what approving
        /// it would allow.
        /// </summary>
        /// <param name="id">Item identifier, the EntityId of the list.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getInboxItem")]
        public Task<InboxItemDetail?> GetItemAsync(string id, CancellationToken token = default)
        {
            return _Transport.GetAsync<InboxItemDetail>($"/api/v1/inbox/{ArmadaQueryString.Escape(id)}", null, token);
        }

        /// <summary>
        /// Dashboard <c>answerInboxItem</c>: POST `/api/v1/inbox/${id}/answer`. An approval runs the act, so this waits up to two
        /// minutes.
        /// </summary>
        /// <param name="id">Item identifier.</param>
        /// <param name="answer">One of the item's options, with a reason if there is one.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("answerInboxItem")]
        public Task<InboxAnswer?> AnswerAsync(string id, InboxAnswerRequest answer, CancellationToken token = default)
        {
            return _Transport.PostAsync<InboxAnswer>($"/api/v1/inbox/{ArmadaQueryString.Escape(id)}/answer", answer, ArmadaRequestOptions.WithTimeout(120000), token);
        }

        /// <summary>
        /// Dashboard <c>snoozeInboxItem</c>: POST `/api/v1/inbox/${id}/snooze`. Hides the item from the caller's own inbox.
        /// </summary>
        /// <param name="id">Item identifier.</param>
        /// <param name="minutes">Minutes to hide it, or 0 to show it again.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("snoozeInboxItem")]
        public Task<InboxSnooze?> SnoozeAsync(string id, int minutes = 1440, CancellationToken token = default)
        {
            return _Transport.PostAsync<InboxSnooze>($"/api/v1/inbox/{ArmadaQueryString.Escape(id)}/snooze", new { Minutes = minutes }, null, token);
        }

        /// <summary>
        /// GET /api/v1/inbox/preferences: the caller's delivery preferences, each tier filled with its default when unset.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The preferences.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getDeliveryPreferences")]
        public Task<DeliveryPreferences?> GetPreferencesAsync(CancellationToken token = default)
        {
            return _Transport.GetAsync<DeliveryPreferences>("/api/v1/inbox/preferences", null, token);
        }

        /// <summary>
        /// PUT /api/v1/inbox/preferences: replace the caller's delivery preferences.
        /// </summary>
        /// <param name="preferences">Tiers, kinds and quiet hours.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The preferences as stored.</returns>
        /// <exception cref="ArgumentNullException">Thrown when preferences is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("setDeliveryPreferences")]
        public Task<DeliveryPreferences?> SetPreferencesAsync(DeliveryPreferences preferences, CancellationToken token = default)
        {
            if (preferences == null) throw new ArgumentNullException(nameof(preferences));
            return _Transport.PutAsync<DeliveryPreferences>("/api/v1/inbox/preferences", preferences, null, token);
        }

        /// <summary>
        /// Dashboard <c>dismissInboxNotices</c>: POST `/api/v1/inbox/dismiss`. Dismisses notices and named failures (background tasks, merges, landings, missions, deployments) together; any other item stays.
        /// </summary>
        /// <param name="request">Which notices; null for every one the caller has.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What was dismissed and what stays.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("dismissInboxNotices")]
        public Task<InboxDismissResult?> DismissAsync(InboxDismissRequest? request = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<InboxDismissResult>("/api/v1/inbox/dismiss", request ?? new InboxDismissRequest(), null, token);
        }

        #endregion
    }
}
