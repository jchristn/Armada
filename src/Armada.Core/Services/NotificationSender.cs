namespace Armada.Core.Services
{
    using System;
    using System.Net.Http;
    using System.Net.Http.Headers;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;

    /// <summary>
    /// Sends one delivery to a notification endpoint (AG-5.11): the stored JSON body, signed with the endpoint's signing secret
    /// from the vault, with the endpoint's credential as a bearer token when it has one, through the outbound address policy,
    /// which refuses a private address a tenant admin did not allow and follows no redirect.
    /// </summary>
    public sealed class NotificationSender
    {
        #region Private-Members

        private readonly ISecretStore _Secrets;
        private readonly IOutboundAddressPolicy _Policy;
        private readonly ArmadaSettings _Settings;
        private readonly TimeProvider _Time;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="secrets">Secret store.</param>
        /// <param name="policy">Outbound address policy.</param>
        /// <param name="settings">Settings.</param>
        /// <param name="time">Clock, or null for the system's.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public NotificationSender(ISecretStore secrets, IOutboundAddressPolicy policy, ArmadaSettings settings, TimeProvider? time = null)
        {
            _Secrets = secrets ?? throw new ArgumentNullException(nameof(secrets));
            _Policy = policy ?? throw new ArgumentNullException(nameof(policy));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Time = time ?? TimeProvider.System;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Send a delivery once.
        /// </summary>
        /// <param name="endpoint">Endpoint.</param>
        /// <param name="delivery">Delivery.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What happened.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<NotificationSendResult> SendAsync(NotificationEndpoint endpoint, NotificationDelivery delivery, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(endpoint);
            ArgumentNullException.ThrowIfNull(delivery);
            string? secret = String.IsNullOrEmpty(endpoint.SigningSecretId) ? null : await _Secrets.UseAsync(endpoint.TenantId, endpoint.SigningSecretId, token).ConfigureAwait(false);
            if (String.IsNullOrEmpty(secret)) return new NotificationSendResult { Error = "The endpoint's signing secret is missing from the vault. Rotate it with an update." };
            string? credential = null;
            if (!String.IsNullOrEmpty(endpoint.CredentialSecretId))
            {
                credential = await _Secrets.UseAsync(endpoint.TenantId, endpoint.CredentialSecretId, token).ConfigureAwait(false);
                if (String.IsNullOrEmpty(credential)) return new NotificationSendResult { Error = "The endpoint's credential is missing from the vault." };
            }

            using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, endpoint.Url);
            request.Content = new StringContent(delivery.Payload, Encoding.UTF8, "application/json");
            request.Headers.TryAddWithoutValidation(NotificationSigner.SignatureHeader, NotificationSigner.Sign(secret, _Time.GetUtcNow().ToUnixTimeSeconds(), delivery.Payload));
            request.Headers.TryAddWithoutValidation(NotificationSigner.EventHeader, delivery.EventName);
            request.Headers.TryAddWithoutValidation(NotificationSigner.DeliveryHeader, delivery.Id);
            request.Headers.UserAgent.Add(new ProductInfoHeaderValue("Armada-Notifications", "2.0"));
            if (delivery.TraceParent != null) request.Headers.TryAddWithoutValidation(LineageTrace.TraceParentHeader, delivery.TraceParent);
            if (credential != null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", credential);

            using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
            timeout.CancelAfter(TimeSpan.FromSeconds(_Settings.NotificationEndpoints.RequestTimeoutSeconds));
            try
            {
                using HttpResponseMessage response = await _Policy.SendAsync(endpoint.TenantId, request, timeout.Token).ConfigureAwait(false);
                int status = (int)response.StatusCode;
                if (status >= 200 && status < 300) return new NotificationSendResult { Delivered = true, StatusCode = status };
                return new NotificationSendResult
                {
                    StatusCode = status,
                    Error = "The endpoint answered " + status + ".",
                    Retryable = status == 408 || status == 429 || status >= 500
                };
            }
            catch (OutboundUrlRefusedException refused)
            {
                return new NotificationSendResult { Error = refused.Message };
            }
            catch (OperationCanceledException) when (!token.IsCancellationRequested)
            {
                return new NotificationSendResult { Error = "The endpoint did not answer within " + _Settings.NotificationEndpoints.RequestTimeoutSeconds + " seconds.", Retryable = true };
            }
            catch (HttpRequestException ex)
            {
                return new NotificationSendResult { Error = "The request failed: " + ex.Message, Retryable = true };
            }
        }

        #endregion
    }
}
