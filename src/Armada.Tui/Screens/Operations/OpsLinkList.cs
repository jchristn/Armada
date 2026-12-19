namespace Armada.Tui.Screens.Operations
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Tui.Text;
    using Armada.Tui.Widgets;
    using TUIKit;
    using TUIKit.Input;

    /// <summary>
    /// A short list of lines, some of which act on <c>Enter</c> or a click (alert banners with View, recent events,
    /// linked records). <c>Up</c>/<c>Down</c> move between lines; focusable only when some line has an action.
    /// Not thread-safe.
    /// </summary>
    public class OpsLinkList : ArmadaWidget
    {
        #region Public-Members

        /// <summary>
        /// Lines.
        /// </summary>
        public List<OpsLinkItem> Items { get; set; } = new List<OpsLinkItem>();

        /// <summary>
        /// Cursor line.
        /// </summary>
        public int Cursor { get; private set; } = 0;

        /// <summary>
        /// True to continue a long line on the next rows; false (the default) to cut it.
        /// </summary>
        public bool Wrap { get; set; } = false;

        /// <summary>
        /// Not a focus stop while there is nothing to act on (see <see cref="TUIKit.Widgets.IHideable"/>).
        /// </summary>
        public override bool IsVisible
        {
            get { return base.IsVisible && Items.Any(i => i.Action != null); }
        }

        #endregion

        #region Private-Members

        private readonly List<int> _RowItems = new List<int>();
        private int _Scroll = 0;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Rows that all lines need at a width.
        /// </summary>
        /// <param name="width">Width in cells.</param>
        /// <returns>Rows.</returns>
        public int HeightFor(int width)
        {
            return Items.Sum(i => Rows(i, width).Count);
        }

        /// <inheritdoc />
        public override bool HandleKey(KeyEvent key)
        {
            if (Items.Count == 0) return false;
            switch (key.Code)
            {
                case KeyCode.Up:
                    if (Cursor == 0) return false;
                    Cursor--;
                    return true;
                case KeyCode.Down:
                    if (Cursor >= Items.Count - 1) return false;
                    Cursor++;
                    return true;
                case KeyCode.Enter:
                    Cursor = Math.Clamp(Cursor, 0, Items.Count - 1);
                    if (Items[Cursor].Action == null) return false;
                    Items[Cursor].Action!();
                    return true;
                default:
                    return false;
            }
        }

        /// <inheritdoc />
        public override bool HandleMouse(MouseEvent mouse)
        {
            if (mouse.Kind != MouseEventKind.Press) return false;
            if (mouse.Y < 0 || mouse.Y >= _RowItems.Count || _RowItems[mouse.Y] >= Items.Count) return false;
            int idx = _RowItems[mouse.Y];
            Cursor = idx;
            Items[idx].Action?.Invoke();
            return true;
        }

        /// <inheritdoc />
        public override void Render(ISurface surface)
        {
            int width = surface.Size.Width;
            int height = surface.Size.Height;
            SurfaceText.FillRect(surface, new Rect(0, 0, width, height), Theme.Text);
            _RowItems.Clear();
            if (Items.Count == 0) return;
            Cursor = Math.Clamp(Cursor, 0, Items.Count - 1);
            if (Cursor < _Scroll) _Scroll = Cursor;
            while (_Scroll < Cursor && Enumerable.Range(_Scroll, Cursor - _Scroll + 1).Sum(i => Rows(Items[i], width).Count) > height) _Scroll++;
            for (int idx = _Scroll; idx < Items.Count && _RowItems.Count < height; idx++)
            {
                OpsLinkItem item = Items[idx];
                bool cursor = IsFocused && idx == Cursor;
                CellStyle style = item.Style != null ? item.Style(Theme) : Theme.Text;
                if (cursor) style = style.WithBackground(Theme.GridCursor.Background);
                int nw = TextCells.Width(item.Note);
                List<string> rows = Rows(item, width);
                for (int line = 0; line < rows.Count && _RowItems.Count < height; line++)
                {
                    int row = _RowItems.Count;
                    if (cursor) SurfaceText.FillRow(surface, 0, row, width, Theme.GridCursor);
                    string lead = line > 0 ? "    " : cursor && item.Action != null ? "> " : "  ";
                    SurfaceText.Draw(surface, 0, row, lead + rows[line], style, Math.Max(1, width - nw - 1));
                    if (nw > 0 && line == 0) SurfaceText.Draw(surface, width - nw, row, item.Note, cursor ? Theme.GridCursor : Theme.Muted, nw);
                    _RowItems.Add(idx);
                }
            }
        }

        #endregion

        #region Private-Methods

        private List<string> Rows(OpsLinkItem item, int width)
        {
            if (!Wrap) return new List<string> { item.Text };
            List<string> rows = TextCells.Wrap(item.Text, Math.Max(10, width - TextCells.Width(item.Note) - 5));
            return rows.Count > 0 ? rows : new List<string> { item.Text };
        }

        #endregion
    }
}
