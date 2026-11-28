namespace Armada.Tui.Screens.Build
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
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
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Captains hub, Logins tab (ML-8.4, dashboard route <c>/captains/logins</c>): every runtime login in the caller's
    /// scope with its harness, name, account (as the server returns it, masked when the identity display setting says
    /// so), host, status (a text marker plus words, never color alone), five-hour and weekly usage bars drawn with
    /// <c>#</c> and <c>-</c>, and the bound captain count. The name and account columns are pinned so a narrow terminal
    /// drops host, then the captain count, then the usage bars and never truncates the account. Filters: search, harness, status. Row
    /// actions: Open, Verify, Sign-in commands, Edit, Set API key, Drain, View JSON, Copy ID, Delete (bound captains
    /// return to the host default login). Refreshes on <c>login.changed</c>, <c>login.deleted</c>, and
    /// <c>usage.snapshot</c>.
    /// </summary>
    public class RuntimeLoginsScreen : EntityListScreen<RuntimeLogin>
    {
        #region Public-Members

        /// <inheritdoc />
        public override string EntityLabel
        {
            get { return "Login"; }
        }

        /// <summary>
        /// Usage read for each row on the current page, by login ID (tests).
        /// </summary>
        public IReadOnlyDictionary<string, RuntimeLoginUsage> Usage
        {
            get { return _Usage; }
        }

        #endregion

        #region Private-Members

        private const int AccountWidth = 24;
        private Dictionary<string, RuntimeLoginUsage> _Usage = new Dictionary<string, RuntimeLoginUsage>(StringComparer.Ordinal);
        private Dictionary<string, string> _HarborNames = new Dictionary<string, string>(StringComparer.Ordinal);
        private List<Harbor> _Harbors = new List<Harbor>();

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route.</param>
        /// <param name="context">Context.</param>
        public RuntimeLoginsScreen(RouteMatch route, TuiContext context)
            : base(route, context)
        {
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Verify the login under the cursor.
        /// </summary>
        public void VerifyCurrent()
        {
            RuntimeLogin? row = Grid.Current;
            if (row != null && CanCreate) RuntimeLoginForms.Verify(Context, row, l => Reload());
        }

        /// <summary>
        /// Show the sign-in commands for the login under the cursor.
        /// </summary>
        public void SignInCurrent()
        {
            RuntimeLogin? row = Grid.Current;
            if (row != null && CanCreate) RuntimeLoginForms.ShowSignIn(Context, row);
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc />
        protected override string IdOf(RuntimeLogin row)
        {
            return row.Id;
        }

        /// <inheritdoc />
        protected override string NameOf(RuntimeLogin row)
        {
            return row.Name;
        }

        /// <inheritdoc />
        protected override string? DetailPath(RuntimeLogin row)
        {
            return "/captains/logins/" + Uri.EscapeDataString(row.Id);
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
        protected override string CreateLabel
        {
            get { return "+ Login"; }
        }

        /// <inheritdoc />
        protected override IEnumerable<string> LiveEvents
        {
            get { return new[] { "login.changed", "login.deleted", "usage.snapshot" }; }
        }

        /// <inheritdoc />
        protected override void BuildColumns(ArmadaGrid<RuntimeLogin> grid)
        {
            // Pinned name and account never drop; at narrow widths the grid drops host, then the captain count, then
            // the usage bars, so who, which harness, and whether it is healthy stay visible longest.
            grid.AddColumn(new GridColumn<RuntimeLogin>("name", "Name", l => l.Name) { Weight = 2, MinWidth = 10, Sortable = true, Pinned = true, Primary = true });
            grid.AddColumn(new GridColumn<RuntimeLogin>("account", "Account", RuntimeLoginText.Account) { Width = AccountWidth, MinWidth = AccountWidth, Sortable = true, Pinned = true, Primary = false });
            grid.AddColumn(new GridColumn<RuntimeLogin>("runtime", "Harness", l => CaptainForm.RuntimeLabel(l.Runtime)) { Width = 11, Sortable = true });
            grid.AddColumn(new GridColumn<RuntimeLogin>("status", "Status", l => RuntimeLoginText.Status(l, T)) { Width = 13, Sortable = true, Style = (l, t) => StatusBadge.Style(l.Active ? RuntimeLoginText.Severity(l.Status) : StatusSeverityEnum.Warning, t) });
            grid.AddColumn(new GridColumn<RuntimeLogin>("fiveHour", "5-hour", l => RuntimeLoginText.Bar(RuntimeLoginText.FiveHour(UsageOf(l)))) { Width = 10 });
            grid.AddColumn(new GridColumn<RuntimeLogin>("weekly", "Weekly", l => RuntimeLoginText.Bar(RuntimeLoginText.Weekly(UsageOf(l)))) { Width = 10 });
            grid.AddColumn(new GridColumn<RuntimeLogin>("captains", "Captains", CaptainsText) { Width = 8, Align = TUIKit.Widgets.CellAlignment.Right });
            grid.AddColumn(new GridColumn<RuntimeLogin>("host", "Host", l => RuntimeLoginText.Host(l.HarborId, _HarborNames)) { Weight = 1, MinWidth = 8, Sortable = true });
            grid.AddColumn(new GridColumn<RuntimeLogin>("verified", "Verified", l => l.LastVerifiedUtc.HasValue ? EntityUi.When(Context, l.LastVerifiedUtc) : T("Never")) { Width = 12, Sortable = true, DefaultVisible = false });
            grid.AddColumn(new GridColumn<RuntimeLogin>("id", "ID", l => l.Id) { Width = 26, DefaultVisible = false });
            // One login at a time: deleting a login moves its captains, so there is no bulk delete (and no mark column).
            grid.MultiSelect = false;
            grid.EmptyText = "No logins yet. Captains without a login use the host default login; press n to add one.";
        }

        /// <inheritdoc />
        protected override void BuildFilters(FilterBar filters)
        {
            filters.AddSearch("search", "Search name, account, or ID...", 30);
            filters.AddSelect("runtime", "All harnesses", RuntimeLoginText.Harnesses.Select(r => new SelectOption<string>(r.ToString(), CaptainForm.RuntimeLabel(r))), 16);
            filters.AddSelect("status", "All statuses", Enum.GetValues<RuntimeLoginStatusEnum>().Select(s => new SelectOption<string>(s.ToString(), T(RuntimeLoginText.StatusWords(s)))), 16);
        }

        /// <inheritdoc />
        protected override void OnBuilt()
        {
            if (!CanCreate) Notice = "You can view logins; only tenant administrators can add, verify, or change them.";
        }

        /// <inheritdoc />
        protected override bool ServerSorts(string sortKey)
        {
            return true;
        }

        /// <inheritdoc />
        protected override async Task<GridPage<RuntimeLogin>> FetchPageAsync(GridQuery query, CancellationToken token)
        {
            RuntimeLoginQuery q = new RuntimeLoginQuery();
            q.PageNumber = 1;
            q.PageSize = 1000;
            string runtime = Filter("runtime");
            if (runtime.Length > 0 && Enum.TryParse<AgentRuntimeEnum>(runtime, out AgentRuntimeEnum r)) q.Runtime = r;
            EnumerationResult<RuntimeLogin>? result = await Context.Client.RuntimeLogins.ListAsync(q, token).ConfigureAwait(false);
            List<RuntimeLogin> all = result?.Objects ?? new List<RuntimeLogin>();
            await LoadHarborsAsync(token).ConfigureAwait(false);

            string search = Filter("search");
            string status = Filter("status");
            List<RuntimeLogin> filtered = all.Where(l => Matches(search, l.Name, l.AccountEmail, l.Id, l.ConfigDirectory)
                && (status.Length == 0 || String.Equals(l.Status.ToString(), status, StringComparison.OrdinalIgnoreCase))).ToList();
            filtered = Sort(filtered, query.SortKey ?? "name", query.SortDescending);
            GridPage<RuntimeLogin> page = Slice(filtered, query);

            Dictionary<string, RuntimeLoginUsage> usage = new Dictionary<string, RuntimeLoginUsage>(StringComparer.Ordinal);
            List<Task<RuntimeLoginUsage?>> reads = page.Rows.Select(l => ReadUsageAsync(l.Id, token)).ToList();
            RuntimeLoginUsage?[] read = await Task.WhenAll(reads).ConfigureAwait(false);
            foreach (RuntimeLoginUsage? u in read)
            {
                if (u != null && !String.IsNullOrEmpty(u.LoginId)) usage[u.LoginId] = u;
            }

            _Usage = usage;
            return page;
        }

        /// <inheritdoc />
        protected override List<ActionMenuItem> RowActions(RuntimeLogin row)
        {
            List<ActionMenuItem> items = new List<ActionMenuItem>();
            items.Add(new ActionMenuItem("Open", () => Open(row), "Enter"));
            if (CanCreate)
            {
                items.Add(new ActionMenuItem("Verify", () => RuntimeLoginForms.Verify(Context, row, l => Reload()), "v"));
                items.Add(new ActionMenuItem("Sign-in commands", () => RuntimeLoginForms.ShowSignIn(Context, row), "i"));
                items.Add(new ActionMenuItem("Edit", () => OpenEdit(row), "e"));
                if (row.Mode == RuntimeLoginModeEnum.ApiKey) items.Add(new ActionMenuItem("Set API key", () => RuntimeLoginForms.SetApiKey(Context, row, Reload), "k"));
                if (row.Active) items.Add(new ActionMenuItem("Drain", () => RuntimeLoginForms.Drain(Context, row, Reload), "D"));
            }

            items.Add(new ActionMenuItem("View JSON", () => EntityUi.ShowJson(Context, row.Name, row), "j") { Key = ActionMenuItem.JsonKey });
            items.Add(new ActionMenuItem("Copy ID", () => Context.Clipboard.Copy(row.Id, "ID"), "y"));
            if (!String.IsNullOrEmpty(row.AccountEmail)) items.Add(new ActionMenuItem("Copy account", () => Context.Clipboard.Copy(row.AccountEmail!, "Account"), ""));
            if (CanCreate)
            {
                ActionMenuItem delete = new ActionMenuItem("Delete", () => RequestDelete(row), "Del");
                delete.Destructive = true;
                items.Add(delete);
            }

            return items;
        }

        /// <inheritdoc />
        protected override IEnumerable<ArmadaCommand> ExtraCommands()
        {
            return new List<ArmadaCommand>
            {
                Cmd(CommandPrefix + ".verify", "Verify", VerifyCurrent, () => Grid.Current != null && CanCreate, "v"),
                Cmd(CommandPrefix + ".sign-in", "Sign-in commands", SignInCurrent, () => Grid.Current != null && CanCreate, "i")
            };
        }

        /// <inheritdoc />
        protected override void OpenCreate()
        {
            if (!CanCreate) return;
            RuntimeLoginForms.Open(Context, null, _Harbors, l => Reload());
        }

        /// <inheritdoc />
        protected override void OpenEdit(RuntimeLogin row)
        {
            if (!CanEdit(row)) return;
            RuntimeLoginForms.Open(Context, row, _Harbors, l => Reload());
        }

        /// <inheritdoc />
        protected override string DeletingTitle
        {
            get { return "Deleting login"; }
        }

        /// <inheritdoc />
        protected override string DeletingManyTitle
        {
            get { return "{count, plural, one {Deleting # login} other {Deleting # logins}}"; }
        }

        /// <inheritdoc />
        protected override Task DeleteAsync(RuntimeLogin row, CancellationToken token)
        {
            return Context.Client.RuntimeLogins.DeleteAsync(row.Id, null, true, token);
        }

        /// <inheritdoc />
        protected override string DeleteMessage(RuntimeLogin row)
        {
            int? count = RuntimeLoginText.CaptainCount(UsageOf(row));
            if (count.HasValue && count.Value > 0)
                return EntityUi.T(Context, "Delete login \"{{name}}\"? Its {{count}} captain(s) return to the host default login. The account itself is not signed out.", "name", row.Name, "count", count.Value);
            return EntityUi.T(Context, "Delete login \"{{name}}\"? Any captains bound to it return to the host default login. The account itself is not signed out.", "name", row.Name);
        }

        /// <inheritdoc />
        protected override string DeletedText(RuntimeLogin row)
        {
            return EntityUi.T(Context, "Login \"{{name}}\" deleted.", "name", row.Name);
        }

        #endregion

        #region Private-Methods

        private RuntimeLoginUsage? UsageOf(RuntimeLogin login)
        {
            return _Usage.TryGetValue(login.Id, out RuntimeLoginUsage? usage) ? usage : null;
        }

        private string CaptainsText(RuntimeLogin login)
        {
            int? count = RuntimeLoginText.CaptainCount(UsageOf(login));
            return count.HasValue ? count.Value.ToString(CultureInfo.InvariantCulture) : "-";
        }

        private async Task<RuntimeLoginUsage?> ReadUsageAsync(string id, CancellationToken token)
        {
            try
            {
                return await Context.Client.RuntimeLogins.GetUsageAsync(id, token).ConfigureAwait(false);
            }
            catch (ArmadaApiException)
            {
                return null;
            }
        }

        private async Task LoadHarborsAsync(CancellationToken token)
        {
            try
            {
                List<Harbor>? harbors = await Context.Client.Harbors.ListAsync(token).ConfigureAwait(false);
                List<Harbor> list = harbors ?? new List<Harbor>();
                Dictionary<string, string> names = new Dictionary<string, string>(StringComparer.Ordinal);
                foreach (Harbor h in list) names[h.Id] = h.Name;
                _Harbors = list;
                _HarborNames = names;
            }
            catch (ArmadaApiException)
            {
                // Harbors are optional context: a viewer may not read them, and the host column falls back to the ID.
            }
        }

        private List<RuntimeLogin> Sort(List<RuntimeLogin> rows, string key, bool descending)
        {
            Func<RuntimeLogin, string> value;
            switch (key)
            {
                case "runtime": value = l => CaptainForm.RuntimeLabel(l.Runtime); break;
                case "account": value = l => l.AccountEmail ?? ""; break;
                case "status": value = l => l.Status.ToString(); break;
                case "host": value = l => RuntimeLoginText.Host(l.HarborId, _HarborNames); break;
                case "verified": value = l => (l.LastVerifiedUtc ?? DateTime.MinValue).ToString("o", CultureInfo.InvariantCulture); break;
                default: value = l => l.Name; break;
            }

            List<RuntimeLogin> sorted = rows.OrderBy(value, StringComparer.OrdinalIgnoreCase).ThenBy(l => l.Id, StringComparer.Ordinal).ToList();
            if (descending) sorted.Reverse();
            return sorted;
        }

        #endregion
    }
}
