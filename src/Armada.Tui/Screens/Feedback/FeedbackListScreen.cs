namespace Armada.Tui.Screens.Feedback
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Models;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Widgets;

    /// <summary>
    /// What the sections of Feedback share: the filters by state, employee and lineage (also from the address), the live
    /// refresh, and opening a row on its page. UI-thread only.
    /// </summary>
    /// <typeparam name="T">Row type.</typeparam>
    public abstract class FeedbackListScreen<T> : GridScreen<T> where T : class
    {
        #region Public-Members

        /// <summary>
        /// Filters above the grid.
        /// </summary>
        public FilterStrip Filters { get; } = new FilterStrip();

        /// <summary>
        /// State filter.
        /// </summary>
        public SelectField<string> StateFilter { get; } = new SelectField<string>();

        /// <summary>
        /// Employee filter: a name or an id.
        /// </summary>
        public InputField EmployeeFilter { get; } = new InputField();

        /// <summary>
        /// Lineage filter.
        /// </summary>
        public InputField LineageFilter { get; } = new InputField();

        #endregion

        #region Private-Members

        private readonly string _LiveEvent;
        private IDisposable? _Changes = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Matched route.</param>
        /// <param name="context">TUI context.</param>
        /// <param name="title">Title.</param>
        /// <param name="description">One sentence under the title.</param>
        /// <param name="key">Key the preferences are stored under.</param>
        /// <param name="id">Id of a row.</param>
        /// <param name="liveEvent">WebSocket event after which the list is read again.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        protected FeedbackListScreen(RouteMatch route, TuiContext context, string title, string description, string key, Func<T, string> id, string liveEvent)
            : base(route, context, title, description, key, id)
        {
            _LiveEvent = liveEvent ?? throw new ArgumentNullException(nameof(liveEvent));
            Header.AddButton("Refresh", Refresh, "F5");
            AddFixed(Header, w => Header.HeightFor(w));
            if (route.Query.TryGetValue("employee", out string? employee)) EmployeeFilter.Value = employee;
            if (route.Query.TryGetValue("lineage", out string? lineage)) LineageFilter.Value = lineage;
            EmployeeFilter.Placeholder = "Name or ID";
            LineageFilter.Placeholder = "lin_...";
            Filters.Applied += (s, e) => Search();
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public override void OnActivated()
        {
            base.OnActivated();
            _Changes = Context.Events.SubscribeCoalesced(_LiveEvent, Refresh);
        }

        /// <inheritdoc />
        public override void OnDeactivated()
        {
            _Changes?.Dispose();
            _Changes = null;
            base.OnDeactivated();
        }

        #endregion

        #region Protected-Methods

        /// <summary>
        /// Address of a row's page.
        /// </summary>
        /// <param name="row">Row.</param>
        /// <returns>Address.</returns>
        protected abstract string PathOf(T row);

        /// <summary>
        /// Lineage of a row, or null.
        /// </summary>
        /// <param name="row">Row.</param>
        /// <returns>Lineage id or null.</returns>
        protected abstract string? LineageOf(T row);

        /// <inheritdoc />
        protected override void OnActivate(T row)
        {
            Context.Navigate(PathOf(row));
        }

        /// <inheritdoc />
        protected override IEnumerable<ActionMenuItem> RowMenu(T row)
        {
            List<ActionMenuItem> items = new List<ActionMenuItem> { new ActionMenuItem("Open|verb", () => OnActivate(row), "Enter") };
            string? lineage = LineageOf(row);
            if (!String.IsNullOrEmpty(lineage)) items.Add(new ActionMenuItem("Open Lineage", () => Context.Navigate("/lineages/" + Uri.EscapeDataString(lineage))));
            items.AddRange(base.RowMenu(row));
            return items;
        }

        /// <summary>
        /// Fill a filter with every choice and with All in front.
        /// </summary>
        /// <param name="field">Field.</param>
        /// <param name="title">Title of its picker.</param>
        /// <param name="options">Choices.</param>
        /// <param name="chosen">Value chosen at the start.</param>
        protected void Fill(SelectField<string> field, string title, IEnumerable<SelectOption<string>> options, string chosen = "")
        {
            field.ModalHost = Context.Modals;
            field.PickerTitle = title;
            field.Options = new List<SelectOption<string>> { new SelectOption<string>("", Context.Loc.T("All")) }.Concat(options).ToList();
            field.SetValue(chosen);
            field.ValueChanged += (s, e) => Search();
        }

        /// <summary>
        /// Add the employee and lineage filters, and start the grid. Called last by the screen's constructor.
        /// </summary>
        /// <param name="emptyText">What an empty list says.</param>
        protected void Start(string emptyText)
        {
            Filters.Add("Employee", EmployeeFilter, 14);
            Filters.Add("Lineage", LineageFilter, 14);
            AddFixed(Filters, w => Filters.HeightFor(w));
            Grid.EmptyText = emptyText;
            Grid.MultiSelect = false;
            BindPreferences(null, false, 25);
            AddFill(Grid);
            Scope.Focus(Grid);
            Grid.Reload();
        }

        /// <summary>
        /// Employee to ask for, from the filter.
        /// </summary>
        /// <returns>Employee id or null.</returns>
        protected string? Employee()
        {
            return Context.Names.EmployeeId(EmployeeFilter.Value);
        }

        /// <summary>
        /// Lineage to ask for, from the filter.
        /// </summary>
        /// <returns>Lineage id or null.</returns>
        protected string? Lineage()
        {
            return String.IsNullOrWhiteSpace(LineageFilter.Value) ? null : LineageFilter.Value.Trim();
        }

        /// <summary>
        /// A page of rows for the grid.
        /// </summary>
        /// <param name="page">Page, or null.</param>
        /// <returns>Grid page.</returns>
        protected static GridPage<T> PageOf(EnumerationResult<T>? page)
        {
            return page == null ? new GridPage<T>() : new GridPage<T>(page.Objects, page.TotalRecords);
        }

        #endregion

        #region Private-Methods

        private void Search()
        {
            if (Grid.PageNumber == 1) Grid.Reload();
            else Grid.GoToPage(1);
        }

        #endregion
    }
}
