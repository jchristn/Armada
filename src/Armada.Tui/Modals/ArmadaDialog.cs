namespace Armada.Tui.Modals
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Client.Localization;
    using Armada.Tui.Services;
    using Armada.Tui.Text;
    using Armada.Tui.Theming;
    using Armada.Tui.Widgets;
    using TUIKit;
    using TUIKit.Modals;

    /// <summary>
    /// Base for Armada dialogs: a TUIKit <see cref="DialogModal"/> (centered box, title, footer hint) that carries the
    /// Armada palette and localizer. Not thread-safe.
    /// </summary>
    public abstract class ArmadaDialog : DialogModal, IThemeable
    {
        #region Public-Members

        /// <summary>
        /// Palette. Never null.
        /// </summary>
        public ArmadaTheme Theme { get; private set; } = ThemePalettes.Dark();

        /// <summary>
        /// Localizer. Never null.
        /// </summary>
        public ITextLocalizer Localizer { get; }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="title">English title.</param>
        /// <param name="localizer">Localizer, or null for English.</param>
        /// <param name="theme">Palette, or null for dark.</param>
        protected ArmadaDialog(string title, ITextLocalizer? localizer, ArmadaTheme? theme)
        {
            Localizer = localizer ?? new LocalizationService();
            Title = " " + Localizer.T(title ?? "") + " ";
            ApplyTheme(theme ?? ThemePalettes.Dark());
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public override void Render(ISurface surface)
        {
            base.Render(surface);
            Rect box = FrameBounds;
            if (box.Width < 3 || box.Height < 3) return;
            // The dialog that holds focus (TUIKit's Modal.IsTopmost) wears the one focus treatment of the TUI (see
            // FocusFrame): TUIKit draws its whole box in the focus style with heavy lines (FocusedBorder,
            // FocusedBorderStyle, and FocusedTitleStyle, set from the palette). A dialog under another keeps its plain
            // border. The title and footer are drawn again with Armada's truncation ("..."), which TUIKit's centered
            // title (cut without a marker) and footer ("\u2026") do not share.
            if (!IsTopmost) return;
            if (!String.IsNullOrEmpty(Title) && box.Width > 4)
            {
                string label = TextCells.Truncate(" " + Title + " ", box.Width - 2);
                int start = box.X + 1 + Math.Max(0, (box.Width - 2 - TextCells.Width(label)) / 2);
                surface.DrawText(start, box.Y, label, Theme.FocusBorder);
            }

            if (!String.IsNullOrEmpty(FooterHint) && box.Width > 4)
            {
                string hint = FitHints(FooterHint, box.Width - 4);
                if (hint != FooterHint)
                {
                    // The base class drew the long footer; draw the line again under the shorter one.
                    char line = FocusFrame.GlyphsFor(Theme, true)[0];
                    surface.DrawText(box.X + 1, box.Bottom - 1, new string(line, box.Width - 2), Theme.FocusBorder);
                }

                int start = box.X + 1 + Math.Max(0, (box.Width - 2 - TextCells.Width(hint)) / 2);
                surface.DrawText(start, box.Bottom - 1, hint, BorderStyleColor.WithAttribute(CellAttributes.Dim, true));
            }
        }

        /// <summary>
        /// Key hints that fit: whole hints are left out before the last one, so the key that closes a dialog stays.
        /// </summary>
        /// <param name="hints">Hints two blanks apart, such as <c> Enter Save  Esc Cancel </c>.</param>
        /// <param name="width">Cells.</param>
        /// <returns>The hints, or the ones that fit.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the hints are null.</exception>
        public static string FitHints(string hints, int width)
        {
            ArgumentNullException.ThrowIfNull(hints);
            if (TextCells.Width(hints) <= width) return hints;
            List<string> parts = hints.Trim().Split("  ", StringSplitOptions.RemoveEmptyEntries).ToList();
            while (parts.Count > 2 && TextCells.Width(" " + String.Join("  ", parts) + " ") > width) parts.RemoveAt(parts.Count - 2);
            return TextCells.Truncate(" " + String.Join("  ", parts) + " ", width);
        }

        /// <inheritdoc />
        public void ApplyTheme(ArmadaTheme theme)
        {
            Theme = theme ?? throw new ArgumentNullException(nameof(theme));
            BackgroundStyle = theme.Dialog;
            BorderStyleColor = theme.DialogBorder;
            FocusedBorder = FocusFrame.FocusedBorderFor(theme);
            FocusedBorderStyle = theme.FocusBorder;
            FocusedTitleStyle = theme.FocusBorder;
        }

        #endregion

        #region Protected-Methods

        /// <summary>
        /// Translate English text.
        /// </summary>
        /// <param name="text">English text.</param>
        /// <returns>Translated text.</returns>
        protected string T(string text)
        {
            return Localizer.T(text);
        }

        /// <summary>
        /// Dialog text style.
        /// </summary>
        /// <returns>Style.</returns>
        protected CellStyle Body()
        {
            return Theme.Dialog;
        }

        /// <summary>
        /// Muted text over the dialog background.
        /// </summary>
        /// <returns>Style.</returns>
        protected CellStyle Dim()
        {
            return Theme.Dialog.WithForeground(Theme.Muted.Foreground);
        }

        /// <summary>
        /// A palette style recolored onto the dialog background.
        /// </summary>
        /// <param name="style">Style.</param>
        /// <returns>Style on the dialog background.</returns>
        protected CellStyle On(CellStyle style)
        {
            return style.WithBackground(Theme.Dialog.Background);
        }

        #endregion
    }
}
