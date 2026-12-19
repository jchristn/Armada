namespace Armada.Core.Services.Scaffolding
{
    using System;
    using System.Collections.Generic;
    using System.Net;
    using System.Net.Http;
    using System.Net.Http.Headers;
    using System.Net.Http.Json;
    using System.Text;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;

    /// <summary>
    /// Creates repositories on GitHub with the Admiral's own token: under the token's user when the account is that user,
    /// otherwise under the organization of that name. The token never leaves the Admiral.
    /// </summary>
    public sealed class GitHubRepositoryHost : IRepositoryHost
    {
        private const string _Api = "https://api.github.com";
        private static readonly JsonSerializerOptions _Json = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        private readonly string _Token;
        private readonly HttpClient _Client;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="token">GitHub token of the Admiral.</param>
        /// <param name="handler">HTTP handler, or null for the default.</param>
        /// <exception cref="ArgumentNullException">Thrown when the token is null or empty.</exception>
        public GitHubRepositoryHost(string token, HttpMessageHandler? handler = null)
        {
            if (String.IsNullOrWhiteSpace(token)) throw new ArgumentNullException(nameof(token));
            _Token = token.Trim();
            _Client = handler == null ? new HttpClient() : new HttpClient(handler, true);
            _Client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("Armada", Constants.ProductVersion));
            _Client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
            _Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _Token);
        }

        /// <inheritdoc />
        public string Name => "GitHub";

        /// <inheritdoc />
        public string RemoteOf(string account, string name)
        {
            return "https://github.com/" + account + "/" + name + ".git";
        }

        /// <inheritdoc />
        public async Task<bool> ExistsAsync(string account, string name, CancellationToken token = default)
        {
            using HttpResponseMessage response = await _Client.GetAsync(_Api + "/repos/" + Uri.EscapeDataString(account) + "/" + Uri.EscapeDataString(name), token).ConfigureAwait(false);
            if (response.StatusCode == HttpStatusCode.NotFound) return false;
            if (response.IsSuccessStatusCode) return true;
            throw new InvalidOperationException("GitHub answered " + (int)response.StatusCode + " when asked whether " + account + "/" + name + " exists.");
        }

        /// <inheritdoc />
        public async Task<RepositoryHostRepository> CreateAsync(string account, string name, RepositoryVisibilityEnum visibility, string? description, CancellationToken token = default)
        {
            GitHubLogin? user = await GetAsync<GitHubLogin>(_Api + "/user", token).ConfigureAwait(false);
            bool own = user != null && String.Equals(user.Login, account, StringComparison.OrdinalIgnoreCase);
            if (own && visibility == RepositoryVisibilityEnum.Internal) throw new InvalidOperationException("Internal visibility needs an organization; " + account + " is a user.");
            string url = own ? _Api + "/user/repos" : _Api + "/orgs/" + Uri.EscapeDataString(account) + "/repos";
            GitHubCreateRepository body = new GitHubCreateRepository
            {
                Name = name, Description = description, Private = visibility != RepositoryVisibilityEnum.Public, Visibility = visibility.ToString().ToLowerInvariant(), AutoInit = false
            };
            using HttpResponseMessage response = await _Client.PostAsJsonAsync(url, body, token).ConfigureAwait(false);
            string text = await response.Content.ReadAsStringAsync(token).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
                throw new InvalidOperationException("GitHub refused to create " + account + "/" + name + " (" + (int)response.StatusCode + "): " + Shorten(text));
            GitHubRepository? created = JsonSerializer.Deserialize<GitHubRepository>(text, _Json);
            return new RepositoryHostRepository { RemoteUrl = created?.CloneUrl ?? RemoteOf(account, name), WebUrl = created?.HtmlUrl };
        }

        /// <inheritdoc />
        public Dictionary<string, string> PushEnvironment()
        {
            // git reads one extra header for github.com from the environment (git 2.31 and later), so the token is on no command line.
            string basic = Convert.ToBase64String(Encoding.UTF8.GetBytes("x-access-token:" + _Token));
            return new Dictionary<string, string>
            {
                { "GIT_CONFIG_COUNT", "1" },
                { "GIT_CONFIG_KEY_0", "http.https://github.com/.extraheader" },
                { "GIT_CONFIG_VALUE_0", "AUTHORIZATION: basic " + basic },
                { "GIT_TERMINAL_PROMPT", "0" }
            };
        }

        private async Task<T?> GetAsync<T>(string url, CancellationToken token) where T : class
        {
            using HttpResponseMessage response = await _Client.GetAsync(url, token).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode) throw new InvalidOperationException("GitHub answered " + (int)response.StatusCode + " for " + url + ". Check the Admiral's GitHub token.");
            string text = await response.Content.ReadAsStringAsync(token).ConfigureAwait(false);
            return JsonSerializer.Deserialize<T>(text, _Json);
        }

        private static string Shorten(string text)
        {
            string trimmed = (text ?? String.Empty).Trim();
            return trimmed.Length > 300 ? trimmed.Substring(0, 300) : trimmed;
        }

        private sealed class GitHubLogin
        {
            [JsonPropertyName("login")]
            public string? Login { get; set; } = null;
        }

        private sealed class GitHubRepository
        {
            [JsonPropertyName("clone_url")]
            public string? CloneUrl { get; set; } = null;

            [JsonPropertyName("html_url")]
            public string? HtmlUrl { get; set; } = null;
        }

        private sealed class GitHubCreateRepository
        {
            [JsonPropertyName("name")]
            public string Name { get; set; } = String.Empty;

            [JsonPropertyName("description")]
            public string? Description { get; set; } = null;

            [JsonPropertyName("private")]
            public bool Private { get; set; } = true;

            [JsonPropertyName("visibility")]
            public string Visibility { get; set; } = "private";

            [JsonPropertyName("auto_init")]
            public bool AutoInit { get; set; } = false;
        }
    }
}
