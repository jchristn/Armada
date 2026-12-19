namespace Armada.Core.Services.Releases
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net.Http;
    using System.Text;
    using System.Text.Json;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;

    /// <summary>
    /// Asks a registry whether it holds a version, and with which digest (AG-8.9). It never writes. An answer that cannot be read
    /// is <see cref="RegistryVersionStateEnum.Unreachable"/> and never counts as absent. Thread safe.
    /// </summary>
    public sealed class RegistryProbe
    {
        #region Private-Members

        private const string _Vsix = "Microsoft.VisualStudio.Services.VSIXPackage";
        private static readonly Regex _Link = new Regex("<a\\s[^>]*?href=\"([^\"]*)\"([^>]*)>([^<]*)</a>", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(5));
        private readonly ArmadaSettings _Settings;
        private readonly RegistryHttp _Http;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="settings">Settings.</param>
        /// <param name="http">Connection.</param>
        public RegistryProbe(ArmadaSettings settings, RegistryHttp http)
        {
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Http = http ?? throw new ArgumentNullException(nameof(http));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Ask whether a version is published.
        /// </summary>
        /// <param name="registry">Registry.</param>
        /// <param name="package">Package.</param>
        /// <param name="version">Version.</param>
        /// <param name="key">Key, or null to ask without one.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The answer.</returns>
        public async Task<RegistryProbeResult> CheckAsync(PackageRegistry registry, string package, string version, string? key = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(registry);
            RegistryProbeResult result = new RegistryProbeResult
            {
                RegistryId = registry.Id, Package = package, Version = RegistryKindRules.NormalizeVersion(registry.Kind, version), UsedCredential = key != null
            };
            string? problem = await RegistryHttp.ProblemAsync(_Settings, registry.Url, token).ConfigureAwait(false);
            if (problem != null) return Say(result, RegistryVersionStateEnum.Unreachable, problem);
            string name = RegistryKindRules.NormalizePackage(registry.Kind, package);
            try
            {
                string? folder = RegistryHttp.FolderOf(registry.Url);
                if (folder != null)
                {
                    if (registry.Kind != RegistryKindEnum.NuGet) return Say(result, RegistryVersionStateEnum.Unreachable, "Only a NuGet feed can be a folder.");
                    return CheckFolder(result, folder, name);
                }

                switch (registry.Kind)
                {
                    case RegistryKindEnum.NuGet: return await CheckNuGetAsync(result, registry, name, key, token).ConfigureAwait(false);
                    case RegistryKindEnum.Npm: return await CheckNpmAsync(result, registry, name, key, token).ConfigureAwait(false);
                    case RegistryKindEnum.PyPi: return await CheckPyPiAsync(result, registry, name, key, token).ConfigureAwait(false);
                    case RegistryKindEnum.Oci: return await CheckOciAsync(result, registry, name, key, token).ConfigureAwait(false);
                    case RegistryKindEnum.GitHubReleases: return await CheckGitHubAsync(result, registry, package.Trim(), key, token).ConfigureAwait(false);
                    case RegistryKindEnum.OpenVsx: return await CheckOpenVsxAsync(result, registry, name, key, token).ConfigureAwait(false);
                    default: return await CheckMarketplaceAsync(result, registry, name, token).ConfigureAwait(false);
                }
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is JsonException || ex is InvalidDataException || ex is IOException || ex is UnauthorizedAccessException || ex is RegexMatchTimeoutException)
            {
                return Say(result, RegistryVersionStateEnum.Unreachable, ex.Message);
            }
        }

        #endregion

        #region Private-Methods

        private static RegistryProbeResult Say(RegistryProbeResult result, RegistryVersionStateEnum state, string message)
        {
            result.State = state;
            result.Message = message;
            return result;
        }

        private static RegistryProbeResult Absent(RegistryProbeResult result, bool? packageExists)
        {
            result.PackageExists = packageExists;
            return Say(result, RegistryVersionStateEnum.Absent, packageExists == false ? "The registry does not know " + result.Package + " yet." : "The registry does not list " + result.Package + " " + result.Version + ".");
        }

        private static RegistryProbeResult Present(RegistryProbeResult result, string? digest, bool withdrawn = false)
        {
            result.PackageExists = true;
            result.Digest = digest;
            return Say(result, withdrawn ? RegistryVersionStateEnum.Withdrawn : RegistryVersionStateEnum.Present,
                "The registry holds " + result.Package + " " + result.Version + (withdrawn ? ", marked as withdrawn." : "."));
        }

        // Every answer but success, refusal and "not found" says nothing about the version.
        private static RegistryProbeResult? Stop(RegistryProbeResult result, RegistryResponse response)
        {
            if (response.Success || response.Status == 404) return null;
            if (response.Refused) return Say(result, RegistryVersionStateEnum.NeedsCredential, result.UsedCredential ? "The registry refused the key (" + response.Status + ")." : "The registry answers only with a key (" + response.Status + ").");
            return Say(result, RegistryVersionStateEnum.Unreachable, "The registry answered " + response.Status + ".");
        }

        private static RegistryProbeResult CheckFolder(RegistryProbeResult result, string folder, string name)
        {
            if (!Directory.Exists(folder)) return Say(result, RegistryVersionStateEnum.Unreachable, "The folder " + folder + " does not exist.");
            bool known = false;
            List<string> files = Directory.EnumerateFiles(folder, "*.nupkg").ToList();
            string expanded = Path.Combine(folder, name);
            if (Directory.Exists(expanded)) files.AddRange(Directory.EnumerateFiles(expanded, "*.nupkg", SearchOption.AllDirectories));
            foreach (string file in files)
            {
                string title = Path.GetFileNameWithoutExtension(file);
                if (title.EndsWith(".symbols", StringComparison.OrdinalIgnoreCase) || !title.StartsWith(name + ".", StringComparison.OrdinalIgnoreCase)) continue;
                string rest = title.Substring(name.Length + 1);
                if (rest.Length == 0 || !Char.IsAsciiDigit(rest[0])) continue;
                known = true;
                if (RegistryKindRules.NormalizeVersion(RegistryKindEnum.NuGet, rest) != result.Version) continue;
                return Present(result, ReleaseArtifactDigests.OfNuGet(File.ReadAllBytes(file)));
            }

            return Absent(result, known);
        }

        private async Task<RegistryProbeResult> CheckNuGetAsync(RegistryProbeResult result, PackageRegistry registry, string name, string? key, CancellationToken token)
        {
            string? authorization = key == null ? null : RegistryHttp.AuthorizationOf(key.Contains(':', StringComparison.Ordinal) ? key : "armada:" + key);
            RegistryResponse index = await _Http.SendAsync(HttpMethod.Get, registry.Url, authorization, null, null, null, token).ConfigureAwait(false);
            if (Stop(result, index) is RegistryProbeResult stopped) return stopped;
            if (!index.Success) return Say(result, RegistryVersionStateEnum.Unreachable, "The feed has no service index at " + registry.Url + ".");
            string? flat = index.Read<NuGetServiceIndex>().Resources?.FirstOrDefault(r => r.Type != null && r.Type.StartsWith("PackageBaseAddress/", StringComparison.Ordinal))?.Id;
            if (flat == null) return Say(result, RegistryVersionStateEnum.Unreachable, "The feed offers no package addresses.");
            string root = flat.TrimEnd('/') + "/" + name + "/";
            string? onward = SameHost(flat, registry.Url) ? authorization : null;
            RegistryResponse list = await _Http.SendAsync(HttpMethod.Get, root + "index.json", onward, null, null, null, token).ConfigureAwait(false);
            if (Stop(result, list) is RegistryProbeResult unlisted) return unlisted;
            if (!list.Success) return Absent(result, false);
            List<string> versions = list.Read<NuGetVersionList>().Versions ?? new List<string>();
            if (!versions.Any(v => RegistryKindRules.NormalizeVersion(RegistryKindEnum.NuGet, v) == result.Version)) return Absent(result, versions.Count > 0);
            RegistryResponse file = await _Http.SendAsync(HttpMethod.Get, root + result.Version + "/" + name + "." + result.Version + ".nupkg", onward, null, null, null, token).ConfigureAwait(false);
            if (Stop(result, file) is RegistryProbeResult unread) return unread;
            // Listed and not served yet: the feed is still indexing, so it is there and its digest is not known.
            return Present(result, file.Success ? ReleaseArtifactDigests.OfNuGet(file.Body) : null);
        }

        private async Task<RegistryProbeResult> CheckNpmAsync(RegistryProbeResult result, PackageRegistry registry, string name, string? key, CancellationToken token)
        {
            string? authorization = RegistryHttp.AuthorizationOf(key);
            RegistryResponse response = await _Http.SendAsync(HttpMethod.Get, registry.Url.TrimEnd('/') + "/" + name.Replace("/", "%2f", StringComparison.Ordinal), authorization, "application/json", null, null, token).ConfigureAwait(false);
            if (Stop(result, response) is RegistryProbeResult stopped) return stopped;
            if (!response.Success) return Absent(result, false);
            NpmPackument package = response.Read<NpmPackument>();
            NpmVersion? version = null;
            if (package.Versions == null || !package.Versions.TryGetValue(result.Version, out version))
            {
                RegistryProbeResult absent = Absent(result, true);
                // npm keeps the time of a version that was unpublished, which is the only sign that its number is used up.
                if (package.Time == null || !package.Time.ContainsKey(result.Version)) return absent;
                absent.RemovedForever = true;
                absent.Message = "The registry removed " + result.Package + " " + result.Version + ", and never lets that version be published again.";
                return absent;
            }

            string? digest = version.Dist?.Integrity?.Split(' ').FirstOrDefault(i => i.StartsWith("sha512-", StringComparison.Ordinal));
            if (digest == null && version.Dist?.Tarball != null)
            {
                RegistryResponse file = await _Http.SendAsync(HttpMethod.Get, version.Dist.Tarball, SameHost(version.Dist.Tarball, registry.Url) ? authorization : null, null, null, null, token).ConfigureAwait(false);
                if (file.Success) digest = ReleaseArtifactDigests.Of(RegistryKindEnum.Npm, file.Body);
            }

            return Present(result, digest, version.Deprecated);
        }

        private async Task<RegistryProbeResult> CheckPyPiAsync(RegistryProbeResult result, PackageRegistry registry, string name, string? key, CancellationToken token)
        {
            string? authorization = key == null ? null : RegistryHttp.AuthorizationOf(key.Contains(':', StringComparison.Ordinal) ? key : "__token__:" + key);
            RegistryResponse response = await _Http.SendAsync(HttpMethod.Get, registry.Url.TrimEnd('/') + "/" + name + "/", authorization, "application/vnd.pypi.simple.v1+json, text/html;q=0.1", null, null, token).ConfigureAwait(false);
            if (Stop(result, response) is RegistryProbeResult stopped) return stopped;
            if (!response.Success) return Absent(result, false);
            string text = Encoding.UTF8.GetString(response.Body);
            List<PyPiFile> files = text.TrimStart().StartsWith('{') ? response.Read<PyPiProject>().Files ?? new List<PyPiFile>() : ReadLinks(text);
            List<PyPiFile> mine = files.Where(f => VersionOfPythonFile(f.Filename, name) is string v && RegistryKindRules.VersionKey(RegistryKindEnum.PyPi, v) == RegistryKindRules.VersionKey(RegistryKindEnum.PyPi, result.Version)).ToList();
            if (mine.Count == 0) return Absent(result, files.Count > 0);
            result.Files = mine.Select(f => new RegistryFile { Name = f.Filename, Digest = f.Hashes != null && f.Hashes.TryGetValue("sha256", out string? hash) ? "sha256:" + hash.ToLowerInvariant() : null }).ToList();
            return Present(result, null, mine.All(f => f.Yanked));
        }

        private static List<PyPiFile> ReadLinks(string html)
        {
            List<PyPiFile> files = new List<PyPiFile>();
            foreach (Match match in _Link.Matches(html))
            {
                PyPiFile file = new PyPiFile { Filename = System.Net.WebUtility.HtmlDecode(match.Groups[3].Value).Trim(), Yanked = match.Groups[2].Value.Contains("data-yanked", StringComparison.OrdinalIgnoreCase) };
                int hash = match.Groups[1].Value.IndexOf("#sha256=", StringComparison.OrdinalIgnoreCase);
                if (hash >= 0) file.Hashes = new Dictionary<string, string> { ["sha256"] = match.Groups[1].Value.Substring(hash + "#sha256=".Length) };
                files.Add(file);
            }

            return files;
        }

        // A wheel is name-version-tags.whl, and a source archive name-version.tar.gz or .zip.
        internal static string? VersionOfPythonFile(string file, string name)
        {
            string title = file;
            foreach (string ending in new[] { ".whl", ".tar.gz", ".zip", ".tar.bz2" })
                if (title.EndsWith(ending, StringComparison.OrdinalIgnoreCase)) title = title.Substring(0, title.Length - ending.Length);
            if (title == file) return null;
            bool wheel = file.EndsWith(".whl", StringComparison.OrdinalIgnoreCase);
            string[] parts = title.Split('-');
            if (wheel) return parts.Length >= 5 && RegistryKindRules.NormalizePackage(RegistryKindEnum.PyPi, parts[0]) == name ? parts[1] : null;
            int cut = title.LastIndexOf('-');
            return cut > 0 && RegistryKindRules.NormalizePackage(RegistryKindEnum.PyPi, title.Substring(0, cut)) == name ? title.Substring(cut + 1) : null;
        }

        private async Task<RegistryProbeResult> CheckOciAsync(RegistryProbeResult result, PackageRegistry registry, string name, string? key, CancellationToken token)
        {
            OciRegistryClient client = new OciRegistryClient(_Http, registry, name, key);
            RegistryResponse response = await client.ReadManifestAsync(result.Version, token).ConfigureAwait(false);
            if (Stop(result, response) is RegistryProbeResult stopped) return stopped;
            if (!response.Success)
            {
                RegistryResponse tags = await client.ReadTagsAsync(token).ConfigureAwait(false);
                return Absent(result, tags.Success ? true : tags.Status == 404 ? false : null);
            }

            OciManifest manifest = ReleaseArtifactDigests.Parse(response.Body);
            if (manifest.Manifests != null) result.Files = manifest.Manifests.Select(m => new RegistryFile { Name = m.Name, Digest = m.Digest }).ToList();
            // The digest is of the bytes that were served. A header that says something else is not believed.
            return Present(result, "sha256:" + ReleaseArtifactDigests.Sha256(response.Body));
        }

        private async Task<RegistryProbeResult> CheckGitHubAsync(RegistryProbeResult result, PackageRegistry registry, string repository, string? key, CancellationToken token)
        {
            string api = new Uri(registry.Url).Host == "github.com" ? "https://api.github.com" : registry.Url.TrimEnd('/');
            // A tag is the version with or without a v. Both are asked before the version counts as absent.
            string tags = api + "/repos/" + repository + "/releases/tags/";
            RegistryResponse response = await _Http.SendAsync(HttpMethod.Get, tags + Uri.EscapeDataString("v" + result.Version), RegistryHttp.AuthorizationOf(key), "application/vnd.github+json", null, null, token).ConfigureAwait(false);
            if (Stop(result, response) is RegistryProbeResult stopped) return stopped;
            if (!response.Success) response = await _Http.SendAsync(HttpMethod.Get, tags + Uri.EscapeDataString(result.Version), RegistryHttp.AuthorizationOf(key), "application/vnd.github+json", null, null, token).ConfigureAwait(false);
            if (Stop(result, response) is RegistryProbeResult refused) return refused;
            if (!response.Success) return Absent(result, null);
            GitHubReleaseAnswer release = response.Read<GitHubReleaseAnswer>();
            result.Files = (release.Assets ?? new List<GitHubReleaseAsset>()).Where(a => a.State == null || a.State == "uploaded").Select(a => new RegistryFile { Name = a.Name, Digest = a.Digest?.ToLowerInvariant() }).ToList();
            return Present(result, null);
        }

        private async Task<RegistryProbeResult> CheckOpenVsxAsync(RegistryProbeResult result, PackageRegistry registry, string name, string? key, CancellationToken token)
        {
            string root = registry.Url.TrimEnd('/') + "/api/" + name.Replace('.', '/');
            RegistryResponse response = await _Http.SendAsync(HttpMethod.Get, root + "/" + result.Version, RegistryHttp.AuthorizationOf(key), "application/json", null, null, token).ConfigureAwait(false);
            if (Stop(result, response) is RegistryProbeResult stopped) return stopped;
            if (!response.Success)
            {
                RegistryResponse any = await _Http.SendAsync(HttpMethod.Get, root, RegistryHttp.AuthorizationOf(key), "application/json", null, null, token).ConfigureAwait(false);
                return Absent(result, any.Success ? true : any.Status == 404 ? false : null);
            }

            Dictionary<string, string>? files = response.Read<OpenVsxVersion>().Files;
            return Present(result, files != null && files.TryGetValue("download", out string? download) ? await DigestOfAsync(download, token).ConfigureAwait(false) : null);
        }

        private async Task<RegistryProbeResult> CheckMarketplaceAsync(RegistryProbeResult result, PackageRegistry registry, string name, CancellationToken token)
        {
            // Filter 7 is the extension name; flags 1 and 2 ask for the versions and their files.
            byte[] query = Encoding.UTF8.GetBytes("{\"filters\":[{\"criteria\":[{\"filterType\":7,\"value\":" + JsonSerializer.Serialize(name) + "}]}],\"flags\":3}");
            RegistryResponse response = await _Http.SendAsync(HttpMethod.Post, registry.Url.TrimEnd('/') + "/_apis/public/gallery/extensionquery", null, "application/json;api-version=3.0-preview.1", query, "application/json", token).ConfigureAwait(false);
            if (Stop(result, response) is RegistryProbeResult stopped) return stopped;
            if (!response.Success) return Say(result, RegistryVersionStateEnum.Unreachable, "The Marketplace answered " + response.Status + ".");
            MarketplaceExtension? extension = response.Read<MarketplaceAnswer>().Results?.FirstOrDefault()?.Extensions?.FirstOrDefault();
            if (extension == null) return Absent(result, false);
            MarketplaceVersion? version = extension.Versions?.FirstOrDefault(v => v.Version == result.Version);
            if (version == null) return Absent(result, true);
            string? source = version.Files?.FirstOrDefault(f => f.AssetType == _Vsix)?.Source;
            return Present(result, source == null ? null : await DigestOfAsync(source, token).ConfigureAwait(false));
        }

        private async Task<string?> DigestOfAsync(string url, CancellationToken token)
        {
            RegistryResponse file = await _Http.SendAsync(HttpMethod.Get, url, null, null, null, null, token).ConfigureAwait(false);
            return file.Success ? "sha256:" + ReleaseArtifactDigests.Sha256(file.Body) : null;
        }

        private static bool SameHost(string one, string other)
        {
            return Uri.TryCreate(one, UriKind.Absolute, out Uri? a) && Uri.TryCreate(other, UriKind.Absolute, out Uri? b) && a.Scheme == b.Scheme && String.Equals(a.Authority, b.Authority, StringComparison.OrdinalIgnoreCase);
        }

        #endregion
    }
}
