namespace Armada.Tui.Screens.Feedback
{
    using System;
    using System.Collections.Generic;
    using System.Text;
    using Armada.Tui.Theming;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Text of any length on a detail page. The page scrolls from row to row, so a text taller than the window is added as
    /// several rows and can be read to its end with the arrow keys. Thread-safe (stateless).
    /// </summary>
    public static class LongText
    {
        #region Public-Members

        /// <summary>
        /// The most characters one row takes.
        /// </summary>
        public const int RowLength = 360;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Add a text. Nothing is added when there is none.
        /// </summary>
        /// <param name="view">Detail view.</param>
        /// <param name="label">Label of its first row, in English.</param>
        /// <param name="text">Text.</param>
        /// <param name="style">Style, or null.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="view"/> is null.</exception>
        public static void Add(LinkDetailView view, string label, string? text, Func<ArmadaTheme, TUIKit.CellStyle>? style = null)
        {
            ArgumentNullException.ThrowIfNull(view);
            foreach (string row in Rows(text))
            {
                view.Row(label, row, style);
                label = "";
            }
        }

        /// <summary>
        /// The rows of a text: its paragraphs, the long ones cut between words.
        /// </summary>
        /// <param name="text">Text, or null.</param>
        /// <returns>Rows.</returns>
        public static List<string> Rows(string? text)
        {
            List<string> rows = new List<string>();
            foreach (string paragraph in (text ?? "").Replace("\r\n", "\n").Split('\n'))
            {
                string rest = paragraph.Trim();
                while (rest.Length > RowLength)
                {
                    int cut = rest.LastIndexOf(' ', RowLength);
                    if (cut < RowLength / 2) cut = Char.IsHighSurrogate(rest[RowLength - 1]) ? RowLength - 1 : RowLength;
                    rows.Add(rest.Substring(0, cut).TrimEnd());
                    rest = rest.Substring(cut).TrimStart();
                }

                if (rest.Length > 0) rows.Add(rest);
            }

            return rows;
        }

        /// <summary>
        /// The start of a text, for a line that must stay short.
        /// </summary>
        /// <param name="text">Text, or null.</param>
        /// <param name="length">The most characters it takes.</param>
        /// <returns>The text, or its start with three dots.</returns>
        public static string Start(string? text, int length = 200)
        {
            string line = String.Join(" ", (text ?? "").Split(new[] { ' ', '\r', '\n', '\t' }, StringSplitOptions.RemoveEmptyEntries));
            if (line.Length <= length) return line;
            StringBuilder start = new StringBuilder(line, 0, Char.IsHighSurrogate(line[length - 1]) ? length - 1 : length, length + 3);
            return start.ToString().TrimEnd() + "...";
        }

        #endregion
    }
}
