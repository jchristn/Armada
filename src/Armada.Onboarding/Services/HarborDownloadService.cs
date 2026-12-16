namespace Armada.Onboarding.Services
{
    using System;
    using System.Collections.Generic;
    using System.Net.Http;
    using System.Text.Json;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Onboarding.GitHub;
    using Armada.Onboarding.Models;
    using Armada.Onboarding.Settings;
    using SyslogLogging;

    /// <summary>
    /// Harbor installers from the latest GitHub release, cached for a few minutes. When GitHub cannot be reached the
    /// answer has no assets and links to the releases page.
    /// </summary>
    public class HarborDownloadService : IDisposable
    {
        #region Private-Members

        private readonly string _Header = "[HarborDownloadService] ";
        private readonly OnboardingSettings _Settings;
        private readonly TimeProvider _Time;
        private readonly LoggingModule _Logging;
        private readonly HttpClient _Http;
        private readonly SemaphoreSlim _Lock = new SemaphoreSlim(1, 1);
        private HarborDownloads? _Cached = null;
        private DateTime _CachedUntilUtc = DateTime.MinValue;
        private bool _Disposed = false;

        private static readonly Regex _Dmg = new Regex(@"^armada-harbor-[^/]+-osx-(arm64|x64)\.dmg$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private static readonly Regex _Exe = new Regex(@"^armada-harbor-[^/]+-win-(x64|arm64)\.exe$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private static readonly Regex _Deb = new Regex(@"^armada-harbor_[^/]+_(amd64|arm64)\.deb$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private static readonly Regex _Rpm = new Regex(@"^armada-harbor-[^/]+\.(x86_64|aarch64)\.rpm$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="settings">Settings.</param>
        /// <param name="time">Clock.</param>
        /// <param name="logging">Logging.</param>
        /// <param name="handler">HTTP handler (tests pass a fake), or null.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public HarborDownloadService(OnboardingSettings settings, TimeProvider time, LoggingModule logging, HttpMessageHandler? handler = null)
        {
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Time = time ?? throw new ArgumentNullException(nameof(time));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Http = handler == null ? new HttpClient() : new HttpClient(handler, false);
            _Http.Timeout = TimeSpan.FromSeconds(15);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The Harbor downloads of the latest release.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Downloads (no assets and the releases page link when GitHub failed).</returns>
        public async Task<HarborDownloads> GetAsync(CancellationToken token = default)
        {
            DateTime now = _Time.GetUtcNow().UtcDateTime;
            HarborDownloads? cached = _Cached;
            if (cached != null && now < _CachedUntilUtc) return cached;

            await _Lock.WaitAsync(token).ConfigureAwait(false);
            try
            {
                if (_Cached != null && now < _CachedUntilUtc) return _Cached;
                HarborDownloads result;
                try
                {
                    GitHubRelease release = await FetchAsync(token).ConfigureAwait(false);
                    result = Map(release, ReleasesUrl(), now);
                    _CachedUntilUtc = now.AddMinutes(_Settings.ReleasesCacheMinutes);
                }
                catch (Exception e) when (e is HttpRequestException || e is JsonException || e is TaskCanceledException || e is InvalidOperationException)
                {
                    if (token.IsCancellationRequested) throw;
                    _Logging.Warn(_Header + "could not read the latest release: " + e.Message);
                    if (_Cached != null)
                    {
                        _CachedUntilUtc = now.AddMinutes(1);
                        return _Cached;
                    }

                    result = new HarborDownloads { ReleaseUrl = ReleasesUrl(), FetchedUtc = now };
                    _CachedUntilUtc = now.AddMinutes(1);
                }

                _Cached = result;
                return result;
            }
            finally
            {
                _Lock.Release();
            }
        }

        /// <summary>
        /// Map a GitHub release to the Harbor downloads (the contract's asset table).
        /// </summary>
        /// <param name="release">Release.</param>
        /// <param name="fallbackUrl">Link when the release has no page.</param>
        /// <param name="now">Fetch time.</param>
        /// <returns>Downloads.</returns>
        /// <exception cref="ArgumentNullException">The release is null.</exception>
        public static HarborDownloads Map(GitHubRelease release, string fallbackUrl, DateTime now)
        {
            ArgumentNullException.ThrowIfNull(release);
            HarborDownloads downloads = new HarborDownloads
            {
                Version = release.TagName?.TrimStart('v', 'V'),
                ReleaseUrl = String.IsNullOrEmpty(release.HtmlUrl) ? fallbackUrl : release.HtmlUrl,
                PublishedUtc = release.PublishedAt?.ToUniversalTime(),
                FetchedUtc = now
            };

            foreach (GitHubAsset asset in release.Assets)
            {
                if (String.IsNullOrEmpty(asset.BrowserDownloadUrl)) continue;
                if (String.Equals(asset.Name, "SHA256SUMS", StringComparison.OrdinalIgnoreCase) || String.Equals(asset.Name, "SHA256SUMS.txt", StringComparison.OrdinalIgnoreCase))
                {
                    downloads.ChecksumsUrl = asset.BrowserDownloadUrl;
                    continue;
                }

                HarborAsset? mapped = MapAsset(asset);
                if (mapped != null) downloads.Assets.Add(mapped);
            }

            return downloads;
        }

        /// <summary>
        /// Dispose.
        /// </summary>
        public void Dispose()
        {
            if (_Disposed) return;
            _Http.Dispose();
            _Lock.Dispose();
            _Disposed = true;
            GC.SuppressFinalize(this);
        }

        #endregion

        #region Private-Methods

        private static HarborAsset? MapAsset(GitHubAsset asset)
        {
            Match match = _Dmg.Match(asset.Name);
            if (match.Success) return Asset(asset, "macOS", match.Groups[1].Value.ToLowerInvariant(), "dmg");
            match = _Exe.Match(asset.Name);
            if (match.Success) return Asset(asset, "Windows", match.Groups[1].Value.ToLowerInvariant(), "installer");
            match = _Deb.Match(asset.Name);
            if (match.Success) return Asset(asset, "Linux", match.Groups[1].Value.Equals("amd64", StringComparison.OrdinalIgnoreCase) ? "x64" : "arm64", "deb");
            match = _Rpm.Match(asset.Name);
            if (match.Success) return Asset(asset, "Linux", match.Groups[1].Value.Equals("x86_64", StringComparison.OrdinalIgnoreCase) ? "x64" : "arm64", "rpm");
            return null;
        }

        private static HarborAsset Asset(GitHubAsset asset, string os, string arch, string kind)
        {
            return new HarborAsset { Os = os, Arch = arch, Kind = kind, Name = asset.Name, Url = asset.BrowserDownloadUrl!, SizeBytes = asset.Size };
        }

        private string ReleasesUrl()
        {
            return "https://github.com/" + _Settings.GitHubRepository + "/releases";
        }

        private async Task<GitHubRelease> FetchAsync(CancellationToken token)
        {
            string url = _Settings.GitHubApiUrl.TrimEnd('/') + "/repos/" + _Settings.GitHubRepository + "/releases/latest";
            using (HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, url))
            {
                request.Headers.TryAddWithoutValidation("User-Agent", "Armada-Onboarding");
                request.Headers.TryAddWithoutValidation("Accept", "application/vnd.github+json");
                using (HttpResponseMessage response = await _Http.SendAsync(request, token).ConfigureAwait(false))
                {
                    if (!response.IsSuccessStatusCode) throw new HttpRequestException("GitHub returned " + (int)response.StatusCode);
                    string text = await response.Content.ReadAsStringAsync(token).ConfigureAwait(false);
                    GitHubRelease? release = JsonSerializer.Deserialize<GitHubRelease>(text);
                    if (release == null) throw new InvalidOperationException("GitHub returned an empty release.");
                    return release;
                }
            }
        }

        #endregion
    }
}
