namespace Armada.Harbor
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Runtimes.Logins;
    using Avalonia;
    using Avalonia.Automation;
    using Avalonia.Controls;
    using Avalonia.Controls.Shapes;
    using Avalonia.Layout;
    using Avalonia.Media;

    /// <summary>
    /// One row of the Logins tab: a status dot, the account (the most prominent text), the status in words, the Admiral's
    /// name for the login or that it is untracked, the mode and plan, what is left of the 5-hour and weekly limits, the
    /// directory, the last detail, and the actions that apply (Sign in, Verify, Adopt or Adopt default). Below
    /// <see cref="NarrowWidth"/> the actions move under the text so the details keep the full width.
    /// </summary>
    public class HarborLoginRow : Border
    {
        #region Public-Members

        /// <summary>
        /// The login this row shows.
        /// </summary>
        public RuntimeLoginLocalEntry Entry { get; }

        /// <summary>
        /// Raised when Sign in is clicked.
        /// </summary>
        public event Action<HarborLoginRow>? SignIn;

        /// <summary>
        /// Raised when Verify is clicked.
        /// </summary>
        public event Action<HarborLoginRow>? Verify;

        /// <summary>
        /// Raised when Adopt or Adopt default is clicked.
        /// </summary>
        public event Action<HarborLoginRow>? Adopt;

        /// <summary>
        /// Row width in pixels below which the actions sit under the text instead of beside it.
        /// </summary>
        public const double NarrowWidth = 640;

        /// <summary>
        /// True while the actions sit under the text (the row is narrower than <see cref="NarrowWidth"/>).
        /// </summary>
        public bool ActionsBelow { get; private set; } = false;

        #endregion

        #region Private-Members

        private readonly List<Button> _Buttons = new List<Button>();
        private readonly TextBlock _Note = new TextBlock { FontSize = 12, TextWrapping = TextWrapping.Wrap, IsVisible = false };
        private readonly StackPanel _Actions;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="entry">The login.</param>
        /// <param name="canAdopt">Whether the Admiral can be asked to track it.</param>
        /// <exception cref="ArgumentNullException">entry is null.</exception>
        public HarborLoginRow(RuntimeLoginLocalEntry entry, bool canAdopt) : this(entry, canAdopt, null)
        {
        }

        /// <summary>
        /// Instantiate with the usage the Admiral reported for the login.
        /// </summary>
        /// <param name="entry">The login.</param>
        /// <param name="canAdopt">Whether the Admiral can be asked to track it.</param>
        /// <param name="usage">The Admiral's 5-hour and weekly usage for a tracked login, or null when none.</param>
        /// <exception cref="ArgumentNullException">entry is null.</exception>
        public HarborLoginRow(RuntimeLoginLocalEntry entry, bool canAdopt, RuntimeLoginUsageSummary? usage)
        {
            Entry = entry ?? throw new ArgumentNullException(nameof(entry));
            Padding = new Thickness(0, 8, 0, 10);
            BorderThickness = new Thickness(0, 0, 0, 1);
            this.Bind(BorderBrushProperty, this.GetResourceObservable("HarborBorderBrush"));

            string status = HarborLoginText.Status(entry.Status);
            string brush = HarborLoginText.StatusBrush(entry.Status);

            Ellipse dot = new Ellipse { Width = 10, Height = 10, Margin = new Thickness(0, 5, 10, 0), VerticalAlignment = VerticalAlignment.Top };
            dot.Bind(Shape.FillProperty, dot.GetResourceObservable(brush));
            ToolTip.SetTip(dot, status);

            TextBlock account = new TextBlock
            {
                FontWeight = FontWeight.SemiBold,
                TextTrimming = TextTrimming.CharacterEllipsis,
                VerticalAlignment = VerticalAlignment.Center
            };
            // An account email or login name is data; only the fallback is translated.
            HarborText.SetVerbatim(account, true);
            account.Text = !String.IsNullOrWhiteSpace(entry.AccountEmail) ? entry.AccountEmail : entry.IsTracked && !String.IsNullOrWhiteSpace(entry.Name) ? entry.Name : HarborText.T("No account reported");
            ToolTip.SetTip(account, account.Text);
            TextBlock statusText = new TextBlock { Text = status, FontSize = 12, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center };
            statusText.Bind(TextBlock.ForegroundProperty, statusText.GetResourceObservable(brush));
            WrapPanel title = new WrapPanel { Orientation = Orientation.Horizontal, ItemSpacing = 10 };
            title.Children.Add(account);
            title.Children.Add(statusText);

            List<string> facts = new List<string>();
            facts.Add(entry.IsTracked ? HarborText.T("Admiral login {{name}}", "name", entry.Name) : HarborText.T("Not tracked by the Admiral"));
            facts.Add(HarborLoginText.Mode(entry.Mode));
            if (!String.IsNullOrWhiteSpace(entry.AccountPlan)) facts.Add(entry.AccountPlan!);
            if (entry.IsTracked && !entry.Active) facts.Add(HarborText.T("Inactive (no new missions)"));
            if (entry.ProbedUtc.HasValue) facts.Add(HarborText.T("Checked {{time}}", "time", HarborUi.LocalTime(entry.ProbedUtc.Value)));
            TextBlock factLine = HarborUi.Secondary(new TextBlock { FontSize = 12, TextWrapping = TextWrapping.Wrap });
            HarborText.SetVerbatim(factLine, true);
            factLine.Text = String.Join("  -  ", facts);

            StackPanel text = new StackPanel { Spacing = 3 };
            text.Children.Add(title);
            text.Children.Add(factLine);
            string? usageText = HarborLoginText.Usage(entry, usage);
            if (usageText != null)
            {
                TextBlock usageLine = new TextBlock { Text = usageText, FontSize = 12, TextWrapping = TextWrapping.Wrap };
                usageLine.Bind(TextBlock.ForegroundProperty, usageLine.GetResourceObservable(HarborLoginText.UsageBrush(usage)));
                text.Children.Add(usageLine);
            }

            string where = HarborLoginText.Location(entry);
            SelectableTextBlock directory = HarborUi.ReadOnlyValue(HarborUi.Secondary(new SelectableTextBlock
            {
                Text = where,
                FontSize = 11,
                FontFamily = new FontFamily(HarborUi.MonospaceFonts),
                TextWrapping = TextWrapping.Wrap
            }));
            text.Children.Add(directory);

            if (!String.IsNullOrWhiteSpace(entry.StatusDetail))
                text.Children.Add(HarborUi.Help(entry.StatusDetail!));
            text.Children.Add(_Note);

            if (!canAdopt && !entry.IsTracked)
                text.Children.Add(HarborUi.Help("Adopt needs the Admiral: once Harbor can reach it, choose Adopt to let captains run as this login."));
            StackPanel actions = HarborUi.ButtonRow();
            actions.VerticalAlignment = VerticalAlignment.Top;
            actions.Margin = new Thickness(12, 0, 0, 0);
            _Actions = actions;
            if (CanSignIn(entry))
            {
                Button signIn = Action("Sign in", "Open a terminal in this login's directory with its sign-in command", () => SignIn?.Invoke(this));
                if (entry.NeedsSignIn) signIn.Classes.Add("accent");
                actions.Children.Add(signIn);
            }

            actions.Children.Add(Action("Verify", "Check this login on this computer with the harness's own status command", () => Verify?.Invoke(this)));
            if (canAdopt && !entry.IsTracked)
            {
                bool hostDefault = entry.Mode == RuntimeLoginModeEnum.HostDefault;
                actions.Children.Add(Action(
                    hostDefault ? "Adopt default" : "Adopt",
                    hostDefault
                        ? "Ask the Admiral to track this harness's default login on this Harbor, used in place"
                        : "Ask the Admiral to track this login directory on this Harbor, used in place",
                    () => Adopt?.Invoke(this)));
            }

            Grid grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), RowDefinitions = new RowDefinitions("Auto,Auto") };
            grid.Children.Add(dot);
            Grid.SetColumn(text, 1);
            grid.Children.Add(text);
            Grid.SetColumn(actions, 2);
            grid.Children.Add(actions);
            Child = grid;
            AutomationProperties.SetName(this, LoginRowName(entry, status));
            SizeChanged += (sender, args) => PlaceActions(args.NewSize.Width < NarrowWidth);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Enable or disable the row's actions (disabled while one runs).
        /// </summary>
        /// <param name="enabled">True to enable.</param>
        public void SetBusy(bool enabled)
        {
            foreach (Button button in _Buttons) button.IsEnabled = enabled;
        }

        /// <summary>
        /// Show what the last action on this login is doing or did, under the row's details, so the outcome appears where
        /// the action was clicked.
        /// </summary>
        /// <param name="text">The sentence, or null to hide it.</param>
        /// <param name="isError">True to show it as an error.</param>
        public void ShowNote(string? text, bool isError)
        {
            HarborUi.SetMessage(_Note, text, isError);
            if (_Note.IsVisible) _Note.BringIntoView();
        }

        /// <summary>
        /// Whether Sign in applies: not for API-key logins (they need no sign-in) or Mux (it has no account sign-in).
        /// </summary>
        /// <param name="entry">The login.</param>
        /// <returns>True when Sign in is offered.</returns>
        public static bool CanSignIn(RuntimeLoginLocalEntry entry)
        {
            if (entry == null) return false;
            return entry.Mode != RuntimeLoginModeEnum.ApiKey && entry.Runtime != AgentRuntimeEnum.Mux;
        }

        #endregion

        #region Private-Methods

        private void PlaceActions(bool below)
        {
            if (below == ActionsBelow) return;
            ActionsBelow = below;
            Grid.SetRow(_Actions, below ? 1 : 0);
            Grid.SetColumn(_Actions, below ? 1 : 2);
            _Actions.Margin = below ? new Thickness(0, 8, 0, 0) : new Thickness(12, 0, 0, 0);
            _Actions.HorizontalAlignment = below ? HorizontalAlignment.Left : HorizontalAlignment.Stretch;
        }

        private Button Action(string text, string tip, Action onClick)
        {
            Button button = HarborUi.Button(text, onClick, tip);
            // Every row has the same buttons, so a screen reader names the login each one acts on.
            AutomationProperties.SetName(button, HarborText.T("{{action}}: {{runtime}} login {{login}}", "action", HarborText.T(text), "runtime", RuntimeLoginLocalInventory.RuntimeName(Entry.Runtime), "login", Entry.Label));
            _Buttons.Add(button);
            return button;
        }

        private static string LoginRowName(RuntimeLoginLocalEntry entry, string status)
        {
            return HarborText.T("{{runtime}} login {{login}}, {{status}}", "runtime", RuntimeLoginLocalInventory.RuntimeName(entry.Runtime), "login", entry.Label, "status", status);
        }

        #endregion
    }
}
