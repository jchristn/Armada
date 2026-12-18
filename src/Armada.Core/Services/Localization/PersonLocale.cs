namespace Armada.Core.Services.Localization
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Models;

    /// <summary>
    /// A person's language (AG-2.29): which locales count, how a client's language becomes one, and the line that tells an
    /// employee which language to write in. The locales are those of the shared catalog.
    /// </summary>
    public static class PersonLocale
    {
        #region Public-Members

        /// <summary>
        /// The language of someone who has none set.
        /// </summary>
        public const string Default = "en";

        /// <summary>
        /// The shipped locales with the English name a prompt uses.
        /// </summary>
        public static IReadOnlyDictionary<string, string> EnglishNames { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["en"] = "English",
            ["es"] = "Spanish",
            ["zh-Hans"] = "Simplified Chinese",
            ["zh-Hant"] = "Traditional Chinese",
            ["yue-Hant"] = "Cantonese",
            ["ja"] = "Japanese",
            ["de"] = "German",
            ["fr"] = "French",
            ["it"] = "Italian"
        };

        #endregion

        #region Private-Members

        private static readonly Dictionary<string, string> _Aliases = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["zh-TW"] = "zh-Hant", ["cmn-Hant"] = "zh-Hant",
            ["zh-HK"] = "yue-Hant", ["zh-MO"] = "yue-Hant", ["yue"] = "yue-Hant", ["zh-Hant-HK"] = "yue-Hant", ["zh-Hant-MO"] = "yue-Hant",
            ["zh"] = "zh-Hans", ["cmn"] = "zh-Hans"
        };

        #endregion

        #region Public-Methods

        /// <summary>
        /// The shipped locale for a code, an alias or a regional form such as <c>es-MX</c>.
        /// </summary>
        /// <param name="locale">BCP 47 tag, or null.</param>
        /// <returns>The shipped code, or null when Armada does not ship the language.</returns>
        public static string? Resolve(string? locale)
        {
            string tag = (locale ?? String.Empty).Trim().Replace('_', '-');
            while (tag.Length > 0)
            {
                string? shipped = EnglishNames.Keys.FirstOrDefault(k => String.Equals(k, tag, StringComparison.OrdinalIgnoreCase));
                if (shipped != null) return shipped;
                if (_Aliases.TryGetValue(tag, out string? alias)) return alias;
                int dash = tag.LastIndexOf('-');
                tag = dash < 0 ? String.Empty : tag.Substring(0, dash);
            }

            return null;
        }

        /// <summary>
        /// The first language of an <c>Accept-Language</c> header that Armada ships, by its weight.
        /// </summary>
        /// <param name="header">Header value, or null.</param>
        /// <returns>The shipped code, or null.</returns>
        public static string? FromAcceptLanguage(string? header)
        {
            if (String.IsNullOrWhiteSpace(header)) return null;
            return header.Split(',')
                .Select(part => part.Split(';'))
                .OrderByDescending(Weight)
                .Where(part => Weight(part) > 0)
                .Select(part => Resolve(part[0]))
                .FirstOrDefault(code => code != null);
        }

        /// <summary>
        /// The line that tells an employee which language to write in for a person.
        /// </summary>
        /// <param name="locale">The person's language, or null when none is set.</param>
        /// <returns>One line of prompt text.</returns>
        public static string PromptLine(string? locale)
        {
            string code = Resolve(locale) ?? Default;
            return "Language: write what this person will read in " + EnglishNames[code] + " (" + code + "), unless they write in another language or ask for one. "
                + "Keep code, commands, paths, identifiers and quoted text as they are.";
        }

        /// <summary>
        /// The <see cref="PromptLine"/> for a user.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="userId">User identifier, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One line of prompt text; English when the user is unknown.</returns>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public static async Task<string> PromptLineForAsync(DatabaseDriver database, string? userId, CancellationToken token = default)
        {
            if (database == null) throw new ArgumentNullException(nameof(database));
            UserMaster? user = String.IsNullOrEmpty(userId) ? null : await database.Users.ReadByIdAsync(userId!, token).ConfigureAwait(false);
            return PromptLine(user?.Locale);
        }

        /// <summary>
        /// Record the language of the client a person signs in with, when they have none yet.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="userId">User who signed in, or null.</param>
        /// <param name="clientLocale">The language the client says it shows, or null.</param>
        /// <param name="acceptLanguage">The request's <c>Accept-Language</c> header, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when a language was recorded.</returns>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public static async Task<bool> RecordFirstClientAsync(DatabaseDriver database, string? userId, string? clientLocale, string? acceptLanguage, CancellationToken token = default)
        {
            if (database == null) throw new ArgumentNullException(nameof(database));
            string? locale = Resolve(clientLocale) ?? FromAcceptLanguage(acceptLanguage);
            if (locale == null || String.IsNullOrEmpty(userId)) return false;
            return await database.Users.SetLocaleIfNoneAsync(userId!, locale, token).ConfigureAwait(false);
        }

        #endregion

        #region Private-Methods

        private static double Weight(string[] part)
        {
            foreach (string parameter in part.Skip(1))
            {
                string[] pair = parameter.Split('=');
                if (pair.Length == 2 && String.Equals(pair[0].Trim(), "q", StringComparison.OrdinalIgnoreCase)
                    && Double.TryParse(pair[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double weight)) return weight;
            }

            return 1;
        }

        #endregion
    }
}
