namespace Armada.Tui.Screens.Admin
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Client;
    using Armada.Client.Localization;
    using Armada.Client.Models;
    using Armada.Core.Models;
    using Armada.Tui.Modals;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Settings, Tenants tab (dashboard <c>admin/Tenants.tsx</c>). Global admins list every tenant (select, name, id,
    /// active, created, last updated) with name search, create (name and an optional admin password; a server-generated
    /// password is shown once), edit (name, active), delete and bulk delete
    /// with a typed "delete" confirmation, and View JSON. Other users see their own tenant read-only. Writes are
    /// blocked behind Armada.Proxy. Not thread-safe.
    /// </summary>
    public class TenantsScreen : GridScreen<TenantMetadata>
    {
        #region Public-Members

        /// <summary>
        /// Filters.
        /// </summary>
        public FilterStrip Filters { get; } = new FilterStrip();

        /// <summary>
        /// Name search.
        /// </summary>
        public InputField NameFilter { get; } = new InputField();

        /// <summary>
        /// All tenants loaded (before the search).
        /// </summary>
        public IReadOnlyList<TenantMetadata> Items
        {
            get { return _Items; }
        }

        #endregion

        #region Private-Members

        private readonly Button _DeleteSelected;
        private readonly Button _Create;
        private List<TenantMetadata> _Items = new List<TenantMetadata>();

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route.</param>
        /// <param name="context">Context.</param>
        public TenantsScreen(RouteMatch route, TuiContext context)
            : base(route, context, "Tenants", context.Session.IsGlobalAdmin ? "Manage tenants in the system. Each tenant is an isolated organizational unit." : "View your tenant information.", "tenants", t => t.Id)
        {
            _DeleteSelected = Header.AddButton("Delete Selected", OnDeleteSelected, "Del");
            _Create = Header.AddButton("+ Tenant", OnCreate, "n");
            Header.AddButton("Refresh", Refresh, "F5");
            AddFixed(Header, w => Header.HeightFor(w));
            NameFilter.Placeholder = "Search...";
            NameFilter.ValueChanged += (s, e) => Apply();
            Filters.Add("Name", NameFilter, 24);
            AddFixed(Filters, w => Filters.HeightFor(w));
            Grid.AddColumn(new GridColumn<TenantMetadata>("createdIso", "Created (UTC)", t => UserAdminOps.SortStamp(t.CreatedUtc)) { Width = 20, Sortable = true, DefaultVisible = false });
            Grid.AddColumn(new GridColumn<TenantMetadata>("name", "Name", t => t.Name) { Weight = 2, Sortable = true, SortKey = "name" });
            Grid.AddColumn(new GridColumn<TenantMetadata>("id", "ID", t => t.Id) { Width = 28, Style = (t, th) => th.Muted });
            Grid.AddColumn(new GridColumn<TenantMetadata>("active", "Active", t => UserAdminOps.YesNo(Context, t.Active)) { Width = 8, Sortable = true });
            Grid.AddColumn(new GridColumn<TenantMetadata>("created", "Created", t => ScreenOps.Relative(Context, t.CreatedUtc)) { Width = 12, Sortable = true, SortKey = "createdIso", Style = (t, th) => th.Muted });
            Grid.AddColumn(new GridColumn<TenantMetadata>("updated", "Last Updated", t => ScreenOps.Relative(Context, t.LastUpdateUtc)) { Width = 14, Style = (t, th) => th.Muted });
            Grid.EmptyText = "No tenants found.";
            BindPreferences("name", false, 25);
            AddFill(Grid);
            Scope.Focus(Grid);
            Banner = UserAdminOps.RemoteBanner(context, "Tenant");
            Load();
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// True when the user may create, edit, and delete tenants (global admin outside proxy mode).
        /// </summary>
        public bool CanWrite
        {
            get { return Context.Session.IsGlobalAdmin && UserAdminOps.RemoteInstance(Context) == null; }
        }

        /// <inheritdoc />
        public override void Refresh()
        {
            Load();
        }

        /// <summary>
        /// Load tenants (all for admins, the user's own tenant otherwise).
        /// </summary>
        public void Load()
        {
            if (!Context.Session.IsGlobalAdmin)
            {
                TenantMetadata? own = Context.Session.Identity?.Tenant;
                _Items = own != null ? new List<TenantMetadata> { own } : new List<TenantMetadata>();
                Apply();
                return;
            }

            Grid.SetLoading();
            ScreenOps.Run(Context, () => ArmadaPaging.ReadWholeAsync(new PagedQuery(), Context.Client.Tenants.ListAsync), r =>
            {
                _Items = r?.Objects ?? new List<TenantMetadata>();
                Apply();
            }, "Failed to load tenants.", ex => Grid.SetError(FailureText.Of(Context.Loc, "Failed to load tenants.", ex)));
        }

        /// <summary>
        /// Open the create (null) or edit form.
        /// </summary>
        /// <param name="editing">Tenant to edit, or null.</param>
        /// <returns>The modal, or null when not allowed.</returns>
        public FormModal? OpenForm(TenantMetadata? editing)
        {
            if (!CanWrite) return null;
            FormView form = new FormView();
            InputField name = form.AddField("Name", new InputField());
            name.Value = editing?.Name ?? "";
            name.Validator = v => String.IsNullOrWhiteSpace(v) ? "Name is required." : null;
            ToggleField active = new ToggleField(editing?.Active ?? true);
            if (editing != null) form.AddField("Active", active);
            InputField adminPassword = new InputField();
            adminPassword.Masked = true;
            adminPassword.Placeholder = "Leave blank to generate one";
            adminPassword.Validator = v => ValidateAdminPassword(v);
            if (editing == null) form.AddField("Admin Password (optional)", adminPassword);
            form.MarkClean();
            FormModal modal = new FormModal(editing != null ? "Edit Tenant" : "Create Tenant", form, Context, "Save");
            TenantCreateResult? created = null;
            modal.SubmitAsync = async () =>
            {
                if (editing != null)
                {
                    TenantMetadata body = new TenantMetadata(name.Value.Trim());
                    body.Active = active.Value;
                    await Context.Client.Tenants.UpdateAsync(editing.Id, body).ConfigureAwait(false);
                    return null;
                }

                string? error = ValidateAdminPassword(adminPassword.Value);
                if (error != null) return error;
                TenantCreateRequest request = new TenantCreateRequest(name.Value.Trim());
                request.Active = active.Value;
                if (adminPassword.Value.Length > 0) request.AdminPassword = adminPassword.Value;
                created = await Context.Client.Tenants.CreateAsync(request).ConfigureAwait(false);
                return null;
            };
            Context.Modals.Show(modal, result =>
            {
                adminPassword.Value = "";
                if (!(result is bool ok) || !ok) return;
                ScreenOps.Toast(Context, NotificationSeverityEnum.Success, editing != null ? "Tenant \"{{name}}\" saved." : "Tenant \"{{name}}\" created.", LocalizationArgs.Of("name", name.Value.Trim()));
                if (created != null && !String.IsNullOrEmpty(created.AdminPassword)) ShowGeneratedPassword(created.AdminEmail, created.AdminPassword!);
                created = null;
                Load();
            });
            return modal;
        }

        /// <summary>
        /// The server's rule for a supplied tenant admin password: blank (generate one) or at least
        /// <see cref="PasswordChangeRequest.MinimumLength"/> characters.
        /// </summary>
        /// <param name="password">Password.</param>
        /// <returns>English error, or null.</returns>
        public static string? ValidateAdminPassword(string? password)
        {
            if (String.IsNullOrEmpty(password)) return null;
            if (password.Length < PasswordChangeRequest.MinimumLength) return "Admin password must be at least 8 characters.";
            return null;
        }

        /// <summary>
        /// Show the server-generated tenant admin password once (y copies it). It is held only by the dialog, never
        /// stored on the screen or in preferences.
        /// </summary>
        /// <param name="email">Seeded admin email, or null.</param>
        /// <param name="password">Generated password.</param>
        /// <returns>The dialog.</returns>
        public ViewerModal ShowGeneratedPassword(string? email, string password)
        {
            if (String.IsNullOrEmpty(password)) throw new ArgumentNullException(nameof(password));
            string text = Context.Loc.T("Copy this password now. It is shown only once and cannot be retrieved later.") + "\n\n"
                + Context.Loc.T("Admin email") + ": " + (String.IsNullOrEmpty(email) ? "admin@armada" : email) + "\n"
                + password + "\n\n" + Context.Loc.T("Copy password") + ": y";
            return ScreenOps.ShowViewer(Context, "Tenant admin password (shown once)", new JsonOrTextViewer(text), password, "Password");
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc />
        protected override void BeforeRender(int width, int height)
        {
            _DeleteSelected.Visible = CanWrite && Grid.Marked.Count > 0;
            _DeleteSelected.Hint = "(" + Grid.Marked.Count + ")";
            _Create.Visible = CanWrite;
        }

        /// <inheritdoc />
        protected override void OnActivate(TenantMetadata row)
        {
            if (CanWrite) OpenForm(row);
            else ScreenOps.ShowJson(Context, JsonTitle(row), row);
        }

        /// <inheritdoc />
        protected override IEnumerable<ActionMenuItem> RowMenu(TenantMetadata row)
        {
            List<ActionMenuItem> items = new List<ActionMenuItem>();
            if (CanWrite) items.Add(new ActionMenuItem("Edit", () => OpenForm(row), "Enter"));
            items.Add(new ActionMenuItem("View JSON", () => ScreenOps.ShowJson(Context, JsonTitle(row), row), "j"));
            if (CanWrite)
            {
                ActionMenuItem delete = new ActionMenuItem("Delete", () => OnDeleteRow(row), "Del");
                delete.Destructive = true;
                items.Add(delete);
            }

            return items;
        }

        /// <inheritdoc />
        protected override string JsonTitle(TenantMetadata row)
        {
            return Context.Loc.T("Tenant") + ": " + row.Name;
        }

        /// <inheritdoc />
        protected override bool SupportsCreate()
        {
            return true;
        }

        /// <inheritdoc />
        protected override bool CanCreate()
        {
            return CanWrite;
        }

        /// <inheritdoc />
        protected override void OnCreate()
        {
            if (CanWrite) OpenForm(null);
        }

        /// <inheritdoc />
        protected override bool SupportsDelete()
        {
            return true;
        }

        /// <inheritdoc />
        protected override bool CanDeleteRows()
        {
            return CanWrite && base.CanDeleteRows();
        }

        /// <inheritdoc />
        protected override void OnDeleteRow(TenantMetadata row)
        {
            if (!CanWrite) return;
            string id = row.Id;
            string name = row.Name;
            Context.Confirm("Delete Tenant", Context.Loc.T("Delete tenant \"{{name}}\"? This is destructive and cannot be undone.", LocalizationArgs.Of("name", name)), () =>
            {
                DeleteProgress.RunVoid(Context, "Deleting tenant", ct => Context.Client.Tenants.DeleteAsync(id, ct), () =>
                {
                    ScreenOps.Toast(Context, NotificationSeverityEnum.Warning, "Tenant \"{{name}}\" deleted.", LocalizationArgs.Of("name", name));
                    Load();
                }, "Delete failed.");
            }, "Delete", "delete");
        }

        /// <inheritdoc />
        protected override void OnDeleteSelected()
        {
            if (!CanWrite) return;
            List<string> ids = Grid.Marked.ToList();
            if (ids.Count == 0) return;
            Context.Confirm("Delete Selected Tenants", Context.Loc.T("Delete {{count}} tenant(s)? This cannot be undone.", LocalizationArgs.Of("count", ids.Count)), () =>
            {
                Grid.ClearMarks();
                UserAdminOps.BulkDelete(Context, ids, id => Context.Client.Tenants.DeleteAsync(id), "tenants", Load, "{count, plural, one {Deleting # tenant} other {Deleting # tenants}}");
            }, "Delete", "delete");
        }

        #endregion

        #region Private-Methods

        private void Apply()
        {
            string search = NameFilter.Value.Trim();
            Grid.EmptyText = _Items.Count == 0 ? "No tenants found." : "No tenants match filters.";
            Grid.SetLocalRows(_Items.Where(t => search.Length == 0 || (t.Name ?? "").Contains(search, StringComparison.OrdinalIgnoreCase)));
        }

        #endregion
    }
}
