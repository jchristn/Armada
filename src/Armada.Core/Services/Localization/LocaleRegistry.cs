namespace Armada.Core.Services.Localization
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;

    /// <summary>
    /// The languages Armada ships, read from <c>Resources/i18n/index.json</c>. A language is added there and nowhere in code.
    /// </summary>
    public static class LocaleRegistry
    {
        /// <summary>
        /// The languages, in the order pickers list them.
        /// </summary>
        public static IReadOnlyList<ShippedLocale> Locales { get; } = Read();

        /// <summary>
        /// The language a tag means: a code, an alias, or either of them with a region or script behind it.
        /// </summary>
        /// <param name="tag">BCP 47 tag, or null.</param>
        /// <returns>The language, or null when Armada does not ship it.</returns>
        public static ShippedLocale? Find(string? tag)
        {
            string rest = (tag ?? String.Empty).Trim().Replace('_', '-');
            while (rest.Length > 0)
            {
                ShippedLocale? found = Locales.FirstOrDefault(l => Same(l.Code, rest)) ?? Locales.FirstOrDefault(l => l.Aliases.Any(a => Same(a, rest)));
                if (found != null) return found;
                int dash = rest.LastIndexOf('-');
                rest = dash < 0 ? String.Empty : rest.Substring(0, dash);
            }

            return null;
        }

        private static bool Same(string a, string b)
        {
            return String.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        }

        private static IReadOnlyList<ShippedLocale> Read()
        {
            using Stream stream = typeof(LocaleRegistry).Assembly.GetManifestResourceStream("Armada.Core.i18n.index.json")
                ?? throw new InvalidOperationException("The embedded list of languages is missing.");
            ShippedLocaleIndex index = JsonSerializer.Deserialize<ShippedLocaleIndex>(stream, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                ?? throw new InvalidOperationException("The embedded list of languages is empty.");
            return index.SupportedLocales.AsReadOnly();
        }
    }
}
