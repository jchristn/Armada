namespace Armada.Client.Localization
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Client.Models;

    /// <summary>
    /// A client's language setting: <see cref="Auto"/> follows the system's language, as VS Code's <c>armada.language</c>
    /// does, and any other value names one of the shipped languages. The setting is resolved to a catalog locale with
    /// <see cref="LocalizationService.Normalize"/>, so aliases and regional codes (de-AT, zh-TW) choose the same language
    /// in every client.
    /// </summary>
    public static class LocaleChoice
    {
        #region Public-Members

        /// <summary>
        /// The setting that follows the system's language.
        /// </summary>
        public const string Auto = "auto";

        #endregion

        #region Public-Methods

        /// <summary>
        /// The locale a setting chooses.
        /// </summary>
        /// <param name="setting"><see cref="Auto"/>, empty or null for the system's language, else a locale code or alias.</param>
        /// <param name="systemCulture">The system's culture name, such as <c>de-DE</c>; empty or null reads as English.</param>
        /// <param name="localizer">Localizer whose catalog lists the shipped languages.</param>
        /// <returns>A supported locale code; English when nothing matches.</returns>
        /// <exception cref="ArgumentNullException">The localizer is null.</exception>
        public static string Resolve(string? setting, string? systemCulture, LocalizationService localizer)
        {
            ArgumentNullException.ThrowIfNull(localizer);
            return localizer.Normalize(IsAuto(setting) ? systemCulture : setting);
        }

        /// <summary>
        /// True when a setting follows the system's language.
        /// </summary>
        /// <param name="setting">Setting.</param>
        /// <returns>True for <see cref="Auto"/>, empty or null.</returns>
        public static bool IsAuto(string? setting)
        {
            return String.IsNullOrWhiteSpace(setting) || String.Equals(setting.Trim(), Auto, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// True when a setting may be saved: <see cref="Auto"/> or the exact code of a shipped language.
        /// </summary>
        /// <param name="setting">Setting.</param>
        /// <param name="locales">Shipped languages.</param>
        /// <returns>True when valid.</returns>
        /// <exception cref="ArgumentNullException">The locales are null.</exception>
        public static bool IsValid(string? setting, IEnumerable<I18nLocaleMeta> locales)
        {
            ArgumentNullException.ThrowIfNull(locales);
            if (IsAuto(setting)) return true;
            return locales.Any(l => String.Equals(l.Code, setting!.Trim(), StringComparison.Ordinal));
        }

        #endregion
    }
}
