namespace Armada.Core.Services.Localization
{
    using System;
    using System.IO;
    using System.Text;

    /// <summary>
    /// The catalog as one file, <c>armada.json</c>, for clients from before it was split by language. Put together from
    /// <c>index.json</c> and the file of each language when one asks for it.
    /// </summary>
    public static class CombinedCatalog
    {
        /// <summary>
        /// The name of the combined file.
        /// </summary>
        public const string FileName = "armada.json";

        /// <summary>
        /// Put the catalog together.
        /// </summary>
        /// <param name="open">Opens a catalog file by its name, such as <c>index.json</c>; null when there is none.</param>
        /// <returns>UTF-8 JSON, or null when there is no index.</returns>
        /// <exception cref="ArgumentNullException">Thrown when open is null.</exception>
        public static byte[]? Build(Func<string, Stream?> open)
        {
            ArgumentNullException.ThrowIfNull(open);
            string? index = Read(open, "index.json");
            if (index == null) return null;

            StringBuilder text = new StringBuilder(index.TrimEnd().TrimEnd('}').TrimEnd());
            text.Append(",\"locales\":{");
            bool first = true;
            foreach (ShippedLocale locale in LocaleRegistry.Locales)
            {
                string? pack = Read(open, locale.Code + ".json");
                if (pack == null) continue;
                if (!first) text.Append(',');
                first = false;
                text.Append('"').Append(locale.Code).Append("\":").Append(pack);
            }

            return Encoding.UTF8.GetBytes(text.Append("}}").ToString());
        }

        private static string? Read(Func<string, Stream?> open, string name)
        {
            using Stream? stream = open(name);
            if (stream == null) return null;
            using StreamReader reader = new StreamReader(stream, Encoding.UTF8);
            return reader.ReadToEnd();
        }
    }
}
