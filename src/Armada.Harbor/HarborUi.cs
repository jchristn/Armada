namespace Armada.Harbor
{
    using System;
    using System.Net.Http;
    using System.Text;
    using Armada.Client;
    using Avalonia;
    using Avalonia.Automation;
    using Avalonia.Controls;
    using Avalonia.Controls.Shapes;
    using Avalonia.Layout;
    using Avalonia.Media;

    /// <summary>
    /// Small builders for the label/value grids, section headings, and notices the Harbor views assemble in code,
    /// so they share one look.
    /// </summary>
    public static class HarborUi
    {
        #region Public-Members

        /// <summary>
        /// Monospace font stack for logs and JSON.
        /// </summary>
        public const string MonospaceFonts = "Cascadia Code, SF Mono, Menlo, Consolas, monospace";

        #endregion

        #region Private-Members

        private static readonly Geometry _RefreshGeometry = Geometry.Parse("M 13.5,8 A 5.5,5.5 0 1 1 11.9,4.1 M 12,1.5 V 4.5 H 9");

        #endregion

        #region Public-Methods

        /// <summary>
        /// A state as the dashboard writes it: "LandingFailed" is "Landing Failed" and "healthy" is "Healthy".
        /// </summary>
        /// <param name="state">The state's name.</param>
        /// <returns>The words.</returns>
        /// <exception cref="ArgumentNullException">Thrown when state is null.</exception>
        public static string StateWords(string state)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            StringBuilder words = new StringBuilder();
            foreach (char letter in state)
            {
                if (words.Length == 0) words.Append(Char.ToUpperInvariant(letter));
                else if (Char.IsUpper(letter)) words.Append(' ').Append(letter);
                else words.Append(letter);
            }

            return words.ToString();
        }

        /// <summary>
        /// A state or enum name from the Admiral (such as <c>InProgress</c> or <c>healthy</c>) in the active language: the
        /// catalog's word for the name when it has one, as the TUI draws an enum value, else its words translated.
        /// </summary>
        /// <param name="state">State name.</param>
        /// <returns>Label.</returns>
        /// <exception cref="ArgumentNullException">state is null.</exception>
        public static string StateLabel(string state)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            string translated = HarborText.T(state);
            if (!String.Equals(translated, state, StringComparison.Ordinal)) return translated;
            return HarborText.T(StateWords(state));
        }

        /// <summary>
        /// A grid with a fixed label column and a stretching value column.
        /// </summary>
        /// <param name="labelWidth">Label column width.</param>
        /// <returns>The grid.</returns>
        public static Grid DetailGrid(double labelWidth = 150)
        {
            return new Grid
            {
                ColumnDefinitions = new ColumnDefinitions(labelWidth.ToString(System.Globalization.CultureInfo.InvariantCulture) + ",*"),
                RowSpacing = 6
            };
        }

        /// <summary>
        /// Append a label and a selectable value to a <see cref="DetailGrid"/>.
        /// </summary>
        /// <param name="grid">Grid.</param>
        /// <param name="label">Label.</param>
        /// <param name="value">Value.</param>
        /// <returns>The value control, to update later.</returns>
        public static SelectableTextBlock AddRow(Grid grid, string label, string? value)
        {
            if (grid == null) throw new ArgumentNullException(nameof(grid));
            int row = grid.RowDefinitions.Count;
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

            TextBlock labelBlock = new TextBlock { Text = label, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Top };
            Grid.SetRow(labelBlock, row);
            Grid.SetColumn(labelBlock, 0);
            grid.Children.Add(labelBlock);

            SelectableTextBlock valueBlock = ReadOnlyValue(Secondary(new SelectableTextBlock { Text = value ?? "-", TextWrapping = TextWrapping.Wrap }), labelBlock);
            Grid.SetRow(valueBlock, row);
            Grid.SetColumn(valueBlock, 1);
            grid.Children.Add(valueBlock);
            return valueBlock;
        }

        /// <summary>
        /// Append a label and any control (an ID, a URL) to a <see cref="DetailGrid"/>.
        /// </summary>
        /// <typeparam name="T">Control type.</typeparam>
        /// <param name="grid">Grid.</param>
        /// <param name="label">Label.</param>
        /// <param name="value">Value control.</param>
        /// <returns>The value control.</returns>
        public static T AddControlRow<T>(Grid grid, string label, T value) where T : Control
        {
            if (grid == null) throw new ArgumentNullException(nameof(grid));
            if (value == null) throw new ArgumentNullException(nameof(value));
            int row = grid.RowDefinitions.Count;
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

            TextBlock labelBlock = new TextBlock { Text = label, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetRow(labelBlock, row);
            Grid.SetColumn(labelBlock, 0);
            grid.Children.Add(labelBlock);

            if (value is CopyableIdText) value.HorizontalAlignment = HorizontalAlignment.Left;
            if (value is SelectableTextBlock) ReadOnlyValue(value, labelBlock);
            Grid.SetRow(value, row);
            Grid.SetColumn(value, 1);
            grid.Children.Add(value);
            return value;
        }

        /// <summary>
        /// Append a label and a copyable ID (<see cref="CopyableIdText"/>) to a <see cref="DetailGrid"/>.
        /// </summary>
        /// <param name="grid">Grid.</param>
        /// <param name="label">Label, also the ID's accessible name.</param>
        /// <param name="id">ID, or null.</param>
        /// <returns>The ID control, to update later.</returns>
        public static CopyableIdText AddIdRow(Grid grid, string label, string? id)
        {
            return AddControlRow(grid, label, new CopyableIdText(id, label));
        }

        /// <summary>
        /// Append a label and a read-only URL with Validate (<see cref="UrlTextBox"/>) to a <see cref="DetailGrid"/>.
        /// </summary>
        /// <param name="grid">Grid.</param>
        /// <param name="label">Label, also the URL's accessible name.</param>
        /// <param name="url">URL, or null.</param>
        /// <returns>The URL control, to update later.</returns>
        public static UrlTextBox AddUrlRow(Grid grid, string label, string? url)
        {
            return AddControlRow(grid, label, new UrlTextBox(url, label, true));
        }

        /// <summary>
        /// A section heading.
        /// </summary>
        /// <param name="text">Heading text.</param>
        /// <returns>The heading.</returns>
        public static TextBlock Heading(string text)
        {
            TextBlock heading = new TextBlock { Text = text, Margin = new Thickness(0, 2, 0, 2) };
            heading.Classes.Add("title");
            return heading;
        }

        /// <summary>
        /// Wrapped secondary-colored explanatory text.
        /// </summary>
        /// <param name="text">Text.</param>
        /// <returns>The text block.</returns>
        public static TextBlock Note(string text)
        {
            return Secondary(new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, FontSize = 12 });
        }

        /// <summary>
        /// Help text under a form field: smaller and dimmer than <see cref="Note"/> so it does not compete with the
        /// field.
        /// </summary>
        /// <param name="text">Text.</param>
        /// <returns>The text block.</returns>
        public static TextBlock Help(string text)
        {
            TextBlock block = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, FontSize = 11 };
            block.Bind(TextBlock.ForegroundProperty, block.GetResourceObservable("HarborHelpTextBrush"));
            return block;
        }

        /// <summary>
        /// A card: a titled, bordered panel a step above the window background that sets one section of a page apart
        /// from the next (styled by the "card" class in App.axaml).
        /// </summary>
        /// <param name="title">Card title, or null for none.</param>
        /// <param name="body">Card content.</param>
        /// <param name="headerActions">Controls at the right of the title (buttons), or null.</param>
        /// <returns>The card.</returns>
        public static Border Card(string? title, Control body, Control? headerActions)
        {
            if (body == null) throw new ArgumentNullException(nameof(body));

            StackPanel content = new StackPanel();
            if (title != null || headerActions != null)
            {
                Grid header = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(0, 0, 0, 10) };
                if (title != null)
                {
                    TextBlock heading = new TextBlock { Text = title, VerticalAlignment = VerticalAlignment.Center };
                    heading.Classes.Add("title");
                    header.Children.Add(heading);
                }

                if (headerActions != null)
                {
                    Grid.SetColumn(headerActions, 1);
                    header.Children.Add(headerActions);
                }

                content.Children.Add(header);
            }

            content.Children.Add(body);

            Border card = new Border { Child = content };
            card.Classes.Add("card");
            return card;
        }

        /// <summary>
        /// A tab header. A text block keeps the header's font size from reaching the tab's content.
        /// </summary>
        /// <param name="text">Header text.</param>
        /// <returns>The header.</returns>
        public static TextBlock TabHeader(string text)
        {
            return new TextBlock { Text = text, FontSize = 15 };
        }

        /// <summary>
        /// The page layout every tab uses: a scrolling column of cards with consistent spacing.
        /// </summary>
        /// <param name="sections">Cards and notes, top to bottom.</param>
        /// <returns>The page.</returns>
        public static ScrollViewer Page(params Control[] sections)
        {
            StackPanel column = new StackPanel { Spacing = 14, Margin = new Thickness(20, 16, 20, 20) };
            foreach (Control section in sections) column.Children.Add(section);
            return new ScrollViewer { Content = column, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled };
        }

        /// <summary>
        /// A table that scrolls sideways in a narrow window instead of losing its last columns, with the mouse or, when it has the
        /// focus, with the left and right arrow keys. Its first column takes the space that is left over.
        /// </summary>
        /// <param name="table">Grid whose first column holds names.</param>
        /// <returns>The scrolling table.</returns>
        /// <exception cref="ArgumentNullException">table is null.</exception>
        public static ScrollViewer WideTable(Grid table)
        {
            if (table == null) throw new ArgumentNullException(nameof(table));
            const double minName = 150;
            table.Margin = new Thickness(0, 0, 0, 4);
            ScrollViewer scroller = new ScrollViewer
            {
                Content = table,
                HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
                VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled
            };
            AutomationProperties.SetName(scroller, AutomationProperties.GetName(table) ?? String.Empty);
            scroller.SizeChanged += (sender, args) =>
            {
                double others = table.ColumnSpacing * (table.ColumnDefinitions.Count - 1);
                for (int i = 1; i < table.ColumnDefinitions.Count; i++) others += table.ColumnDefinitions[i].ActualWidth;
                table.MinWidth = args.NewSize.Width;
                table.ColumnDefinitions[0].MaxWidth = Math.Max(minName, args.NewSize.Width - others);
                scroller.Focusable = minName + others > args.NewSize.Width;
            };
            scroller.KeyDown += (sender, args) =>
            {
                if (args.Key != Avalonia.Input.Key.Left && args.Key != Avalonia.Input.Key.Right) return;
                if (args.Key == Avalonia.Input.Key.Left) scroller.LineLeft();
                else scroller.LineRight();
                args.Handled = true;
            };
            return scroller;
        }

        /// <summary>
        /// Color a message block as an error (red that stays readable in light and dark) or as ordinary secondary text.
        /// </summary>
        /// <param name="block">Message block.</param>
        /// <param name="text">Text, or null to hide the block.</param>
        /// <param name="isError">True for an error.</param>
        public static void SetMessage(TextBlock block, string? text, bool isError)
        {
            if (block == null) throw new ArgumentNullException(nameof(block));
            block.Text = text ?? String.Empty;
            block.IsVisible = !String.IsNullOrEmpty(text);
            block.Bind(TextBlock.ForegroundProperty, block.GetResourceObservable(isError ? "HarborDangerBrush" : "HarborSecondaryTextBrush"));
        }

        /// <summary>
        /// A bordered notice panel (warnings such as "restart required").
        /// </summary>
        /// <param name="text">Text.</param>
        /// <returns>The panel and its text block.</returns>
        public static Border Notice(TextBlock text)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));
            text.TextWrapping = TextWrapping.Wrap;
            Border border = new Border
            {
                BorderThickness = new Thickness(3, 0, 0, 0),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(12, 8),
                Child = text
            };
            border.Bind(Border.BorderBrushProperty, border.GetResourceObservable("HarborAccentBrush"));
            border.Bind(Border.BackgroundProperty, border.GetResourceObservable("HarborAccentSoftBrush"));
            text.Bind(TextBlock.ForegroundProperty, text.GetResourceObservable("HarborTextBrush"));
            return border;
        }

        /// <summary>
        /// Mark a control that shows a read-only value (a name, a path, a status, a message) as no Tab stop: Tab moves
        /// through the controls a person can act on, while a click still selects the text and a screen reader still
        /// reads it (with its row label, when one is given).
        /// </summary>
        /// <typeparam name="T">Control type.</typeparam>
        /// <param name="control">Control.</param>
        /// <param name="label">The label of its row, read with the value by a screen reader, or null.</param>
        /// <returns>The control.</returns>
        /// <exception cref="ArgumentNullException">The control is null.</exception>
        public static T ReadOnlyValue<T>(T control, Control? label = null) where T : Control
        {
            if (control == null) throw new ArgumentNullException(nameof(control));
            control.IsTabStop = false;
            if (label != null) AutomationProperties.SetLabeledBy(control, label);
            return control;
        }

        /// <summary>
        /// Color a text control with the secondary text brush (follows light and dark).
        /// </summary>
        /// <typeparam name="T">Text control type.</typeparam>
        /// <param name="control">Control.</param>
        /// <returns>The control.</returns>
        public static T Secondary<T>(T control) where T : TextBlock
        {
            control.Bind(TextBlock.ForegroundProperty, control.GetResourceObservable("HarborSecondaryTextBrush"));
            return control;
        }

        /// <summary>
        /// A horizontal button row.
        /// </summary>
        /// <returns>The panel.</returns>
        public static StackPanel ButtonRow()
        {
            return new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        }

        /// <summary>
        /// A button with a click handler.
        /// </summary>
        /// <param name="text">Caption.</param>
        /// <param name="onClick">Handler.</param>
        /// <param name="tip">Tooltip, or null.</param>
        /// <returns>The button.</returns>
        public static Button Button(string text, Action onClick, string? tip = null)
        {
            Button button = new Button { Content = text };
            button.Click += (sender, args) => onClick();
            if (!String.IsNullOrEmpty(tip)) ToolTip.SetTip(button, tip);
            return button;
        }

        /// <summary>
        /// A refresh button that shows a circular-arrow icon instead of the word Refresh.
        /// Screen readers still announce it as Refresh.
        /// </summary>
        /// <param name="onClick">Handler.</param>
        /// <param name="tip">Tooltip, or null.</param>
        /// <returns>The button.</returns>
        public static Button RefreshButton(Action onClick, string? tip = null)
        {
            Path icon = new Path
            {
                Data = _RefreshGeometry,
                Width = 14,
                Height = 14,
                Stretch = Stretch.Uniform,
                StrokeThickness = 1.6,
                StrokeLineCap = PenLineCap.Round,
                StrokeJoin = PenLineJoin.Round,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            icon.Bind(Shape.StrokeProperty, icon.GetResourceObservable("HarborTextBrush"));

            Button button = Button("Refresh", onClick, tip);
            button.Content = icon;
            button.VerticalAlignment = VerticalAlignment.Stretch;
            button.VerticalContentAlignment = VerticalAlignment.Center;
            AutomationProperties.SetName(button, "Refresh");
            return button;
        }

        /// <summary>
        /// The useful part of an API error for a sentence that already names the Admiral. The client words a network
        /// failure as "Could not reach the Armada server at URL: reason"; this returns only the reason, so callers can
        /// say "Could not reach the Admiral at URL: reason" without repeating it.
        /// </summary>
        /// <param name="ex">Error.</param>
        /// <returns>Detail text.</returns>
        /// <exception cref="ArgumentNullException">ex is null.</exception>
        public static string ApiErrorDetail(ArmadaApiException ex)
        {
            if (ex == null) throw new ArgumentNullException(nameof(ex));
            if (ex.StatusCode == 0 && ex.InnerException is HttpRequestException inner && !String.IsNullOrWhiteSpace(inner.Message)) return inner.Message;
            return ex.Message;
        }

        /// <summary>
        /// Local time text for a UTC time, in the app's language (date and time with seconds).
        /// </summary>
        /// <param name="utc">Time.</param>
        /// <returns>Text, or "-" for an unset time.</returns>
        public static string LocalTime(DateTime utc)
        {
            if (utc == DateTime.MinValue) return "-";
            return utc.ToLocalTime().ToString("G", HarborText.Culture);
        }

        #endregion
    }
}
