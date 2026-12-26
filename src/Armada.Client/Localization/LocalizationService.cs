namespace Armada.Client.Localization
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Text;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Models;
    using Armada.Core.Services.Localization;

    /// <summary>
    /// The TUI's i18n runtime over the dashboard's shared catalog (<c>/dashboard/i18n</c>): exact phrases,
    /// section labels, single-word terms, ICU plural blocks with locale plural rules, <c>{{name}}</c> interpolation,
    /// and locale formatting. Dynamic text is translated as a keyed template plus arguments (for example
    /// <c>T("{{count}}s ago", args)</c>); rendered text is never re-parsed with patterns, and argument values (user
    /// data such as names) are inserted after translation, so they are never translated themselves. Text passed to
    /// <see cref="T(string)"/> is still looked up as an exact phrase, section, or single-word term, so callers pass
    /// fixed English labels there, not user data. English is the source
    /// locale and the fallback. Reads are thread-safe; <see cref="SetLocale"/> and <see cref="SetCatalog"/> should be
    /// called on the UI loop thread.
    /// </summary>
    public class LocalizationService : ITextLocalizer
    {
        #region Public-Members

        /// <inheritdoc />
        public string Locale
        {
            get { return _Locale; }
        }

        /// <summary>
        /// Culture used for number and date formatting.
        /// </summary>
        public CultureInfo Culture { get; private set; } = CultureInfo.GetCultureInfo("en-US");

        /// <summary>
        /// Loaded catalog, or null before <see cref="LoadAsync"/> succeeds (English only).
        /// </summary>
        public I18nCatalog? Catalog
        {
            get { return _Catalog; }
        }

        /// <summary>
        /// Supported locales (the catalog's list, or the dashboard's built-in list). Never null.
        /// </summary>
        public IReadOnlyList<I18nLocaleMeta> SupportedLocales
        {
            get
            {
                I18nCatalog? catalog = _Catalog;
                IReadOnlyList<I18nLocaleMeta> all = catalog != null && catalog.SupportedLocales.Count > 0 ? catalog.SupportedLocales : DefaultLocales;
                return LeftToRightOnly ? all.Where(l => l.Dir != "rtl").ToList() : all;
            }
        }

        /// <summary>
        /// Leave out languages written from right to left. Set by the TUI: terminals do not agree on who orders such text.
        /// </summary>
        public bool LeftToRightOnly { get; set; } = false;

        /// <summary>
        /// Raised after the locale or catalog changes.
        /// </summary>
        public event EventHandler? Changed;

        /// <summary>
        /// The languages this build ships, used until the catalog loads.
        /// </summary>
        public static IReadOnlyList<I18nLocaleMeta> DefaultLocales { get; } = BuildDefaultLocales();

        #endregion

        #region Private-Members

        private static readonly Regex _IcuPluralStart = new Regex(@"\{\s*([A-Za-z_][A-Za-z0-9_]*)\s*,\s*plural\s*,", RegexOptions.Compiled);
        private static readonly Regex _WordWithUse = new Regex(@"^(\s*[A-Z][a-z]+(?: [A-Z][a-z]+)?)\|(?:verb|noun|work|tab)(\s*)$", RegexOptions.Compiled);
        private volatile I18nCatalog? _Catalog = null;
        private volatile string _Locale = "en";
        private volatile ArmadaClient? _Client = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate in English with no catalog.
        /// </summary>
        public LocalizationService()
        {
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Fetch the list of languages and the active one's translations from the server; <see cref="SetLocale"/> fetches
        /// another language when it is chosen. A server older than the split catalog sends all at once. Failures leave the service in English and return false.
        /// </summary>
        /// <param name="client">Client.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when a catalog was loaded.</returns>
        public async Task<bool> LoadAsync(ArmadaClient client, CancellationToken token = default)
        {
            if (client == null) throw new ArgumentNullException(nameof(client));
            try
            {
                I18nCatalog? catalog = await IndexAsync(client, token).ConfigureAwait(false)
                    ?? await client.Support.GetI18nCatalogAsync(token).ConfigureAwait(false);
                if (catalog == null) return false;
                _Client = client;
                await AddPackAsync(client, catalog, _Locale, token).ConfigureAwait(false);
                _Catalog = catalog;
                return true;
            }
            catch (ArmadaApiException)
            {
                return false;
            }
        }

        /// <summary>
        /// Replace the catalog (tests, offline use) and raise <see cref="Changed"/>.
        /// </summary>
        /// <param name="catalog">Catalog, or null for English only.</param>
        public void SetCatalog(I18nCatalog? catalog)
        {
            _Catalog = catalog;
            SetLocale(_Locale);
        }

        /// <summary>
        /// Select a locale (aliases such as <c>zh-CN</c> and <c>ja-JP</c> are normalized; unknown codes fall back to the
        /// catalog default) and raise <see cref="Changed"/>. When its translations are not here yet they are fetched, and
        /// <see cref="Changed"/> is raised again, from another thread, once they are.
        /// </summary>
        /// <param name="locale">Locale code or alias.</param>
        /// <returns>The normalized locale code.</returns>
        public string SetLocale(string? locale)
        {
            _Locale = Normalize(locale);
            Culture = ResolveCulture(_Locale);
            EventHandler? handler = Changed;
            if (handler != null) handler(this, EventArgs.Empty);
            ArmadaClient? client = _Client;
            I18nCatalog? catalog = _Catalog;
            if (client != null && catalog != null && NeedsPack(catalog, _Locale)) _ = FetchAsync(client, catalog, _Locale);
            return _Locale;
        }

        /// <summary>
        /// Normalize a locale code or alias to a supported code (the dashboard's <c>normalizeLocale</c>).
        /// </summary>
        /// <param name="locale">Code or alias.</param>
        /// <returns>Supported code, or the default locale.</returns>
        public string Normalize(string? locale)
        {
            string source = (locale ?? "").Trim();
            string fallback = _Catalog != null && !String.IsNullOrEmpty(_Catalog.DefaultLocale) ? _Catalog.DefaultLocale : "en";
            if (source.Length == 0) return fallback;
            if (String.Equals(source, PseudoLocale.Code, StringComparison.OrdinalIgnoreCase)) return PseudoLocale.Code;
            foreach (I18nLocaleMeta meta in SupportedLocales)
            {
                if (String.Equals(meta.Code, source, StringComparison.OrdinalIgnoreCase)) return meta.Code;
                if (meta.Aliases != null && meta.Aliases.Any(a => String.Equals(a, source, StringComparison.OrdinalIgnoreCase))) return meta.Code;
            }

            string lang = source.Split('-', '_')[0];
            foreach (I18nLocaleMeta meta in SupportedLocales)
            {
                if (String.Equals(meta.Code.Split('-')[0], lang, StringComparison.OrdinalIgnoreCase)) return meta.Code;
            }

            return fallback;
        }

        /// <inheritdoc />
        public string T(string text)
        {
            return Translate(text);
        }

        /// <inheritdoc />
        public string T(string text, IDictionary<string, object?> args)
        {
            string translated = Translate(text);
            string plural = FormatIcuPlurals(translated, args);
            return Interpolate(plural, args);
        }

        /// <inheritdoc />
        public string FormatNumber(long value)
        {
            return value.ToString("N0", Culture);
        }

        /// <inheritdoc />
        public string FormatDateTime(DateTime utc)
        {
            DateTime local = (utc.Kind == DateTimeKind.Local ? utc : DateTime.SpecifyKind(utc, DateTimeKind.Utc)).ToLocalTime();
            return local.ToString("g", Culture);
        }

        /// <inheritdoc />
        public string FormatRelative(DateTime utc, DateTime nowUtc)
        {
            TimeSpan span = nowUtc - utc;
            if (span.TotalSeconds < 5) return Translate("just now");
            if (span.TotalSeconds < 60) return T("{{count}}s ago", LocalizationArgs.Of("count", (int)span.TotalSeconds));
            if (span.TotalMinutes < 60) return T("{{count}}m ago", LocalizationArgs.Of("count", (int)span.TotalMinutes));
            if (span.TotalHours < 24) return T("{{count}}h ago", LocalizationArgs.Of("count", (int)span.TotalHours));
            return T("{{count}}d ago", LocalizationArgs.Of("count", (int)span.TotalDays));
        }

        /// <summary>
        /// Format ICU plural blocks: <c>#</c> becomes the locale-formatted count, <c>=N</c> exact branches win, and
        /// malformed messages are returned unchanged (the dashboard's <c>formatIcuPlurals</c>).
        /// </summary>
        /// <param name="text">Message.</param>
        /// <param name="args">Values; the plural variable must be numeric.</param>
        /// <returns>Formatted text.</returns>
        public string FormatIcuPlurals(string text, IDictionary<string, object?>? args)
        {
            if (String.IsNullOrEmpty(text) || !text.Contains("plural")) return text ?? "";
            StringBuilder result = new StringBuilder();
            int cursor = 0;
            Match match = _IcuPluralStart.Match(text, 0);
            while (match.Success)
            {
                Dictionary<string, string>? branches = ParsePluralBranches(text, match.Index + match.Length, out int end);
                if (branches == null) break;
                long count = 0;
                if (args != null && args.TryGetValue(match.Groups[1].Value, out object? raw) && raw != null)
                {
                    Int64.TryParse(Convert.ToString(raw, CultureInfo.InvariantCulture), NumberStyles.Any, CultureInfo.InvariantCulture, out count);
                }

                string category = PluralRules.Select(_Locale, count);
                string branch = branches.TryGetValue("=" + count, out string? exact) ? exact
                    : branches.TryGetValue(category, out string? cat) ? cat
                    : branches.TryGetValue("other", out string? other) ? other : "";
                result.Append(text.Substring(cursor, match.Index - cursor));
                result.Append(FormatIcuPlurals(branch, args).Replace("#", FormatNumber(count)));
                cursor = end;
                match = _IcuPluralStart.Match(text, end);
            }

            result.Append(text.Substring(cursor));
            return result.ToString();
        }

        #endregion

        #region Private-Methods

        private static async Task<I18nCatalog?> IndexAsync(ArmadaClient client, CancellationToken token)
        {
            try
            {
                I18nCatalog? index = await client.Support.GetI18nIndexAsync(token).ConfigureAwait(false);
                return index != null && index.SupportedLocales.Count > 0 ? index : null;
            }
            catch (ArmadaApiException)
            {
                return null;
            }
        }

        // The pseudo-locale marks what any language translates, so it reads one of them.
        private static string PackOf(string locale)
        {
            return locale == PseudoLocale.Code ? "es" : locale;
        }

        private static bool NeedsPack(I18nCatalog catalog, string locale)
        {
            string code = PackOf(locale);
            return code != "en" && !catalog.Locales.ContainsKey(code) && catalog.SupportedLocales.Any(l => l.Code == code);
        }

        private static async Task<bool> AddPackAsync(ArmadaClient client, I18nCatalog catalog, string locale, CancellationToken token)
        {
            if (!NeedsPack(catalog, locale)) return false;
            I18nLocalePack? pack = await client.Support.GetI18nPackAsync(PackOf(locale), token).ConfigureAwait(false);
            if (pack == null) return false;
            Dictionary<string, I18nLocalePack> locales = new Dictionary<string, I18nLocalePack>(catalog.Locales) { [PackOf(locale)] = pack };
            catalog.Locales = locales;
            return true;
        }

        private async Task FetchAsync(ArmadaClient client, I18nCatalog catalog, string locale)
        {
            try
            {
                if (!await AddPackAsync(client, catalog, locale, CancellationToken.None).ConfigureAwait(false) || _Locale != locale) return;
                EventHandler? handler = Changed;
                if (handler != null) handler(this, EventArgs.Empty);
            }
            catch (ArmadaApiException)
            {
                // The words stay in English; choosing the language again tries again.
            }
        }

        private string Translate(string text)
        {
            if (String.IsNullOrEmpty(text)) return text ?? "";
            bool selectionKey = text.StartsWith("usageSelection.", StringComparison.Ordinal);
            if (_Locale == "en") return selectionKey ? Armada.Core.Services.UsageSelectionText.Get(text) : WithoutUse(text);
            I18nCatalog? catalog = _Catalog;
            if (_Locale == PseudoLocale.Code)
            {
                if (selectionKey) return PseudoLocale.Write(Armada.Core.Services.UsageSelectionText.Get(text));
                return IsCatalogMessage(catalog, text.Trim()) ? Preserve(text, PseudoLocale.Write(WithoutUse(text))) : WithoutUse(text);
            }

            if (catalog == null || !catalog.Locales.TryGetValue(_Locale, out I18nLocalePack? pack) || pack == null) return selectionKey ? Armada.Core.Services.UsageSelectionText.Get(text) : WithoutUse(text);
            string trimmed = text.Trim();
            if (trimmed.Length == 0) return text;

            if (pack.Phrases != null && pack.Phrases.TryGetValue(trimmed, out string? phrase)) return Preserve(text, phrase);
            if (pack.Sections != null && pack.Sections.TryGetValue(trimmed, out string? section)) return Preserve(text, section);

            if (!trimmed.Contains(' ') && !trimmed.Contains('\n') && pack.Terms != null && pack.Terms.TryGetValue(trimmed, out string? term))
                return Preserve(text, term);

            return selectionKey ? Armada.Core.Services.UsageSelectionText.Get(text) : WithoutUse(text);
        }

        // One English word can need two translations: "Open" is an action in a key hint and a state in a table. The second use has
        // its own catalog key, the word and what it is there ("Open|verb", "Review|noun"). English shows the word alone.
        private static string WithoutUse(string text)
        {
            return text.Contains('|') ? _WordWithUse.Replace(text, "$1$2") : text;
        }

        private static bool IsCatalogMessage(I18nCatalog? catalog, string text)
        {
            if (catalog == null) return false;
            return catalog.Locales.Values.Any(pack => (pack.Phrases != null && pack.Phrases.ContainsKey(text))
                || (pack.Sections != null && pack.Sections.ContainsKey(text))
                || (pack.Terms != null && pack.Terms.ContainsKey(text)));
        }

        private static string Preserve(string original, string translated)
        {
            int lead = original.Length - original.TrimStart().Length;
            int trail = original.Length - original.TrimEnd().Length;
            return original.Substring(0, lead) + translated.Trim() + original.Substring(original.Length - trail);
        }

        private static string Interpolate(string template, IDictionary<string, object?>? args)
        {
            if (args == null || args.Count == 0 || String.IsNullOrEmpty(template)) return template ?? "";
            string result = template;
            foreach (KeyValuePair<string, object?> kvp in args)
            {
                result = result.Replace("{{" + kvp.Key + "}}", kvp.Value == null ? "" : Convert.ToString(kvp.Value, CultureInfo.InvariantCulture));
            }

            return result;
        }

        private static Dictionary<string, string>? ParsePluralBranches(string text, int start, out int end)
        {
            Dictionary<string, string> branches = new Dictionary<string, string>(StringComparer.Ordinal);
            int i = start;
            end = start;
            while (i < text.Length)
            {
                while (i < text.Length && Char.IsWhiteSpace(text[i])) i++;
                if (i < text.Length && text[i] == '}')
                {
                    end = i + 1;
                    return branches;
                }

                Match selector = Regex.Match(text.Substring(i), @"^(=\d+|[A-Za-z]+)\s*\{");
                if (!selector.Success) return null;
                string key = selector.Groups[1].Value;
                i += selector.Length;
                int depth = 1;
                int bodyStart = i;
                while (i < text.Length && depth > 0)
                {
                    if (text[i] == '{') depth++;
                    else if (text[i] == '}') depth--;
                    if (depth > 0) i++;
                }

                if (depth != 0) return null;
                branches[key] = text.Substring(bodyStart, i - bodyStart);
                i++;
            }

            return null;
        }

        private static CultureInfo ResolveCulture(string locale)
        {
            string name = locale switch
            {
                "en" => "en-US",
                "zh-Hans" => "zh-CN",
                "zh-Hant" => "zh-TW",
                "yue-Hant" => "zh-HK",
                _ => locale
            };
            try
            {
                return CultureInfo.GetCultureInfo(name);
            }
            catch (CultureNotFoundException)
            {
                return CultureInfo.InvariantCulture;
            }
        }

        private static IReadOnlyList<I18nLocaleMeta> BuildDefaultLocales()
        {
            return LocaleRegistry.Locales
                .Select(l => new I18nLocaleMeta { Code = l.Code, Label = l.Label, NativeLabel = l.NativeLabel, Dir = l.Dir, Aliases = l.Aliases.ToList() })
                .ToList().AsReadOnly();
        }

        #endregion
    }
}
