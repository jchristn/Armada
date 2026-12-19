namespace Armada.Core.Services.Publishing
{
    using System;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Publishing.GitHub;
    using Armada.Core.Settings;

    /// <summary>
    /// The places an outward post can go to (AG-8.18), named the same in an authority item, in a rate and in a record:
    /// <c>github:owner/repo/issues</c>, <c>/pulls</c>, <c>/releases</c> or <c>/discussions</c>. An item that names only
    /// <c>github:owner/repo</c> covers all four. A repository on a GitHub Enterprise server carries its host:
    /// <c>github:git.example.com/owner/repo/issues</c>.
    /// </summary>
    public static class OutwardChannels
    {
        private const string _Prefix = "github:";
        private static readonly string[] _Places = new[] { "issues", "pulls", "releases", "discussions" };

        /// <summary>
        /// The channel of a kind of post for a vessel.
        /// </summary>
        /// <param name="vessel">Vessel.</param>
        /// <param name="kind">Kind of post.</param>
        /// <returns>The channel, or null when the vessel's repository is not on GitHub.</returns>
        /// <exception cref="ArgumentNullException">vessel is null.</exception>
        public static string? Of(Vessel vessel, OutwardPostKindEnum kind)
        {
            ArgumentNullException.ThrowIfNull(vessel);
            GitHubRepositoryAddress address;
            try
            {
                address = GitHubIntegrationService.AddressOf(vessel, new ArmadaSettings(), null);
            }
            catch (InvalidOperationException)
            {
                return null;
            }

            string host = String.Equals(address.ApiBaseUrl, "https://api.github.com", StringComparison.Ordinal) ? "" : new Uri(address.ApiBaseUrl).Authority + "/";
            return (_Prefix + host + address.FullName + "/" + PlaceOf(kind)).ToLowerInvariant();
        }

        /// <summary>
        /// The channel of the whole repository a channel belongs to.
        /// </summary>
        /// <param name="channel">Channel with a place.</param>
        /// <returns>The channel without it.</returns>
        /// <exception cref="ArgumentNullException">channel is null.</exception>
        public static string RepositoryOf(string channel)
        {
            ArgumentNullException.ThrowIfNull(channel);
            return channel.Substring(0, channel.LastIndexOf('/'));
        }

        /// <summary>
        /// The stored form of a channel a person wrote.
        /// </summary>
        /// <param name="channel">What was written.</param>
        /// <returns>The channel, or null when it names none.</returns>
        public static string? Normalize(string? channel)
        {
            string text = (channel ?? "").Trim().TrimEnd('/').ToLowerInvariant();
            if (!text.StartsWith(_Prefix, StringComparison.Ordinal) || text.Length > 450) return null;
            string[] parts = text.Substring(_Prefix.Length).Split('/');
            int names = _Places.Contains(parts[^1]) && parts.Length > 2 ? parts.Length - 1 : parts.Length;
            if (names != 2 && !(names == 3 && (parts[0].Contains('.') || parts[0].Contains(':')))) return null;
            return parts.All(p => p.Length > 0 && p.All(c => Char.IsAsciiLetterOrDigit(c) || c == '-' || c == '_' || c == '.' || c == ':')) ? text : null;
        }

        private static string PlaceOf(OutwardPostKindEnum kind)
        {
            switch (kind)
            {
                case OutwardPostKindEnum.IssueComment: return "issues";
                case OutwardPostKindEnum.PullRequestComment: return "pulls";
                case OutwardPostKindEnum.ReleaseNotes: return "releases";
                default: return "discussions";
            }
        }
    }
}
