namespace Armada.Client.Localization
{
    using System;

    /// <summary>
    /// CLDR cardinal plural categories for the dashboard's locales (the TUI's equivalent of <c>Intl.PluralRules</c>).
    /// Thread-safe (stateless).
    /// </summary>
    public static class PluralRules
    {
        #region Public-Methods

        /// <summary>
        /// Plural category for a count: <c>one</c> or <c>other</c> for most supported locales (French treats 0 and 1 as
        /// one; Chinese, Cantonese, Japanese and Malay have only other). Russian adds <c>few</c> and <c>many</c>, Arabic also
        /// <c>zero</c> and <c>two</c>.
        /// </summary>
        /// <param name="locale">Locale code.</param>
        /// <param name="count">Count.</param>
        /// <returns>Category name.</returns>
        public static string Select(string? locale, long count)
        {
            string lang = (locale ?? "en").Split('-')[0].ToLowerInvariant();
            switch (lang)
            {
                case "ja":
                case "zh":
                case "yue":
                case "ko":
                case "ms":
                    return "other";
                case "fr":
                case "hi":
                case "pt":
                    return count == 0 || count == 1 ? "one" : "other";
                case "ru":
                    return Russian(Math.Abs(count));
                case "ar":
                    return Arabic(Math.Abs(count));
                default:
                    return count == 1 ? "one" : "other";
            }
        }

        #endregion

        #region Private-Methods

        private static string Russian(long count)
        {
            long last = count % 10;
            long lastTwo = count % 100;
            if (last == 1 && lastTwo != 11) return "one";
            return last >= 2 && last <= 4 && (lastTwo < 12 || lastTwo > 14) ? "few" : "many";
        }

        private static string Arabic(long count)
        {
            if (count == 0) return "zero";
            if (count == 1) return "one";
            if (count == 2) return "two";
            long lastTwo = count % 100;
            if (lastTwo >= 3 && lastTwo <= 10) return "few";
            return lastTwo >= 11 ? "many" : "other";
        }

        #endregion
    }
}
