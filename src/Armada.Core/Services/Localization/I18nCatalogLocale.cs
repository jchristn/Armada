namespace Armada.Core.Services.Localization
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json.Serialization;

    /// <summary>
    /// One locale of the shared catalog.
    /// </summary>
    internal sealed class I18nCatalogLocale
    {
        /// <summary>Translations by English phrase.</summary>
        [JsonPropertyName("phrases")]
        public Dictionary<string, string> Phrases { get; set; } = new Dictionary<string, string>(StringComparer.Ordinal);
    }
}
