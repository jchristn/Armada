namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.RegularExpressions;

    /// <summary>
    /// Finds text that sends a person to a place in Settings that does not exist, such as a tab Settings had before 2.0.
    /// The tabs and their sections are read from the dashboard's <c>lib/settingsLayout.ts</c>, which every client follows.
    /// A path is written "Settings > Tab" or "Settings > Tab > Section". "Harbor > Settings" is the Harbor app's own window.
    /// </summary>
    public sealed class SettingsPathScanner
    {
        private static readonly Regex _Group = new Regex(@"^    id: '[^']+', title: '(?<tab>[^']+)',.*?parts: \[(?<parts>.*?)\],\r?$", RegexOptions.Multiline | RegexOptions.Singleline | RegexOptions.Compiled);
        private static readonly Regex _Title = new Regex(@"title: '(?<title>[^']+)'", RegexOptions.Compiled);
        private static readonly Regex _Path = new Regex(@"(?<!Harbor (?:> )?)\bSettings (?:>|&gt;) (?<path>[A-Z].*)", RegexOptions.Compiled);
        private static readonly Regex _CommaPath = new Regex(@"(?<![.\w])Settings, (?<name>[A-Z][\w-]*(?: [A-Z][\w-]*)*)", RegexOptions.Compiled);
        private readonly Dictionary<string, List<string>> _Tabs = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        private readonly HashSet<string> _Names;

        /// <summary>
        /// Read the layout.
        /// </summary>
        /// <param name="settingsLayout">Text of the dashboard's settingsLayout.ts.</param>
        /// <exception cref="ArgumentNullException">Thrown when settingsLayout is null.</exception>
        public SettingsPathScanner(string settingsLayout)
        {
            if (settingsLayout == null) throw new ArgumentNullException(nameof(settingsLayout));
            foreach (Match group in _Group.Matches(settingsLayout))
                _Tabs[group.Groups["tab"].Value] = _Title.Matches(group.Groups["parts"].Value).Select(m => m.Groups["title"].Value).ToList();
            // Credentials is what the Access tab was called in 1.x.
            _Names = new HashSet<string>(_Tabs.Keys.Concat(_Tabs.Values.SelectMany(p => p)).Append("Credentials"), StringComparer.Ordinal);
            // There only on a server that was upgraded, and the first tab of the Harbor app's own Settings window.
            _Tabs["What Changed"] = new List<string>();
            _Tabs["General"] = new List<string>();
        }

        /// <summary>
        /// The tabs, each with its sections.
        /// </summary>
        public IReadOnlyDictionary<string, List<string>> Tabs => _Tabs;

        /// <summary>
        /// Whether a line of code, a translation or a page names a place in Settings that does not exist. Comment lines pass.
        /// </summary>
        /// <param name="line">The line.</param>
        /// <returns>True when it does.</returns>
        /// <exception cref="ArgumentNullException">Thrown when line is null.</exception>
        public bool IsStale(string line)
        {
            if (line == null) throw new ArgumentNullException(nameof(line));
            string text = line.TrimStart();
            if (text.StartsWith("//", StringComparison.Ordinal) || text.StartsWith("*", StringComparison.Ordinal) || text.StartsWith("/*", StringComparison.Ordinal)) return false;
            if (_CommaPath.Matches(text).Any(m => _Names.Contains(m.Groups["name"].Value))) return true;

            for (Match match = _Path.Match(text); match.Success; match = _Path.Match(text, match.Groups["path"].Index))
            {
                string path = match.Groups["path"].Value.Replace("&gt;", ">", StringComparison.Ordinal);
                string? tab = StartingName(path, _Tabs.Keys);
                if (tab == null) return true;
                // The Server tab is one page with headings of its own, so what follows it is not a section of the layout.
                string rest = path.Substring(tab.Length);
                if (tab != "Server" && rest.StartsWith(" > ", StringComparison.Ordinal) && StartingName(rest.Substring(3), _Tabs[tab]) == null) return true;
            }

            return false;
        }

        private static string? StartingName(string text, IEnumerable<string> names)
        {
            return names.FirstOrDefault(n => text.StartsWith(n, StringComparison.Ordinal) && (text.Length == n.Length || !Char.IsLetterOrDigit(text[n.Length])));
        }
    }
}
