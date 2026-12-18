namespace Armada.Tui.Screens.Admin
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Tui.Input;
    using Armada.Tui.Modals;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Settings, Vault tab (<c>/server?tab=vault</c>): the secrets the Admiral keeps, by name and kind, with who wrote each. An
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
        /// Whether the person administers the tenant.
        /// </summary>
        public bool Administrator
        {
            get { return Context.Session.IsTenantAdmin || Context.Session.IsGlobalAdmin; }
        }

        #endregion

        #region Private-Members

        private Dictionary<string, string> _Names = new Dictionary<string, string>(StringComparer.Ordinal);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route.</param>
        /// <param name="context">Services.</param>
        public VaultScreen(RouteMatch route, TuiContext context)
            : base(route, context, "Vault", "Secrets the Admiral keeps encrypted. The list never shows a value.", "vault", s => s.Id)
        {
            Secrets = new SecretDialogs(context);
            if (Administrator)
            {
                Header.AddButton("Store a secret", OnCreate, "n");
                Header.AddButton("Reveals", () => ShowReveals());
            }

            Header.AddButton("Refresh", Refresh, "F5");
            AddFixed(Header, w => Header.HeightFor(w));
            Grid.AddColumn(new GridColumn<Secret>("name", "Name", s => s.Name) { Weight = 3, MinWidth = 16, Primary = true, Style = (s, t) => t.Link });
            Grid.AddColumn(new GridColumn<Secret>("kind", "Kind", s => Context.Loc.T(SecretDialogs.KindText(s.Kind))) { Width = 20 });
            Grid.AddColumn(new GridColumn<Secret>("writer", "Written by", s => Context.Names.Person(s.ValueSetByUserId ?? s.CreatedByUserId) ?? "-") { Weight = 2, MinWidth = 12 });
            Grid.AddColumn(new GridColumn<Secret>("written", "Written", s => ScreenOps.Relative(Context, s.ValueSetUtc)) { Width = 9, Style = (s, t) => t.Muted });
            Grid.AddColumn(new GridColumn<Secret>("shown", "Last shown", s => s.LastRevealedUtc.HasValue ? ScreenOps.Relative(Context, s.LastRevealedUtc) : Context.Loc.T("Never")) { Width = 11, Style = (s, t) => t.Muted });
            Grid.AddColumn(new GridColumn<Secret>("description", "Description", s => String.IsNullOrEmpty(s.Description) ? "-" : s.Description!) { Weight = 3, MinWidth = 12, DefaultVisible = false });
            Grid.EmptyText = Administrator ? "No secret is stored yet. Press n to store one." : "No secret is stored yet.";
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
            List<ActionMenuItem> items = new List<ActionMenuItem> { new ActionMenuItem("Open", () => OnActivate(row), "Enter") };
            if (Administrator)
            {
                items.Add(new ActionMenuItem("Show secret", () => ShowValue(row), "v"));
                items.Add(new ActionMenuItem("Replace the value", () => Secrets.Replace(row, Refresh), "e"));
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
                Command(ScreenKey + ".replace", "Replace the value", () => { if (Grid.Current != null) Secrets.Replace(Grid.Current, Refresh); }, () => Administrator && Grid.Current != null, "e")
            };
        }

        #endregion

        #region Private-Methods

        private void ShowValue(Secret row)
        {
            Secrets.Reveal(row);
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
            return new GridPage<Secret>(page.Objects, page.TotalRecords);
        }

        #endregion
    }
}
