namespace Armada.Core.Services.Chat.Slack
{
    using System;
    using System.Text;
    using System.Text.RegularExpressions;

    /// <summary>
    /// Between Markdown and the markup of Slack. Text from Armada cannot mention anybody or a whole channel: the characters that
    /// would do it are escaped.
    /// </summary>
    internal static class SlackText
    {
        private static readonly Regex _Link = new Regex(@"\[([^\]\n]+)\]\((https?://[^\s)]+)\)", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));
        private static readonly Regex _Bold = new Regex(@"\*\*(?=\S)([^\n]+?)(?<=\S)\*\*", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));
        private static readonly Regex _Heading = new Regex(@"^#{1,6}\s+(.+?)\s*#*$", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));
        private static readonly Regex _Bullet = new Regex(@"^(\s*)[*-]\s+", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));
        private static readonly Regex _Reference = new Regex(@"<([^<>\n]+)>", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

        internal static string FromMarkdown(string markdown)
        {
            StringBuilder text = new StringBuilder();
            bool code = false;
            foreach (string raw in Escape(markdown).Split('\n'))
            {
                string line = raw.TrimEnd('\r');
                if (text.Length > 0) text.Append('\n');
                if (line.TrimStart().StartsWith("```", StringComparison.Ordinal))
                {
                    // Slack shows the language of a code block as its first line.
                    text.Append(code ? line : "```");
                    code = !code;
                    continue;
                }

                text.Append(code ? line : Line(line));
            }

            return text.ToString();
        }

        internal static string Escape(string text)
        {
            return text.Replace("&", "&amp;", StringComparison.Ordinal).Replace("<", "&lt;", StringComparison.Ordinal).Replace(">", "&gt;", StringComparison.Ordinal);
        }

        // A message of a person as plain text, and whether it mentions the app.
        internal static string ToPlain(string? slack, string? botUserId, out bool mentioned)
        {
            bool found = false;
            string text = _Reference.Replace(slack ?? String.Empty, match =>
            {
                string inner = match.Groups[1].Value;
                int bar = inner.IndexOf('|', StringComparison.Ordinal);
                string target = bar < 0 ? inner : inner.Substring(0, bar);
                string? label = bar < 0 ? null : inner.Substring(bar + 1);
                if (target.StartsWith('@'))
                {
                    if (!String.Equals(target.Substring(1), botUserId, StringComparison.Ordinal)) return "@" + (label ?? target.Substring(1)).TrimStart('@');
                    found = true;
                    return String.Empty;
                }

                if (target.StartsWith('#')) return "#" + (label ?? target.Substring(1));
                if (target.StartsWith('!')) return "@" + (label ?? target.Substring(1)).TrimStart('@');
                return label == null || label == target ? target : label + " (" + target + ")";
            });
            mentioned = found;
            return text.Replace("&lt;", "<", StringComparison.Ordinal).Replace("&gt;", ">", StringComparison.Ordinal).Replace("&amp;", "&", StringComparison.Ordinal).Trim();
        }

        private static string Line(string line)
        {
            string text = line;
            if (text.StartsWith("&gt;", StringComparison.Ordinal)) text = ">" + text.Substring(4);
            Match heading = _Heading.Match(text);
            if (heading.Success) return "*" + heading.Groups[1].Value.Replace("**", "", StringComparison.Ordinal) + "*";
            text = _Bullet.Replace(text, "$1\u2022 ");
            text = _Link.Replace(text, match => "<" + match.Groups[2].Value.Replace("|", "%7C", StringComparison.Ordinal) + "|" + match.Groups[1].Value.Replace("|", "/", StringComparison.Ordinal) + ">");
            return _Bold.Replace(text, "*$1*");
        }
    }
}
