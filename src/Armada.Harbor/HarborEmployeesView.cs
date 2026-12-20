namespace Armada.Harbor
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Client.Metrics;
    using Armada.Core.Harbor;
    using Armada.Core.Metrics.Charts;
    using Armada.Core.Models;
    using Avalonia;
    using Avalonia.Automation;
    using Avalonia.Controls;
    using Avalonia.Controls.Primitives;
    using Avalonia.Layout;
    using Avalonia.Threading;

    /// <summary>
    /// The Employees tab of the Status window (AG-9.19): who used this computer over the last hour, 24 hours, or 7 days. Seats in
    /// use and tokens per employee as stacked bars, and a table with every employee's jobs, seat time, tokens and launch speed.
    /// Reads the breakdown of GET /api/v1/harbors/{id}/metrics with Harbor's own credential, like the Activity tab, and keeps the
    /// last charts when the Admiral cannot answer.
    /// </summary>
    public class HarborEmployeesView : UserControl
    {
        #region Public-Members

        /// <summary>
        /// Seats in use by employee.
        /// </summary>
        public StackedBarChart SeatsChart { get; } = new StackedBarChart(240);

        /// <summary>
        /// Tokens by employee.
        /// </summary>
        public StackedBarChart TokensChart { get; } = new StackedBarChart(240);

        #endregion

        #region Private-Members

        private readonly HarborSession _Session;
        private readonly HarborMetricsRefresher _Refresher;
        private readonly List<ToggleButton> _RangeButtons = new List<ToggleButton>();
        private readonly HarborFreezeBanner _Freeze = new HarborFreezeBanner();
        private readonly TextBlock _Updated = HarborUi.Note("Loading...");
        private readonly TextBlock _MessageText = new TextBlock();
        private readonly Border _Message;
        private readonly TextBlock _Empty = HarborUi.Note(String.Empty);
        private readonly StackPanel _Charts = new StackPanel { Spacing = 14, IsVisible = false };
        private readonly ChartLegend _SeatsLegend = new ChartLegend();
        private readonly ChartLegend _TokensLegend = new ChartLegend();
        private readonly StackPanel _Table = new StackPanel();
        // Whether work is held arrives with the heartbeats, which raise no event.
        private readonly DispatcherTimer _FreezeTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
        private string _Range = "24h";
        private HarborMetrics? _Shown = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="session">Harbor session.</param>
        /// <exception cref="ArgumentNullException">session is null.</exception>
        public HarborEmployeesView(HarborSession session)
        {
            _Session = session ?? throw new ArgumentNullException(nameof(session));
            _Refresher = new HarborMetricsRefresher(_Session.CreateMetricsFeed(), HarborActivityView.RefreshInterval);
            _Refresher.Loaded += (sender, result) => Dispatcher.UIThread.Post(() => Apply(result));

            StackPanel actions = HarborUi.ButtonRow();
            for (int i = 0; i < HarborActivityView.Ranges.Length; i++)
            {
                string range = HarborActivityView.Ranges[i];
                ToggleButton button = new ToggleButton { Content = HarborActivityView.RangeLabels[i], IsChecked = range == _Range };
                AutomationProperties.SetName(button, HarborText.T("Show the {{range}}", "range", HarborActivityView.RangeText(range)));
                button.Click += (sender, args) => SetRange(range);
                _RangeButtons.Add(button);
                actions.Children.Add(button);
            }

            actions.Children.Add(HarborUi.RefreshButton(() => _Refresher.RefreshNow(), "Ask the Admiral for the latest numbers now"));

            _Message = HarborUi.Notice(_MessageText);
            _Message.IsVisible = false;
            AutomationProperties.SetLiveSetting(_MessageText, AutomationLiveSetting.Polite);
            _Empty.IsVisible = false;
            _Freeze.IsVisible = false;
            _Freeze.OpenLink += link =>
            {
                if (!PlatformShell.Open(link, out string? error))
                    _ = HarborDialog.ShowMessageAsync(TopLevel.GetTopLevel(this) as Window, "Could not open the dashboard", error ?? "Unknown error");
            };

            StackPanel summary = new StackPanel { Spacing = 10 };
            summary.Children.Add(_Freeze);
            summary.Children.Add(HarborUi.Note("Who the jobs on this computer worked for. A job holds a seat, one of this Harbor's slots, from its start until it ends."));
            summary.Children.Add(_Updated);
            summary.Children.Add(_Message);
            summary.Children.Add(_Empty);

            TokensChart.EmptyText = "No token usage in this time range";
            _Charts.Children.Add(HarborUi.Card("Seats in use", HarborActivityView.Stack(SeatsChart, _SeatsLegend), null));
            _Charts.Children.Add(HarborUi.Card("Tokens", HarborActivityView.Stack(TokensChart, _TokensLegend), null));
            _Charts.Children.Add(HarborUi.Card("By employee", _Table, null));
            Content = HarborUi.Page(HarborUi.Card("Employees on this computer", summary, actions), _Charts);

            _FreezeTimer.Tick += (sender, args) => ShowFreeze();
            AttachedToVisualTree += (sender, args) =>
            {
                _Session.Changed += OnSessionChanged;
                ShowFreeze();
                _FreezeTimer.Start();
                _Refresher.Start(_Range);
            };
            DetachedFromVisualTree += (sender, args) =>
            {
                _Session.Changed -= OnSessionChanged;
                _FreezeTimer.Stop();
                _Refresher.Stop();
            };
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Show another range and load it now.
        /// </summary>
        /// <param name="range">1h, 24h, or 7d.</param>
        public void SetRange(string range)
        {
            if (Array.IndexOf(HarborActivityView.Ranges, range) < 0) return;
            _Range = range;
            for (int i = 0; i < _RangeButtons.Count; i++) _RangeButtons[i].IsChecked = HarborActivityView.Ranges[i] == range;
            _Updated.Text = HarborText.T("Loading the {{range}}...", "range", HarborActivityView.RangeText(range));
            if (VisualRoot != null) _Refresher.SetRange(range);
        }

        /// <summary>
        /// Show an answer (the refresher posts each one here; tests and screenshots may call it directly).
        /// </summary>
        /// <param name="result">Answer.</param>
        /// <exception cref="ArgumentNullException">result is null.</exception>
        public void Apply(HarborMetricsLoadResult result)
        {
            if (result == null) throw new ArgumentNullException(nameof(result));
            if (!String.Equals(result.Range, _Range, StringComparison.Ordinal)) return;
            ShowFreeze();
            if (result.IsLoaded)
            {
                _Message.IsVisible = false;
                _Updated.Text = HarborText.T("Updated {{time}} ({{range}}, refreshes every {{seconds}}s)", "time", HarborUi.LocalTime(result.ReceivedUtc), "range", HarborActivityView.RangeText(result.Range), "seconds", (int)HarborActivityView.RefreshInterval.TotalSeconds);
                Show(result.Metrics!);
                return;
            }

            _MessageText.Text = HarborText.Say(result.MessageWords);
            _Message.IsVisible = true;
            if (_Shown != null && String.Equals(_Shown.Range, result.Range, StringComparison.Ordinal))
            {
                _Updated.Text = HarborText.T("Showing the numbers from {{time}}", "time", HarborUi.LocalTime(_Shown.GeneratedUtc));
                return;
            }

            _Updated.Text = "No numbers yet";
            _Shown = null;
            _Empty.IsVisible = false;
            _Charts.IsVisible = false;
        }

        #endregion

        #region Private-Methods

        private void OnSessionChanged(object? sender, EventArgs e)
        {
            ShowFreeze();
        }

        private void ShowFreeze()
        {
            _Freeze.Show(HarborFreezeNotice.For(_Session.Window.LiveJobs(), _Session.Window.AllWorkHeld, _Session.Settings.DashboardUrl));
        }

        private void Show(HarborMetrics metrics)
        {
            _Shown = metrics;
            bool any = metrics.Employees.Count > 0;
            _Charts.IsVisible = any;
            _Empty.IsVisible = !any;
            // The Admiral words its reason in English; a fixed reason is in the catalog, an error is quoted as it comes.
            _Empty.Text = metrics.EmployeesWithheld != null ? HarborText.T(metrics.EmployeesWithheld)
                : (metrics.Slots.Peak > 0 || metrics.Tokens.TotalTokens > 0
                    ? "The Admiral does not send these numbers by employee. Update it to see them."
                    : "No job ran on this Harbor in this time range.");
            if (!any) return;

            BucketChartModel seats = HarborEmployeeCharts.Seats(metrics);
            SeatsChart.Model = seats;
            _SeatsLegend.Show(seats);
            BucketChartModel tokens = HarborEmployeeCharts.Tokens(metrics);
            TokensChart.Model = tokens;
            _TokensLegend.IsVisible = tokens.HasData;
            _TokensLegend.Show(tokens);
            ShowTable(metrics);
        }

        private void ShowTable(HarborMetrics metrics)
        {
            _Table.Children.Clear();
            Grid grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto,Auto,Auto,Auto,Auto,Auto,Auto"), RowSpacing = 6, ColumnSpacing = 18 };
            HarborActivityView.AddRow(grid, HarborEmployeeCharts.Columns.Append("First output trend").ToArray(), true);
            List<DateTime> starts = HarborChartMapper.BucketStarts(metrics);
            foreach (HarborEmployeeMetrics employee in metrics.Employees)
            {
                int row = HarborActivityView.AddRow(grid, HarborChartText.EmployeeCells(employee), false);
                SparklineModel model = HarborEmployeeCharts.LaunchTrend(employee);
                model.Name = HarborText.T("First output trend for {{runtime}}", "runtime", HarborChartText.EmployeeName(employee));
                Sparkline trend = new Sparkline { Model = model, BucketStartsUtc = starts, BucketMinutes = metrics.BucketMinutes, VerticalAlignment = VerticalAlignment.Center };
                Grid.SetRow(trend, row);
                Grid.SetColumn(trend, HarborEmployeeCharts.Columns.Count);
                grid.Children.Add(trend);
            }

            AutomationProperties.SetName(grid, "Seats, tokens and launch speed by employee");
            _Table.Children.Add(HarborUi.WideTable(grid));
            if (metrics.Tokens.EstimatedCount > 0)
                _Table.Children.Add(HarborUi.Note(HarborText.T("Some token counts are estimates: {{count}} of {{total}} records.", "count", HarborActivityView.Number(metrics.Tokens.EstimatedCount), "total", HarborActivityView.Number(metrics.Tokens.RecordCount))));
        }

        #endregion
    }
}
