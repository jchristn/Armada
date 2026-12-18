namespace Armada.Helm.Infrastructure
{
    using System;
    using System.Net;
    using System.Net.Http;
    using System.Text;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Client;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// Answers the Admiral's ElevationRequired: asks the person for their password once, elevates the session, and sends the
    /// request again. The elevation lives in this object until the command ends and is never written anywhere.
    /// </summary>
    public sealed class ElevationHandler : DelegatingHandler
    {
        #region Private-Members

        private const string _Path = "/api/v1/account/elevate";
        private static readonly JsonSerializerOptions _Json = new JsonSerializerOptions { PropertyNameCaseInsensitive = true, Converters = { new JsonStringEnumConverter() } };
        private readonly AdmiralTarget _Target;
        private readonly IElevationPrompt _Prompt;
        private string? _Elevation = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="target">Admiral the command talks to. The elevation goes to no other host.</param>
        /// <param name="prompt">Asks for the password.</param>
        /// <param name="inner">Handler that sends requests.</param>
        /// <exception cref="ArgumentNullException">An argument is missing.</exception>
        public ElevationHandler(AdmiralTarget target, IElevationPrompt prompt, HttpMessageHandler inner)
            : base(inner ?? throw new ArgumentNullException(nameof(inner)))
        {
            _Target = target ?? throw new ArgumentNullException(nameof(target));
            _Prompt = prompt ?? throw new ArgumentNullException(nameof(prompt));
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc />
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);
            bool ours = request.RequestUri != null && Uri.TryCreate(_Target.BaseUrl, UriKind.Absolute, out Uri? origin) && Uri.Compare(origin, request.RequestUri, UriComponents.SchemeAndServer, UriFormat.Unescaped, StringComparison.OrdinalIgnoreCase) == 0;
            if (!ours) return await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
            if (request.Content != null) await request.Content.LoadIntoBufferAsync(cancellationToken).ConfigureAwait(false);
            Apply(request);
            HttpResponseMessage response = await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
            if (response.StatusCode != HttpStatusCode.Forbidden || !_Prompt.CanAsk || !await NeedsElevationAsync(response, cancellationToken).ConfigureAwait(false)) return response;

            string? password = _Prompt.Ask("This needs your password again:");
            if (password == null) return response;
            using (HttpRequestMessage elevate = new HttpRequestMessage(HttpMethod.Post, _Target.BaseUrl + _Path))
            {
                _Target.ApplyCredentials(elevate.Headers);
                elevate.Content = new StringContent(JsonSerializer.Serialize(new ElevateRequest { Password = password }, _Json), Encoding.UTF8, "application/json");
                HttpResponseMessage answer = await base.SendAsync(elevate, cancellationToken).ConfigureAwait(false);
                if (!answer.IsSuccessStatusCode)
                {
                    response.Dispose();
                    return answer;
                }

                using (answer)
                {
                    ElevationResult? elevated = JsonSerializer.Deserialize<ElevationResult>(await answer.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false), _Json);
                    _Elevation = elevated?.Elevation;
                }
            }

            if (String.IsNullOrEmpty(_Elevation)) return response;
            response.Dispose();
            Apply(request);
            return await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
        }

        #endregion

        #region Private-Methods

        private void Apply(HttpRequestMessage request)
        {
            request.Headers.Remove(ElevationService.HeaderName);
            if (!String.IsNullOrEmpty(_Elevation)) request.Headers.TryAddWithoutValidation(ElevationService.HeaderName, _Elevation);
        }

        private static async Task<bool> NeedsElevationAsync(HttpResponseMessage response, CancellationToken token)
        {
            await response.Content.LoadIntoBufferAsync(token).ConfigureAwait(false);
            string body = await response.Content.ReadAsStringAsync(token).ConfigureAwait(false);
            try
            {
                return String.Equals(JsonSerializer.Deserialize<ApiErrorEnvelope>(body, _Json)?.Data?.Code, ActRefusal.ElevationRequired, StringComparison.Ordinal);
            }
            catch (JsonException)
            {
                return false;
            }
        }

        #endregion
    }
}
