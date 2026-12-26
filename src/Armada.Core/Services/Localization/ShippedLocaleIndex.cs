namespace Armada.Core.Services.Localization
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// The content of <c>Resources/i18n/index.json</c>.
    /// </summary>
    public sealed class ShippedLocaleIndex
    {
        /// <summary>
        /// The language of the source texts, shown when no other is chosen.
        /// </summary>
        public string DefaultLocale { get; set; } = "en";

        /// <summary>
        /// The languages, in the order pickers list them.
        /// </summary>
        public List<ShippedLocale> SupportedLocales { get; set; } = new List<ShippedLocale>();
    }
}
