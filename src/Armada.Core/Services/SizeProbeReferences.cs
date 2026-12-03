namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Text.RegularExpressions;

    /// <summary>
    /// Reads the paths, modules and symbols a request names (R17-5.1). Deterministic text rules only, no model call.
    /// </summary>
    public static class SizeProbeReferences
    {
        #region Public-Members

        /// <summary>Most symbols kept from one request.</summary>
        public const int MaxSymbols = 40;

        /// <summary>Most paths or modules kept from one request.</summary>
        public const int MaxPaths = 60;

        /// <summary>Extensions that make a token without a slash a file path.</summary>
        public static readonly IReadOnlyCollection<string> KnownExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "c", "cc", "cfg", "cpp", "cs", "csproj", "css", "go", "h", "hpp", "html", "ini", "java", "js", "json", "jsx", "kt",
            "lock", "md", "php", "proto", "props", "py", "rb", "rs", "scss", "sh", "sln", "sql", "swift", "toml", "ts", "tsx",
            "txt", "xml", "yaml", "yml"
        };

        #endregion

        #region Private-Members

        private static readonly Regex _Token = new Regex(@"[A-Za-z0-9_@./\-]+", RegexOptions.Compiled | RegexOptions.CultureInvariant);
        private static readonly Regex _Backticked = new Regex(@"`([^`\r\n]{1,200})`", RegexOptions.Compiled | RegexOptions.CultureInvariant);
        private static readonly Regex _Call = new Regex(@"\b([A-Za-z_][A-Za-z0-9_]{2,})\(", RegexOptions.Compiled | RegexOptions.CultureInvariant);
        private static readonly Regex _Identifier = new Regex(@"^[A-Za-z_][A-Za-z0-9_]{2,}$", RegexOptions.Compiled | RegexOptions.CultureInvariant);
        private static readonly Regex _Dotted = new Regex(@"^[A-Za-z_][A-Za-z0-9_]*(\.[A-Za-z_][A-Za-z0-9_]*)+$", RegexOptions.Compiled | RegexOptions.CultureInvariant);
        private static readonly Regex _Camel = new Regex(@"^[A-Z][A-Za-z0-9]*[a-z][A-Za-z0-9]*$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

        #endregion

        #region Public-Methods

        /// <summary>
        /// Read the references in a request.
        /// </summary>
        /// <param name="text">The request (the Architect mission's description); null reads as empty.</param>
        /// <returns>The references found.</returns>
        public static SizeProbeReferenceSet Extract(string? text)
        {
            SizeProbeReferenceSet set = new SizeProbeReferenceSet();
            if (String.IsNullOrWhiteSpace(text)) return set;
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);

            foreach (Match match in _Token.Matches(text))
            {
                string token = Trim(match.Value);
                if (token.Length < 2 || token.Contains("://", StringComparison.Ordinal) || token.StartsWith("@", StringComparison.Ordinal)) continue;
                if (IsUrlContext(text, match.Index)) continue;
                if (token.Contains('/'))
                {
                    if (token.StartsWith("/", StringComparison.Ordinal) || token.Contains("//", StringComparison.Ordinal)) continue;
                    AddPath(set.Paths, seen, token);
                }
                else if (HasKnownExtension(token))
                {
                    AddPath(set.Paths, seen, token);
                }
                else if (_Dotted.IsMatch(token))
                {
                    if (set.Modules.Count < MaxPaths && seen.Add("m:" + token)) set.Modules.Add(token);
                    // Type.Member (LedgerService.PostEntry) names code, not a file: its symbol-shaped segments are symbols too.
                    foreach (string segment in token.Split('.'))
                        if (IsSymbolShape(segment)) AddSymbol(set.Symbols, seen, segment);
                }
                else if (IsSymbolShape(token))
                {
                    AddSymbol(set.Symbols, seen, token);
                }
            }

            foreach (Match match in _Backticked.Matches(text))
            {
                foreach (string part in match.Groups[1].Value.Split(new[] { ' ', '\t', '(', ')', ',', '=', '[', ']' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    string token = Trim(part);
                    if (_Identifier.IsMatch(token)) AddSymbol(set.Symbols, seen, token);
                }
            }

            foreach (Match match in _Call.Matches(text))
                AddSymbol(set.Symbols, seen, match.Groups[1].Value);

            return set;
        }

        /// <summary>
        /// Whether a token ends in a known file extension (see <see cref="KnownExtensions"/>).
        /// </summary>
        /// <param name="token">Token.</param>
        /// <returns>True when the last dot is followed by a known extension.</returns>
        public static bool HasKnownExtension(string? token)
        {
            if (String.IsNullOrEmpty(token)) return false;
            int slash = token.LastIndexOf('/');
            int dot = token.LastIndexOf('.');
            if (dot <= slash + 1 || dot == token.Length - 1) return false;
            return KnownExtensions.Contains(token.Substring(dot + 1));
        }

        #endregion

        #region Private-Methods

        private static string Trim(string token)
        {
            string value = token.Trim('\'', '"', '`').TrimEnd('.', ',', ';', ':', '-').TrimStart('-');
            while (value.StartsWith("./", StringComparison.Ordinal)) value = value.Substring(2);
            return value;
        }

        private static bool IsUrlContext(string text, int index)
        {
            int start = Math.Max(0, index - 8);
            string before = text.Substring(start, index - start);
            return before.EndsWith("http://", StringComparison.OrdinalIgnoreCase) || before.EndsWith("https://", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsSymbolShape(string token)
        {
            if (!_Identifier.IsMatch(token)) return false;
            if (token.Contains('_')) return token.Trim('_').Length >= 3;
            if (!_Camel.IsMatch(token)) return false;
            int uppers = 0;
            foreach (char c in token) if (Char.IsUpper(c)) uppers++;
            return uppers >= 2;
        }

        private static void AddPath(List<string> paths, HashSet<string> seen, string token)
        {
            string path = OwnedPathMatcher.Normalize(token);
            if (path.StartsWith("./", StringComparison.Ordinal)) path = path.Substring(2);
            if (path.Length < 2 || paths.Count >= MaxPaths) return;
            if (seen.Add("p:" + path)) paths.Add(path);
        }

        private static void AddSymbol(List<string> symbols, HashSet<string> seen, string token)
        {
            if (symbols.Count >= MaxSymbols || token.Length < 3) return;
            if (seen.Add("s:" + token)) symbols.Add(token);
        }

        #endregion
    }
}
