namespace Armada.Core.Services.Localization
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json.Serialization;

    /// <summary>
    /// The part of the shared catalog file the server reads.
    /// </summary>
    internal sealed class I18nCatalogFile
    {
        /// <summary>Phrases by locale code.</summary>
        [JsonPropertyName("locales")]
        public Dictionary<string, I18nCatalogLocale> Locales { get; set; } = new Dictionary<string, I18nCatalogLocale>(StringComparer.Ordinal);
    }
}
