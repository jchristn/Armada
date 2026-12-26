namespace Armada.Core.Services.Localization
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Text.Json;

    /// <summary>
    /// The translations of <see cref="ServerMessages"/>, for the one text the server must word itself: the title and body
    /// of a push, which the phone shows without starting the app. Loaded once from the shared catalog, of which only the
    /// declared sentences are kept. Thread safe.
    /// </summary>
    public sealed class ServerMessageCatalog
    {
        #region Public-Members

        /// <summary>
        /// Locales with translations, English not included.
        /// </summary>
        public IReadOnlyCollection<string> Locales => _Phrases.Keys;

        #endregion

        #region Private-Members

        private readonly Dictionary<string, Dictionary<string, string>> _Phrases = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Read the shared catalog, one language at a time.
        /// </summary>
        /// <param name="open">Opens a catalog file by its name, such as <c>de.json</c>; null when there is none.</param>
        /// <exception cref="ArgumentNullException">Thrown when open is null.</exception>
        /// <exception cref="JsonException">Thrown when a file is not a language of the catalog.</exception>
        public ServerMessageCatalog(Func<string, Stream?> open)
        {
            ArgumentNullException.ThrowIfNull(open);
            foreach (ShippedLocale locale in LocaleRegistry.Locales)
            {
                using Stream? stream = open(locale.Code + ".json");
                if (stream == null) continue;
                I18nCatalogLocale pack = JsonSerializer.Deserialize<I18nCatalogLocale>(stream) ?? new I18nCatalogLocale();
                Dictionary<string, string> kept = new Dictionary<string, string>(StringComparer.Ordinal);
                foreach (string key in ServerMessages.Templates.Keys)
                    if (pack.Phrases.TryGetValue(key, out string? phrase) && !String.IsNullOrEmpty(phrase)) kept[key] = phrase;
                _Phrases[locale.Code] = kept;
            }
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The translated template of a key, or null when the locale lacks it.
        /// </summary>
        /// <param name="locale">Catalog locale code.</param>
        /// <param name="key">Message key.</param>
        /// <returns>The template, or null.</returns>
        public string? Template(string? locale, string key)
        {
            if (locale == null || !_Phrases.TryGetValue(locale, out Dictionary<string, string>? phrases)) return null;
            return phrases.TryGetValue(key, out string? phrase) ? phrase : null;
        }

        /// <summary>
        /// Word a message in a person's language, in English when the locale is unknown or lacks it.
        /// </summary>
        /// <param name="message">Message.</param>
        /// <param name="locale">A locale or an alias such as "de-AT", or null.</param>
        /// <returns>The sentence.</returns>
        /// <exception cref="ArgumentNullException">Thrown when message is null.</exception>
        public string Word(ServerMessage message, string? locale)
        {
            ArgumentNullException.ThrowIfNull(message);
            string? template = Template(PersonLocale.Resolve(locale), message.Key);
            return template == null ? message.Text : ServerMessage.Fill(template, message.Params);
        }

        #endregion
    }
}
