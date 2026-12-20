namespace Armada.Tui.Screens.Configuration
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Models;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Input;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Screens.Organization;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Organization, Employees tab (dashboard <c>Employees.tsx</c>): the employees grid (name, ID, description, prompt
    /// template, visibility, built-in, active, created; every column but ID and visibility sortable, default name
    /// ascending), name/description/template filters, row actions (View Detail, Edit, Duplicate, Edit Backing Prompt,
    /// View JSON, Copy ID, Retire, Bring back), and the create/edit form. Editing follows the scoping rules; built-in employees
    /// cannot be deleted. The server only pages, so the screen reads every employee and filters and sorts locally.
    /// </summary>
    public class EmployeesScreen : EntityListScreen<Employee>
    {
        #region Public-Members

        /// <inheritdoc />
        public override string EntityLabel
        {
            get { return "Employee"; }
        }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route.</param>
        /// <param name="context">Context.</param>
        public EmployeesScreen(RouteMatch route, TuiContext context)
            : base(route, context)
        {
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Retire an employee as the org tree does: ask who takes its reports, show what stops, and then confirm.
        /// </summary>
        /// <param name="row">Employee.</param>
        public override void RequestDelete(Employee row)
        {
            ArgumentNullException.ThrowIfNull(row);
            if (CanDelete(row)) new OrgTreeDialogs(Context).Retire(row, Reload);
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc />
        protected override string IdOf(Employee row)
        {
            return row.Id;
        }

        /// <inheritdoc />
        protected override string NameOf(Employee row)
        {
            return row.Name;
        }

        /// <inheritdoc />
        protected override string? DetailPath(Employee row)
        {
            return "/employees/" + Uri.EscapeDataString(row.Id);
        }

        /// <inheritdoc />
        protected override bool HasCreate
        {
            get { return true; }
        }

        /// <inheritdoc />
        protected override bool HasEdit
        {
            get { return true; }
        }

        /// <inheritdoc />
        protected override bool HasDelete
        {
            get { return true; }
        }

        /// <inheritdoc />
        protected override bool CanCreate
        {
            get { return Context.Session.IsSignedIn; }
        }

        /// <inheritdoc />
        protected override string CreateLabel
        {
            get { return "Create Employee"; }
        }

        /// <inheritdoc />
        protected override bool CanEdit(Employee row)
        {
            return row.Status != EmployeeStatusEnum.Retired && ScopeRules.CanEdit(Context.Session, row.Scope, row.TenantId, row.UserId);
        }

        /// <inheritdoc />
        protected override bool CanDelete(Employee row)
        {
            return !row.IsBuiltIn && CanEdit(row);
        }

        /// <inheritdoc />
        protected override void BuildColumns(ArmadaGrid<Employee> grid)
        {
            // Each retirement has its own preview, so rows are not marked for a joint one.
            grid.MultiSelect = false;
            grid.AddColumn(new GridColumn<Employee>("name", "Name", p => p.Name) { Weight = 2, MinWidth = 12, Sortable = true, Pinned = true });
            grid.AddColumn(new GridColumn<Employee>("title", "Title", p => EntityUi.Dash(p.Title)) { MinWidth = 10, ContentMaxWidth = 28, Sortable = true });
            grid.AddColumn(new GridColumn<Employee>("status", "Status", p => StatusBadge.Label(p.Status.ToString(), T(p.Status.ToString()))) { Width = 11, Sortable = true, Style = (p, t) => StatusBadge.Style(p.Status.ToString(), t) });
            grid.AddColumn(new GridColumn<Employee>("duties", "Duties", p => EntityUi.Dash(DutyText.Names(p.Duties, T))) { MinWidth = 8, ContentMaxWidth = 24, FitValue = (p, width) => EntityUi.Dash(DutyText.Fit(p.Duties, width, T)) });
            grid.AddColumn(new GridColumn<Employee>("manager", "Manager", p => EntityUi.Dash(Context.Names.Employee(p.ParentEmployeeId))) { MinWidth = 10, ContentMaxWidth = 24 });
            grid.AddColumn(new GridColumn<Employee>("description", "Description", p => EntityUi.Dash(p.Description)) { Weight = 4, MinWidth = 16, Sortable = true });
            grid.AddColumn(new GridColumn<Employee>("promptTemplateName", "Prompt Template", p => p.PromptTemplateName) { Weight = 2, MinWidth = 16, Sortable = true });
            grid.AddColumn(new GridColumn<Employee>("visibility", "Visibility", p => T(ScopeRules.Label(p.Scope))) { Width = 12 });
            grid.AddColumn(new GridColumn<Employee>("isBuiltIn", "Built-in", p => p.IsBuiltIn ? "+ " + T("Built-in") : "-") { Width = 10, Sortable = true });
            grid.AddColumn(new GridColumn<Employee>("createdUtc", "Created", p => EntityUi.When(Context, p.CreatedUtc)) { Width = 12, Sortable = true });
            grid.AddColumn(new GridColumn<Employee>("id", "ID", p => p.Id) { Width = 26 });
            grid.EmptyText = "No employees match the current filters.";
        }

        /// <inheritdoc />
        protected override void BuildFilters(FilterBar filters)
        {
            filters.AddSearch("name", "Filter by name...", 24);
            filters.AddSearch("description", "Filter by description...", 26);
            filters.AddSearch("template", "Filter by prompt template...", 28);
        }

        /// <inheritdoc />
        protected override async Task<GridPage<Employee>> FetchPageAsync(GridQuery query, CancellationToken token)
        {
            List<Employee> all = await ArmadaPaging.ReadAllAsync(new EmployeeEnumerateRequest(), (q, ct) => Context.Client.Employees.EnumerateAsync(q, ct), 20, token).ConfigureAwait(false);
            List<Employee> filtered = all.Where(p => Matches(Filter("name"), p.Name)
                && Matches(Filter("description"), p.Description)
                && Matches(Filter("template"), p.PromptTemplateName))
                .OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
            return Slice(filtered, query);
        }

        /// <inheritdoc />
        protected override IComparable? SortValue(Employee row, string sortKey)
        {
            switch (sortKey)
            {
                case "name": return row.Name.ToLowerInvariant();
                case "title": return (row.Title ?? "").ToLowerInvariant();
                case "description": return (row.Description ?? "").ToLowerInvariant();
                case "promptTemplateName": return row.PromptTemplateName.ToLowerInvariant();
                case "isBuiltIn": return row.IsBuiltIn ? 1 : 0;
                case "status": return row.Status.ToString();
                case "createdUtc": return row.CreatedUtc;
                default: return null;
            }
        }

        /// <inheritdoc />
        protected override List<ActionMenuItem> RowActions(Employee row)
        {
            List<ActionMenuItem> items = new List<ActionMenuItem>();
            items.Add(new ActionMenuItem("View Detail", () => Open(row), "Enter"));
            if (CanEdit(row)) items.Add(new ActionMenuItem("Edit", () => OpenEdit(row), "e"));
            items.Add(new ActionMenuItem("Duplicate|verb", () => EmployeeForms.Duplicate(Context, row)));
            items.Add(new ActionMenuItem("Edit Backing Prompt", () => Context.Navigate("/prompt-templates/" + Uri.EscapeDataString(row.PromptTemplateName))));
            items.Add(new ActionMenuItem("View JSON", () => EntityUi.ShowJson(Context, T("Employee") + ": " + row.Name, row), "j"));
            items.Add(new ActionMenuItem("Copy ID", () => Context.Clipboard.Copy(row.Id, "ID"), "y"));
            if (CanDelete(row))
            {
                ActionMenuItem delete = new ActionMenuItem("Retire", () => RequestDelete(row), "Del");
                delete.Destructive = true;
                items.Add(delete);
            }

            if (OrgTreeDialogs.CanRestore(Context.Session, row)) items.Add(new ActionMenuItem("Bring back", () => Restore(row), "u"));
            return items;
        }

        /// <inheritdoc />
        protected override IEnumerable<ArmadaCommand> ExtraCommands()
        {
            return new List<ArmadaCommand>
            {
                Cmd(CommandPrefix + ".restore", "Bring back", () => { if (Grid.Current != null) Restore(Grid.Current); }, () => Grid.Current != null && OrgTreeDialogs.CanRestore(Context.Session, Grid.Current), "u")
            };
        }

        /// <inheritdoc />
        protected override void OpenCreate()
        {
            EmployeeForms.OpenListForm(Context, null, Reload);
        }

        /// <inheritdoc />
        protected override void OpenEdit(Employee row)
        {
            if (!CanEdit(row)) return;
            EmployeeForms.OpenListForm(Context, row, Reload);
        }

        /// <inheritdoc />
        protected override string DeleteLabel
        {
            get { return "Retire"; }
        }

        #endregion

        #region Private-Methods

        private void Restore(Employee row)
        {
            if (OrgTreeDialogs.CanRestore(Context.Session, row)) new OrgTreeDialogs(Context).Restore(row, Reload);
        }

        #endregion
    }
}
