namespace Armada.Tui.Screens.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Text;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Screens.Configuration;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Widgets;

    /// <summary>
    /// The revisions of a standing order: who changed it, why, and what each change was. Not thread-safe; use on the UI
    /// thread.
    /// </summary>
    public class StandingOrderRevisionsPanel
    {
        #region Public-Members

        /// <summary>
        /// Revisions, newest first.
        /// </summary>
        public ArmadaGrid<StandingOrderRevision> Grid { get; } = new ArmadaGrid<StandingOrderRevision>(r => r.Number.ToString(CultureInfo.InvariantCulture));

        #endregion

        #region Private-Members

        private readonly TuiContext _Context;
        private string? _OrderId = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">Services.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
        public StandingOrderRevisionsPanel(TuiContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
            Grid.Dispatcher = context.Dispatcher;
            Grid.ModalHost = context.Modals;
            Grid.MultiSelect = false;
            Grid.EmptyText = "No revisions found.";
            Grid.AddColumn(new GridColumn<StandingOrderRevision>("number", "Number", r => r.Number.ToString(CultureInfo.InvariantCulture)) { Width = 7 });
            Grid.AddColumn(new GridColumn<StandingOrderRevision>("change", "Change", r => T(r.Change)) { Width = 12 });
            Grid.AddColumn(new GridColumn<StandingOrderRevision>("author", "Changed by", Author) { Weight = 2, MinWidth = 14 });
            Grid.AddColumn(new GridColumn<StandingOrderRevision>("reason", "Reason", r => EntityUi.Dash(r.Reason)) { Weight = 3, MinWidth = 14, Primary = true });
            Grid.AddColumn(new GridColumn<StandingOrderRevision>("createdUtc", "Created", r => EntityUi.When(_Context, r.CreatedUtc)) { Width = 12 });
            Grid.Activated += (s, r) => Compare();
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Load the revisions of an order.
        /// </summary>
        /// <param name="orderId">Order id.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="orderId"/> is null.</exception>
        public void Show(string orderId)
        {
            _OrderId = orderId ?? throw new ArgumentNullException(nameof(orderId));
            Grid.Loader = async (query, token) =>
            {
                EnumerationQuery paging = new EnumerationQuery();
                paging.CopyPagingFrom(query.Paging);
                EnumerationResult<StandingOrderRevision>? page = await _Context.Client.StandingOrders.EnumerateRevisionsAsync(orderId, paging, token).ConfigureAwait(false);
                return page == null ? new GridPage<StandingOrderRevision>() : new GridPage<StandingOrderRevision>(page.Objects, page.TotalRecords);
            };
            Grid.Reload();
        }

        /// <summary>
        /// Show the revision under the cursor: what it changed, or the whole order for the first one.
        /// </summary>
        public void Compare()
        {
            StandingOrderRevision? revision = Grid.Current;
            string? id = _OrderId;
            if (revision == null || id == null) return;
            if (revision.Number <= 1)
            {
                Show(revision, null);
                return;
            }

            // The one before may be on the next page of the list.
            ScreenOps.Run(_Context, async () =>
            {
                List<StandingOrderRevision> all = await Armada.Client.ArmadaPaging.ReadAllAsync(new EnumerationQuery(), (q, ct) => _Context.Client.StandingOrders.EnumerateRevisionsAsync(id, q, ct)).ConfigureAwait(false);
                return all.FirstOrDefault(r => r.Number == revision.Number - 1);
            }, before => Show(revision, before), "Failed to load the revision.");
        }

        #endregion

        #region Private-Methods

        private void Show(StandingOrderRevision revision, StandingOrderRevision? before)
        {
            string title = EntityUi.T(_Context, "Revision {{number}}", "number", revision.Number);
            string head = T(revision.Change) + ", " + Author(revision) + ", " + EntityUi.Date(_Context, revision.CreatedUtc) + "\n"
                + T("Reason") + ": " + EntityUi.Dash(revision.Reason) + "\n\n";
            string after = Definition(revision.Definition);
            string first = before == null ? "" : Definition(before.Definition);
            if (before == null || String.Equals(first, after, StringComparison.Ordinal))
            {
                string text = head + (before == null ? after : T("What the order asks for did not change."));
                ScreenOps.ShowText(_Context, title, text);
                return;
            }

            DiffViewer viewer = new DiffViewer(head + ProfileFormSupport.LineDiff(EntityUi.T(_Context, "Revision {{number}}", "number", before.Number), first, title, after));
            ScreenOps.ShowViewer(_Context, title, viewer, viewer.PlainText, "Diff");
        }

        private string Definition(StandingOrderDefinition d)
        {
            StringBuilder text = new StringBuilder();
            Line(text, "Title", d.Title);
            Line(text, "Keeps an eye on", d.Objective);
            Line(text, "What good looks like", d.Healthy);
            Line(text, "What it may do about it", d.MayDo);
            Line(text, "When it comes to you", d.EscalateTo);
            if (d.Schedule == StandingOrderScheduleEnum.Cron) Line(text, "When it wakes", WakeText.Schedule(_Context.Loc, d, 0, 0));
            else
            {
                Line(text, "At most every", d.MinIntervalMinutes.HasValue ? WakeText.Length(_Context.Loc, d.MinIntervalMinutes.Value) : T("Your server's setting"));
                Line(text, "At least every", d.MaxIntervalMinutes.HasValue ? WakeText.Length(_Context.Loc, d.MaxIntervalMinutes.Value) : T("Your server's setting"));
            }

            Line(text, "What happens", T(d.Action == StandingOrderActionEnum.Dispatch ? "Sends work to a vessel" : "Wakes the employee, which decides what to do"));
            if (d.Action == StandingOrderActionEnum.Dispatch)
            {
                Line(text, "Vessel", d.VesselId);
                Line(text, "Pipeline", d.Pipeline);
                Line(text, "Who does the work", WorkerChoice.Of(null, d.WorkEmployeeId, d.WorkDuty).Text(T, _Context.Names.Employee));
                Line(text, "Instructions", d.Instructions);
            }

            Line(text, "After the server was down", T(d.CatchUp == WakeCatchUpEnum.RunOnce ? "Wakes once for what it missed" : "Waits for the next time"));
            return text.ToString().TrimEnd();
        }

        private void Line(StringBuilder text, string label, string? value)
        {
            if (!String.IsNullOrWhiteSpace(value)) text.Append(T(label)).Append(": ").Append(value.Trim()).Append('\n');
        }

        private string Author(StandingOrderRevision revision)
        {
            return _Context.Names.Employee(revision.EmployeeId) ?? _Context.Names.Person(revision.UserId) ?? "Armada";
        }

        private string T(string text)
        {
            return _Context.Loc.T(text);
        }

        #endregion
    }
}
