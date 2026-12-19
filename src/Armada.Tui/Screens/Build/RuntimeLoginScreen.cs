namespace Armada.Tui.Screens.Build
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
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Runtime login detail (ML-8.4, route <c>/captains/logins/:id</c>): Overview (account, harness, host, mode,
    /// directory, status and detail, expiry, last verified, renewal, API key preview, cap, notes), Usage (five-hour and
    /// weekly bars plus every window of the newest snapshots), Captains (bound captains, Enter opens one), and Sign-in
    /// (the commands for the login's host; <c>y</c> copies the command under the cursor). Actions: Verify, Sign-in,
    /// Edit, Set API key, Drain, View JSON, Delete. Refreshes on <c>login.changed</c>.
    /// </summary>
    public class RuntimeLoginScreen : EntityDetailScreen<RuntimeLogin>
    {
        #region Public-Members

        /// <inheritdoc />
        public override string EntityLabel
        {
            get { return "Login"; }
        }

        /// <summary>
        /// Overview panel.
        /// </summary>
        public LinkDetailView Overview { get; } = new LinkDetailView();

        /// <summary>
        /// Usage panel.
        /// </summary>
        public LinkDetailView UsagePanel { get; } = new LinkDetailView();

        /// <summary>
        /// Bound captains panel.
        /// </summary>
        public LinkDetailView CaptainsPanel { get; } = new LinkDetailView();

        /// <summary>
        /// Sign-in commands panel.
        /// </summary>
        public LinkDetailView SignInPanel { get; } = new LinkDetailView();

        #endregion

        #region Private-Members

        private RuntimeLoginUsage? _Usage = null;
        private List<Captain> _Captains = new List<Captain>();
        private int _CaptainTotal = 0;
        private RuntimeLoginSignIn? _SignIn = null;
        private string? _SignInError = null;
        private Dictionary<string, string> _HarborNames = new Dictionary<string, string>(StringComparer.Ordinal);
        private List<Harbor> _Harbors = new List<Harbor>();

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route.</param>
        /// <param name="context">Context.</param>
        public RuntimeLoginScreen(RouteMatch route, TuiContext context)
            : base(route, context)
        {
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc />
        protected override Task<RuntimeLogin?> FetchAsync(CancellationToken token)
        {
            return Context.Client.RuntimeLogins.GetAsync(EntityId, token);
        }

        /// <inheritdoc />
        protected override async Task FetchRelatedAsync(RuntimeLogin entity, CancellationToken token)
        {
            try { _Usage = await Context.Client.RuntimeLogins.GetUsageAsync(entity.Id, token).ConfigureAwait(false); }
            catch (ArmadaApiException) { _Usage = null; }
            try
            {
                EnumerationResult<Captain>? captains = await ArmadaPaging.ReadWholeAsync(new PagedQuery(), (q, ct) => Context.Client.RuntimeLogins.GetCaptainsAsync(entity.Id, q, ct), token).ConfigureAwait(false);
                _Captains = captains?.Objects ?? new List<Captain>();
                _CaptainTotal = (int)(captains?.TotalRecords ?? _Captains.Count);
            }
            catch (ArmadaApiException)
            {
                _Captains = new List<Captain>();
                _CaptainTotal = 0;
            }

            try
            {
                List<Harbor>? harbors = await Context.Client.Harbors.ListAsync(token).ConfigureAwait(false);
                _Harbors = harbors ?? new List<Harbor>();
                _HarborNames = _Harbors.ToDictionary(h => h.Id, h => h.Name, StringComparer.Ordinal);
            }
            catch (ArmadaApiException)
            {
                // The host falls back to the Harbor ID.
            }

            _SignIn = null;
            _SignInError = null;
            if (CanManage())
            {
                try { _SignIn = await Context.Client.RuntimeLogins.GetSignInAsync(entity.Id, token).ConfigureAwait(false); }
                catch (ArmadaApiException ex) { _SignInError = ex.Message; }
            }
        }

        /// <inheritdoc />
        protected override void BuildActions()
        {
            AddAction("verify", "Verify", () => { if (Entity != null) RuntimeLoginForms.Verify(Context, Entity, l => Reload()); }, () => Entity != null && CanManage(), "v");
            AddAction("sign-in", "Sign-in commands", () => { if (Entity != null) ShowPanel("sign-in"); }, () => Entity != null && CanManage(), "i");
            // Offered for every login that signs in (UT-18): when the host cannot open a terminal, t says so and points at
            // the sign-in command instead of doing nothing.
            AddAction("open-terminal", "Open sign-in terminal", OpenTerminal, () => Entity != null && CanManage() && Entity.Mode != RuntimeLoginModeEnum.ApiKey, "t");
            AddAction("edit", "Edit", () => { if (Entity != null) RuntimeLoginForms.Open(Context, Entity, _Harbors, l => Reload()); }, () => Entity != null && CanManage(), "e");
            AddAction("api-key", "Set API key", () => { if (Entity != null) RuntimeLoginForms.SetApiKey(Context, Entity, Reload); }, () => Entity != null && CanManage() && Entity.Mode == RuntimeLoginModeEnum.ApiKey, "k");
            AddAction("drain", "Drain", () => { if (Entity != null) RuntimeLoginForms.Drain(Context, Entity, Reload); }, () => Entity != null && CanManage() && Entity.Active, "D");
            AddJsonAction();
            AddAction("delete", "Delete", RequestDelete, () => Entity != null && CanManage(), "delete");
        }

        private void OpenTerminal()
        {
            if (Entity == null) return;
            if (_SignIn != null && !_SignIn.CanOpenTerminal)
            {
                EntityUi.Toast(Context, NotificationSeverityEnum.Warning, T("This login's host cannot open a sign-in terminal. Press i for the sign-in command and run it in a terminal on the host."));
                return;
            }

            // Sign-in details not read yet (or not readable): the server's answer says whether the host can open one.
            RuntimeLoginForms.OpenTerminal(Context, Entity);
        }

        /// <inheritdoc />
        protected override void BuildPanels()
        {
            Overview.CopyRequested += (s, v) => Context.Clipboard.Copy(v, "Value");
            SignInPanel.CopyRequested += (s, v) => Context.Clipboard.Copy(v, "Command");
            AddPanel("overview", "Overview", Overview);
            AddPanel("usage", "Usage", UsagePanel);
            AddPanel("captains", "Captains", CaptainsPanel);
            AddPanel("sign-in", "Sign-in", SignInPanel);
        }

        /// <inheritdoc />
        protected override string HeaderTitle(RuntimeLogin entity)
        {
            return entity.Name;
        }

        /// <inheritdoc />
        protected override IEnumerable<string> HeaderStatuses(RuntimeLogin entity)
        {
            List<string> statuses = new List<string> { RuntimeLoginText.StatusWords(entity.Status) };
            if (!entity.Active) statuses.Add("Inactive");
            return statuses;
        }

        /// <inheritdoc />
        protected override IEnumerable<string> LiveEvents
        {
            get { return new[] { "login.changed", "usage.snapshot" }; }
        }

        /// <inheritdoc />
        protected override void Populate(RuntimeLogin login)
        {
            Overview.Reset();
            if (!CanManage()) Overview.Row("Note", T("You can view this login; only tenant administrators can verify or change it."), t => t.Warning);
            Overview.Section("Login");
            Overview.Row("Account", RuntimeLoginText.Account(login, Context.Loc));
            Overview.Row("Status", RuntimeLoginText.StatusLong(login, T, s => EntityUi.T(Context, "{{status}}, inactive", "status", s)), t => StatusBadge.Style(RuntimeLoginText.StatusSeverity(login), t));
            if (!String.IsNullOrEmpty(login.StatusDetail)) Overview.Row("Detail", login.StatusDetail);
            if (login.Status == RuntimeLoginStatusEnum.SignedOut || login.Status == RuntimeLoginStatusEnum.Expired || login.Status == RuntimeLoginStatusEnum.Unverified)
            {
                Overview.Row("Next step", T("Run the sign-in command on the login's host (Sign-in tab), then press v to verify."), t => t.Warning);
                // Recovery starts from who is stuck: name the captains that wait for this sign-in.
                if (login.Status != RuntimeLoginStatusEnum.Unverified && _Captains.Count > 0)
                    Overview.Row("Waiting", EntityUi.T(Context, "{{count}} captain(s) wait for this sign-in: {{names}}", "count", _CaptainTotal, "names", String.Join(", ", _Captains.Select(c => c.Name))), t => t.Warning);
            }
            else if (RuntimeLoginText.ExpiresSoon(login, DateTime.UtcNow) && login.Mode == RuntimeLoginModeEnum.ConfigDirectory)
            {
                Overview.Row("Needs attention", T("Sign-in expires soon") + ". " + T("Renewing the access token does not extend it. Sign in again before then to keep its captains running."), t => t.Warning);
                Overview.Row("Next step", T("Run the sign-in command on the login's host (Sign-in tab), then press v to verify."), t => t.Warning);
            }
            Overview.Row("Harness", CaptainForm.RuntimeLabel(login.Runtime));
            string platform = RuntimeLoginText.PlatformWords(login.HostPlatform);
            Overview.Row("Host", RuntimeLoginText.HostOf(login, _HarborNames) + (platform.Length == 0 ? "" : " (" + platform + ")"));
            Overview.Row("Mode", T(RuntimeLoginText.ModeWords(login.Mode)));
            if (!String.IsNullOrEmpty(login.ConfigDirectory)) Overview.Row("Directory", login.ConfigDirectory, t => t.Code);
            if (login.Mode == RuntimeLoginModeEnum.ApiKey) Overview.Row("API key", login.HasApiKey ? "..." + (login.ApiKeyPreview ?? "") + "  " + EntityUi.Date(Context, login.ApiKeyUpdatedUtc) : T("Not set"));
            if (!String.IsNullOrEmpty(login.AccountOrganization)) Overview.Row("Organization", login.AccountOrganization);
            if (!String.IsNullOrEmpty(login.AccountPlan)) Overview.Row("Plan", login.AccountPlan);
            Overview.Row("Expires", login.LoginExpiresUtc.HasValue ? EntityUi.Date(Context, login.LoginExpiresUtc) : "-");
            Overview.Row("Last verified", login.LastVerifiedUtc.HasValue ? EntityUi.When(Context, login.LastVerifiedUtc) : T("Never"));
            if (login.LastRenewalOutcome.HasValue) Overview.Row("Last renewal", T(RuntimeLoginText.RenewalWords(login.LastRenewalOutcome.Value)) + " " +EntityUi.When(Context, login.LastRenewalAttemptUtc));
            Overview.Row("Max concurrent", login.MaxConcurrentMissions.HasValue ? login.MaxConcurrentMissions.Value.ToString(CultureInfo.InvariantCulture) : T("Unlimited"));
            Overview.Row("Notes", EntityUi.Dash(login.Notes));
            Overview.Row("ID", login.Id, t => t.Code);
            Overview.Row("Created", EntityUi.Date(Context, login.CreatedUtc));

            PopulateUsage(login);
            PopulateCaptains();
            PopulateSignIn(login);
        }

        #endregion

        #region Private-Methods

        private bool CanManage()
        {
            return Context.Session.IsTenantAdmin;
        }

        private void PopulateUsage(RuntimeLogin login)
        {
            UsagePanel.Reset();
            UsagePanel.Section("Limits");
            double? fiveHour = RuntimeLoginText.FiveHour(_Usage);
            double? weekly = RuntimeLoginText.Weekly(_Usage);
            if (!fiveHour.HasValue && !weekly.HasValue)
            {
                // The dashboard's words for a login without plan limits to show; the grid keeps "-".
                UsagePanel.Row("Limits", T(RuntimeLoginText.NoLimitsWords(login)), t => t.Muted);
            }
            else
            {
                UsagePanel.Row("5-hour", UsageText(fiveHour));
                UsagePanel.Row("Weekly", UsageText(weekly));
            }

            if (_Usage == null || _Usage.Snapshots.Count == 0)
            {
                if (login.Mode != RuntimeLoginModeEnum.ApiKey)
                    UsagePanel.Row("Usage", T("No usage observed yet. Usage appears after a captain on this login runs or captures."), t => t.Muted);
                return;
            }

            foreach (UsageSnapshotView view in _Usage.Snapshots)
            {
                UsagePanel.Section((view.Provider ?? view.Runtime.ToString()) + (view.Stale ? " (" + T("Stale") + ")" : ""));
                UsagePanel.Row("Observed", Context.Loc.FormatRelative(view.ObservedUtc ?? view.CapturedUtc, Context.Clock.UtcNow));
                foreach (UsageWindow window in view.Windows)
                {
                    string label = T(RuntimeLoginText.WindowLabel(window)) + (String.IsNullOrEmpty(window.Model) ? "" : " (" + window.Model + ")");
                    string resets = window.ResetsUtc.HasValue ? "  " + T("resets") + " " + Context.Loc.FormatRelative(window.ResetsUtc.Value, Context.Clock.UtcNow) : "";
                    UsagePanel.Row(label, UsageText(window.UsedPercent) + resets);
                }
            }
        }

        private string UsageText(double? usedPercent)
        {
            // The bar fills with what is used; the words say both, as the dashboard's tooltip does.
            if (!usedPercent.HasValue) return T("Unknown");
            string used = RuntimeLoginText.Bar(usedPercent).Substring(0, RuntimeLoginText.BarCells);
            string usedText = Math.Round(Math.Max(0, Math.Min(100, usedPercent.Value))).ToString("0", CultureInfo.InvariantCulture) + "%";
            return used + " " + EntityUi.T(Context, "{{used}} used, {{left}} left", "used", usedText, "left", RuntimeLoginText.LeftPercent(usedPercent));
        }

        private void PopulateCaptains()
        {
            CaptainsPanel.Reset();
            CaptainsPanel.Section(T("Bound captains") + " (" + _CaptainTotal.ToString(CultureInfo.InvariantCulture) + ")");
            if (_Captains.Count == 0)
            {
                CaptainsPanel.Row("Captains", T("No captains use this login. Bind one from the captain's Edit form."), t => t.Muted);
                return;
            }

            foreach (Captain captain in _Captains)
            {
                string id = captain.Id;
                CaptainsPanel.Link(captain.Name, captain.State + "  " + id, () => Context.Navigate("/captains/" + Uri.EscapeDataString(id)));
            }
        }

        private void PopulateSignIn(RuntimeLogin login)
        {
            SignInPanel.Reset();
            if (!CanManage())
            {
                SignInPanel.Row("Sign-in", T("Only tenant administrators can see sign-in commands."), t => t.Muted);
                return;
            }

            if (_SignIn == null)
            {
                SignInPanel.Row("Sign-in", _SignInError ?? T("Sign-in commands are unavailable."), t => t.Warning);
                return;
            }

            RuntimeLoginForms.AppendSignIn(Context, SignInPanel, _SignIn);
        }

        private void RequestDelete()
        {
            RuntimeLogin? login = Entity;
            if (login == null || !CanManage()) return;
            string message = _CaptainTotal > 0
                ? EntityUi.T(Context, "Delete login \"{{name}}\"? Its {{count}} captain(s) return to the host default login. The account itself is not signed out.", "name", login.Name, "count", _CaptainTotal)
                : EntityUi.T(Context, "Delete login \"{{name}}\"? Any captains bound to it return to the host default login. The account itself is not signed out.", "name", login.Name);
            Context.Confirm("Delete Login", message, () =>
            {
                DeleteProgress.RunVoid(Context, "Deleting record", ct => Context.Client.RuntimeLogins.DeleteAsync(login.Id, null, true, ct), () =>
                {
                    EntityUi.Toast(Context, NotificationSeverityEnum.Warning, EntityUi.T(Context, "Login \"{{name}}\" deleted.", "name", login.Name));
                    Context.Navigate("/captains?tab=logins");
                }, "Delete failed.");
            }, "Delete");
        }

        #endregion
    }
}
