namespace Armada.Tui.Screens.Activity
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using Armada.Client;
    using Armada.Client.Localization;
    using Armada.Client.Models;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Input;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Screens.Operations;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Activity, Concurrency tab (route <c>/activity?source=concurrency</c>): how long missions waited and for what. Slot wait
    /// figures, the time waited by cause over the window with the missions that waited as a line over it, and the gates as a
    /// table. A window and a vessel narrow it. Not thread-safe.
    /// </summary>
    public class ConcurrencyScreen : StackScreen
    {
        #region Public-Members

        /// <summary>
        /// Window picker.
        /// </summary>
        public SelectField<string> WindowField { get; } = new SelectField<string>();

        /// <summary>
        /// Vessel picker.
        /// </summary>
        public SelectField<string> VesselField { get; } = new SelectField<string>();

        /// <summary>
        /// Slot wait figures, in one line.
        /// </summary>
        public TextBlock Figures { get; } = new TextBlock("", t => t.Accent) { Translate = false };

        /// <summary>
        /// Time waited by cause.
        /// </summary>
        public MultiSeriesChart Chart { get; } = new MultiSeriesChart();

        /// <summary>
        /// Time waited by gate.
        /// </summary>
        public ArmadaGrid<GateWaitTotal> Grid { get; } = new ArmadaGrid<GateWaitTotal>(g => g.Gate.ToString());

        /// <summary>
        /// Last answer, or null.
        /// </summary>
        public ConcurrencyMetrics? Metrics { get; private set; } = null;

        /// <inheritdoc />
        public override IReadOnlyList<KeyValuePair<string, string>> Hints
        {
            get { return new List<KeyValuePair<string, string>> { new KeyValuePair<string, string>("w", "Next window"), new KeyValuePair<string, string>("y", "Copy chart") }; }
        }

        #endregion

        #region Private-Members

        // Four causes in a fixed order, as on the dashboard; a gate that is in none of them belongs to the last one.
        private static readonly KeyValuePair<string, MissionWaitGateEnum[]>[] _Causes = new[]
        {
            new KeyValuePair<string, MissionWaitGateEnum[]>("Captain slot", new[] { MissionWaitGateEnum.CaptainSlot }),
            new KeyValuePair<string, MissionWaitGateEnum[]>("Vessel and voyage slots", new[] { MissionWaitGateEnum.VesselVoyageSlot, MissionWaitGateEnum.VoyageMissionSlot }),
            new KeyValuePair<string, MissionWaitGateEnum[]>("Other capacity", new[] { MissionWaitGateEnum.GlobalSlot, MissionWaitGateEnum.RuntimeSlot, MissionWaitGateEnum.EndpointSlot, MissionWaitGateEnum.BranchLock, MissionWaitGateEnum.Placement }),
            new KeyValuePair<string, MissionWaitGateEnum[]>("Dependencies and parents", Array.Empty<MissionWaitGateEnum>())
        };

        private static readonly KeyValuePair<string, int>[] _Windows = new[]
        {
            new KeyValuePair<string, int>("6 hours", 6), new KeyValuePair<string, int>("24 hours", 24), new KeyValuePair<string, int>("7 days", 168), new KeyValuePair<string, int>("30 days", 720)
        };

        private readonly ScreenHeader _Header = new ScreenHeader("Concurrency", "How long missions waited, and for what");
        private readonly FilterStrip _Controls = new FilterStrip();
        private readonly TextBlock _Note = new TextBlock("", t => t.Warning);
        private int _Generation = 0;
        private bool _Short = false;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route.</param>
        /// <param name="context">Context.</param>
        public ConcurrencyScreen(RouteMatch route, TuiContext context)
            : base(route, context)
        {
            AddFixed(_Header, w => _Header.HeightFor(w));
            WindowField.ModalHost = context.Modals;
            WindowField.PickerTitle = "Window";
            WindowField.Options = _Windows.Select(w => new SelectOption<string>(w.Value.ToString(CultureInfo.InvariantCulture), context.Loc.T(w.Key))).ToList();
            WindowField.SetValue("24");
            WindowField.ValueChanged += (s, e) => Load();
            VesselField.ModalHost = context.Modals;
            VesselField.PickerTitle = "Vessel";
            VesselField.Options = new List<SelectOption<string>> { new SelectOption<string>("", context.Loc.T("All vessels")) };
            VesselField.SetValue("");
            VesselField.ValueChanged += (s, e) => Load();
            _Controls.Add("Window", WindowField, 14);
            _Controls.Add("Vessel", VesselField, 28);
            AddFixed(_Controls, w => _Controls.HeightFor(w));
            _Note.Translate = false;
            AddFixed(_Note, w => _Note.Text.Length > 0 ? _Note.Lines(Math.Max(1, w)).Count : 0);
            AddFixed(Figures, w => Figures.Text.Length == 0 ? 0 : Figures.Lines(Math.Max(1, w)).Count);
            Chart.Title = "";
            Chart.LegendLines = 2;
            Chart.EmptyText = "No waits recorded in this window.";
            Chart.ValueFormatter = MissionWaitText.Duration;
            Chart.OverlayFormatter = v => context.Loc.FormatNumber((long)v);
            AddFixed(Chart, w => Chart.Series.Count == 0 ? 0 : _Short ? 7 : 9);
            Grid.MultiSelect = false;
            Grid.ShowPagingBar = false;
            Grid.PageSize = 100;
            Grid.EmptyText = "No waits recorded in this window.";
            Grid.AddColumn(new GridColumn<GateWaitTotal>("gate", "Gate", g => context.Loc.T(MissionWaitText.GateLabel(g.Gate))) { Pinned = true, Primary = true, MinWidth = 20, Sortable = true });
            Grid.AddColumn(new GridColumn<GateWaitTotal>("seconds", "Time waited", g => MissionWaitText.Duration(g.Seconds)) { MinWidth = 12, Sortable = true, SortValue = g => g.Seconds });
            Grid.AddColumn(new GridColumn<GateWaitTotal>("missions", "Missions", g => context.Loc.FormatNumber(g.Missions)) { MinWidth = 9, Sortable = true, SortValue = g => g.Missions });
            AddFill(Grid);
            Scope.Focus(Grid);
            Grid.SetLoading();
            ScreenOps.Quiet(context, () => ArmadaPaging.ReadWholeAsync(new ArmadaPageQuery(), context.Client.Vessels.ListAsync), vessels =>
            {
                if (vessels != null) VesselField.Options = VesselField.Options.Take(1).Concat(vessels.Objects.OrderBy(v => v.Name, StringComparer.CurrentCultureIgnoreCase).Select(v => new SelectOption<string>(v.Id, v.Name))).ToList();
            });
            Load();
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public override Action? RefreshAction()
        {
            return Load;
        }

        /// <inheritdoc />
        public override IEnumerable<ArmadaCommand> Commands()
        {
            return new List<ArmadaCommand>
            {
                new ArmadaCommand(ScreenKey + ".window", "Next window", CommandMenuEnum.Actions, NextWindow, "w"),
                new ArmadaCommand(ScreenKey + ".copy", "Copy chart", CommandMenuEnum.Actions, () => Context.Clipboard.Copy(Chart.ToTextTable(), "Chart"), "y")
            };
        }

        /// <summary>
        /// Read the waits of the window.
        /// </summary>
        public void Load()
        {
            int generation = ++_Generation;
            DateTime to = Context.Clock.UtcNow;
            DateTime from = to.AddHours(-Hours());
            string? vessel = String.IsNullOrEmpty(VesselField.Value) ? null : VesselField.Value;
            _ = System.Threading.Tasks.Task.Run(async () =>
            {
                ConcurrencyMetrics? metrics = null;
                string? problem = null;
                try
                {
                    metrics = await Context.Client.Concurrency.GetMetricsAsync(from, to, vessel).ConfigureAwait(false);
                }
                catch (ArmadaApiException ex)
                {
                    problem = ex.Message;
                }

                Context.Dispatcher.Post(() =>
                {
                    if (generation != _Generation) return;
                    if (problem != null) Grid.SetError(Context.Loc.T("Concurrency metrics unavailable: {{message}}", LocalizationArgs.Of("message", problem)));
                    else Accept(metrics ?? new ConcurrencyMetrics());
                });
            });
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc />
        protected override int MinimumFill
        {
            get { return _Short ? 2 : 4; }
        }

        /// <inheritdoc />
        protected override void BeforeRender(int width, int height)
        {
            // The tab names the page already; on a short screen that line goes to the chart.
            _Short = height < 26;
            _Header.Visible = !_Short;
        }

        #endregion

        #region Private-Methods

        private int Hours()
        {
            return Int32.TryParse(WindowField.Value, NumberStyles.None, CultureInfo.InvariantCulture, out int hours) ? hours : 24;
        }

        private void NextWindow()
        {
            int at = WindowField.Options.ToList().FindIndex(o => o.Value == WindowField.Value);
            WindowField.Choose(WindowField.Options[(at + 1) % WindowField.Options.Count]);
        }

        private void Accept(ConcurrencyMetrics metrics)
        {
            Metrics = metrics;
            SlotWaitStatistics waits = metrics.SlotWait;
            Figures.Text = Context.Loc.T("Slot wait: p50 {{p50}}, p95 {{p95}}, longest {{longest}}.", LocalizationArgs.Of("p50", Seconds(waits.P50Seconds), "p95", Seconds(waits.P95Seconds), "longest", Seconds(waits.MaxSeconds)))
                + " " + Context.Loc.T("Missions that waited") + ": " + Context.Loc.FormatNumber(waits.Missions);
            List<ConcurrencyMetricsBucket> buckets = metrics.Buckets;
            string pattern = Hours() <= 24 ? "t" : "m";
            bool waited = metrics.ByGate.Count > 0;
            List<ChartSeries> series = !waited ? new List<ChartSeries>() : _Causes.Select((cause, i) => new ChartSeries(cause.Key, buckets.Select(b => b.ByGate.Where(g => CauseOf(g.Gate) == i).Sum(g => g.Seconds)))).Where(s => s.Sum > 0).ToList();
            Chart.Overlay = waited ? new ChartSeries("Missions waiting", buckets.Select(b => (double)b.MissionsWaiting)) : null;
            Chart.SetData(buckets.Select(b => DateTime.SpecifyKind(b.StartUtc, DateTimeKind.Utc).ToLocalTime().ToString(pattern, Context.Loc.Culture)).ToList(), series);
            _Note.Text = metrics.Truncated ? Context.Loc.T("More than 50000 waits matched; totals are a lower bound. Narrow the window or pick a vessel.") : "";
            Grid.SetLocalRows(metrics.ByGate.OrderByDescending(g => g.Seconds));
        }

        private static string Seconds(double? seconds)
        {
            return seconds.HasValue ? MissionWaitText.Duration(seconds.Value) : "-";
        }

        private static int CauseOf(MissionWaitGateEnum gate)
        {
            int found = Array.FindIndex(_Causes, c => c.Value.Contains(gate));
            return found >= 0 ? found : _Causes.Length - 1;
        }

        #endregion
    }
}
