namespace Armada.Core.Services.Releases
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.RegularExpressions;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The rules of each kind of registry (AG-8.9), as code: whether a deleted version can return, whether a version can move, how
    /// names and versions are compared, and how a key reaches the tool. Commands take <c>{version}</c>, <c>{package}</c>,
    /// <c>{artifact}</c> and <c>{url}</c>; the key is only ever in an environment variable.
    /// </summary>
    public static class RegistryKindRules
    {
        #region Private-Members

        private const string _Never = "A version of this package can never be replaced or published a second time, even after it is deleted.";

        private static readonly IReadOnlyDictionary<RegistryKindEnum, RegistryKindRule> _Rules = new[]
        {
            new RegistryKindRule
            {
                Kind = RegistryKindEnum.NuGet, Name = "NuGet", KeyVariable = "NUGET_API_KEY", MaxKeyDays = 30, KeyPageUrl = "https://www.nuget.org/account/apikeys",
                WithdrawalAct = "unlist", Permanence = _Never,
                PublishCommand = "dotnet nuget push \"{artifact}\" --source \"{url}\" --api-key \"$NUGET_API_KEY\"",
                InstallCommand = "dotnet package download \"{package}@{version}\" --source \"{url}\" --output packages",
                WithdrawCommand = "dotnet nuget delete \"{package}\" \"{version}\" --source \"{url}\" --api-key \"$NUGET_API_KEY\" --non-interactive"
            },
            new RegistryKindRule
            {
                Kind = RegistryKindEnum.Npm, Name = "npm", KeyVariable = "NPM_TOKEN", KeyPageUrl = "https://www.npmjs.com/settings/~/tokens",
                WithdrawalAct = "deprecate", Permanence = _Never,
                PublishCommand = "npm publish \"./{artifact}\" --registry \"{url}\" --ignore-scripts{npmtag}",
                DryRunCommand = "npm publish \"./{artifact}\" --registry \"{url}\" --ignore-scripts{npmtag} --dry-run",
                InstallCommand = "npm install \"{package}@{version}\" --registry \"{url}\" --no-audit --no-fund --ignore-scripts",
                WithdrawCommand = "npm deprecate \"{package}@{version}\" \"Withdrawn by its publisher\" --registry \"{url}\""
            },
            new RegistryKindRule
            {
                Kind = RegistryKindEnum.PyPi, Name = "PyPI", KeyVariable = "TWINE_PASSWORD", ManyFiles = true, KeyPageUrl = "https://pypi.org/manage/account/token/",
                WithdrawalAct = "yank", Permanence = "A file of this package can never be replaced or uploaded a second time, even after it is deleted.",
                PublishCommand = "twine upload --non-interactive --repository-url \"{url}\" \"{artifact}\"",
                DryRunCommand = "twine check \"{artifact}\"",
                InstallCommand = "python3 -m pip install --target packages --no-deps --index-url \"{url}\" \"{package}=={version}\""
            },
            new RegistryKindRule
            {
                Kind = RegistryKindEnum.Oci, Name = "container registry", KeyVariable = "REGISTRY_AUTH", DeletedVersionReturns = true, VersionMoves = true, IndexLast = true,
                KeyPageUrl = "https://app.docker.com/settings/personal-access-tokens",
                WithdrawalAct = "delete the tag", Permanence = "A container tag can be moved, but whoever pulled the image keeps it.",
                PublishCommand = "skopeo copy --all --preserve-digests --dest-creds \"$REGISTRY_AUTH\" \"oci-archive:{artifact}\" \"docker://{url}/{package}:{version}\""
            },
            new RegistryKindRule
            {
                Kind = RegistryKindEnum.GitHubReleases, Name = "GitHub Releases", KeyVariable = "GH_TOKEN", DeletedVersionReturns = true, ManyFiles = true,
                KeyPageUrl = "https://github.com/settings/personal-access-tokens",
                WithdrawalAct = "delete the release", Permanence = "A release can be deleted, but whoever downloaded a file keeps it.",
                PublishCommand = "gh release view \"{tag}\" --repo \"{package}\" >/dev/null 2>&1 || gh release create \"{tag}\" --repo \"{package}\" --verify-tag{ghprerelease} --title \"{tag}\" --notes \"\"; gh release upload \"{tag}\" \"{artifact}\" --repo \"{package}\""
            },
            new RegistryKindRule
            {
                Kind = RegistryKindEnum.VsCodeMarketplace, Name = "Visual Studio Code Marketplace", KeyVariable = "VSCE_PAT", KeyPageUrl = "https://dev.azure.com/_usersSettings/tokens",
                WithdrawalAct = "unpublish", Permanence = _Never,
                PublishCommand = "vsce publish --packagePath \"{artifact}\""
            },
            new RegistryKindRule
            {
                Kind = RegistryKindEnum.OpenVsx, Name = "Open VSX", KeyVariable = "OVSX_PAT", KeyPageUrl = "https://open-vsx.org/user-settings/tokens",
                WithdrawalAct = "ask the registry to remove the version", Permanence = _Never,
                PublishCommand = "ovsx publish \"{artifact}\" --registryUrl \"{url}\""
            }
        }.ToDictionary(r => r.Kind);

        private static readonly Regex _PythonVersion = new Regex(
            @"^v?(?:(?<epoch>\d+)!)?(?<release>\d+(?:\.\d+)*)(?:[-_.]?(?<pre>alpha|a|beta|b|preview|pre|c|rc)[-_.]?(?<pren>\d*))?(?:(?:[-_.]?(?:post|rev|r)[-_.]?(?<post>\d*))|-(?<post2>\d+))?(?:[-_.]?dev[-_.]?(?<dev>\d*))?$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        #endregion

        #region Public-Methods

        /// <summary>
        /// The rules of a kind.
        /// </summary>
        /// <param name="kind">Kind.</param>
        /// <returns>The rules.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown for a kind that has none.</exception>
        public static RegistryKindRule For(RegistryKindEnum kind)
        {
            return _Rules.TryGetValue(kind, out RegistryKindRule? rule) ? rule : throw new ArgumentOutOfRangeException(nameof(kind));
        }

        /// <summary>
        /// A package name as the registry compares it. NuGet, npm, PyPI, GitHub and the extension registries ignore case, and PyPI
        /// reads runs of dots, dashes and underscores as one dash.
        /// </summary>
        /// <param name="kind">Kind.</param>
        /// <param name="package">Package.</param>
        /// <returns>The name.</returns>
        public static string NormalizePackage(RegistryKindEnum kind, string package)
        {
            if (String.IsNullOrWhiteSpace(package)) throw new ArgumentException("The package needs a name.", nameof(package));
            string name = package.Trim().ToLowerInvariant();
            return kind == RegistryKindEnum.PyPi ? Regex.Replace(name, "[-_.]+", "-", RegexOptions.CultureInvariant) : name;
        }

        /// <summary>
        /// A version as the registry writes it: <c>1.0</c> and <c>1.0.0.0</c> are <c>1.0.0</c> on NuGet, <c>1.0.0-rc.1</c> is
        /// <c>1.0.0rc1</c> on PyPI, and a container tag takes no plus sign.
        /// </summary>
        /// <param name="kind">Kind.</param>
        /// <param name="version">Version.</param>
        /// <returns>The version.</returns>
        public static string NormalizeVersion(RegistryKindEnum kind, string version)
        {
            if (String.IsNullOrWhiteSpace(version)) throw new ArgumentException("The version is empty.", nameof(version));
            string text = version.Trim();
            switch (kind)
            {
                case RegistryKindEnum.NuGet: return NormalizeNuGet(text);
                case RegistryKindEnum.PyPi: return NormalizePython(text);
                case RegistryKindEnum.Oci: return text.Replace('+', '_');
                case RegistryKindEnum.GitHubReleases: return text;
                default:
                    int build = text.IndexOf('+');
                    return (build < 0 ? text : text.Substring(0, build)).TrimStart('v', '=');
            }
        }

        /// <summary>
        /// The form in which two spellings of one version are equal. PyPI reads <c>1.0</c> and <c>1.0.0</c> as one version.
        /// </summary>
        /// <param name="kind">Kind.</param>
        /// <param name="version">Version.</param>
        /// <returns>The key to compare.</returns>
        public static string VersionKey(RegistryKindEnum kind, string version)
        {
            string text = NormalizeVersion(kind, version);
            if (kind != RegistryKindEnum.PyPi) return text;
            Match match = Regex.Match(text, @"^((?:\d+!)?\d+(?:\.\d+)*?)(?:\.0)*(?![\d.])(.*)$", RegexOptions.CultureInvariant);
            return match.Success ? match.Groups[1].Value + match.Groups[2].Value : text;
        }

        /// <summary>
        /// The claim on a version, which two spellings of one name or version share.
        /// </summary>
        /// <param name="registry">Registry.</param>
        /// <param name="package">Package.</param>
        /// <param name="version">Version.</param>
        /// <returns>The claim key.</returns>
        public static string ClaimKey(PackageRegistry registry, string package, string version)
        {
            ArgumentNullException.ThrowIfNull(registry);
            return PublishIntent.KeyOf(registry.Id, NormalizePackage(registry.Kind, package), VersionKey(registry.Kind, version));
        }

        /// <summary>
        /// Whether a registry that reports a version absent has thereby said that it can be published. It has not when Armada
        /// published that version before and deleted versions do not return.
        /// </summary>
        /// <param name="kind">Kind.</param>
        /// <param name="publishedBefore">Whether the version was confirmed at the registry before.</param>
        /// <returns>True when the version can be published.</returns>
        public static bool AbsentIsFree(RegistryKindEnum kind, bool publishedBefore)
        {
            return !publishedBefore || For(kind).DeletedVersionReturns;
        }

        /// <summary>
        /// How close a key is to its expiry: a notice from the last quarter of its life, and a decision in its last three days.
        /// </summary>
        /// <param name="expires">When the key expires, or null.</param>
        /// <param name="issued">When it was made.</param>
        /// <param name="now">The time.</param>
        /// <returns>The window.</returns>
        public static RegistryKeyWindowEnum KeyWindow(DateTime? expires, DateTime issued, DateTime now)
        {
            if (!expires.HasValue) return RegistryKeyWindowEnum.None;
            if (expires.Value <= now) return RegistryKeyWindowEnum.Expired;
            TimeSpan left = expires.Value - now;
            if (left <= TimeSpan.FromDays(3)) return RegistryKeyWindowEnum.Decision;
            TimeSpan life = expires.Value - issued;
            return life > TimeSpan.Zero && left <= life / 4 ? RegistryKeyWindowEnum.Notice : RegistryKeyWindowEnum.Fine;
        }

        /// <summary>
        /// The page where a person makes a new key for a registry.
        /// </summary>
        /// <param name="registry">Registry.</param>
        /// <returns>The page, or null when none is known. The common page of a kind is offered only for the registry it belongs to.</returns>
        public static string? KeyPage(PackageRegistry registry)
        {
            ArgumentNullException.ThrowIfNull(registry);
            if (!String.IsNullOrWhiteSpace(registry.KeyPageUrl)) return registry.KeyPageUrl;
            string? page = For(registry.Kind).KeyPageUrl;
            if (page == null || !Uri.TryCreate(registry.Url, UriKind.Absolute, out Uri? url) || url.IsFile) return null;
            string host = new Uri(page).Host;
            string domain = String.Join(".", host.Split('.').TakeLast(2));
            bool same = url.Host.EndsWith(domain, StringComparison.OrdinalIgnoreCase) || registry.Kind == RegistryKindEnum.Oci && url.Host.EndsWith("docker.io", StringComparison.OrdinalIgnoreCase);
            return same || registry.Kind == RegistryKindEnum.VsCodeMarketplace ? page : null;
        }

        /// <summary>
        /// Fill in a command. A value that a shell would read as more than text is refused, so a package or a file name cannot
        /// change what runs.
        /// </summary>
        /// <param name="template">Command.</param>
        /// <param name="registry">Registry.</param>
        /// <param name="package">Package.</param>
        /// <param name="version">Version.</param>
        /// <param name="artifact">File, or null.</param>
        /// <param name="push">Whether the address is the one a push goes to.</param>
        /// <returns>The command.</returns>
        /// <exception cref="ArgumentException">Thrown when a value holds a character that is not allowed.</exception>
        public static string Fill(string template, PackageRegistry registry, string package, string version, string? artifact, bool push = true)
        {
            if (String.IsNullOrWhiteSpace(template)) throw new ArgumentException("The command is empty.", nameof(template));
            ArgumentNullException.ThrowIfNull(registry);
            string url = push && !String.IsNullOrWhiteSpace(registry.PublishUrl) ? registry.PublishUrl! : registry.Url;
            if (registry.Kind == RegistryKindEnum.Oci && Uri.TryCreate(url, UriKind.Absolute, out Uri? address) && !address.IsFile) url = address.Authority + address.AbsolutePath.TrimEnd('/');
            // npm refuses a prerelease without a tag, and under "latest" everyone who names no version would get it. GitHub shows
            // the newest release that is not marked as a prerelease as the latest one.
            bool prerelease = version.Split('+')[0].Contains('-', StringComparison.Ordinal);
            return template.Replace("{npmtag}", prerelease ? " --tag next" : "", StringComparison.Ordinal).Replace("{ghprerelease}", prerelease ? " --prerelease" : "", StringComparison.Ordinal).Replace("{version}", Plain(version, "version"), StringComparison.Ordinal).Replace("{package}", Plain(package, "package"), StringComparison.Ordinal)
                .Replace("{artifact}", Plain(artifact ?? "", "artifact"), StringComparison.Ordinal).Replace("{url}", Plain(url, "url"), StringComparison.Ordinal);
        }

        /// <summary>
        /// Refuse a value that a shell could read as more than text.
        /// </summary>
        /// <param name="value">Value.</param>
        /// <param name="what">What it is, for the message.</param>
        /// <returns>The value.</returns>
        /// <exception cref="ArgumentException">Thrown when it holds a character that is not allowed.</exception>
        public static string Plain(string value, string what)
        {
            ArgumentNullException.ThrowIfNull(value);
            foreach (char c in value)
            {
                bool ok = Char.IsAsciiLetterOrDigit(c) || "._-+@/:=~,".Contains(c, StringComparison.Ordinal) || c == ' ' && what == "url" || c == '\\' && OperatingSystem.IsWindows();
                if (!ok) throw new ArgumentException("The " + what + " '" + value + "' holds the character '" + c + "', which a release command does not take.", nameof(value));
            }

            if (value.StartsWith('-')) throw new ArgumentException("The " + what + " '" + value + "' starts with a dash, which a tool would read as an option.", nameof(value));
            return value;
        }

        #endregion

        #region Private-Methods

        private static string NormalizeNuGet(string version)
        {
            string text = version.TrimStart('v', 'V');
            int build = text.IndexOf('+');
            if (build >= 0) text = text.Substring(0, build);
            int dash = text.IndexOf('-');
            string label = dash < 0 ? "" : text.Substring(dash).ToLowerInvariant();
            List<string> parts = (dash < 0 ? text : text.Substring(0, dash)).Split('.').ToList();
            if (parts.Count > 4 || parts.Any(p => p.Length == 0 || !p.All(Char.IsAsciiDigit))) return text.ToLowerInvariant();
            parts = parts.Select(p => p.TrimStart('0')).Select(p => p.Length == 0 ? "0" : p).ToList();
            while (parts.Count < 3) parts.Add("0");
            if (parts.Count == 4 && parts[3] == "0") parts.RemoveAt(3);
            return String.Join(".", parts) + label;
        }

        private static string NormalizePython(string version)
        {
            int local = version.IndexOf('+');
            string text = local < 0 ? version : version.Substring(0, local);
            Match match = _PythonVersion.Match(text);
            if (!match.Success) return text.ToLowerInvariant();
            string result = match.Groups["epoch"].Success && Number(match.Groups["epoch"].Value) != "0" ? Number(match.Groups["epoch"].Value) + "!" : "";
            result += String.Join(".", match.Groups["release"].Value.Split('.').Select(Number));
            if (match.Groups["pre"].Success)
            {
                string pre = match.Groups["pre"].Value.ToLowerInvariant();
                result += (pre.StartsWith('a') ? "a" : pre.StartsWith('b') ? "b" : "rc") + Number(match.Groups["pren"].Value);
            }

            if (match.Groups["post"].Success || match.Groups["post2"].Success) result += ".post" + Number(match.Groups["post2"].Success ? match.Groups["post2"].Value : match.Groups["post"].Value);
            if (match.Groups["dev"].Success) result += ".dev" + Number(match.Groups["dev"].Value);
            return result;
        }

        private static string Number(string digits)
        {
            string text = digits.TrimStart('0');
            return text.Length == 0 ? "0" : text;
        }

        #endregion
    }
}
