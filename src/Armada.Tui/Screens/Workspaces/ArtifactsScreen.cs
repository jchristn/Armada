namespace Armada.Tui.Screens.Workspaces
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Tui.Input;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Screens.Organization;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Artifacts (<c>/artifacts</c>, with <c>?mission=</c> and <c>?employee=</c>): the files work was given and handed in, newest
    /// first. Not thread-safe.
    /// </summary>
    public class ArtifactsScreen : GridScreen<Artifact>
    {
        #region Public-Members

        /// <summary>
        /// Filters.
        /// </summary>
        public FilterStrip Filters { get; } = new FilterStrip();

        /// <summary>
        /// Employee filter, empty for everyone.
        /// </summary>
        public SelectField<string> EmployeeFilter { get; } = new SelectField<string>();

        /// <summary>
        /// Mission the list is limited to, or null.
        /// </summary>
        public string? MissionId { get; }

        /// <summary>
        /// Lineage the list is limited to, or null.
        /// </summary>
        public string? LineageId { get; }

        /// <summary>
        /// Conversation the list is limited to, or null.
        /// </summary>
        public string? ConversationId { get; }

        #endregion

        #region Private-Members

        private readonly ArtifactDialogs _Dialogs;
        private IDisposable? _Changes = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route.</param>
        /// <param name="context">Services.</param>
        public ArtifactsScreen(RouteMatch route, TuiContext context)
            : base(route, context, "Artifacts", "Files that work was given or handed in.", "artifacts", a => a.Id)
        {
            _Dialogs = new ArtifactDialogs(context);
            route.Query.TryGetValue("mission", out string? mission);
            route.Query.TryGetValue("employee", out string? employee);
            MissionId = String.IsNullOrEmpty(mission) ? null : mission;
            LineageId = route.Query.TryGetValue("lineage", out string? lineage) && !String.IsNullOrEmpty(lineage) ? lineage : null;
            ConversationId = route.Query.TryGetValue("conversation", out string? conversation) && !String.IsNullOrEmpty(conversation) ? conversation : null;
            if (MissionId != null)
            {
                Header.Subtitle = "What one mission was given or handed in.";
                Header.AddButton("Open Mission", () => Context.Navigate("/missions/" + Uri.EscapeDataString(MissionId)), "m");
            }
            else if (LineageId != null)
            {
                Header.Subtitle = "What one lineage of work handed in.";
            }
            else if (ConversationId != null)
            {
                Header.Subtitle = "What one conversation was given or handed in.";
            }

            if (IsScoped()) Header.AddButton("All Artifacts", () => Context.Navigate(TabLinks.ArtifactsPath), "a");

            Header.AddButton("Refresh", Refresh, "F5");
            AddFixed(Header, w => Header.HeightFor(w));
            EmployeeFilter.ModalHost = context.Modals;
            EmployeeFilter.PickerTitle = "Made by";
            EmployeeFilter.Options = new List<SelectOption<string>> { new SelectOption<string>("", context.Loc.T("Anyone")) };
            if (!String.IsNullOrEmpty(employee)) EmployeeFilter.Options.Add(new SelectOption<string>(employee, context.Names.Employee(employee) ?? employee));
            EmployeeFilter.SetValue(employee ?? "");
            EmployeeFilter.ValueChanged += (s, e) =>
            {
                if (Grid.PageNumber == 1) Grid.Reload();
                else Grid.GoToPage(1);
            };
            Filters.Add("Made by", EmployeeFilter, 24);
            if (!IsScoped()) AddFixed(Filters, w => Filters.HeightFor(w));
            Grid.AddColumn(new GridColumn<Artifact>("name", "Name", a => ArtifactWords.Printable(a.Name)) { Weight = 4, MinWidth = 18, Primary = true, Style = (a, t) => t.Link });
            Grid.AddColumn(new GridColumn<Artifact>("from", "Made by", a => Context.Names.Employee(a.EmployeeId) ?? Context.Loc.T(ArtifactWords.Origin(a.Origin))) { Weight = 2, MinWidth = 12 });
            Grid.AddColumn(new GridColumn<Artifact>("size", "Size", a => EntityUi.Bytes(a.SizeBytes)) { Width = 9 });
            Grid.AddColumn(new GridColumn<Artifact>("created", "Created", a => ScreenOps.Relative(Context, a.CreatedUtc)) { Width = 10, Style = (a, t) => t.Muted });
            Grid.AddColumn(new GridColumn<Artifact>("kept", "Kept until", a => a.ExpiresUtc.HasValue ? Context.Loc.FormatDateTime(a.ExpiresUtc.Value) : Context.Loc.T("Deleted by hand")) { Width = 19, Style = (a, t) => t.Muted });
            Grid.AddColumn(new GridColumn<Artifact>("type", "Type", a => a.MediaType) { Weight = 1, MinWidth = 12, DefaultVisible = false });
            Grid.EmptyText = MissionId != null ? "This mission was given no file and handed none in yet." : IsScoped() ? "No file was handed in here yet." : "No artifact yet. Work without a repository hands in its answer here, and any mission can store a file.";
            Grid.MultiSelect = false;
            Grid.Loader = LoadAsync;
            BindPreferences(null, false, 25);
            AddFill(Grid);
            Scope.Focus(Grid);
            Grid.Reload();
            ScreenOps.Quiet(context, () => EntityLookups.EmployeesAsync(context.Client), everyone =>
            {
                List<SelectOption<string>> options = new List<SelectOption<string>> { EmployeeFilter.Options[0] };
                options.AddRange(everyone.OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase).Select(e => new SelectOption<string>(e.Id, e.Name, EmployeeLabel.JobTitle(e.Name, e.Title) ?? "")));
                SelectOption<string>? chosen = EmployeeFilter.Selected;
                if (chosen != null && options.All(o => o.Value != chosen.Value)) options.Add(chosen);
                EmployeeFilter.Options = options;
            });
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public override void OnActivated()
        {
            base.OnActivated();
            _Changes = Context.Events.SubscribeCoalesced(Artifact.CreatedEventType, Refresh);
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

        /// <inheritdoc />
        protected override void OnActivate(Artifact row)
        {
            Context.Navigate(TabLinks.Artifact(row.Id));
        }

        /// <inheritdoc />
        protected override IEnumerable<ActionMenuItem> RowMenu(Artifact row)
        {
            List<ActionMenuItem> items = new List<ActionMenuItem>
            {
                new ActionMenuItem("View Detail", () => OnActivate(row), "Enter"),
                new ActionMenuItem("Save to a file", () => _Dialogs.Save(row), "d")
            };
            if (_Dialogs.CanDelete(row)) items.Add(new ActionMenuItem("Delete", () => OnDeleteRow(row), "Del") { Destructive = true });
            items.AddRange(base.RowMenu(row));
            return items;
        }

        /// <inheritdoc />
        protected override string JsonTitle(Artifact row)
        {
            return Context.Loc.T("Artifact") + ": " + row.Name;
        }

        /// <inheritdoc />
        protected override bool SupportsDelete()
        {
            return true;
        }

        /// <inheritdoc />
        protected override bool CanDeleteRows()
        {
            return Grid.Current != null && _Dialogs.CanDelete(Grid.Current);
        }

        /// <inheritdoc />
        protected override void OnDeleteRow(Artifact row)
        {
            _Dialogs.Delete(row, Refresh);
        }

        /// <inheritdoc />
        protected override IEnumerable<ArmadaCommand> ExtraCommands()
        {
            List<ArmadaCommand> commands = new List<ArmadaCommand> { Command(ScreenKey + ".save", "Save to a file", () => { if (Grid.Current != null) _Dialogs.Save(Grid.Current); }, () => Grid.Current != null, "d") };
            if (MissionId != null) commands.Add(Command(ScreenKey + ".mission", "Open Mission", () => Context.Navigate("/missions/" + Uri.EscapeDataString(MissionId)), () => true, "m"));
            if (IsScoped())
            {
                commands.Add(Command(ScreenKey + ".all", "All Artifacts", () => Context.Navigate(TabLinks.ArtifactsPath), () => true, "a"));
            }

            return commands;
        }

        #endregion

        #region Private-Methods

        private bool IsScoped()
        {
            return MissionId != null || LineageId != null || ConversationId != null;
        }

        private async Task<GridPage<Artifact>> LoadAsync(GridQuery query, CancellationToken token)
        {
            EnumerationQuery request = new EnumerationQuery { MissionId = MissionId, LineageId = LineageId, ConversationId = ConversationId, Employee = String.IsNullOrEmpty(EmployeeFilter.Value) ? null : EmployeeFilter.Value };
            request.CopyPagingFrom(query.Paging);
            EnumerationResult<Artifact>? page = await Context.Client.Artifacts.EnumerateAsync(request, token).ConfigureAwait(false);
            return page == null ? new GridPage<Artifact>() : new GridPage<Artifact>(page.Objects, page.TotalRecords);
        }

        #endregion
    }
}
