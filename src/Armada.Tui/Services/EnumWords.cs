namespace Armada.Tui.Services
{
    using System;
    using System.Text;
    using Armada.Client.Localization;

    /// <summary>
    /// A status as words: the catalog's translation, or the name split into words ("InProgress" reads "In progress").
    /// </summary>
    public static class EnumWords
    {
        /// <summary>
        /// Say a status.
        /// </summary>
        /// <param name="loc">Text localizer.</param>
        /// <param name="name">Name of the status, as the server sends it.</param>
        /// <returns>Words.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the localizer is null.</exception>
        public static string Say(ITextLocalizer loc, string? name)
        {
            ArgumentNullException.ThrowIfNull(loc);
            if (String.IsNullOrEmpty(name)) return "";
            string translated = loc.T(name);
            if (!String.Equals(translated, name, StringComparison.Ordinal)) return translated;
            StringBuilder words = new StringBuilder();
            for (int i = 0; i < name.Length; i++)
            {
                bool starts = i > 0 && Char.IsUpper(name[i]) && Char.IsLower(name[i - 1]);
                if (starts) words.Append(' ');
                words.Append(starts ? Char.ToLowerInvariant(name[i]) : name[i]);
            }

            return words.ToString();
        }
    }
}
