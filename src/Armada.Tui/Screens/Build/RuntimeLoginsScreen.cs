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
        /// Captains bound to each login, by login ID, counted from one captain list read (tests).
        /// </summary>
        public IReadOnlyDictionary<string, int> CaptainCounts
        {
            get { return _CaptainCounts; }
        }

        #endregion

        #region Private-Members

        private const int StatusWidth = 18;
        private Dictionary<string, int> _CaptainCounts = new Dictionary<string, int>(StringComparer.Ordinal);
        private bool _CaptainsLoaded = false;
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

        /// <summary>
        /// Find logins already on a host (the Admiral or a Harbor) that Armada does not track, and adopt one.
        /// </summary>
        public void DiscoverLogins()
        {
            if (CanCreate) RuntimeLoginForms.Discover(Context, _Harbors, l => Reload());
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

        private string InactiveText(string status)
        {
            return EntityUi.T(Context, "{{status}}, inactive", "status", status);
        }

        /// <inheritdoc />
        protected override void BuildColumns(ArmadaGrid<RuntimeLogin> grid)
        {
            // The account is the identity (the dashboard's Account column): pinned, never cut. The usage columns show
            // what is left, as the dashboard does. When the table is too narrow for the bars, Host and Name drop first,
            // then the usage columns switch to percents only ("5h left", "Wk left"), so at 80 columns who, which
            // harness, whether it is healthy, how much is left and how many captains share it all stay visible.
            grid.AddColumn(new GridColumn<RuntimeLogin>("account", "Account", RuntimeLoginText.Identity) { Weight = 2, MinWidth = 12, Sortable = true, Pinned = true, Primary = true });
            grid.AddColumn(new GridColumn<RuntimeLogin>("runtime", "Harness", l => CaptainForm.RuntimeLabel(l.Runtime)) { Width = 11, Sortable = true });
            // An inactive login reads "Signed out, inactive" when the column has room, "Inactive" when it does not.
            grid.AddColumn(new GridColumn<RuntimeLogin>("status", "Status", l => RuntimeLoginText.StatusLong(l, T, InactiveText)) { MinWidth = StatusWidth, Weight = 1, Sortable = true, FitValue = (l, w) => RuntimeLoginText.StatusFit(l, T, InactiveText, w), CompactWidth = StatusWidth, CompactValue = l => RuntimeLoginText.Status(l, T), Style = (l, t) => StatusBadge.Style(RuntimeLoginText.StatusSeverity(l), t) });
            grid.AddColumn(new GridColumn<RuntimeLogin>("fiveHour", "5h left", l => RuntimeLoginText.LeftBar(l.Usage?.FiveHourUsedPercent)) { Width = 10, Align = TUIKit.Widgets.CellAlignment.Right, Sortable = true, CompactWidth = 9, CompactTitle = "5h left", CompactValue = l => RuntimeLoginText.LeftPercent(l.Usage?.FiveHourUsedPercent) });
            grid.AddColumn(new GridColumn<RuntimeLogin>("weekly", "Week left", l => RuntimeLoginText.LeftBar(l.Usage?.WeeklyUsedPercent)) { Width = 10, Align = TUIKit.Widgets.CellAlignment.Right, Sortable = true, CompactWidth = 9, CompactTitle = "Wk left", CompactValue = l => RuntimeLoginText.LeftPercent(l.Usage?.WeeklyUsedPercent) });
            grid.AddColumn(new GridColumn<RuntimeLogin>("captains", "Captains", CaptainsText) { Width = 8, Align = TUIKit.Widgets.CellAlignment.Right, Sortable = true, CompactWidth = 4, CompactTitle = "Capt" });
            grid.AddColumn(new GridColumn<RuntimeLogin>("host", "Host", l => RuntimeLoginText.HostOf(l, _HarborNames)) { Weight = 1, MinWidth = 8, Sortable = true });
            grid.AddColumn(new GridColumn<RuntimeLogin>("name", "Name", RuntimeLoginText.SecondaryName) { Weight = 1, MinWidth = 8, Sortable = true, Primary = false });
            grid.AddColumn(new GridColumn<RuntimeLogin>("verified", "Verified", l => l.LastVerifiedUtc.HasValue ? EntityUi.When(Context, l.LastVerifiedUtc) : T("Never")) { Width = 12, Sortable = true, DefaultVisible = false });
            grid.AddColumn(new GridColumn<RuntimeLogin>("id", "ID", l => l.Id) { Width = 26, DefaultVisible = false });
            // One login at a time: deleting a login moves its captains, so there is no bulk delete (and no mark column).
            grid.MultiSelect = false;
            grid.EmptyText = "No logins yet. Captains without a login use the host default login; press n to add one, or d to find logins already on a host.";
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
            q.MaxResults = 1000;
            q.IncludeUsage = true;
            string runtime = Filter("runtime");
            if (runtime.Length > 0 && Enum.TryParse<AgentRuntimeEnum>(runtime, out AgentRuntimeEnum r)) q.Runtime = r;
            EnumerationResult<RuntimeLogin>? result = await ArmadaPaging.ReadWholeAsync(q, Context.Client.RuntimeLogins.ListAsync, token).ConfigureAwait(false);
            List<RuntimeLogin> all = result?.Objects ?? new List<RuntimeLogin>();
            await LoadHarborsAsync(token).ConfigureAwait(false);
            await LoadCaptainCountsAsync(token).ConfigureAwait(false);

            string search = Filter("search");
            string status = Filter("status");
            List<RuntimeLogin> filtered = all.Where(l => Matches(search, l.Name, l.AccountEmail, l.Id, l.ConfigDirectory)
                && (status.Length == 0 || String.Equals(l.Status.ToString(), status, StringComparison.OrdinalIgnoreCase))).ToList();
            filtered = Sort(filtered, query.SortKey ?? "account", query.SortDescending);
            return Slice(filtered, query);
        }

        /// <inheritdoc />
        protected override List<ActionMenuItem> RowActions(RuntimeLogin row)
        {
            List<ActionMenuItem> items = new List<ActionMenuItem>();
            items.Add(new ActionMenuItem("Open|verb", () => Open(row), "Enter"));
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
                Cmd(CommandPrefix + ".sign-in", "Sign-in commands", SignInCurrent, () => Grid.Current != null && CanCreate, "i"),
                Cmd(CommandPrefix + ".discover", "Discover logins on a host", DiscoverLogins, () => CanCreate, "d")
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
        protected override Task DeleteAsync(RuntimeLogin row, CancellationToken token)
        {
            return Context.Client.RuntimeLogins.DeleteAsync(row.Id, null, true, token);
        }

        /// <inheritdoc />
        protected override string DeleteMessage(RuntimeLogin row)
        {
            int? count = CaptainCount(row);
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

        private int? CaptainCount(RuntimeLogin login)
        {
            if (!_CaptainsLoaded) return null;
            return _CaptainCounts.TryGetValue(login.Id, out int count) ? count : 0;
        }

        private string CaptainsText(RuntimeLogin login)
        {
            int? count = CaptainCount(login);
            return count.HasValue ? count.Value.ToString(CultureInfo.InvariantCulture) : "-";
        }

        private async Task LoadCaptainCountsAsync(CancellationToken token)
        {
            try
            {
                EnumerationResult<Captain>? captains = await ArmadaPaging.ReadWholeAsync(new ArmadaPageQuery(), Context.Client.Captains.ListAsync, token).ConfigureAwait(false);
                Dictionary<string, int> counts = new Dictionary<string, int>(StringComparer.Ordinal);
                foreach (Captain captain in captains?.Objects ?? new List<Captain>())
                {
                    if (String.IsNullOrEmpty(captain.LoginId)) continue;
                    counts[captain.LoginId!] = counts.TryGetValue(captain.LoginId!, out int n) ? n + 1 : 1;
                }

                _CaptainCounts = counts;
                _CaptainsLoaded = true;
            }
            catch (ArmadaApiException)
            {
                // A caller who cannot list captains sees "-" in the count column.
                _CaptainsLoaded = false;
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
                case "account": value = RuntimeLoginText.Identity; break;
                case "status": value = l => l.Status.ToString(); break;
                case "host": value = l => RuntimeLoginText.HostOf(l, _HarborNames); break;
                case "verified": value = l => (l.LastVerifiedUtc ?? DateTime.MinValue).ToString("o", CultureInfo.InvariantCulture); break;
                default: value = l => l.Name; break;
            }

            if (key == "fiveHour" || key == "weekly" || key == "captains")
            {
                // Numbers sort as numbers. Ascending puts the login closest to its limit (least left) or with the
                // fewest captains first; logins with no usage reported always sort last.
                Func<RuntimeLogin, double?> number;
                if (key == "fiveHour") number = l => RuntimeLoginText.LeftOf(l.Usage?.FiveHourUsedPercent);
                else if (key == "weekly") number = l => RuntimeLoginText.LeftOf(l.Usage?.WeeklyUsedPercent);
                else number = l => CaptainCount(l);
                List<RuntimeLogin> known = rows.Where(l => number(l).HasValue).OrderBy(l => number(l)!.Value).ThenBy(l => RuntimeLoginText.Identity(l), StringComparer.OrdinalIgnoreCase).ToList();
                if (descending) known.Reverse();
                known.AddRange(rows.Where(l => !number(l).HasValue).OrderBy(l => RuntimeLoginText.Identity(l), StringComparer.OrdinalIgnoreCase));
                return known;
            }

            List<RuntimeLogin> sorted = rows.OrderBy(value, StringComparer.OrdinalIgnoreCase).ThenBy(l => l.Id, StringComparer.Ordinal).ToList();
            if (descending) sorted.Reverse();
            return sorted;
        }

        #endregion
    }
}
