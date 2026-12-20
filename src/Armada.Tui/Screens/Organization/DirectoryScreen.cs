namespace Armada.Tui.Screens.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Input;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Organization, Directory tab (<c>/organization?tab=directory</c>): find employees by words, duty, skill or tag, with how
    /// each one is reached and who outside the organization can reach it. A person changes that and adds employees that run
    /// somewhere else from here (<see cref="ExposureDialogs"/>, <see cref="RemoteEmployeeDialogs"/>). Words, skill and tag apply on Enter; a duty applies when chosen. Enter on a row opens the employee.
    /// <c>?text=</c>, <c>?duty=</c>, <c>?skill=</c> and <c>?tag=</c> fill the filters. Not thread-safe.
    /// </summary>
    public class DirectoryScreen : GridScreen<DirectoryEntry>
    {
        #region Public-Members

        /// <summary>
        /// Filters.
        /// </summary>
        public FilterStrip Filters { get; } = new FilterStrip();

        /// <summary>
        /// Words in the name, title, description or Agent Card.
        /// </summary>
        public InputField TextFilter { get; } = new InputField();

        /// <summary>
        /// Duty filter, or empty for any.
        /// </summary>
        public SelectField<string> DutyFilter { get; } = new SelectField<string>();

        /// <summary>
        /// Skill filter.
        /// </summary>
        public InputField SkillFilter { get; } = new InputField();

        /// <summary>
        /// Tag filter.
        /// </summary>
        public InputField TagFilter { get; } = new InputField();

        #endregion

        #region Private-Members

        private Dictionary<string, Employee> _Employees = new Dictionary<string, Employee>(StringComparer.Ordinal);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route.</param>
        /// <param name="context">Services.</param>
        public DirectoryScreen(RouteMatch route, TuiContext context)
            : base(route, context, "Directory", "Find an employee by what it does, and see how to reach it.", "directory", d => d.EmployeeId)
        {
            Header.AddButton("Add a remote employee", OnCreate, "n");
            Header.AddButton("Refresh", Refresh, "F5");
            AddFixed(Header, w => Header.HeightFor(w));
            if (route.Query.TryGetValue("text", out string? text)) TextFilter.Value = text;
            if (route.Query.TryGetValue("skill", out string? skill)) SkillFilter.Value = skill;
            if (route.Query.TryGetValue("tag", out string? tag)) TagFilter.Value = tag;
            TextFilter.Placeholder = "Name, title or words...";
            DutyFilter.ModalHost = context.Modals;
            DutyFilter.PickerTitle = "Duty";
            DutyFilter.Options = new List<SelectOption<string>> { new SelectOption<string>("", context.Loc.T("Any")) };
            DutyFilter.Options.AddRange(Enum.GetValues<DutyEnum>().Select(d => new SelectOption<string>(d.ToString(), DutyText.Name(d, context.Loc.T))));
            DutyFilter.SetValue(route.Query.TryGetValue("duty", out string? duty) && Enum.TryParse(duty, true, out DutyEnum parsed) ? parsed.ToString() : "");
            Filters.Add("Search", TextFilter, 24);
            Filters.Add("Duty", DutyFilter, 16);
            Filters.Add("Skill", SkillFilter, 16);
            Filters.Add("Tag", TagFilter, 14);
            Filters.Applied += (s, e) => Search();
            DutyFilter.ValueChanged += (s, e) => Search();
            AddFixed(Filters, w => Filters.HeightFor(w));
            Grid.AddColumn(new GridColumn<DirectoryEntry>("name", "Name", NameText) { Weight = 2, MinWidth = 12, Primary = true, Style = (d, t) => t.Link });
            Grid.AddColumn(new GridColumn<DirectoryEntry>("title", "Title", d => String.IsNullOrEmpty(d.Title) ? "-" : d.Title!) { Weight = 2, MinWidth = 10 });
            Grid.AddColumn(new GridColumn<DirectoryEntry>("duties", "Duties", d => d.Duties.Count == 0 ? "-" : DutyText.Names(d.Duties, Context.Loc.T)) { Weight = 2, MinWidth = 10 });
            Grid.AddColumn(new GridColumn<DirectoryEntry>("manager", "Manager", d => String.IsNullOrEmpty(d.ManagerName) ? "-" : d.ManagerName!) { Width = 14, DefaultVisible = false });
            Grid.AddColumn(new GridColumn<DirectoryEntry>("reach", "How to reach it", d => d.Reach?.Text ?? "-") { Weight = 4, MinWidth = 20, Style = (d, t) => t.Muted });
            Grid.AddColumn(new GridColumn<DirectoryEntry>("open", "Open to", OpenText) { Width = 9, Style = (d, t) => _Employees.TryGetValue(d.EmployeeId, out Employee? e) && e.Exposure != EmployeeExposureEnum.None ? t.Warning : t.Muted });
            Grid.AddColumn(new GridColumn<DirectoryEntry>("skills", "Skills", d => d.Skills.Count == 0 ? "-" : String.Join(", ", d.Skills)) { Weight = 2, MinWidth = 8 });
            Grid.EmptyText = "No employee matches.";
            Grid.MultiSelect = false;
            Grid.Loader = LoadAsync;
            BindPreferences(null, false, 25);
            AddFill(Grid);
            Scope.Focus(Grid);
            Grid.Reload();
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The request the filters make, without paging.
        /// </summary>
        /// <returns>Request.</returns>
        public DirectorySearchRequest Request()
        {
            DirectorySearchRequest request = new DirectorySearchRequest
            {
                Text = Blank(TextFilter.Value),
                Skill = Blank(SkillFilter.Value),
                Tag = Blank(TagFilter.Value)
            };
            if (!String.IsNullOrEmpty(DutyFilter.Value)) request.Duty = Enum.Parse<DutyEnum>(DutyFilter.Value);
            return request;
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc />
        protected override void OnActivate(DirectoryEntry row)
        {
            Context.Navigate("/employees/" + Uri.EscapeDataString(row.EmployeeId));
        }

        /// <inheritdoc />
        protected override IEnumerable<ActionMenuItem> RowMenu(DirectoryEntry row)
        {
            List<ActionMenuItem> items = new List<ActionMenuItem> { new ActionMenuItem("Open|verb", () => OnActivate(row), "Enter") };
            if (CanOpen(row)) items.Add(new ActionMenuItem("Who can reach it", () => ChangeReach(row), "o"));
            items.AddRange(base.RowMenu(row));
            return items;
        }

        /// <inheritdoc />
        protected override bool SupportsCreate()
        {
            return true;
        }

        /// <inheritdoc />
        protected override void OnCreate()
        {
            new RemoteEmployeeDialogs(Context).Add();
        }

        /// <inheritdoc />
        protected override IEnumerable<ArmadaCommand> ExtraCommands()
        {
            return new List<ArmadaCommand> { Command(ScreenKey + ".reach", "Who can reach it", () => { if (Grid.Current != null) ChangeReach(Grid.Current); }, () => Grid.Current != null && CanOpen(Grid.Current), "o") };
        }

        /// <inheritdoc />
        protected override string JsonTitle(DirectoryEntry row)
        {
            return Context.Loc.T("Employee") + ": " + row.Name;
        }

        #endregion

        #region Private-Methods

        // A new search starts at the first page, which is read again when the grid is on it already.
        private void Search()
        {
            if (Grid.PageNumber == 1) Grid.Reload();
            else Grid.GoToPage(1);
        }

        private void ChangeReach(DirectoryEntry row)
        {
            new ExposureDialogs(Context).Change(row.EmployeeId, Refresh);
        }

        private bool CanOpen(DirectoryEntry row)
        {
            return _Employees.TryGetValue(row.EmployeeId, out Employee? employee) && ExposureDialogs.CanChange(Context.Session, employee);
        }

        private string NameText(DirectoryEntry row)
        {
            bool remote = _Employees.TryGetValue(row.EmployeeId, out Employee? employee) && employee.RuntimeKind == EmployeeRuntimeKindEnum.Remote;
            return remote ? Context.Loc.T("{{name}} (remote)", LocalizationArgs.Of("name", row.Name)) : row.Name;
        }

        private string OpenText(DirectoryEntry row)
        {
            return _Employees.TryGetValue(row.EmployeeId, out Employee? employee) ? Context.Loc.T(ExposureText.Short(employee.Exposure)) : "-";
        }

        // A directory entry does not say who can reach the employee, so the employees are read beside it. The list stands without them.
        private async Task<Dictionary<string, Employee>> EmployeesAsync(CancellationToken token)
        {
            try
            {
                List<Employee> rows = await PeerDialogs.EmployeesAsync(Context.Client, token).ConfigureAwait(false);
                return rows.GroupBy(e => e.Id).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
            }
            catch (ArmadaApiException)
            {
                return new Dictionary<string, Employee>(StringComparer.Ordinal);
            }
        }

        private async Task<GridPage<DirectoryEntry>> LoadAsync(GridQuery query, CancellationToken token)
        {
            DirectorySearchRequest request = Request();
            request.CopyPagingFrom(query.Paging);
            Task<Dictionary<string, Employee>> employees = EmployeesAsync(token);
            EnumerationResult<DirectoryEntry>? page = await Context.Client.Directory.SearchAsync(request, token).ConfigureAwait(false);
            _Employees = await employees.ConfigureAwait(false);
            return page == null ? new GridPage<DirectoryEntry>() : new GridPage<DirectoryEntry>(page.Objects, page.TotalRecords);
        }

        private static string? Blank(string? value)
        {
            return String.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        #endregion
    }
}
