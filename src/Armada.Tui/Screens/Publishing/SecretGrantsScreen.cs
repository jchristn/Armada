namespace Armada.Tui.Screens.Publishing
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Input;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Settings, Vault, Who uses them: which employee or workflow profile may use which secret, where and until when.
    /// </summary>
    public class SecretGrantsScreen : GridScreen<SecretGrant>
    {
        #region Public-Members

        /// <summary>
        /// Whether grants that ended are listed too.
        /// </summary>
        public bool WithEnded { get; private set; } = false;

        #endregion

        #region Private-Members

        private readonly SecretGrantDialogs _Dialogs;
        private readonly PublishingNames _Names = new PublishingNames();
        private readonly string? _SecretId;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route match.</param>
        /// <param name="context">TUI context.</param>
        public SecretGrantsScreen(RouteMatch route, TuiContext context)
            : base(route, context, "Who uses them", "A run gets a secret only through one of these.", "secret-grants", g => g.Id)
        {
            _Dialogs = new SecretGrantDialogs(context);
            route.Query.TryGetValue("secret", out _SecretId);
            if (SecretGrantDialogs.CanManage(context)) Header.AddButton("Let somebody use a secret", OnCreate, "n");
            Header.AddButton("With ended ones", ToggleEnded, "h");
            Header.AddButton("Refresh", Refresh, "F5");
            AddFixed(Header, w => Header.HeightFor(w));
            SecretGrantColumns.AddTo(Grid, context, _Names, true);
            Grid.EmptyText = SecretGrantDialogs.CanManage(context) ? "Nobody may use a secret yet. Press n to let an employee use one." : "Nobody may use a secret yet.";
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
        /// List the grants that ended too, or only those in use.
        /// </summary>
        public void ToggleEnded()
        {
            WithEnded = !WithEnded;
            Refresh();
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc/>
        protected override void OnActivate(SecretGrant row)
        {
            _Dialogs.Show(row, _Names);
        }

        /// <inheritdoc/>
        protected override IEnumerable<ActionMenuItem> RowMenu(SecretGrant row)
        {
            List<ActionMenuItem> items = new List<ActionMenuItem> { new ActionMenuItem("View Detail", () => OnActivate(row), "Enter") };
            if (CanDeleteRows()) items.Add(new ActionMenuItem("Take back", () => OnDeleteRow(row), "Del") { Destructive = true });
            items.AddRange(base.RowMenu(row));
            return items;
        }

        /// <inheritdoc/>
        protected override string JsonTitle(SecretGrant row)
        {
            return Context.Loc.T("Grant") + ": " + (row.SecretName ?? row.SecretId);
        }

        /// <inheritdoc/>
        protected override bool SupportsCreate()
        {
            return true;
        }

        /// <inheritdoc/>
        protected override bool CanCreate()
        {
            return SecretGrantDialogs.CanManage(Context);
        }

        /// <inheritdoc/>
        protected override void OnCreate()
        {
            _Dialogs.Open(_SecretId, null, Refresh);
        }

        /// <inheritdoc/>
        protected override bool SupportsDelete()
        {
            return true;
        }

        /// <inheritdoc/>
        protected override bool CanDeleteRows()
        {
            return SecretGrantDialogs.CanManage(Context) && Grid.Current?.State == SecretGrantStateEnum.Active;
        }

        /// <inheritdoc/>
        protected override void OnDeleteRow(SecretGrant row)
        {
            _Dialogs.TakeBack(row, Refresh);
        }

        /// <inheritdoc/>
        protected override IEnumerable<ArmadaCommand> ExtraCommands()
        {
            return new List<ArmadaCommand> { Command(ScreenKey + ".ended", "With ended ones", ToggleEnded, null, "h") };
        }

        #endregion

        #region Private-Methods

        private async Task<GridPage<SecretGrant>> LoadAsync(GridQuery query, CancellationToken token)
        {
            SecretGrantQuery request = new SecretGrantQuery { IncludeRevoked = WithEnded, SecretId = _SecretId };
            request.CopyPagingFrom(query.Paging);
            EnumerationResult<SecretGrant>? page = await Context.Client.SecretGrants.EnumerateAsync(request, token).ConfigureAwait(false);
            await _Names.ReadAsync(Context.Client, token).ConfigureAwait(false);
            return page == null ? new GridPage<SecretGrant>() : new GridPage<SecretGrant>(page.Objects, page.TotalRecords);
        }

        #endregion
    }
}
