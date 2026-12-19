namespace Armada.Core.Services.Publishing.GitHub
{
    using System;
    using System.Net;
    using System.Net.Http;
    using System.Net.Http.Headers;
    using System.Net.Http.Json;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Settings;

    /// <summary>
    /// The calls to GitHub that a release needs beyond the integration's own: a read that says what was missing, and a write
    /// that says whether it happened. Follows no redirect with the token. Thread safe.
    /// </summary>
    public sealed class GitHubApi : IDisposable
    {
        private static readonly JsonSerializerOptions _Json = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };
        private readonly ArmadaSettings _Settings;
        private readonly HttpClient _Client;

        /// <summary>
        /// Where the tokens of vessels are kept, or null to use only the server's token.
        /// </summary>
        public Armada.Core.Database.DatabaseDriver? Database { get; set; } = null;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="settings">Settings: the token and the hosted mode.</param>
        /// <param name="handler">Answers the requests instead of the network, or null.</param>
        /// <exception cref="ArgumentNullException">settings is null.</exception>
        public GitHubApi(ArmadaSettings settings, HttpMessageHandler? handler = null)
        {
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Client = new HttpClient(handler ?? new HttpClientHandler { AllowAutoRedirect = false }, true) { Timeout = TimeSpan.FromSeconds(30) };
            _Client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("Armada", Constants.ProductVersion));
            _Client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        }

        /// <summary>
        /// Release the client.
        /// </summary>
        public void Dispose()
        {
            _Client.Dispose();
        }

        internal GitHubRepositoryAddress AddressOf(Vessel vessel)
        {
            return GitHubIntegrationService.AddressOf(vessel, _Settings, Database);
        }

        // Never throws for an answer of GitHub or for a lost connection: the reply says which of the two it was.
        internal async Task<GitHubReply<T>> SendAsync<T>(GitHubRepositoryAddress address, HttpMethod method, string url, object? body, CancellationToken token) where T : class
        {
            using HttpRequestMessage request = new HttpRequestMessage(method, url);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await address.TokenAsync(token).ConfigureAwait(false));
            if (body != null) request.Content = JsonContent.Create(body, body.GetType(), options: _Json);
            try
            {
                using HttpResponseMessage response = await _Client.SendAsync(request, token).ConfigureAwait(false);
                string text = await response.Content.ReadAsStringAsync(token).ConfigureAwait(false);
                GitHubReply<T> reply = new GitHubReply<T> { Status = response.StatusCode };
                if (!response.IsSuccessStatusCode)
                {
                    reply.Message = Read<GitHubError>(text)?.Message ?? "GitHub answered " + (int)response.StatusCode + ".";
                    if (reply.Message.Length > 300) reply.Message = reply.Message.Substring(0, 300);
                    return reply;
                }

                reply.Value = Read<T>(text);
                return reply;
            }
            catch (Exception e) when (e is HttpRequestException || e is TaskCanceledException && !token.IsCancellationRequested)
            {
                return new GitHubReply<T> { Message = "GitHub could not be reached, or did not answer in time." };
            }
        }

        internal Task<GitHubReply<T>> GetAsync<T>(GitHubRepositoryAddress address, string path, CancellationToken token) where T : class
        {
            return SendAsync<T>(address, HttpMethod.Get, address.RepositoryUrl + path, null, token);
        }

        private static T? Read<T>(string text) where T : class
        {
            try
            {
                return String.IsNullOrWhiteSpace(text) ? null : JsonSerializer.Deserialize<T>(text, _Json);
            }
            catch (JsonException)
            {
                return null;
            }
        }
    }
}
