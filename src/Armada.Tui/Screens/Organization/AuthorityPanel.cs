namespace Armada.Tui.Screens.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.ChatSetup;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// The Authority panel of an employee: what it may do without asking, what it asks for, and each permission somebody gave
    /// it. Not thread-safe; use on the UI loop thread.
    /// </summary>
    public class AuthorityPanel
    {
        #region Public-Members

        /// <summary>
        /// The permissions, newest first.
        /// </summary>
        public ArmadaGrid<AuthorityItem> Grid { get; } = new ArmadaGrid<AuthorityItem>(i => i.Id);

        /// <summary>
        /// What they mean together.
        /// </summary>
        public LinkDetailView Meaning { get; } = new LinkDetailView();

        /// <summary>
        /// The forms.
        /// </summary>
        public AuthorityDialogs Dialogs { get; }

        #endregion

        #region Private-Members

        private readonly TuiContext _Context;
        private readonly Dictionary<string, string> _Names = new Dictionary<string, string>(StringComparer.Ordinal);
        private Employee? _Employee = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">Services.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
        public AuthorityPanel(TuiContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
            Dialogs = new AuthorityDialogs(context);
            Grid.Dispatcher = context.Dispatcher;
            Grid.ModalHost = context.Modals;
            Grid.MultiSelect = false;
            Grid.EmptyText = "No permission was given. It asks before anything else.";
            Grid.AddColumn(new GridColumn<AuthorityItem>("kind", "Permission", i => _Context.Loc.T(PermissionText.Name(i.Kind))) { Weight = 3, MinWidth = 16, Primary = true });
            Grid.AddColumn(new GridColumn<AuthorityItem>("scope", "Where", i => PermissionText.Scopes(_Context.Loc, i.Scopes, _Names)) { Weight = 3, MinWidth = 14 });
            Grid.AddColumn(new GridColumn<AuthorityItem>("state", "State", i => _Context.Loc.T(i.State.ToString())) { Width = 9 });
            Grid.AddColumn(new GridColumn<AuthorityItem>("expires", "Until", i => i.ExpiresUtc.HasValue ? _Context.Loc.FormatDateTime(i.ExpiresUtc.Value) : "-") { Width = 16 });
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Show an employee, or read it again.
        /// </summary>
        /// <param name="employee">Employee.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="employee"/> is null.</exception>
        public void Show(Employee employee)
        {
            bool first = _Employee == null;
            _Employee = employee ?? throw new ArgumentNullException(nameof(employee));
            string id = employee.Id;
            Grid.Loader = async (query, token) =>
            {
                EnumerationQuery paging = new EnumerationQuery();
                paging.CopyPagingFrom(query.Paging);
                EnumerationResult<AuthorityItem>? page = await _Context.Client.Authority.EnumerateAsync(id, paging, token).ConfigureAwait(false);
                return page == null ? new GridPage<AuthorityItem>() : new GridPage<AuthorityItem>(page.Objects, page.TotalRecords);
            };
            Grid.Reload();
            ScreenOps.Quiet(_Context, () => _Context.Client.Authority.PreviewAsync(id), preview =>
            {
                Meaning.Reset();
                if (preview != null) AuthorityPreviewText.Fill(_Context, Meaning, preview);
            });
            if (!first) return;
            ScreenOps.Quiet(_Context, () => EntityLookups.VesselsAsync(_Context.Client), rows => Know(rows.Select(v => new KeyValuePair<string, string>(v.Id, v.Name))));
            ScreenOps.Quiet(_Context, () => ChatDialogs.ScopeNamesAsync(_Context), Know);
            ScreenOps.Quiet(_Context, () => EntityLookups.FleetsAsync(_Context.Client), rows => Know(rows.Select(f => new KeyValuePair<string, string>(f.Id, f.Name))));
        }

        /// <summary>
        /// Give the employee a permission.
        /// </summary>
        /// <returns>The form, or null before the employee is known.</returns>
        public FormModal? Grant()
        {
            Employee? employee = _Employee;
            return employee == null ? null : Dialogs.Grant(employee.Id, employee.Name, granted: () => Show(employee));
        }

        /// <summary>
        /// Whether the selected permission can be taken back.
        /// </summary>
        /// <returns>True when it is in force.</returns>
        public bool CanRevoke()
        {
            return Grid.Current != null && Grid.Current.State == AuthorityItemStateEnum.Active;
        }

        /// <summary>
        /// Take the selected permission back.
        /// </summary>
        public void Revoke()
        {
            AuthorityItem? item = Grid.Current;
            Employee? employee = _Employee;
            if (item == null || employee == null || !CanRevoke()) return;
            string what = employee.Name + ": " + _Context.Loc.T(PermissionText.Name(item.Kind)) + ", " + PermissionText.Scopes(_Context.Loc, item.Scopes, _Names);
            Dialogs.Revoke(employee.Id, item.Id, what, () => Show(employee));
        }

        /// <summary>
        /// Open what the employee did.
        /// </summary>
        public void OpenActs()
        {
            if (_Employee != null) _Context.Navigate(TabLinks.AgentActs(_Employee.Id));
        }

        #endregion

        #region Private-Methods

        private void Know(IEnumerable<KeyValuePair<string, string>> names)
        {
            foreach (KeyValuePair<string, string> name in names) _Names[name.Key] = name.Value;
        }

        #endregion
    }
}
