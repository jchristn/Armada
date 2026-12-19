namespace Armada.Client
{
    using System;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Http;
    using Armada.Core.Client;
    using Armada.Core.Models;

    /// <summary>
    /// Triggers (AG-5.7): what starts work when a webhook, an Armada event or GitHub delivers something, their tests and their
    /// fires. A sender signs its deliveries with <see cref="Armada.Core.Services.Triggers.TriggerSignature"/>.
    /// </summary>
    public sealed class TriggersClient
    {
        #region Private-Members

        private readonly ArmadaTransport _Transport;

        #endregion

        #region Constructors-and-Factories

        internal TriggersClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// POST /api/v1/triggers/enumerate: one page of triggers, never with a signing secret.
        /// </summary>
        /// <param name="query">Paging and filters, or null for the first page.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("enumerateTriggers")]
        public Task<EnumerationResult<Trigger>?> EnumerateAsync(TriggerEnumerateRequest? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<Trigger>>("/api/v1/triggers/enumerate", query ?? new TriggerEnumerateRequest(), null, token);
        }

        /// <summary>
        /// GET /api/v1/triggers: the first page of triggers.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("listTriggers")]
        public Task<EnumerationResult<Trigger>?> ListAsync(CancellationToken token = default)
        {
            return _Transport.GetAsync<EnumerationResult<Trigger>>("/api/v1/triggers", null, token);
        }

        /// <summary>
        /// GET /api/v1/triggers/{id}: one trigger by id or name.
        /// </summary>
        /// <param name="idOrName">Trigger id (trg_) or name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The trigger.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getTrigger")]
        public Task<Trigger?> GetAsync(string idOrName, CancellationToken token = default)
        {
            return _Transport.GetAsync<Trigger>($"/api/v1/triggers/{ArmadaQueryString.Escape(idOrName)}", null, token);
        }

        /// <summary>
        /// POST /api/v1/triggers: create a trigger. A person's act; the answer holds a Webhook or GitHub trigger's signing secret
        /// this once.
        /// </summary>
        /// <param name="request">The trigger.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The trigger and its secret.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the request is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("createTrigger")]
        public Task<TriggerWriteResult?> CreateAsync(TriggerWriteRequest request, CancellationToken token = default)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            return _Transport.PostAsync<TriggerWriteResult>("/api/v1/triggers", request, null, token);
        }

        /// <summary>
        /// PUT /api/v1/triggers/{id}: change a trigger; RotateSecret answers with the new signing secret this once.
        /// </summary>
        /// <param name="idOrName">Trigger id or name.</param>
        /// <param name="change">What changes.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The trigger, and its new secret when rotated.</returns>
        /// <exception cref="ArgumentNullException">Thrown when change is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("updateTrigger")]
        public Task<TriggerWriteResult?> UpdateAsync(string idOrName, TriggerWriteRequest change, CancellationToken token = default)
        {
            if (change == null) throw new ArgumentNullException(nameof(change));
            return _Transport.PutAsync<TriggerWriteResult>($"/api/v1/triggers/{ArmadaQueryString.Escape(idOrName)}", change, null, token);
        }

        /// <summary>
        /// DELETE /api/v1/triggers/{id}: delete a trigger and its signing secret; its fires stay.
        /// </summary>
        /// <param name="idOrName">Trigger id or name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A task.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("deleteTrigger")]
        public Task DeleteAsync(string idOrName, CancellationToken token = default)
        {
            return _Transport.SendNoResultAsync(HttpMethod.Delete, $"/api/v1/triggers/{ArmadaQueryString.Escape(idOrName)}", null, null, token);
        }

        /// <summary>
        /// POST /api/v1/triggers/{id}/test: what a sample would start; it fires only when Fire is true.
        /// </summary>
        /// <param name="idOrName">Trigger id or name.</param>
        /// <param name="request">The sample.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The result.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the request is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("testTrigger")]
        public Task<TriggerTestResult?> TestAsync(string idOrName, TriggerTestRequest request, CancellationToken token = default)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            return _Transport.PostAsync<TriggerTestResult>($"/api/v1/triggers/{ArmadaQueryString.Escape(idOrName)}/test", request, null, token);
        }

        /// <summary>
        /// POST /api/v1/triggers/{id}/fires/enumerate: one page of a trigger's fires, without payloads.
        /// </summary>
        /// <param name="idOrName">Trigger id or name.</param>
        /// <param name="query">Paging and the Outcome filter, or null for the first page.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("enumerateTriggerFires")]
        public Task<EnumerationResult<TriggerFire>?> EnumerateFiresAsync(string idOrName, TriggerEnumerateRequest? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<TriggerFire>>($"/api/v1/triggers/{ArmadaQueryString.Escape(idOrName)}/fires/enumerate", query ?? new TriggerEnumerateRequest(), null, token);
        }

        /// <summary>
        /// GET /api/v1/triggers/{id}/fires/{fireId}: one fire with its payload, which is outside text.
        /// </summary>
        /// <param name="idOrName">Trigger id or name.</param>
        /// <param name="fireId">Fire id (tfr_).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The fire.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getTriggerFire")]
        public Task<TriggerFire?> GetFireAsync(string idOrName, string fireId, CancellationToken token = default)
        {
            return _Transport.GetAsync<TriggerFire>($"/api/v1/triggers/{ArmadaQueryString.Escape(idOrName)}/fires/{ArmadaQueryString.Escape(fireId)}", null, token);
        }

        #endregion
    }
}
