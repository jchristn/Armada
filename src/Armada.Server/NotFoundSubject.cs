namespace Armada.Server
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;
    using System.Text.Json;
    using System.Text.RegularExpressions;
    using Armada.Server.Routes;

    /// <summary>
    /// Completes an answer such as "Vessel not found" with the id that the caller asked for. It repeats only what the request
    /// says, so a record of another tenant and one that does not exist give the same answer.
    /// </summary>
    internal static class NotFoundSubject
    {
        #region Private-Members

        private const int _MaxLength = 200;

        private static readonly Regex _Message = new Regex(
            "^(?<kind>[A-Za-z][A-Za-z -]{0,40}?) not found(?<tail> or not accessible| or inactive| or not in Queued status)?(?<end>\\.?)(?<hint> Check the id: .*)?$",
            RegexOptions.CultureInvariant | RegexOptions.Compiled);

        // The last word of these kinds names the id on its own, as in runId for a check run.
        private static readonly HashSet<string> _ShortKinds = new HashSet<string>(StringComparer.Ordinal)
        {
            "artifact", "batch", "decision", "device", "endpoint", "entry", "execution", "outcome", "profile", "request", "rule", "run", "template"
        };

        private static readonly Dictionary<string, string> _Collections = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["backlog"] = "objective",
            ["inbox"] = "inbox item",
            ["merge-queue"] = "merge entry",
            ["request-history"] = "request history entry",
            ["scratch"] = "scratch workspace"
        };

        // Kinds whose collection has another name.
        private static readonly Dictionary<string, string> _Aliases = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["notice"] = "account notice",
            ["thread"] = "conversation",
            ["token"] = "credential"
        };

        #endregion

        #region Internal-Methods

        /// <summary>
        /// Complete the message of a REST answer.
        /// </summary>
        /// <param name="message">Message.</param>
        /// <param name="path">Path of the request, without its query.</param>
        /// <param name="isParameter">Whether a segment of the path is the value of a route parameter, and not a part of the route's name.</param>
        /// <param name="query">Reads a query value, or null.</param>
        /// <param name="body">Reads the JSON body, or null.</param>
        /// <returns>The message with the id, or as it was when the request names none of that kind.</returns>
        internal static string Complete(string message, string? path, Func<string, bool> isParameter, Func<string, string?> query, Func<string?> body)
        {
            Match match = _Message.Match(message);
            if (!match.Success) return message;
            string kind = Kind(match);
            List<string> names = Names(kind);
            return With(match, FromPath(kind, path, isParameter) ?? names.Select(query).FirstOrDefault(value => !String.IsNullOrWhiteSpace(value)) ?? FromJson(names, body()));
        }

        /// <summary>
        /// Complete the message of an MCP tool's error.
        /// </summary>
        /// <param name="message">Message.</param>
        /// <param name="arguments">Arguments of the call as JSON, or null.</param>
        /// <returns>The message with the id, or as it was when the arguments name none of that kind.</returns>
        internal static string Complete(string message, string? arguments)
        {
            Match match = _Message.Match(message);
            if (!match.Success) return message;
            return With(match, FromJson(Names(Kind(match)), arguments));
        }

        #endregion

        #region Private-Methods

        private static string With(Match match, string? id)
        {
            string? asked = id?.Trim();
            if (String.IsNullOrEmpty(asked) || asked.Length > _MaxLength || asked.Any(Char.IsControl)) return match.Value;
            string hint = match.Groups["hint"].Value;
            return match.Groups["kind"].Value + " not found" + match.Groups["tail"].Value + ": " + asked
                + (hint.Length > 0 ? "." + hint : match.Groups["end"].Value);
        }

        private static List<string> Names(string kind)
        {
            string[] words = kind.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            string whole = words[0] + String.Concat(words.Skip(1).Select(word => Char.ToUpperInvariant(word[0]) + word.Substring(1)));
            List<string> names = new List<string> { whole + "Id" };
            if (words.Length > 1 && _ShortKinds.Contains(words[words.Length - 1])) names.Add(words[words.Length - 1] + "Id");
            return names;
        }

        private static string? FromPath(string kind, string? path, Func<string, bool> isParameter)
        {
            string[] segments = (path ?? "").Split('/', StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i + 1 < segments.Length; i++)
            {
                string collection = Singular(segments[i]);
                bool same = collection == kind || (_ShortKinds.Contains(collection) && kind.EndsWith(" " + collection, StringComparison.Ordinal));
                if (same && isParameter(segments[i + 1])) return RouteParameters.Decode(segments[i + 1]);
            }

            return null;
        }

        private static string Kind(Match match)
        {
            string kind = match.Groups["kind"].Value.ToLowerInvariant().Replace('-', ' ');
            return _Aliases.TryGetValue(kind, out string? named) ? named : kind;
        }

        private static string Singular(string collection)
        {
            string name = collection.ToLowerInvariant();
            if (_Collections.TryGetValue(name, out string? kind)) return kind;
            if (name.EndsWith("ies", StringComparison.Ordinal)) name = name.Substring(0, name.Length - 3) + "y";
            else if (name.EndsWith("ches", StringComparison.Ordinal)) name = name.Substring(0, name.Length - 2);
            else if (name.EndsWith("s", StringComparison.Ordinal)) name = name.Substring(0, name.Length - 1);
            return name.Replace('-', ' ');
        }

        private static string? FromJson(List<string> names, string? json)
        {
            if (String.IsNullOrWhiteSpace(json)) return null;
            try
            {
                Utf8JsonReader reader = new Utf8JsonReader(Encoding.UTF8.GetBytes(json));
                if (!reader.Read() || reader.TokenType != JsonTokenType.StartObject) return null;
                while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
                {
                    string name = reader.GetString() ?? "";
                    if (!reader.Read()) return null;
                    if (reader.TokenType == JsonTokenType.String && names.Contains(name, StringComparer.OrdinalIgnoreCase)) return reader.GetString();
                    reader.Skip();
                }
            }
            catch (JsonException)
            {
                // A body that is not JSON names nothing.
            }

            return null;
        }

        #endregion
    }
}
