namespace Armada.Tui.Screens.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Widgets;

    /// <summary>
    /// One report or brief (<c>/reports/{id}</c>): its text, and its figures, each with a link to the records it was counted
    /// from. Not thread-safe; use on the UI thread.
    /// </summary>
    public class ReportScreen : EntityDetailScreen<Report>
    {
        #region Public-Members

        /// <inheritdoc />
        public override string EntityLabel
        {
            get { return "Report"; }
        }

        /// <summary>
        /// The text.
        /// </summary>
        public MarkdownView Body { get; } = new MarkdownView();

        /// <summary>
        /// The figures and where the report came from.
        /// </summary>
        public LinkDetailView Figures { get; } = new LinkDetailView();

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route.</param>
        /// <param name="context">Context.</param>
        public ReportScreen(RouteMatch route, TuiContext context)
            : base(route, context)
        {
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc />
        protected override Task<Report?> FetchAsync(CancellationToken token)
        {
            return Context.Client.Reports.GetAsync(EntityId, token);
        }

        /// <inheritdoc />
        protected override void BuildPanels()
        {
            Figures.CopyRequested += (s, v) => Context.Clipboard.Copy(v, "Value");
            AddPanel("report", "Report", Body);
            AddPanel("figures", "Figures and sources", Figures);
            if (Route.Query.TryGetValue("tab", out string? tab)) ShowPanel(tab);
        }

        /// <inheritdoc />
        protected override void BuildActions()
        {
            AddAction("figures", "Figures and sources", () => ShowPanel("figures"), () => Entity != null && ActivePanel != "figures", "f");
            AddAction("text", "Read the report", () => ShowPanel("report"), () => ActivePanel == "figures", "r");
            AddAction("needs", "Needs You", () => Context.Navigate("/inbox"), () => Entity?.Metrics.Any(m => m.Counted) == true, "n");
            AddAction("copy", "Copy", () => Context.Clipboard.Copy(Body.PlainText, "Text"), () => Entity != null, "c");
            AddJsonAction();
        }

        /// <inheritdoc />
        protected override string HeaderTitle(Report entity)
        {
            return entity.Title;
        }

        /// <inheritdoc />
        protected override IEnumerable<string> HeaderStatuses(Report entity)
        {
            return new[] { ReportText.Health(entity.Health) };
        }

        /// <inheritdoc />
        protected override void Populate(Report report)
        {
            Body.Markdown = ReportText.Markdown(Context.Loc, report);
            Figures.Reset();
            foreach (ReportMetric metric in report.Metrics)
            {
                string value = ReportText.Value(Context.Loc, metric) + (metric.Counted ? "" : " (" + T("as the writer gave it") + ")");
                Figures.Link(ReportText.Label(Context.Loc, metric), value, String.IsNullOrEmpty(metric.Source) ? null : () => Open(metric.Source));
            }

            if (report.Metrics.Count == 0) Figures.Row("Figures", T("None"), t => t.Muted);
            else if (report.Metrics.Any(m => !String.IsNullOrEmpty(m.Source))) Figures.Row("", T("Press Enter on a figure to see the records behind it."), t => t.Muted);
            Figures.Section("Where it comes from");
            Figures.Row("Kind", T(ReportText.Kind(report.Kind)));
            Figures.Row("How things are", T(ReportText.Health(report.Health)), t => ReportText.Status(report.Health).Length == 0 ? t.Text : StatusBadge.Style(ReportText.Status(report.Health), t));
            Figures.Link("Written by", report.EmployeeName ?? Context.Names.Employee(report.EmployeeId) ?? report.EmployeeId, () => Context.Navigate("/employees/" + Uri.EscapeDataString(report.EmployeeId)));
            Figures.Row("For", T(ReportText.Audience(report.Audience)));
            if (report.PeriodStartUtc.HasValue) Figures.Row("Covers the time since", EntityUi.Date(Context, report.PeriodStartUtc));
            Figures.Row("Filed", EntityUi.Date(Context, report.CreatedUtc));
            if (!String.IsNullOrEmpty(report.WakeId)) Figures.Link("Wake", report.WakeId, () => Context.Navigate(TabLinks.Wake(report.WakeId)));
            if (!String.IsNullOrEmpty(report.LineageId)) Figures.Link("Lineage", report.LineageId, () => Context.Navigate("/lineages/" + Uri.EscapeDataString(report.LineageId)));
            Figures.Row("ID", report.Id, t => t.Code);
        }

        #endregion

        #region Private-Methods

        // A writer may name any source; one that is an address opens, and anything else is shown.
        private void Open(string source)
        {
            if (source.StartsWith('/')) Context.Navigate(source);
            else Armada.Tui.Screens.Kit.ScreenOps.ShowText(Context, "Source", source);
        }

        #endregion
    }
}
