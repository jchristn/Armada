namespace Armada.Tui.Screens.Guards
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
    using Armada.Core.Services;
    using Armada.Tui.Input;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Settings, Guards, Limits: every limit in force for the tenant or for one executive's team, how much is used, what
    /// happens at the limit and where the limit was set. An admin changes one with Enter. UI-thread only.
    /// </summary>
    public class GuardsScreen : GridScreen<GuardLimitRow>
    {
        #region Public-Members

        /// <summary>
        /// Whose limits are shown: the tenant's, or an executive's.
        /// </summary>
        public SelectField<string> For { get; } = new SelectField<string>();

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Matched route.</param>
        /// <param name="context">TUI context.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public GuardsScreen(RouteMatch route, TuiContext context)
            : base(route, context, "Limits", "Guards stop work that employees keep each other busy with. Work you send out yourself never counts.", "guards", r => r.Limit.Setting)
        {
            Header.AddButton("Refresh", Refresh, "F5");
            AddFixed(Header, w => Header.HeightFor(w));
            FilterStrip filters = new FilterStrip();
            For.ModalHost = context.Modals;
            For.PickerTitle = "Limits for";
            For.Options = new List<SelectOption<string>> { Everyone() };
            For.SetValue("");
            if (route.Query.TryGetValue("employee", out string? employee) && !String.IsNullOrEmpty(employee))
            {
                For.Options.Add(new SelectOption<string>(employee, context.Names.Employee(employee) ?? employee));
                For.SetValue(employee);
            }

            For.ValueChanged += (s, e) => Grid.Reload();
            filters.Add("Limits for", For, 32);
            AddFixed(filters, w => filters.HeightFor(w));
            Grid.AddColumn(new GridColumn<GuardLimitRow>("guard", "What is limited", Label) { Weight = 4, MinWidth = 20, Primary = true, Style = (r, t) => t.Link });
            Grid.AddColumn(new GridColumn<GuardLimitRow>("limit", "Limit", r => GuardText.Limit(Context.Loc, r.Limit)) { Weight = 2, MinWidth = 13, Style = (r, t) => r.Limit.Enabled ? t.Text : t.Warning });
            Grid.AddColumn(new GridColumn<GuardLimitRow>("used", "Used", r => r.Limit.Used.HasValue ? Context.Loc.FormatNumber(r.Limit.Used.Value) : "-") { Width = 8, Style = (r, t) => r.Limit.Enabled && r.Limit.Used >= r.Limit.Limit ? t.Warning : t.Muted });
            Grid.AddColumn(new GridColumn<GuardLimitRow>("action", "When it is reached", r => Context.Loc.T(GuardText.Action(r.Guard.Action))) { Weight = 4, MinWidth = 18 });
            Grid.AddColumn(new GridColumn<GuardLimitRow>("source", "Where it was set", Source) { Weight = 3, MinWidth = 14, Style = (r, t) => r.Limit.Source == GuardLimitScopeEnum.Server ? t.Muted : t.Accent });
            Grid.EmptyText = "This server has no limits.";
            Grid.MultiSelect = false;
            Grid.ShowPagingBar = false;
            Grid.Loader = LoadAsync;
            BindPreferences(null, false, 50);
            AddFill(Grid);
            Scope.Focus(Grid);
            Grid.Reload();
            _ = ScreenOps.Quiet(Context, () => ArmadaPaging.ReadAllAsync(new EmployeeEnumerateRequest { HasOffice = true, ExcludeRetired = true }, (q, ct) => Context.Client.Employees.EnumerateAsync(q, ct)), Offer);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Change a limit: what it is for, whether it is on, and the number.
        /// </summary>
        /// <param name="row">Row.</param>
        /// <returns>The shown form.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="row"/> is null.</exception>
        public FormModal Change(GuardLimitRow row)
        {
            ArgumentNullException.ThrowIfNull(row);
            string? employee = String.IsNullOrEmpty(For.Value) ? null : For.Value;
            GuardSetting? setting = GuardSettingCatalog.Find(row.Limit.Setting);
            FormView form = new FormView();
            // A team's limit can only be stricter, so only the tenant's can be switched off, and only where the guard allows it.
            ToggleField? on = employee == null && setting?.OnWith == null && row.Limit.Setting != GuardSettingCatalog.ReviewRounds ? form.AddField("In force", new ToggleField(row.Limit.Enabled)) : null;
            InputField limit = form.AddField("Limit", new InputField { Value = row.Limit.Limit.ToString(CultureInfo.InvariantCulture) }, setting?.HigherIsStricter == true ? "A higher number is stricter." : "A lower number is stricter.");
            form.MarkClean();
            form.Scope.Focus(limit);
            FormModal modal = new FormModal("Change the limit", form, Context, "Save")
            {
                Intro = Label(row) + "\n" + Context.Loc.T(GuardText.Help(row.Guard.Guard)) + " " + Context.Loc.T("At the limit:") + " " + Context.Loc.T(GuardText.Action(row.Guard.Action)) + "\n" + Context.Loc.T("For:") + " " + (For.Selected?.Label ?? Context.Loc.T("Everyone in this tenant"))
            };
            modal.SubmitAsync = async () =>
            {
                bool off = on != null && !on.Value;
                if (!Int64.TryParse(limit.Value?.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out long number) || number < 1) return "Enter a whole number above zero.";
                await Context.Client.Guards.SetAsync(new GuardSetRequest { Setting = row.Limit.Setting, Enabled = on == null ? null : !off, Limit = number, EmployeeId = employee }).ConfigureAwait(false);
                return null;
            };
            Context.Modals.Show(modal, result =>
            {
                if (!(result is bool ok) || !ok) return;
                ScreenOps.Toast(Context, NotificationSeverityEnum.Success, "The limit is changed.");
                Refresh();
            });
            return modal;
        }

        /// <summary>
        /// Take back a limit set here, so that the one above it applies.
        /// </summary>
        /// <param name="row">Row.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="row"/> is null.</exception>
        public void Clear(GuardLimitRow row)
        {
            ArgumentNullException.ThrowIfNull(row);
            string? employee = String.IsNullOrEmpty(For.Value) ? null : For.Value;
            Context.Confirm("Take back this limit?", Label(row) + "\n" + Context.Loc.T(employee == null ? "The default of this server applies again." : "The limit of the tenant applies again."), () =>
                ScreenOps.Run(Context, () => Context.Client.Guards.ClearAsync(row.Limit.Setting, employee), _ =>
                {
                    ScreenOps.Toast(Context, NotificationSeverityEnum.Success, "The limit is taken back.");
                    Refresh();
                }, "The limit could not be taken back."), "Take Back");
        }

        /// <summary>
        /// Everything about a limit, in sentences.
        /// </summary>
        /// <param name="row">Row.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="row"/> is null.</exception>
        public void Explain(GuardLimitRow row)
        {
            ArgumentNullException.ThrowIfNull(row);
            ScreenOps.ShowText(Context, Label(row), String.Join("\n\n", new[]
            {
                Context.Loc.T(GuardText.Help(row.Guard.Guard)),
                Context.Loc.T("Limit") + ": " + GuardText.Limit(Context.Loc, row.Limit) + (row.Limit.Used.HasValue ? "\n" + Context.Loc.T("Used") + ": " + Context.Loc.FormatNumber(row.Limit.Used.Value) : ""),
                Context.Loc.T("At the limit:") + " " + Context.Loc.T(GuardText.Action(row.Guard.Action)),
                Context.Loc.T(row.Guard.Advice),
                Source(row)
            }));
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc />
        protected override void OnActivate(GuardLimitRow row)
        {
            Explain(row);
        }

        /// <inheritdoc />
        protected override IEnumerable<ActionMenuItem> RowMenu(GuardLimitRow row)
        {
            List<ActionMenuItem> items = new List<ActionMenuItem>
            {
                new ActionMenuItem("Explain", () => Explain(row), "Enter"),
                new ActionMenuItem("Change Limit", () => Change(row), "e"),
                new ActionMenuItem("Limits Reached", () => Context.Navigate(FeedbackLinks.Trips() + "&guard=" + row.Guard.Guard))
            };
            if (SetHere(row)) items.Add(new ActionMenuItem("Take Back", () => Clear(row), "x"));
            return items.Concat(base.RowMenu(row));
        }

        /// <inheritdoc />
        protected override string JsonTitle(GuardLimitRow row)
        {
            return Context.Loc.T("Limit") + ": " + row.Limit.Setting;
        }

        /// <inheritdoc />
        protected override IEnumerable<ArmadaCommand> ExtraCommands()
        {
            return new List<ArmadaCommand>
            {
                Command(ScreenKey + ".change", "Change Limit", () => { if (Grid.Current != null) Change(Grid.Current); }, () => Grid.Current != null, "e"),
                Command(ScreenKey + ".clear", "Take Back", () => { if (Grid.Current != null) Clear(Grid.Current); }, () => Grid.Current != null && SetHere(Grid.Current), "x")
            };
        }

        #endregion

        #region Private-Methods

        private SelectOption<string> Everyone()
        {
            return new SelectOption<string>("", Context.Loc.T("Everyone in this tenant"));
        }

        private void Offer(List<Employee> executives)
        {
            string chosen = For.Value ?? "";
            List<SelectOption<string>> options = new List<SelectOption<string>> { Everyone() };
            options.AddRange(executives.OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase).Select(e => new SelectOption<string>(e.Id, Context.Loc.T("The team of {{name}}", LocalizationArgs.Of("name", e.Name)))));
            if (chosen.Length > 0 && options.All(o => o.Value != chosen)) options.Add(For.Selected!);
            For.Options = options;
            For.SetValue(chosen);
        }

        private bool SetHere(GuardLimitRow row)
        {
            return row.Limit.Source == (String.IsNullOrEmpty(For.Value) ? GuardLimitScopeEnum.Tenant : GuardLimitScopeEnum.Subtree);
        }

        private string Label(GuardLimitRow row)
        {
            string setting = GuardText.Setting(row.Limit.Setting);
            string name = Context.Loc.T(GuardText.Name(row.Guard.Guard));
            return setting.Length == 0 ? name : name + ": " + Context.Loc.T(setting);
        }

        private string Source(GuardLimitRow row)
        {
            return Context.Loc.T(GuardText.Source(row.Limit.Source));
        }

        private async Task<GridPage<GuardLimitRow>> LoadAsync(GridQuery query, CancellationToken token)
        {
            GuardsInForce? inForce = await Context.Client.Guards.ExplainAsync(null, String.IsNullOrEmpty(For.Value) ? null : For.Value, null, token).ConfigureAwait(false);
            List<GuardLimitRow> rows = (inForce?.Guards ?? new List<GuardExplanation>()).SelectMany(g => g.Limits.Select(l => new GuardLimitRow(g, l))).ToList();
            return new GridPage<GuardLimitRow>(rows, rows.Count);
        }

        #endregion
    }
}
