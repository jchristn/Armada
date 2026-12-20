namespace Armada.Tui.Screens.Guards
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Localization;
    using Armada.Client.Models;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Setting and clearing a budget. No figure is suggested: Armada limits nothing a person did not ask for. UI-thread only.
    /// </summary>
    public class BudgetDialogs
    {
        #region Private-Members

        private readonly TuiContext _Context;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">TUI context.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
        public BudgetDialogs(TuiContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Read who a budget can be for and the logins it can count, then open the form of a new budget.
        /// </summary>
        /// <param name="saved">Called after it was set, or null.</param>
        public void Open(Action? saved = null)
        {
            List<RuntimeLogin> logins = new List<RuntimeLogin>();
            ScreenOps.Run(_Context, async () =>
            {
                logins = await LoginsAsync().ConfigureAwait(false);
                return await ArmadaPaging.ReadAllAsync(new EmployeeEnumerateRequest { ExcludeRetired = true }, (q, ct) => _Context.Client.Employees.EnumerateAsync(q, ct)).ConfigureAwait(false);
            }, employees => Set(employees, logins, saved), "The list could not be loaded.");
        }

        /// <summary>
        /// The form of a new budget.
        /// </summary>
        /// <param name="employees">Employees it can be for.</param>
        /// <param name="logins">Logins it can count.</param>
        /// <param name="saved">Called after it was set, or null.</param>
        /// <returns>The shown form.</returns>
        /// <exception cref="ArgumentNullException">Thrown when a list is null.</exception>
        public FormModal Set(IReadOnlyList<Employee> employees, IReadOnlyList<RuntimeLogin> logins, Action? saved = null)
        {
            ArgumentNullException.ThrowIfNull(employees);
            ArgumentNullException.ThrowIfNull(logins);
            FormView form = new FormView();
            SelectField<BudgetScopeEnum> scope = Choice(form, "What it is for", new[] { BudgetScopeEnum.Tenant, BudgetScopeEnum.Subtree, BudgetScopeEnum.Employee, BudgetScopeEnum.Lineage }, BudgetWords.Scope);
            SelectField<string> employee = form.AddField("Employee", new SelectField<string> { ModalHost = _Context.Modals, PickerTitle = "Employee", Placeholder = "Choose", Visible = false });
            employee.Options = employees.OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase).Select(e => new SelectOption<string>(e.Id, e.Name)).ToList();
            InputField lineage = form.AddField("Lineage", new InputField { Placeholder = "lin_...", Visible = false });
            SelectField<BudgetMeasureEnum> measure = Choice(form, "What is counted", logins.Count > 0 ? Enum.GetValues<BudgetMeasureEnum>() : new[] { BudgetMeasureEnum.Tokens, BudgetMeasureEnum.Cost }, BudgetWords.Measure);
            SelectField<string> login = form.AddField("Login", new SelectField<string> { ModalHost = _Context.Modals, PickerTitle = "Login", Placeholder = "Choose", Visible = false });
            login.Options = logins.OrderBy(l => l.Name, StringComparer.OrdinalIgnoreCase).Select(l => new SelectOption<string>(l.Id, l.Name)).ToList();
            InputField amount = form.AddField("Amount", new InputField());
            SelectField<BudgetPeriodEnum> period = Choice(form, "For how long", BudgetWords.Periods(BudgetMeasureEnum.Tokens), BudgetWords.Period);
            SelectField<BudgetActionEnum> action = Choice(form, "When it is used up", Enum.GetValues<BudgetActionEnum>(), BudgetWords.Action);
            action.SetValue(BudgetActionEnum.Warn);
            InputField reason = form.AddField("Reason (optional)", new InputField());
            scope.ValueChanged += (s, e) =>
            {
                employee.Visible = scope.Value == BudgetScopeEnum.Employee || scope.Value == BudgetScopeEnum.Subtree;
                lineage.Visible = scope.Value == BudgetScopeEnum.Lineage;
            };
            measure.ValueChanged += (s, e) =>
            {
                login.Visible = measure.Value == BudgetMeasureEnum.Allowance;
                period.Options = Options(BudgetWords.Periods(measure.Value), BudgetWords.Period);
                if (!BudgetWords.Periods(measure.Value).Contains(period.Value)) period.SetValue(BudgetWords.Periods(measure.Value)[0]);
            };
            form.MarkClean();
            form.Scope.FocusFirst();
            FormModal modal = new FormModal("Set a budget", form, _Context, "Save")
            {
                Intro = _Context.Loc.T("Without a budget nothing is limited. Set one when you want to be told, or want work to wait.")
            };
            modal.SubmitAsync = async () =>
            {
                bool one = scope.Value == BudgetScopeEnum.Employee || scope.Value == BudgetScopeEnum.Subtree;
                string? scopeId = one ? employee.Value : scope.Value == BudgetScopeEnum.Lineage ? lineage.Value?.Trim() : null;
                if (scope.Value != BudgetScopeEnum.Tenant && String.IsNullOrEmpty(scopeId)) return "Choose what it is for.";
                if (measure.Value == BudgetMeasureEnum.Allowance && String.IsNullOrEmpty(login.Value)) return "Choose the login.";
                if (!TryAmount(amount.Value, out decimal limit)) return "Enter an amount above zero.";
                if (measure.Value == BudgetMeasureEnum.Allowance && limit > 100) return "A share of a login is at most 100 percent.";
                await _Context.Client.Budgets.SetAsync(new BudgetRequest
                {
                    Scope = scope.Value,
                    ScopeId = scopeId,
                    Measure = measure.Value,
                    LoginId = measure.Value == BudgetMeasureEnum.Allowance ? login.Value : null,
                    Period = period.Value,
                    Limit = limit,
                    Action = action.Value,
                    Reason = String.IsNullOrWhiteSpace(reason.Value) ? null : reason.Value.Trim()
                }).ConfigureAwait(false);
                return null;
            };
            return Show(modal, "The budget is set.", saved);
        }

        /// <summary>
        /// Change the amount of a budget.
        /// </summary>
        /// <param name="budget">Budget.</param>
        /// <param name="saved">Called after it was set, or null.</param>
        /// <returns>The shown form.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="budget"/> is null.</exception>
        public FormModal Change(Budget budget, Action? saved = null)
        {
            ArgumentNullException.ThrowIfNull(budget);
            FormView form = new FormView();
            InputField amount = form.AddField("Amount", new InputField { Value = budget.Limit.ToString("0.######", CultureInfo.InvariantCulture) });
            form.MarkClean();
            form.Scope.FocusFirst();
            FormModal modal = new FormModal("Change the budget", form, _Context, "Save")
            {
                SubmitOnEnter = true,
                Intro = Name(budget) + "\n" + _Context.Loc.T(BudgetWords.Measure(budget.Measure)) + ", " + _Context.Loc.T(BudgetWords.Period(budget.Period))
            };
            modal.SubmitAsync = async () =>
            {
                if (!TryAmount(amount.Value, out decimal limit)) return "Enter an amount above zero.";
                if (budget.Measure == BudgetMeasureEnum.Allowance && limit > 100) return "A share of a login is at most 100 percent.";
                await _Context.Client.Budgets.SetAsync(new BudgetRequest { Scope = budget.Scope, ScopeId = budget.ScopeId, Measure = budget.Measure, LoginId = budget.LoginId, Period = budget.Period, Limit = limit, Action = budget.Action, Reason = budget.Reason }).ConfigureAwait(false);
                return null;
            };
            return Show(modal, "The budget is set.", saved);
        }

        /// <summary>
        /// Clear a budget, after a question.
        /// </summary>
        /// <param name="budget">Budget.</param>
        /// <param name="cleared">Called after it was cleared, or null.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="budget"/> is null.</exception>
        public void Clear(Budget budget, Action? cleared = null)
        {
            ArgumentNullException.ThrowIfNull(budget);
            string freeze = String.IsNullOrEmpty(budget.Status?.FreezeId) ? "" : "\n" + _Context.Loc.T("What it froze stays frozen until you release it.");
            _Context.Confirm("Clear this budget?", Name(budget) + freeze, () => ScreenOps.Run(_Context, () => _Context.Client.Budgets.ClearAsync(budget.Id), _ =>
            {
                ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, "The budget is cleared.");
                cleared?.Invoke();
            }, "The budget could not be cleared."), "Clear Budget");
        }

        /// <summary>
        /// What a budget is for, with the name of the employee or the lineage.
        /// </summary>
        /// <param name="budget">Budget.</param>
        /// <returns>Translated text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="budget"/> is null.</exception>
        public string Name(Budget budget)
        {
            ArgumentNullException.ThrowIfNull(budget);
            switch (budget.Scope)
            {
                case BudgetScopeEnum.Employee: return _Context.Names.Employee(budget.ScopeId) ?? "-";
                case BudgetScopeEnum.Subtree: return _Context.Loc.T("The team of {{name}}", LocalizationArgs.Of("name", _Context.Names.Employee(budget.ScopeId)));
                case BudgetScopeEnum.Lineage: return _Context.Loc.T("Lineage") + " " + budget.ScopeId;
                default: return _Context.Loc.T("Everything in this tenant");
            }
        }

        #endregion

        #region Private-Methods

        // Digits with a decimal point; a separator would read 1,5 as fifteen.
        private static bool TryAmount(string? text, out decimal amount)
        {
            return Decimal.TryParse(text?.Trim(), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out amount) && amount > 0;
        }

        private async Task<List<RuntimeLogin>> LoginsAsync()
        {
            try
            {
                return (await ArmadaPaging.ReadWholeAsync(new RuntimeLoginQuery { MaxResults = 1000 }, _Context.Client.RuntimeLogins.ListAsync).ConfigureAwait(false))?.Objects ?? new List<RuntimeLogin>();
            }
            catch (ArmadaApiException)
            {
                // A person who may not read the logins can still set a budget in tokens or dollars.
                return new List<RuntimeLogin>();
            }
        }

        private List<SelectOption<TValue>> Options<TValue>(IEnumerable<TValue> values, Func<TValue, string> name)
        {
            return values.Select(v => new SelectOption<TValue>(v, _Context.Loc.T(name(v)))).ToList();
        }

        private SelectField<TValue> Choice<TValue>(FormView form, string label, IReadOnlyList<TValue> values, Func<TValue, string> name)
        {
            SelectField<TValue> field = form.AddField(label, new SelectField<TValue> { ModalHost = _Context.Modals, PickerTitle = label });
            field.Options = Options(values, name);
            field.SetValue(values[0]);
            return field;
        }

        private FormModal Show(FormModal modal, string toast, Action? done)
        {
            _Context.Modals.Show(modal, result =>
            {
                if (!(result is bool ok) || !ok) return;
                ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, toast);
                done?.Invoke();
            });
            return modal;
        }

        #endregion
    }
}
