namespace Armada.Tui.Widgets
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Tui.Text;
    using Armada.Tui.Theming;
    using TUIKit;
    using TUIKit.Input;

    /// <summary>
    /// Detail pages' labeled values in sections (the dashboard's detail panels): a cursor row moves with Up/Down,
    /// <c>y</c> raises <see cref="CopyRequested"/> with the row's value (IDs, branches, paths), long values wrap,
    /// values can carry a status style, and Markdown values are laid out at the value column's width. Not thread-safe.
    /// </summary>
    public class DetailView : ArmadaWidget
    {
        #region Public-Members

        /// <summary>
        /// Raised when the user copies the value under the cursor.
        /// </summary>
        public event EventHandler<string>? CopyRequested;

        /// <summary>
        /// Index of the cursor row among value rows.
        /// </summary>
        public int Cursor
        {
            get { return _Cursor; }
        }

        #endregion

        #region Private-Members

        private readonly List<DetailRow> _Rows = new List<DetailRow>();
        private int _Cursor = 0;
        private int _Scroll = 0;
        private int _ViewRows = 0;
        private int _CursorTop = 0;
        private List<int> _ValueRows = new List<int>();
        private readonly Dictionary<DetailRow, KeyValuePair<int, IReadOnlyList<StyledText>>> _Markdown = new Dictionary<DetailRow, KeyValuePair<int, IReadOnlyList<StyledText>>>();

        #endregion

        #region Public-Methods

        /// <summary>
        /// Remove all rows.
        /// </summary>
        public void Clear()
        {
            _Rows.Clear();
            _Markdown.Clear();
            _Cursor = 0;
            _Scroll = 0;
        }

        /// <summary>
        /// Add a section heading.
        /// </summary>
        /// <param name="title">English title.</param>
        public void AddSection(string title)
        {
            _Rows.Add(new DetailRow(title, null, null, true));
        }

        /// <summary>
        /// Add a labeled value.
        /// </summary>
        /// <param name="label">English label.</param>
        /// <param name="value">Value (shown as-is), or null for a dash.</param>
        /// <param name="style">Optional style selector for the value (status coloring).</param>
        public void Add(string label, string? value, Func<ArmadaTheme, CellStyle>? style = null)
        {
            _Rows.Add(new DetailRow(label, value, style, false));
        }

        /// <summary>
        /// Add a labeled Markdown value, rendered at the value column's width; <c>y</c> copies the raw Markdown.
        /// </summary>
        /// <param name="label">English label.</param>
        /// <param name="markdown">Markdown, or null for a dash.</param>
        public void AddMarkdown(string label, string? markdown)
        {
            _Rows.Add(new DetailRow(label, markdown, null, false, true));
        }

        /// <summary>
        /// Value of the cursor row, or null.
        /// </summary>
        /// <returns>Value.</returns>
        public string? CurrentValue()
        {
            List<DetailRow> values = _Rows.Where(r => !r.IsSection).ToList();
            return _Cursor >= 0 && _Cursor < values.Count ? values[_Cursor].Value : null;
        }

        /// <inheritdoc />
        public override bool HandleKey(KeyEvent key)
        {
            int count = _Rows.Count(r => !r.IsSection);
            switch (key.Code)
            {
                case KeyCode.Up:
                    if (Tall() && _Scroll > _CursorTop) _Scroll--;
                    else _Cursor = Math.Max(0, _Cursor - 1);
                    return true;
                case KeyCode.Down:
                    if (Below() > 0) _Scroll++;
                    else _Cursor = Math.Min(Math.Max(0, count - 1), _Cursor + 1);
                    return true;
                case KeyCode.PageUp:
                    if (Tall() && _Scroll > _CursorTop) _Scroll = Math.Max(_CursorTop, _Scroll - Math.Max(1, _ViewRows - 1));
                    else for (int moved = 0; _Cursor > 0 && moved < _ViewRows - 1 && (moved == 0 || !Tall()); _Cursor--) moved += RowsOf(_Cursor);
                    return true;
                case KeyCode.PageDown:
                    if (Below() > 0) _Scroll += Math.Min(Below(), Math.Max(1, _ViewRows - 1));
                    else for (int moved = 0; _Cursor < count - 1 && moved < _ViewRows - 1 && (moved == 0 || !Tall()); _Cursor++) moved += RowsOf(_Cursor);
                    return true;
                case KeyCode.Home:
                    _Cursor = 0;
                    return true;
                case KeyCode.End:
                    _Cursor = Math.Max(0, count - 1);
                    return true;
                case KeyCode.Character:
                    if (key.Modifiers == KeyModifiers.None && key.Rune == 'y')
                    {
                        string? value = CurrentValue();
                        EventHandler<string>? handler = CopyRequested;
                        if (value != null && handler != null) handler(this, value);
                        return true;
                    }

                    return false;
                default:
                    return false;
            }
        }

        /// <inheritdoc />
        public override void Render(ISurface surface)
        {
            int width = surface.Size.Width;
            int height = surface.Size.Height;
            SurfaceText.FillRect(surface, new Rect(0, 0, width, height), Theme.Text);
            if (width < 4 || height < 1) return;
            int labelWidth = Math.Min(Math.Max(10, _Rows.Where(r => !r.IsSection).Select(r => TextCells.Width(T(r.Label))).DefaultIfEmpty(8).Max() + 2), Math.Max(8, LabelColumnLimit(width)));
            int valueWidth = Math.Max(1, width - labelWidth);

            List<KeyValuePair<DetailRow, List<string>>> laid = new List<KeyValuePair<DetailRow, List<string>>>();
            foreach (DetailRow row in _Rows)
            {
                IReadOnlyList<StyledText>? markdown = MarkdownLines(row, valueWidth);
                List<string> lines = row.IsSection ? new List<string> { T(row.Label) }
                    : markdown != null ? markdown.Select(l => l.ToPlainString()).ToList()
                    : TextCells.Wrap(String.IsNullOrEmpty(row.Value) ? "-" : row.Value, valueWidth);
                laid.Add(new KeyValuePair<DetailRow, List<string>>(row, lines));
            }

            _ValueRows = new List<int>();
            _ViewRows = height;
            int cursorTop = 0;
            int cursorLines = 1;
            int y = 0;
            int valueIndex = 0;
            foreach (KeyValuePair<DetailRow, List<string>> entry in laid)
            {
                if (!entry.Key.IsSection)
                {
                    if (valueIndex == _Cursor)
                    {
                        cursorTop = y;
                        cursorLines = Math.Clamp(entry.Value.Count, 1, height);
                    }

                    _ValueRows.Add(entry.Value.Count);
                    valueIndex++;
                }

                y += entry.Value.Count + (entry.Key.IsSection ? 1 : 0);
            }

            // A value taller than the pane scrolls by rows; any other one is shown whole.
            _CursorTop = cursorTop;
            int rows = RowsOf(_Cursor);
            if (rows > height) _Scroll = Math.Clamp(_Scroll, cursorTop, cursorTop + rows - height);
            else if (cursorTop < _Scroll) _Scroll = cursorTop;
            else if (cursorTop + cursorLines > _Scroll + height) _Scroll = cursorTop + cursorLines - height;

            y = -_Scroll;
            valueIndex = 0;
            foreach (KeyValuePair<DetailRow, List<string>> entry in laid)
            {
                DetailRow row = entry.Key;
                if (row.IsSection)
                {
                    if (y >= 0 && y < height) SurfaceText.Draw(surface, 0, y, entry.Value[0], Theme.Accent, width);
                    y += 2;
                    continue;
                }

                bool cursor = IsFocused && valueIndex == _Cursor;
                CellStyle valueStyle = row.Style != null ? row.Style(Theme) : Theme.Text;
                for (int i = 0; i < entry.Value.Count; i++)
                {
                    if (y >= 0 && y < height)
                    {
                        if (cursor) SurfaceText.FillRow(surface, 0, y, width, Theme.SelectionInactive);
                        if (i == 0) SurfaceText.Draw(surface, 0, y, T(row.Label), cursor ? Theme.SelectionInactive : Theme.Muted, labelWidth - 1);
                        CellStyle drawStyle = cursor ? valueStyle.WithBackground(Theme.SelectionInactive.Background) : valueStyle;
                        if (row.IsMarkdown && _Markdown.TryGetValue(row, out KeyValuePair<int, IReadOnlyList<StyledText>> md) && i < md.Value.Count) surface.DrawStyledText(labelWidth, y, md.Value[i], drawStyle);
                        else SurfaceText.Draw(surface, labelWidth, y, entry.Value[i], drawStyle, valueWidth);
                    }

                    y++;
                }

                valueIndex++;
            }
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc />
        protected override void OnThemeChanged(ArmadaTheme theme)
        {
            _Markdown.Clear();
        }

        #endregion

        #region Private-Methods

        private int RowsOf(int index)
        {
            return index >= 0 && index < _ValueRows.Count ? Math.Max(1, _ValueRows[index]) : 1;
        }

        private bool Tall()
        {
            return _ViewRows > 0 && RowsOf(_Cursor) > _ViewRows;
        }

        // Rows of the value under the cursor that are still below the pane.
        private int Below()
        {
            return Tall() ? Math.Max(0, _CursorTop + RowsOf(_Cursor) - _Scroll - _ViewRows) : 0;
        }

        private IReadOnlyList<StyledText>? MarkdownLines(DetailRow row, int width)
        {
            if (!row.IsMarkdown || String.IsNullOrWhiteSpace(row.Value)) return null;
            if (_Markdown.TryGetValue(row, out KeyValuePair<int, IReadOnlyList<StyledText>> cached) && cached.Key == width) return cached.Value;
            IReadOnlyList<StyledText> lines = ArmadaMarkdown.Render(row.Value, width, Theme);
            _Markdown[row] = new KeyValuePair<int, IReadOnlyList<StyledText>>(width, lines);
            return lines;
        }

        #endregion
    }
}
