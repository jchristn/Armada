namespace Armada.Client.Localization
{
    using System;
    using System.Text;

    /// <summary>
    /// The pseudo-locale: English text with accented letters, brackets and a third more length. A screen read in it shows
    /// a sentence that never went through the catalog (no brackets) and a layout that only fits English (cut-off text).
    /// It is generated, so the catalog holds no strings for it and no language picker lists it. The web clients have the
    /// same transformation in pseudoLocale.ts, and both are tested with the same samples.
    /// </summary>
    public static class PseudoLocale
    {
        /// <summary>
        /// Locale code.
        /// </summary>
        public const string Code = "en-XA";

        private const string _Plain = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ";
        private const string _Accented = "\u00e1\u0180\u00e7\u0111\u00e9\u0192\u011d\u0125\u00ed\u0135\u0137\u013c\u0271\u00f1\u00f3\u00fe\u01eb\u0159\u0161\u0165\u00fa\u1e7d\u0175\u1e8b\u00fd\u017e\u00c1\u0181\u00c7\u0110\u00c9\u0191\u011c\u0124\u00cd\u0134\u0136\u013b\u1e40\u00d1\u00d3\u00de\u01ea\u0158\u0160\u0164\u00da\u1e7c\u0174\u1e8a\u00dd\u017d";

        /// <summary>
        /// Write a text in the pseudo-locale. Placeholders and the syntax of ICU plurals stay as they are.
        /// </summary>
        /// <param name="text">English text.</param>
        /// <returns>The text in the pseudo-locale, or the same text when it is blank.</returns>
        /// <exception cref="ArgumentNullException">The text is null.</exception>
        public static string Write(string text)
        {
            ArgumentNullException.ThrowIfNull(text);
            string trimmed = text.Trim();
            if (trimmed.Length == 0) return text;
            StringBuilder result = new StringBuilder("[");
            int depth = 0;
            int letters = 0;
            int i = 0;
            while (i < trimmed.Length)
            {
                // Text stands outside braces or inside a plural branch (an even depth). At an odd depth it is plural syntax.
                bool isText = depth % 2 == 0;
                if (isText && String.CompareOrdinal(trimmed, i, "{{", 0, 2) == 0)
                {
                    int end = trimmed.IndexOf("}}", i, StringComparison.Ordinal);
                    if (end >= 0)
                    {
                        result.Append(trimmed, i, end + 2 - i);
                        i = end + 2;
                        continue;
                    }
                }

                char letter = trimmed[i];
                if (letter == '{') depth++;
                if (letter == '}' && depth > 0) depth--;
                if (isText && letter != '{' && letter != '}')
                {
                    int index = _Plain.IndexOf(letter);
                    result.Append(index < 0 ? letter : _Accented[index]);
                    letters++;
                }
                else
                {
                    result.Append(letter);
                }

                i++;
            }

            return result.Append('~', (letters + 2) / 3).Append(']').ToString();
        }
    }
}
