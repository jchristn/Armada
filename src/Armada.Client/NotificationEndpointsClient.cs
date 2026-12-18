namespace Armada.Client
{
    using System;
    using System.Collections.Generic;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Http;
    using Armada.Core.Models;

    /// <summary>
    /// Notification endpoints (AG-5.11): addresses Armada posts signed JSON events to, their delivery log and a test. Tenant admins.
    /// </summary>
    public sealed class NotificationEndpointsClient
    {
        #region Private-Members

        private readonly ArmadaTransport _Transport;

        #endregion

        #region Constructors-and-Factories

        internal NotificationEndpointsClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// GET /api/v1/notification-endpoints/events: the events an endpoint subscribes to.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The events.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("listNotificationEvents")]
        public Task<List<NotificationEventDefinition>?> ListEventsAsync(CancellationToken token = default)
        {
            return _Transport.GetAsync<List<NotificationEventDefinition>>("/api/v1/notification-endpoints/events", null, token);
        }

        /// <summary>
        /// POST /api/v1/notification-endpoints/enumerate: one page of the tenant's endpoints, without secrets.
        /// </summary>
        /// <param name="query">Paging, or null for the first page.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("enumerateNotificationEndpoints")]
        public Task<EnumerationResult<NotificationEndpoint>?> EnumerateAsync(EnumerationQuery? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<NotificationEndpoint>>("/api/v1/notification-endpoints/enumerate", query ?? new EnumerationQuery(), null, token);
        }

        /// <summary>
        /// GET /api/v1/notification-endpoints/{id}.
        /// </summary>
        /// <param name="id">Endpoint id (nep_).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The endpoint.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getNotificationEndpoint")]
        public Task<NotificationEndpoint?> GetAsync(string id, CancellationToken token = default)
        {
            return _Transport.GetAsync<NotificationEndpoint>($"/api/v1/notification-endpoints/{ArmadaQueryString.Escape(id)}", null, token);
        }

        /// <summary>
        /// POST /api/v1/notification-endpoints: create an endpoint. The answer carries its signing secret, once.
        /// </summary>
        /// <param name="request">Name, URL, events, severity, cooldown and credential.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The endpoint and its signing secret.</returns>
        /// <exception cref="ArgumentNullException">Thrown when request is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("createNotificationEndpoint")]
        public Task<NotificationEndpointWriteResult?> CreateAsync(NotificationEndpointRequest request, CancellationToken token = default)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            return _Transport.PostAsync<NotificationEndpointWriteResult>("/api/v1/notification-endpoints", request, null, token);
        }

        /// <summary>
        /// PUT /api/v1/notification-endpoints/{id}: change an endpoint; a null field is kept.
        /// </summary>
        /// <param name="id">Endpoint id (nep_).</param>
        /// <param name="change">What changes; RotateSecret makes a new signing secret.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The endpoint, and the new signing secret when it was rotated.</returns>
        /// <exception cref="ArgumentNullException">Thrown when change is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("updateNotificationEndpoint")]
        public Task<NotificationEndpointWriteResult?> UpdateAsync(string id, NotificationEndpointRequest change, CancellationToken token = default)
        {
            if (change == null) throw new ArgumentNullException(nameof(change));
            return _Transport.PutAsync<NotificationEndpointWriteResult>($"/api/v1/notification-endpoints/{ArmadaQueryString.Escape(id)}", change, null, token);
        }

        /// <summary>
        /// DELETE /api/v1/notification-endpoints/{id}: the endpoint, its signing secret and its delivery log.
        /// </summary>
        /// <param name="id">Endpoint id (nep_).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A task.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("deleteNotificationEndpoint")]
        public Task DeleteAsync(string id, CancellationToken token = default)
        {
            return _Transport.SendNoResultAsync(HttpMethod.Delete, $"/api/v1/notification-endpoints/{ArmadaQueryString.Escape(id)}", null, null, token);
        }

        /// <summary>
        /// POST /api/v1/notification-endpoints/{id}/test: send one signed test event now.
        /// </summary>
        /// <param name="id">Endpoint id (nep_).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The logged delivery.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("testNotificationEndpoint")]
        public Task<NotificationTestResult?> TestAsync(string id, CancellationToken token = default)
        {
            return _Transport.PostAsync<NotificationTestResult>($"/api/v1/notification-endpoints/{ArmadaQueryString.Escape(id)}/test", new { }, null, token);
        }

        /// <summary>
        /// POST /api/v1/notification-endpoints/{id}/deliveries/enumerate: one page of an endpoint's delivery log, newest first.
        /// </summary>
        /// <param name="id">Endpoint id (nep_).</param>
        /// <param name="query">Paging and filters (status as the state, event), or null for the first page.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("enumerateNotificationDeliveries")]
        public Task<EnumerationResult<NotificationDelivery>?> EnumerateDeliveriesAsync(string id, NotificationDeliveryQuery? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<NotificationDelivery>>($"/api/v1/notification-endpoints/{ArmadaQueryString.Escape(id)}/deliveries/enumerate", query ?? new NotificationDeliveryQuery(), null, token);
        }

        #endregion
    }
}
