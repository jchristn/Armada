namespace Armada.Core.Services.Chat
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Net;
    using System.Net.Http;
    using System.Text;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Calls the API of a chat service under the outbound address policy of the tenant, with a time and a size limit, and turns
    /// a service that cannot be reached or asks for a pause into <see cref="ChatConnectorException"/>.
    /// </summary>
    internal sealed class ChatHttp
    {
        internal static readonly JsonSerializerOptions Json = new JsonSerializerOptions { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

        private const int _MaxBytes = 4 * 1024 * 1024;
        private static readonly TimeSpan _Timeout = TimeSpan.FromSeconds(30);
        private readonly IOutboundAddressPolicy _Policy;
        private readonly string _TenantId;
        private readonly string _Service;

        internal ChatHttp(IOutboundAddressPolicy policy, string tenantId, string service)
        {
            _Policy = policy ?? throw new ArgumentNullException(nameof(policy));
            _TenantId = tenantId;
            _Service = service;
        }

        internal static HttpContent Body<T>(T value)
        {
            return new StringContent(JsonSerializer.Serialize(value, Json), Encoding.UTF8, "application/json");
        }

        internal static T? Read<T>(string body) where T : class
        {
            try { return JsonSerializer.Deserialize<T>(body, Json); }
            catch (JsonException) { return null; }
        }

        // Any answer but a pause comes back with its status: what it means differs between the services.
        internal async Task<ChatHttpAnswer> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            using CancellationTokenSource limit = CancellationTokenSource.CreateLinkedTokenSource(token);
            limit.CancelAfter(_Timeout);
            try
            {
                using HttpResponseMessage response = await _Policy.SendAsync(_TenantId, request, limit.Token).ConfigureAwait(false);
                TimeSpan? wait = RetryAfter(response);
                if (response.StatusCode == HttpStatusCode.TooManyRequests)
                    throw new ChatConnectorException(ChatConnectorException.Limited, _Service + " asks for a pause.", false, wait ?? TimeSpan.FromSeconds(30));
                return new ChatHttpAnswer { Status = (int)response.StatusCode, Body = await ReadAsync(response, limit.Token).ConfigureAwait(false), RetryAfter = wait, Scopes = response.Headers.TryGetValues("x-oauth-scopes", out IEnumerable<string>? scopes) ? String.Join(",", scopes) : null };
            }
            catch (OutboundUrlRefusedException ex)
            {
                throw new ChatConnectorException("address_refused", ex.Message, true, null, ex);
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is IOException || (ex is OperationCanceledException && !token.IsCancellationRequested))
            {
                throw Unreachable(ex);
            }
        }

        internal Task<HttpMessageHandler> HandlerAsync(CancellationToken token)
        {
            return _Policy.CreateHandlerAsync(_TenantId, token);
        }

        internal ChatConnectorException Unreachable(Exception ex)
        {
            return new ChatConnectorException(ChatConnectorException.Unreachable, _Service + " could not be reached. Armada tries again.", false, null, ex);
        }

        private static TimeSpan? RetryAfter(HttpResponseMessage response)
        {
            TimeSpan? wait = response.Headers.RetryAfter?.Delta ?? (response.Headers.RetryAfter?.Date - DateTimeOffset.UtcNow);
            if (wait == null) return null;
            return wait.Value < TimeSpan.FromSeconds(1) ? TimeSpan.FromSeconds(1) : wait.Value > TimeSpan.FromHours(1) ? TimeSpan.FromHours(1) : wait;
        }

        private async Task<string> ReadAsync(HttpResponseMessage response, CancellationToken token)
        {
            using Stream stream = await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
            using MemoryStream kept = new MemoryStream();
            byte[] buffer = new byte[16384];
            int read;
            while ((read = await stream.ReadAsync(buffer, token).ConfigureAwait(false)) > 0)
            {
                if (kept.Length + read > _MaxBytes) throw new ChatConnectorException("answer_too_large", _Service + " sent an answer that is too large.", false);
                kept.Write(buffer, 0, read);
            }

            return Encoding.UTF8.GetString(kept.GetBuffer(), 0, (int)kept.Length);
        }
    }
}
