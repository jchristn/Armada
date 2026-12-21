namespace Armada.Tui.Screens.Admin
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Input;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Settings, A2A tab (<c>/server?tab=integrations&amp;part=a2a</c>, administrators): the keys that sign this tenant's Agent Cards, and making a new
    /// one. Not thread-safe.
    /// </summary>
    public class A2AScreen : GridScreen<A2ASigningKey>
    {
        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route.</param>
        /// <param name="context">Services.</param>
        public A2AScreen(RouteMatch route, TuiContext context)
            : base(route, context, "A2A", "Keys that sign the Agent Cards other agents read.", "a2a-keys", k => k.Id)
        {
            Header.AddButton("Make New Key", Rotate, "r");
            Header.AddButton("Peers", () => Context.Navigate(TabLinks.PeersPath));
            Header.AddButton("Refresh", Refresh, "F5");
            AddFixed(Header, w => Header.HeightFor(w));
            Grid.AddColumn(new GridColumn<A2ASigningKey>("state", "State", k => Context.Loc.T(StateText(k.State))) { Weight = 2, MinWidth = 22, Primary = true, Style = (k, t) => k.State == A2ASigningKeyStateEnum.Active ? t.Success : t.Muted });
            Grid.AddColumn(new GridColumn<A2ASigningKey>("created", "Created", k => ScreenOps.DateTimeText(Context, k.CreatedUtc)) { Width = 18 });
            Grid.AddColumn(new GridColumn<A2ASigningKey>("by", "Made by", k => Context.Names.Person(k.CreatedByUserId) ?? "-") { Weight = 1, MinWidth = 10 });
            Grid.AddColumn(new GridColumn<A2ASigningKey>("until", "Verifies until", k => ScreenOps.DateTimeText(Context, k.ValidUntilUtc)) { Width = 18 });
            Grid.AddColumn(new GridColumn<A2ASigningKey>("id", "ID", k => k.Id) { Width = 28, Style = (k, t) => t.Code, DefaultVisible = false });
            Grid.EmptyText = "No key yet. Armada makes one when the first Agent Card is signed.";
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
        /// What a key is used for, in English.
        /// </summary>
        /// <param name="state">State.</param>
        /// <returns>Label.</returns>
        public static string StateText(A2ASigningKeyStateEnum state)
        {
            switch (state)
            {
                case A2ASigningKeyStateEnum.Active: return "Signs new cards";
                case A2ASigningKeyStateEnum.Previous: return "Still verifies older cards";
                default: return "No longer used";
            }
        }

        /// <summary>
        /// Make a new signing key after a confirmation.
        /// </summary>
        public void Rotate()
        {
            Context.Confirm("Make a new signing key?", Context.Loc.T("New Agent Cards are signed with the new key. The key used now still verifies older cards for a while, so callers need to do nothing."), () =>
                ScreenOps.Run(Context, () => Context.Client.A2AManagement.RotateSigningKeyAsync(), _ =>
                {
                    ScreenOps.Toast(Context, NotificationSeverityEnum.Success, "New cards are signed with the new key.");
                    Refresh();
                }, "The key could not be made."), "Make New Key");
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc />
        protected override void OnActivate(A2ASigningKey row)
        {
            ScreenOps.ShowText(Context, "Public key", row.PublicJwk);
        }

        /// <inheritdoc />
        protected override IEnumerable<ActionMenuItem> RowMenu(A2ASigningKey row)
        {
            return new List<ActionMenuItem> { new ActionMenuItem("Public key", () => OnActivate(row), "Enter") }.Concat(base.RowMenu(row));
        }

        /// <inheritdoc />
        protected override string JsonTitle(A2ASigningKey row)
        {
            return row.Id;
        }

        /// <inheritdoc />
        protected override IEnumerable<ArmadaCommand> ExtraCommands()
        {
            return new List<ArmadaCommand> { Command(ScreenKey + ".rotate", "Make New Key", Rotate, null, "r") };
        }

        #endregion

        #region Private-Methods

        // The server keeps at most twenty keys and lists them whole.
        private async Task<GridPage<A2ASigningKey>> LoadAsync(GridQuery query, CancellationToken token)
        {
            List<A2ASigningKey> keys = await Context.Client.A2AManagement.ListSigningKeysAsync(token).ConfigureAwait(false) ?? new List<A2ASigningKey>();
            return new GridPage<A2ASigningKey>(keys.Skip((query.PageNumber - 1) * query.PageSize).Take(query.PageSize).ToList(), keys.Count);
        }

        #endregion
    }
}
