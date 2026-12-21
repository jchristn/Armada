namespace Armada.Tui.Screens.Admin
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Input;
    using Armada.Tui.Modals;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Screens.Publishing;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Settings, Vault tab (<c>/server?tab=security&amp;part=vault</c>): the secrets the Admiral keeps, by name and kind, with who wrote each. An
    /// administrator can see a value after a reason, store, replace and delete (<see cref="SecretDialogs"/>). Not thread-safe.
    /// </summary>
    public class VaultScreen : GridScreen<Secret>
    {
        #region Public-Members

        /// <summary>
        /// Acts on a secret.
        /// </summary>
        public SecretDialogs Secrets { get; }

        /// <summary>
        /// Giving a secret to an employee. Never null.
        /// </summary>
        public SecretGrantDialogs Grants { get; }

        /// <summary>
        /// Whether the person administers the tenant.
        /// </summary>
        public bool Administrator
        {
            get { return Context.Session.IsTenantAdmin || Context.Session.IsGlobalAdmin; }
        }

        #endregion

        #region Private-Members

        private Dictionary<string, string> _Names = new Dictionary<string, string>(StringComparer.Ordinal);
        private Dictionary<string, string> _Hosts = new Dictionary<string, string>(StringComparer.Ordinal);
        private List<SecretGrant> _Grants = new List<SecretGrant>();
        private string? _Asked;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route.</param>
        /// <param name="context">Services.</param>
        public VaultScreen(RouteMatch route, TuiContext context)
            : base(route, context, "Vault", "Names only. The list never shows a value.", "vault", s => s.Id)
        {
            Secrets = new SecretDialogs(context);
            Grants = new SecretGrantDialogs(context);
            route.Query.TryGetValue("secret", out _Asked);
            if (Administrator)
            {
                Header.AddButton("Store a secret", OnCreate, "n");
                Header.AddButton("Reveals", () => ShowReveals());
            }

            Header.AddButton("Refresh", Refresh, "F5");
            AddFixed(Header, w => Header.HeightFor(w));
            Grid.AddColumn(new GridColumn<Secret>("name", "Name", s => s.Name) { Weight = 3, MinWidth = 16, Primary = true, Style = (s, t) => t.Link });
            Grid.AddColumn(new GridColumn<Secret>("kind", "Kind", s => Context.Loc.T(SecretDialogs.KindText(s.Kind))) { Width = 20 });
            Grid.AddColumn(new GridColumn<Secret>("where", "Where", s => SecretText.Where(Context.Loc, s, _Hosts)) { Weight = 2, MinWidth = 12 });
            Grid.AddColumn(new GridColumn<Secret>("ends", "Expires", s => SecretText.Ends(Context.Loc, s, Context.Clock.UtcNow, out _)) { Width = 11, Style = (s, t) => { SecretText.Ends(Context.Loc, s, Context.Clock.UtcNow, out StatusSeverityEnum severity); return StatusBadge.Style(severity, t); } });
            Grid.AddColumn(new GridColumn<Secret>("grants", "Used by", s => _Grants.Count(g => g.SecretId == s.Id && g.State == SecretGrantStateEnum.Active).ToString(CultureInfo.InvariantCulture)) { Width = 8 });
            Grid.AddColumn(new GridColumn<Secret>("used", "Last used", s => LastUsed(s) is DateTime used ? ScreenOps.Relative(Context, used) : "-") { Width = 10, Style = (s, t) => t.Muted });
            Grid.AddColumn(new GridColumn<Secret>("writer", "Written by", s => Context.Names.Person(s.ValueSetByUserId ?? s.CreatedByUserId) ?? "-") { Weight = 2, MinWidth = 12 });
            Grid.AddColumn(new GridColumn<Secret>("written", "Written", s => ScreenOps.Relative(Context, s.ValueSetUtc)) { Width = 9, DefaultVisible = false, Style = (s, t) => t.Muted });
            Grid.AddColumn(new GridColumn<Secret>("shown", "Last shown", s => s.LastRevealedUtc.HasValue ? ScreenOps.Relative(Context, s.LastRevealedUtc) : Context.Loc.T("Never")) { Width = 11, Style = (s, t) => t.Muted });
            Grid.AddColumn(new GridColumn<Secret>("description", "Description", s => String.IsNullOrEmpty(s.Description) ? "-" : s.Description!) { Weight = 3, MinWidth = 12, DefaultVisible = false });
            Grid.EmptyText = Administrator ? "No secret is stored yet. Press n to store one." : "No secret is stored yet.";
            Grid.MultiSelect = false;
            Grid.Loader = LoadAsync;
            Grid.CursorChanged += (s, row) => OpenAsked();
            BindPreferences(null, false, 25);
            AddFill(Grid);
            Scope.Focus(Grid);
            Grid.Reload();
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// List who looked at a stored secret or token again.
        /// </summary>
        /// <returns>The list.</returns>
        public ViewerModal ShowReveals()
        {
            return Secrets.Reveals.List(id => Context.Names.Person(id) ?? id,
                r => r.SubjectKind == Reveal.SecretKind && _Names.TryGetValue(r.SubjectId, out string? name) ? name : Context.Loc.T(r.SubjectKind == Reveal.SecretKind ? "Secret" : "Token") + " " + r.SubjectId);
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc />
        protected override void OnActivate(Secret row)
        {
            Secrets.Show(row, Administrator);
        }

        /// <inheritdoc />
        protected override IEnumerable<ActionMenuItem> RowMenu(Secret row)
        {
            List<ActionMenuItem> items = new List<ActionMenuItem> { new ActionMenuItem("Open|verb", () => OnActivate(row), "Enter") };
            if (Administrator)
            {
                items.Add(new ActionMenuItem("Show secret", () => ShowValue(row), "v"));
                items.Add(new ActionMenuItem("Replace the value", () => Replace(row), "e"));
                items.Add(new ActionMenuItem("Let somebody use it", () => Grants.Open(row.Id, null, Refresh), "g"));
                items.Add(new ActionMenuItem("Delete", () => OnDeleteRow(row), "Del") { Destructive = true });
            }

            items.AddRange(base.RowMenu(row));
            return items;
        }

        /// <inheritdoc />
        protected override string JsonTitle(Secret row)
        {
            return Context.Loc.T("Secret") + ": " + row.Name;
        }

        /// <inheritdoc />
        protected override bool SupportsCreate()
        {
            return true;
        }

        /// <inheritdoc />
        protected override bool CanCreate()
        {
            return Administrator;
        }

        /// <inheritdoc />
        protected override void OnCreate()
        {
            Secrets.Create(Refresh);
        }

        /// <inheritdoc />
        protected override bool SupportsDelete()
        {
            return true;
        }

        /// <inheritdoc />
        protected override bool CanDeleteRows()
        {
            return Administrator && Grid.Current != null;
        }

        /// <inheritdoc />
        protected override void OnDeleteRow(Secret row)
        {
            Secrets.Delete(row, Refresh);
        }

        /// <inheritdoc />
        protected override IEnumerable<ArmadaCommand> ExtraCommands()
        {
            return new List<ArmadaCommand>
            {
                Command(ScreenKey + ".show-secret", "Show secret", () => { if (Grid.Current != null) ShowValue(Grid.Current); }, () => Administrator && Grid.Current != null, "v"),
                Command(ScreenKey + ".replace", "Replace the value", () => { if (Grid.Current != null) Replace(Grid.Current); }, () => Administrator && Grid.Current != null, "e"),
                Command(ScreenKey + ".grant", "Let somebody use it", () => { if (Grid.Current != null) Grants.Open(Grid.Current.Id, null, Refresh); }, () => Administrator && Grid.Current != null, "g")
            };
        }

        #endregion

        #region Private-Methods

        private void ShowValue(Secret row)
        {
            if (Secrets.KeptHere(row)) Secrets.Reveal(row);
        }

        private void Replace(Secret row)
        {
            if (Secrets.KeptHere(row)) Secrets.Replace(row, Refresh);
        }

        private DateTime? LastUsed(Secret row)
        {
            return _Grants.Where(g => g.SecretId == row.Id).Max(g => g.LastUsedUtc);
        }

        // What an item of Needs You or a registry points at: the cursor goes there, so a key acts on it and not on the first row.
        private void OpenAsked()
        {
            string? asked = _Asked;
            if (asked == null || Grid.Rows.Count == 0) return;
            _Asked = null;
            int index = Grid.Rows.ToList().FindIndex(s => s.Id == asked);
            if (index >= 0) Grid.MoveCursor(index);
            Secrets.Show(index >= 0 ? Grid.Rows[index] : new Secret { Id = asked }, Administrator);
        }

        private async Task ReadAroundAsync(CancellationToken token)
        {
            try
            {
                _Grants = await ArmadaPaging.ReadAllAsync(new SecretGrantQuery(), (q, ct) => Context.Client.SecretGrants.EnumerateAsync(q, ct), 20, token).ConfigureAwait(false);
                _Hosts = (await Context.Client.Harbors.ListAsync(token).ConfigureAwait(false) ?? new List<Harbor>()).GroupBy(h => h.Id).ToDictionary(g => g.Key, g => g.First().Name, StringComparer.Ordinal);
            }
            catch (ArmadaApiException)
            {
                // The secrets are listed without who uses them, and hosts by id.
            }
        }

        private async Task<GridPage<Secret>> LoadAsync(GridQuery query, CancellationToken token)
        {
            EnumerationQuery request = new EnumerationQuery();
            request.CopyPagingFrom(query.Paging);
            EnumerationResult<Secret>? page = await Context.Client.Secrets.EnumerateAsync(request, token).ConfigureAwait(false);
            if (page == null) return new GridPage<Secret>();
            Dictionary<string, string> names = new Dictionary<string, string>(_Names, StringComparer.Ordinal);
            foreach (Secret secret in page.Objects) names[secret.Id] = secret.Name;
            _Names = names;
            await ReadAroundAsync(token).ConfigureAwait(false);
            return new GridPage<Secret>(page.Objects, page.TotalRecords);
        }

        #endregion
    }
}
