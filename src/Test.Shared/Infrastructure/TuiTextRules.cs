namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.RegularExpressions;
    using Armada.Client.Models;

    /// <summary>
    /// Finds English text in the TUI sources that no shipped language would translate: text missing from the catalog, and
    /// text put on screen without asking the catalog. A single lowercase word outside a translation call looks like a key
    /// and is not reported.
    /// </summary>
    public sealed class TuiTextRules
    {
        #region Private-Members

        private static readonly TimeSpan _Limit = TimeSpan.FromSeconds(2);
        private static readonly Regex _Hole = new Regex(@"\{\{[\w.]+\}\}|\{\}", RegexOptions.CultureInvariant, _Limit);
        private static readonly Regex _Keys = new Regex(@"(?<![A-Za-z])(Enter|Esc|Tab|Space|Del|End|Home|Up|Down|PgUp|PgDn|F\d+|(Ctrl|Alt|Shift)\+?([A-Z0-9](?![a-z]))?)(?![A-Za-z])", RegexOptions.CultureInvariant, _Limit);
        private static readonly Regex _Sentence = new Regex(@"[A-Za-z]{2,}[,.:;]?( +/)? +([A-Za-z] +)*[A-Za-z]{2,}", RegexOptions.CultureInvariant, _Limit);
        private static readonly Regex _Word = new Regex(@"^[^A-Za-z]*[A-Z][a-z]+(-[A-Za-z]+)*[^A-Za-z]*$", RegexOptions.CultureInvariant, _Limit);
        private static readonly Regex _Letters = new Regex("[A-Za-z]{2,}", RegexOptions.CultureInvariant, _Limit);
        private static readonly HashSet<string> _Translate = new HashSet<string>(StringComparer.Ordinal) { "T", "Tr", "L", "Say", "tr", "translate", "Translate" };
        private readonly I18nCatalog _Catalog;
        private readonly TextAllowlist _Allow;
        private readonly HashSet<string> _Used = new HashSet<string>(StringComparer.Ordinal);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="catalog">Catalog the client ships.</param>
        /// <param name="allow">What may stay English; the TUI's when null.</param>
        /// <exception cref="ArgumentNullException">The catalog is null.</exception>
        public TuiTextRules(I18nCatalog catalog, TextAllowlist? allow = null)
        {
            _Catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            _Allow = allow ?? TextAllowlist.Tui;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The locales that lack a text.
        /// </summary>
        /// <param name="text">English text.</param>
        /// <returns>Locale codes; empty when every locale has it.</returns>
        /// <exception cref="ArgumentNullException">The text is null.</exception>
        public List<string> Missing(string text)
        {
            ArgumentNullException.ThrowIfNull(text);
            return _Catalog.Locales.Where(l => l.Value.Phrases?.ContainsKey(text) != true && l.Value.Sections?.ContainsKey(text) != true && (text.Contains(' ') || l.Value.Terms?.ContainsKey(text) != true)).Select(l => l.Key).ToList();
        }

        /// <summary>
        /// Text that is not in the catalog of every locale.
        /// </summary>
        /// <param name="literals">Literals of the TUI sources.</param>
        /// <returns>One line per problem.</returns>
        /// <exception cref="ArgumentNullException">The literals are null.</exception>
        public List<string> NotInCatalog(IEnumerable<TuiTextLiteral> literals)
        {
            ArgumentNullException.ThrowIfNull(literals);
            List<string> problems = new List<string>();
            foreach (TuiTextLiteral literal in literals.Where(l => !l.Interpolated))
            {
                string text = literal.Text.Trim();
                if (!Reads(literal)) continue;
                List<string> missing = Missing(text);
                if (missing.Count == 0 || Allowed(literal)) continue;
                problems.Add(literal.Location + " \"" + text.Replace("\n", "\\n") + "\" is missing from " + String.Join(", ", missing));
            }

            return problems;
        }

        /// <summary>
        /// Text that reaches the screen without asking the catalog: added to other text, or with values written into it.
        /// </summary>
        /// <param name="literals">Literals of the TUI sources.</param>
        /// <returns>One line per problem.</returns>
        /// <exception cref="ArgumentNullException">The literals are null.</exception>
        public List<string> DrawnRaw(IEnumerable<TuiTextLiteral> literals)
        {
            ArgumentNullException.ThrowIfNull(literals);
            return literals.Where(l => (l.Interpolated || l.Joined) && !l.Calls.Any(_Translate.Contains) && Reads(l) && !Allowed(l))
                .Select(l => l.Location + " \"" + l.Text.Replace("\n", "\\n") + "\" is joined to other text without T(...)").ToList();
        }

        /// <summary>
        /// Allowlist entries that no text needed. Call it after the other checks ran over all sources.
        /// </summary>
        /// <returns>One line per entry.</returns>
        public List<string> UnusedAllowances()
        {
            return _Allow.Files.Keys.Concat(_Allow.Members.Keys).Concat(_Allow.Texts.Keys).Concat(_Allow.Calls.Keys).Where(k => !_Used.Contains(k)).ToList();
        }

        #endregion

        #region Private-Methods

        // Whether the literal is text for a person at all.
        private static bool Reads(TuiTextLiteral literal)
        {
            if (literal.Compared) return false;
            bool translated = literal.Calls.Any(_Translate.Contains);
            string text = _Keys.Replace(_Hole.Replace(literal.Text, " "), " ").Trim();
            if (!_Letters.IsMatch(text)) return false;
            // T("Saved {{name}}", "name", value): a name of a value.
            if (translated && literal.Argument >= 1 && _Translate.Contains(literal.Calls[0]) && text.All(Char.IsLetterOrDigit) && Char.IsLower(text[0])) return false;
            if (translated || _Sentence.IsMatch(text)) return true;
            return _Word.IsMatch(text) && text.IndexOfAny(new[] { '_', '/', '<', '>', '\\', '=', '`' }) < 0;
        }

        private bool Allowed(TuiTextLiteral literal)
        {
            string call = literal.Calls.Count > 0 ? literal.Calls[0] : "";
            string? byCall = _Allow.Calls.Keys.FirstOrDefault(k => k[0] == '*' ? call.EndsWith(k.Substring(1), StringComparison.Ordinal) : call == k);
            if (byCall != null) return Use(byCall);
            if (_Allow.Files.ContainsKey(literal.File)) return Use(literal.File);
            string member = literal.File + "#" + literal.Member;
            if (_Allow.Members.ContainsKey(member)) return Use(member);
            string text = _Keys.Replace(_Hole.Replace(literal.Text, " "), " ").Trim(' ', '\n', '(', ')', '[', ']', '{', '}', '`', ':', '-', '+', '"', '.');
            return _Allow.Texts.ContainsKey(text) ? Use(text) : _Allow.Texts.ContainsKey(literal.Text.Trim()) && Use(literal.Text.Trim());
        }

        private bool Use(string entry)
        {
            _Used.Add(entry);
            return true;
        }

        #endregion
    }
}
