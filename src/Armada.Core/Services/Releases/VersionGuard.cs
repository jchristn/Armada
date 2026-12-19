namespace Armada.Core.Services.Releases
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.RegularExpressions;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Compares the places where a repository writes its version with the version a person approved (AG-8.11). Outside a release,
    /// a change to one of them is a finding.
    /// </summary>
    public static class VersionGuard
    {
        private static readonly TimeSpan _Limit = TimeSpan.FromSeconds(2);

        /// <summary>
        /// Why a pattern cannot be used, or null when it can.
        /// </summary>
        /// <param name="location">Location.</param>
        /// <returns>The reason, or null.</returns>
        public static string? Problem(VersionLocation location)
        {
            ArgumentNullException.ThrowIfNull(location);
            string path = (location.Path ?? "").Replace('\\', '/');
            if (path.Length == 0 || path.StartsWith('/') || path.Contains(':', StringComparison.Ordinal) || path.Split('/').Any(p => p == "..")) return "The path '" + location.Path + "' must be a file inside the repository.";
            try
            {
                Regex regex = new Regex(location.Pattern, RegexOptions.None, _Limit);
                return regex.GetGroupNumbers().Length < 2 ? "The pattern for " + path + " needs a group around the version." : null;
            }
            catch (ArgumentException ex)
            {
                return "The pattern for " + path + " is not a regular expression: " + ex.Message;
            }
        }

        /// <summary>
        /// The version a file holds at a location.
        /// </summary>
        /// <param name="location">Location.</param>
        /// <param name="text">Text of the file, or null when there is none.</param>
        /// <returns>The version, or null when the file does not hold one there.</returns>
        public static string? Read(VersionLocation location, string? text)
        {
            ArgumentNullException.ThrowIfNull(location);
            if (text == null) return null;
            try
            {
                Match match = Regex.Match(text, location.Pattern, RegexOptions.Multiline, _Limit);
                return match.Success && match.Groups.Count > 1 ? match.Groups[1].Value.Trim() : null;
            }
            catch (Exception ex) when (ex is ArgumentException || ex is RegexMatchTimeoutException)
            {
                return null;
            }
        }

        /// <summary>
        /// A text with another version at a location.
        /// </summary>
        /// <param name="location">Location.</param>
        /// <param name="text">Text of the file.</param>
        /// <param name="version">Version to write.</param>
        /// <returns>The text, or null when the file does not hold a version there.</returns>
        public static string? Write(VersionLocation location, string text, string version)
        {
            ArgumentNullException.ThrowIfNull(location);
            ArgumentNullException.ThrowIfNull(text);
            Match match = Regex.Match(text, location.Pattern, RegexOptions.Multiline, _Limit);
            if (!match.Success || match.Groups.Count < 2) return null;
            bool python = location.Path.EndsWith(".py", StringComparison.OrdinalIgnoreCase) || location.Path.EndsWith("pyproject.toml", StringComparison.OrdinalIgnoreCase) || location.Path.EndsWith("setup.cfg", StringComparison.OrdinalIgnoreCase);
            Group at = match.Groups[1];
            return text.Substring(0, at.Index) + (python ? RegistryKindRules.NormalizeVersion(RegistryKindEnum.PyPi, version) : version) + text.Substring(at.Index + at.Length);
        }

        /// <summary>
        /// The locations that do not hold the approved version.
        /// </summary>
        /// <param name="locations">Locations.</param>
        /// <param name="approved">Approved version.</param>
        /// <param name="read">Reads a file by its path.</param>
        /// <returns>One sentence for each, empty when all agree.</returns>
        public static List<string> Mismatches(IEnumerable<VersionLocation> locations, string approved, Func<string, string?> read)
        {
            ArgumentNullException.ThrowIfNull(locations);
            ArgumentNullException.ThrowIfNull(read);
            List<string> problems = new List<string>();
            foreach (VersionLocation location in locations)
            {
                string? found = Read(location, read(location.Path));
                if (found == null) problems.Add(location.Path + " holds no version where one is expected.");
                else if (!Same(location.Path, found, approved)) problems.Add(location.Path + " says " + found + " and the approved version is " + approved + ".");
            }

            return problems;
        }

        /// <summary>
        /// The locations whose version changed, for work that is not a release.
        /// </summary>
        /// <param name="locations">Locations.</param>
        /// <param name="before">Reads a file as it was.</param>
        /// <param name="after">Reads a file as it is.</param>
        /// <param name="allowed">Versions a person let this work write.</param>
        /// <returns>One sentence for each change nobody approved, empty when there is none.</returns>
        public static List<string> Unapproved(IEnumerable<VersionLocation> locations, Func<string, string?> before, Func<string, string?> after, IReadOnlyCollection<string> allowed)
        {
            ArgumentNullException.ThrowIfNull(locations);
            ArgumentNullException.ThrowIfNull(before);
            ArgumentNullException.ThrowIfNull(after);
            ArgumentNullException.ThrowIfNull(allowed);
            List<string> problems = new List<string>();
            foreach (VersionLocation location in locations)
            {
                string? old = Read(location, before(location.Path));
                string? now = Read(location, after(location.Path));
                if (String.Equals(old, now, StringComparison.Ordinal) || now != null && allowed.Any(a => Same(location.Path, now, a))) continue;
                problems.Add(location.Path + " changes the version from " + (old ?? "nothing") + " to " + (now ?? "nothing") + ".");
            }

            return problems;
        }

        // A Python file writes 1.0.0rc1 where the release is 1.0.0-rc.1.
        private static bool Same(string path, string found, string approved)
        {
            if (String.Equals(found, approved, StringComparison.Ordinal)) return true;
            bool python = path.EndsWith(".py", StringComparison.OrdinalIgnoreCase) || path.EndsWith("pyproject.toml", StringComparison.OrdinalIgnoreCase) || path.EndsWith("setup.cfg", StringComparison.OrdinalIgnoreCase);
            return python && RegistryKindRules.VersionKey(RegistryKindEnum.PyPi, found) == RegistryKindRules.VersionKey(RegistryKindEnum.PyPi, approved);
        }
    }
}
