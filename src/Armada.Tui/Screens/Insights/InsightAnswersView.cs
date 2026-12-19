namespace Armada.Tui.Screens.Insights
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Tui.Text;
    using Armada.Tui.Widgets;
    using TUIKit;
    using TUIKit.Input;

    /// <summary>
    /// Questions with their answers, one under the other. The arrow keys choose one and <c>Enter</c> opens the numbers behind
    /// it. Not thread-safe.
    /// </summary>
    public class InsightAnswersView : ArmadaWidget
    {
        #region Public-Members

        /// <summary>
        /// Answers shown.
        /// </summary>
        public IReadOnlyList<InsightAnswer> Answers { get; private set; } = new List<InsightAnswer>();

        /// <summary>
        /// Answer that is chosen.
        /// </summary>
        public int Cursor { get; private set; } = 0;

        /// <summary>
        /// Enter on an answer, or a click on the chosen one.
        /// </summary>
        public event EventHandler<InsightAnswer>? Activated;

        /// <inheritdoc />
        public override bool CanFocus { get; set; } = true;

        #endregion

        #region Private-Members

        private readonly List<int> _Tops = new List<int>();
        private int _Scroll = 0;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Show answers, keeping the one that is chosen.
        /// </summary>
        /// <param name="answers">Answers.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="answers"/> is null.</exception>
        public void SetAnswers(IEnumerable<InsightAnswer> answers)
        {
            ArgumentNullException.ThrowIfNull(answers);
            Answers = answers.ToList();
            Cursor = Math.Clamp(Cursor, 0, Math.Max(0, Answers.Count - 1));
        }

        /// <inheritdoc />
        public override bool HandleKey(KeyEvent key)
        {
            if (Answers.Count == 0) return false;
            switch (key.Code)
            {
                case KeyCode.Up:
                    if (Cursor == 0) return false;
                    Cursor--;
                    return true;
                case KeyCode.Down:
                    if (Cursor >= Answers.Count - 1) return false;
                    Cursor++;
                    return true;
                case KeyCode.Home:
                    Cursor = 0;
                    return true;
                case KeyCode.End:
                    Cursor = Answers.Count - 1;
                    return true;
                case KeyCode.Enter:
                    Activated?.Invoke(this, Answers[Cursor]);
                    return true;
                default:
                    return false;
            }
        }

        /// <inheritdoc />
        public override bool HandleMouse(MouseEvent mouse)
        {
            if (mouse.Kind != MouseEventKind.Press) return false;
            int row = mouse.Y + _Scroll;
            int index = _Tops.FindLastIndex(t => t <= row);
            if (index < 0) return false;
            if (index == Cursor) Activated?.Invoke(this, Answers[index]);
            Cursor = index;
            return true;
        }

        /// <inheritdoc />
        public override void Render(ISurface surface)
        {
            int width = surface.Size.Width;
            int height = surface.Size.Height;
            SurfaceText.FillRect(surface, new Rect(0, 0, width, height), Theme.Text);
            if (width < 10 || height < 1) return;
            List<List<string>> bodies = Answers.Select(a => Body(a, true, width)).ToList();
            // When all of it does not fit, every answer stays and only the chosen one says what it rests on.
            if (bodies.Sum(b => b.Count + 1) > height) bodies = Answers.Select((a, i) => Body(a, i == Cursor, width)).ToList();
            // A blank line between answers is dropped before an answer has to leave the screen.
            int gap = bodies.Sum(b => b.Count + 2) - 1 <= height ? 1 : 0;
            _Tops.Clear();
            int total = 0;
            foreach (List<string> body in bodies)
            {
                _Tops.Add(total);
                total += body.Count + 1 + gap;
            }

            if (_Tops.Count == 0) return;
            int bottom = _Tops[Cursor] + bodies[Cursor].Count + (Cursor < Answers.Count - 1 ? 2 : 1);
            if (bottom > _Scroll + height) _Scroll = bottom - height;
            int above = Math.Max(0, _Tops[Cursor] - (Cursor > 0 ? 1 : 0));
            if (above < _Scroll) _Scroll = above;
            _Scroll = Math.Clamp(_Scroll, 0, Math.Max(0, total - gap - height));
            for (int i = 0; i < Answers.Count; i++)
            {
                int y = _Tops[i] - _Scroll;
                bool chosen = i == Cursor && IsFocused;
                if (y >= 0 && y < height)
                {
                    if (chosen) SurfaceText.FillRow(surface, 0, y, width, Theme.GridCursor);
                    string link = T(Answers[i].Evidence);
                    int room = width - TextCells.Width(link) - 2;
                    SurfaceText.Draw(surface, 0, y, TextCells.Truncate(T(Answers[i].Question), room), chosen ? Theme.GridCursor : Theme.Accent, room);
                    SurfaceText.Draw(surface, width - TextCells.Width(link), y, link, chosen ? Theme.GridCursor : Theme.Link, TextCells.Width(link));
                }

                for (int l = 0; l < bodies[i].Count; l++)
                    if (y + 1 + l >= 0 && y + 1 + l < height) SurfaceText.Draw(surface, 2, y + 1 + l, bodies[i][l], Theme.Text, width - 2);
            }

            // A short screen says that there is more above or below.
            if (_Scroll > 0) SurfaceText.Draw(surface, 0, 0, "^ " + T("more"), Theme.Muted, width);
            if (total - gap > _Scroll + height)
            {
                SurfaceText.FillRow(surface, 0, height - 1, width, Theme.Text);
                SurfaceText.Draw(surface, 0, height - 1, "v " + T("more"), Theme.Muted, width);
            }
        }

        #endregion

        #region Private-Methods

        private static List<string> Body(InsightAnswer answer, bool whole, int width)
        {
            string sign = answer.Sign.Length > 0 ? answer.Sign + " " : "";
            return TextCells.Wrap(sign + String.Join(" ", whole ? answer.Lines : answer.Lines.Take(1)), width - 2);
        }

        #endregion
    }
}
