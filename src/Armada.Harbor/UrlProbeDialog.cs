namespace Armada.Harbor
{
    using System;
    using System.Globalization;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Connectivity;
    using Avalonia;
    using Avalonia.Controls;
    using Avalonia.Layout;
    using Avalonia.Media;

    /// <summary>
    /// The modal a <see cref="UrlTextBox"/>'s Validate button opens: it tests the URL with <see cref="UrlProbe"/> (DNS,
    /// TCP, TLS for https and wss, then an HTTP GET or a WebSocket upgrade, never with credentials) and shows each stage,
    /// the time taken, and a plain success or failure reason. Cancel stops a test in progress; Close dismisses it.
    /// </summary>
    public class UrlProbeDialog : Window
    {
        #region Public-Members

        /// <summary>
        /// How long the whole test may take.
        /// </summary>
        public const int TimeoutMs = 10000;

        /// <summary>
        /// The last result, or null while the first test runs.
        /// </summary>
        public UrlProbeResult? Result
        {
            get { return _Result; }
        }

        /// <summary>
        /// True while a test runs.
        /// </summary>
        public bool IsRunning
        {
            get { return _Cts != null; }
        }

        #endregion

        #region Private-Members

        private readonly string _Url;
        private readonly StackPanel _Steps = new StackPanel { Spacing = 8 };
        private readonly TextBlock _Summary = new TextBlock { TextWrapping = TextWrapping.Wrap, FontWeight = FontWeight.SemiBold };
        private readonly TextBlock _Elapsed = new TextBlock { FontSize = 12 };
        private readonly Border _SummaryPanel;
        private readonly ProgressBar _Progress = new ProgressBar { IsIndeterminate = true, Height = 4, MinHeight = 4 };
        private readonly Button _Again = new Button { Content = "Test Again" };
        private readonly Button _Close = new Button { Content = "Cancel", IsCancel = true, IsDefault = true, MinWidth = 80, HorizontalContentAlignment = HorizontalAlignment.Center };
        private CancellationTokenSource? _Cts = null;
        private UrlProbeResult? _Result = null;
        private IDisposable? _SummaryBrush = null;
        private IDisposable? _SummaryBackground = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Parameterless constructor for the Avalonia runtime loader / previewer.
        /// </summary>
        public UrlProbeDialog() : this("URL", "http://127.0.0.1/")
        {
        }

        /// <summary>
        /// Instantiate. The test starts when the window opens.
        /// </summary>
        /// <param name="label">What the URL is, for the title.</param>
        /// <param name="url">URL to test.</param>
        public UrlProbeDialog(string label, string url)
        {
            _Url = url ?? String.Empty;
            Title = HarborText.T("Validate {{what}}", "what", HarborText.T(label ?? "URL"));
            Width = 560;
            SizeToContent = SizeToContent.Height;
            CanResize = false;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            if (Application.Current is App app && app.WindowIcon != null) Icon = app.WindowIcon;

            StackPanel root = new StackPanel { Margin = new Thickness(20), Spacing = 14 };
            root.Children.Add(new TextBlock { Text = Title, FontSize = 16, FontWeight = FontWeight.SemiBold });
            SelectableTextBlock urlText = HarborUi.ReadOnlyValue(HarborUi.Secondary(new SelectableTextBlock
            {
                Text = _Url.Length > 0 ? _Url : "(empty)",
                FontFamily = new FontFamily(HarborUi.MonospaceFonts),
                FontSize = 12.5,
                TextWrapping = TextWrapping.Wrap
            }));
            root.Children.Add(urlText);
            root.Children.Add(HarborUi.Help("Tests whether this computer can reach the address. No Harbor token, password, or other credential is sent."));
            root.Children.Add(_Progress);

            Border steps = new Border { Child = _Steps };
            steps.Classes.Add("card");
            root.Children.Add(steps);

            StackPanel summary = new StackPanel { Spacing = 4 };
            summary.Children.Add(_Summary);
            summary.Children.Add(HarborUi.Secondary(_Elapsed));
            _SummaryPanel = new Border { Child = summary, CornerRadius = new CornerRadius(6), Padding = new Thickness(12, 10), BorderThickness = new Thickness(3, 0, 0, 0) };
            root.Children.Add(_SummaryPanel);

            StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, HorizontalAlignment = HorizontalAlignment.Right };
            ToolTip.SetTip(_Again, "Try reaching the address again from this computer");
            ToolTip.SetTip(_Close, "Close without using the result");
            buttons.Children.Add(_Again);
            buttons.Children.Add(_Close);
            root.Children.Add(buttons);
            Content = root;

            _Again.Click += (sender, args) => _ = RunAsync();
            _Close.Click += (sender, args) =>
            {
                if (_Cts != null) _Cts.Cancel();
                else Close();
            };
            Opened += (sender, args) => _ = RunAsync();
            Closed += (sender, args) => _Cts?.Cancel();
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Show the dialog for a URL: modal to <paramref name="owner"/> when it is visible.
        /// </summary>
        /// <param name="owner">Owner window, or null.</param>
        /// <param name="label">What the URL is.</param>
        /// <param name="url">URL to test.</param>
        /// <returns>Task that completes when the dialog closes.</returns>
        public static async Task ShowAsync(Window? owner, string label, string url)
        {
            UrlProbeDialog dialog = new UrlProbeDialog(label, url);
            if (owner != null && owner.IsVisible)
            {
                await dialog.ShowDialog(owner).ConfigureAwait(true);
                return;
            }

            TaskCompletionSource<bool> closed = new TaskCompletionSource<bool>();
            dialog.Closed += (sender, args) => closed.TrySetResult(true);
            dialog.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            dialog.Show();
            dialog.Activate();
            await closed.Task.ConfigureAwait(true);
        }

        /// <summary>
        /// Run the test (again), replacing what is shown. Does nothing while a test runs.
        /// </summary>
        /// <returns>The result.</returns>
        public async Task<UrlProbeResult?> RunAsync()
        {
            if (_Cts != null) return null;
            CancellationTokenSource cts = new CancellationTokenSource();
            _Cts = cts;
            ShowRunning();
            try
            {
                UrlProbeOptions options = new UrlProbeOptions { TimeoutMs = TimeoutMs, UserAgent = String.Format(CultureInfo.InvariantCulture, "Armada.Harbor/{0} (Validate)", HarborDiagnostics.Version()) };
                UrlProbeResult result = await Task.Run(() => UrlProbe.ProbeAsync(_Url, options, cts.Token)).ConfigureAwait(true);
                _Result = result;
                ShowResult(result);
                return result;
            }
            finally
            {
                _Cts = null;
                cts.Dispose();
                _Progress.IsVisible = false;
                _Again.IsEnabled = true;
                _Close.Content = "Close";
            }
        }

        /// <summary>
        /// What a step found, in the app's language: its message worded, or its technical text (a TLS protocol, an HTTP
        /// status line) as it is.
        /// </summary>
        /// <param name="step">Step.</param>
        /// <returns>Text.</returns>
        /// <exception cref="ArgumentNullException">step is null.</exception>
        public static string StepDetail(UrlProbeStep step)
        {
            ArgumentNullException.ThrowIfNull(step);
            return step.DetailMessage != null ? HarborText.Say(step.DetailMessage) : step.Detail;
        }

        /// <summary>
        /// The result in one or two sentences in the app's language: what was reached, or why it failed.
        /// </summary>
        /// <param name="result">Result.</param>
        /// <returns>Text.</returns>
        /// <exception cref="ArgumentNullException">result is null.</exception>
        public static string SummaryText(UrlProbeResult result)
        {
            ArgumentNullException.ThrowIfNull(result);
            UrlProbeStep? last = result.Steps.Count > 0 ? result.Steps[result.Steps.Count - 1] : null;
            string summary = result.SummaryMessage == null ? result.Summary
                : result.Succeeded
                    ? HarborText.Say(result.SummaryMessage, "ms", HarborText.Number(result.ElapsedMs), "detail", last != null ? StepDetail(last) : String.Empty)
                    : HarborText.Say(result.SummaryMessage);
            if (!result.Succeeded) return Sentence(HarborText.T("Failed: {{summary}}", "summary", summary));
            return result.CredentialsRequired
                ? HarborText.T("{{summary}} The server asks for credentials, which a validation never sends.", "summary", Sentence(summary))
                : Sentence(summary);
        }

        #endregion

        #region Private-Methods

        private static string StatusName(UrlProbeStepStatusEnum status)
        {
            switch (status)
            {
                case UrlProbeStepStatusEnum.Passed: return HarborText.T("Passed");
                case UrlProbeStepStatusEnum.Failed: return HarborText.T("Failed");
                default: return HarborText.T("Skipped");
            }
        }

        private void ShowRunning()
        {
            _Steps.Children.Clear();
            _Steps.Children.Add(HarborUi.Note("Testing..."));
            _Progress.IsVisible = true;
            _Again.IsEnabled = false;
            _Close.Content = "Cancel";
            SetSummary(_Url.Length > 0 ? HarborText.T("Testing {{url}}...", "url", _Url) : HarborText.T("Testing the URL..."), null, "HarborSecondaryTextBrush", "HarborHoverBrush", "HarborBorderBrush");
        }

        private void ShowResult(UrlProbeResult result)
        {
            _Steps.Children.Clear();
            foreach (UrlProbeStep step in result.Steps) _Steps.Children.Add(BuildStep(step));

            string elapsed = HarborText.T("Total time: {{ms}} ms", "ms", HarborText.Number(result.ElapsedMs));
            if (result.Failure == UrlProbeFailureEnum.Cancelled)
                SetSummary(HarborText.T("Cancelled."), elapsed, "HarborSecondaryTextBrush", "HarborHoverBrush", "HarborBorderBrush");
            else if (result.Succeeded)
                SetSummary(SummaryText(result), elapsed, "HarborSuccessBrush", "HarborCardBrush", "HarborSuccessBrush");
            else
                SetSummary(SummaryText(result), elapsed, "HarborDangerBrush", "HarborCardBrush", "HarborDangerBrush");
        }

        private static Control BuildStep(UrlProbeStep step)
        {
            Grid row = new Grid { ColumnDefinitions = new ColumnDefinitions("22,92,*,Auto"), ColumnSpacing = 8 };

            string glyph;
            string brush;
            switch (step.Status)
            {
                case UrlProbeStepStatusEnum.Passed:
                    glyph = "\u2713";
                    brush = "HarborSuccessBrush";
                    break;
                case UrlProbeStepStatusEnum.Failed:
                    glyph = "\u2715";
                    brush = "HarborDangerBrush";
                    break;
                default:
                    glyph = "\u2013";
                    brush = "HarborIdleBrush";
                    break;
            }

            TextBlock icon = new TextBlock { Text = glyph, FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Top };
            icon.Bind(TextBlock.ForegroundProperty, icon.GetResourceObservable(brush));
            Avalonia.Automation.AutomationProperties.SetName(icon, StatusName(step.Status));
            row.Children.Add(icon);

            TextBlock name = new TextBlock { Text = StepName(step.Step), FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Top };
            Grid.SetColumn(name, 1);
            row.Children.Add(name);

            SelectableTextBlock detail = HarborUi.ReadOnlyValue(HarborUi.Secondary(new SelectableTextBlock { Text = StepDetail(step), TextWrapping = TextWrapping.Wrap, FontSize = 12.5 }));
            Grid.SetColumn(detail, 2);
            row.Children.Add(detail);

            TextBlock ms = HarborUi.Secondary(new TextBlock
            {
                Text = step.Status == UrlProbeStepStatusEnum.Skipped ? "" : HarborText.T("{{value}} ms", "value", HarborText.Number(step.ElapsedMs)),
                FontFamily = new FontFamily(HarborUi.MonospaceFonts),
                FontSize = 12,
                VerticalAlignment = VerticalAlignment.Top
            });
            Grid.SetColumn(ms, 3);
            row.Children.Add(ms);
            return row;
        }

        private static string StepName(UrlProbeStepEnum step)
        {
            switch (step)
            {
                case UrlProbeStepEnum.Parse: return "URL";
                case UrlProbeStepEnum.Dns: return "DNS";
                case UrlProbeStepEnum.Tcp: return "TCP";
                case UrlProbeStepEnum.Tls: return "TLS";
                case UrlProbeStepEnum.Http: return "HTTP";
                case UrlProbeStepEnum.WebSocket: return "WebSocket";
                default: return step.ToString();
            }
        }

        private void SetSummary(string text, string? elapsed, string textBrush, string backgroundBrush, string borderBrush)
        {
            _Summary.Text = text;
            _Elapsed.Text = elapsed ?? String.Empty;
            _Elapsed.IsVisible = elapsed != null;
            _SummaryBrush?.Dispose();
            _SummaryBrush = _Summary.Bind(TextBlock.ForegroundProperty, _Summary.GetResourceObservable(textBrush));
            _SummaryBackground?.Dispose();
            _SummaryBackground = _SummaryPanel.Bind(Border.BackgroundProperty, _SummaryPanel.GetResourceObservable(backgroundBrush));
            _SummaryPanel.Bind(Border.BorderBrushProperty, _SummaryPanel.GetResourceObservable(borderBrush));
        }

        private static string Sentence(string text)
        {
            string trimmed = text.Trim();
            if (trimmed.Length == 0) return trimmed;
            char last = trimmed[trimmed.Length - 1];
            if (last == '.' || last == '!' || last == '?' || last == '\u3002' || last == '\uff01' || last == '\uff1f') return trimmed;
            return trimmed + (HarborText.Locale.StartsWith("zh", StringComparison.Ordinal) || HarborText.Locale.StartsWith("yue", StringComparison.Ordinal) || HarborText.Locale == "ja" ? "\u3002" : ".");
        }

        #endregion
    }
}
