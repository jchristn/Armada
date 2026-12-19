namespace Test.Shared.Suites.Tui
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;
    using Armada.Client.Models;
    using Armada.Tui.Text;
    using Test.Shared.Infrastructure;

    /// <summary>
    /// Compares a screen in English with the same screen in another language at one size, and finds the texts that are
    /// whole in English and cut in the translation.
    /// </summary>
    public static class TuiTextFit
    {
        #region Public-Methods

        /// <summary>
        /// Render a route in English and in other locales and report the translations that no longer fit.
        /// </summary>
        /// <param name="catalog">Catalog.</param>
        /// <param name="route">Route with its server.</param>
        /// <param name="width">Columns.</param>
        /// <param name="height">Rows.</param>
        /// <param name="locales">Locale codes.</param>
        /// <returns>One line per cut text.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public static List<string> Cut(I18nCatalog catalog, TuiFocusRoute route, int width, int height, IEnumerable<string> locales)
        {
            ArgumentNullException.ThrowIfNull(catalog);
            ArgumentNullException.ThrowIfNull(route);
            ArgumentNullException.ThrowIfNull(locales);
            List<string> problems = new List<string>();
            List<string>? shown = null;
            foreach (string locale in new[] { "en" }.Concat(locales))
            {
                using (TuiTestHost host = TuiCase.SignedIn(width, height, "/missions", route.Stub()))
                {
                    host.Tui.Context.Loc.SetCatalog(catalog);
                    host.Tui.Context.Loc.SetLocale(locale);
                    host.Tui.Context.Navigate(route.Path);
                    host.SettleRequests();
                    string frame = Flat(host.Screen());
                    if (shown == null)
                    {
                        shown = catalog.Locales["de"].Phrases!.Keys.Where(k => k.Length >= 4 && !k.Contains("{", StringComparison.Ordinal) && Shows(frame, Flat(k))).ToList();
                        continue;
                    }

                    foreach (string key in shown)
                    {
                        string text = Flat(catalog.Locales[locale].Phrases![key]);
                        if (text.Length < 4 || frame.Contains(text, StringComparison.Ordinal)) continue;
                        string? part = Enumerable.Range(2, text.Length - 2).Reverse().Select(n => text.Substring(0, n).TrimEnd()).FirstOrDefault(p => frame.Contains(" " + p + "...", StringComparison.Ordinal) || frame.Contains(" " + p + "~", StringComparison.Ordinal));
                        if (part != null) problems.Add(locale + " " + route.Path + " \"" + key + "\" -> \"" + text + "\" shows \"" + part + "...\"");
                        else if (Environment.GetEnvironmentVariable("ARMADA_TUI_FIT_LOST") == "1") problems.Add("LOST " + locale + " " + route.Path + " \"" + key + "\" -> \"" + text + "\"");
                    }
                }
            }

            return problems;
        }

        #endregion

        #region Private-Methods

        // One line of text: borders and line breaks read as blanks, so wrapped text still matches.
        private static string Flat(string text)
        {
            StringBuilder flat = new StringBuilder(" ");
            foreach (char c in text)
            {
                bool blank = Char.IsWhiteSpace(c) || (c >= '\u2500' && c <= '\u259f') || c == '|';
                if (!blank) flat.Append(c);
                else if (flat[flat.Length - 1] != ' ') flat.Append(' ');
            }

            return flat.ToString().Trim().Insert(0, " ");
        }

        private static bool Shows(string frame, string key)
        {
            int at = frame.IndexOf(key, StringComparison.Ordinal);
            return at >= 0 && (at + key.Length >= frame.Length || !Char.IsLetterOrDigit(frame[at + key.Length]));
        }

        #endregion
    }
}
