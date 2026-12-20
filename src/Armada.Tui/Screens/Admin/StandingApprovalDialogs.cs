namespace Armada.Tui.Screens.Admin
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Client;
    using Armada.Client.Localization;
    using Armada.Client.Models;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Turning a standing approval on, after the person reads what it allows, and revoking one. UI-thread only.
    /// </summary>
    public class StandingApprovalDialogs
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
        public StandingApprovalDialogs(TuiContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Read the employees, then open the form.
        /// </summary>
        /// <param name="saved">Called after it was turned on, or null.</param>
        public void Open(Action? saved = null)
        {
            ScreenOps.Run(_Context,
                () => ArmadaPaging.ReadAllAsync(new EmployeeEnumerateRequest { ExcludeRetired = true }, (q, ct) => _Context.Client.Employees.EnumerateAsync(q, ct)),
                employees => TurnOn(employees, saved), "The list could not be loaded.");
        }

        /// <summary>
        /// The form: whose requests, which kinds of act and a note. Saving asks again, in sentences, before anything is sent.
        /// </summary>
        /// <param name="employees">Employees a Team or Employee scope can name.</param>
        /// <param name="saved">Called after it was turned on, or null.</param>
        /// <returns>The shown form.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="employees"/> is null.</exception>
        public FormModal TurnOn(IReadOnlyList<Employee> employees, Action? saved = null)
        {
            ArgumentNullException.ThrowIfNull(employees);
            FormView form = new FormView();
            SelectField<StandingApprovalScopeEnum> scope = form.AddField("Whose requests", new SelectField<StandingApprovalScopeEnum> { ModalHost = _Context.Modals, PickerTitle = "Whose requests" });
            scope.Options = new[] { StandingApprovalScopeEnum.Employee, StandingApprovalScopeEnum.Team, StandingApprovalScopeEnum.Tenant }
                .Select(s => new SelectOption<StandingApprovalScopeEnum>(s, _Context.Loc.T(StandingApprovalWords.Scope(s)))).ToList();
            scope.SetValue(StandingApprovalScopeEnum.Employee);
            SelectField<string> employee = form.AddField("Employee", new SelectField<string> { ModalHost = _Context.Modals, PickerTitle = "Employee", Placeholder = "Choose" });
            employee.Options = employees.OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase).Select(e => new SelectOption<string>(e.Id, e.Name)).ToList();
            Dictionary<HostCommandActKindEnum, CheckField> acts = new Dictionary<HostCommandActKindEnum, CheckField>();
            foreach (HostCommandActKindEnum act in Enum.GetValues<HostCommandActKindEnum>())
                acts[act] = form.AddField("", new CheckField(StandingApprovalWords.Act(act)));
            InputField reason = form.AddField("Note (optional)", new InputField());
            scope.ValueChanged += (s, e) => employee.Visible = scope.Value != StandingApprovalScopeEnum.Tenant;
            form.MarkClean();
            form.Scope.FocusFirst();
            FormModal modal = new FormModal("Turn on auto-approve", form, _Context, "Turn On")
            {
                ContentWidth = 100,
                // The kinds of act carry no label, so their long names keep the width of the form.
                Intro = _Context.Loc.T(StandingApprovalWords.InYourName) + "\n" + _Context.Loc.T("You will be asked for your password. You can revoke it at any time, without a password.")
                    + "\n\n" + _Context.Loc.T("Choose whose requests are approved at once, and for what.")
            };
            modal.Submit = () =>
            {
                List<HostCommandActKindEnum> chosen = acts.Where(a => a.Value.Value).Select(a => a.Key).ToList();
                if (scope.Value != StandingApprovalScopeEnum.Tenant && String.IsNullOrEmpty(employee.Value)) return "Choose an employee.";
                if (chosen.Count == 0) return "Choose what is approved at once.";
                StandingApprovalRequest request = new StandingApprovalRequest
                {
                    Scope = scope.Value,
                    EmployeeId = scope.Value == StandingApprovalScopeEnum.Tenant ? null : employee.Value,
                    Acts = chosen,
                    Reason = String.IsNullOrWhiteSpace(reason.Value) ? null : reason.Value.Trim()
                };
                string who = Who(request);
                string what = String.Join("; ", chosen.Select(a => _Context.Loc.T(StandingApprovalWords.Act(a))));
                // The modal closes first; the question is the last step before the server is asked.
                _Context.Confirm("Turn on auto-approve?",
                    _Context.Loc.T("From now on, when {{who}} asks to do this, it is approved at once in your name and nobody is asked: {{acts}}. A command can read everything the account of its host can read.", LocalizationArgs.Of("who", who, "acts", what)),
                    () => ScreenOps.Run(_Context, () => _Context.Client.Authority.CreateStandingApprovalAsync(request), _ =>
                    {
                        ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, "Auto-approve is on.");
                        saved?.Invoke();
                    }, "Auto-approve was not turned on."), "Turn On");
                return null;
            };
            _Context.Modals.Show(modal, _ => { });
            return modal;
        }

        /// <summary>
        /// Revoke a standing approval, after a question. No password is asked.
        /// </summary>
        /// <param name="approval">Standing approval.</param>
        /// <param name="revoked">Called after it was revoked, or null.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="approval"/> is null.</exception>
        public void Revoke(StandingApproval approval, Action? revoked = null)
        {
            ArgumentNullException.ThrowIfNull(approval);
            _Context.Confirm("Revoke auto-approve?", _Context.Loc.T("From now on these requests wait for a person again. What it already approved stays done."),
                () => ScreenOps.Run(_Context, () => _Context.Client.Authority.RevokeStandingApprovalAsync(approval.Id), _ =>
                {
                    ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, "Auto-approve is off for this one. New requests wait for a person again.");
                    revoked?.Invoke();
                }, "It was not revoked."), "Revoke");
        }

        /// <summary>
        /// Whose requests a standing approval answers, with the employee's name.
        /// </summary>
        /// <param name="approval">Standing approval.</param>
        /// <returns>Translated text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="approval"/> is null.</exception>
        public string Name(StandingApproval approval)
        {
            ArgumentNullException.ThrowIfNull(approval);
            return Who(new StandingApprovalRequest { Scope = approval.Scope, EmployeeId = approval.EmployeeId });
        }

        #endregion

        #region Private-Methods

        private string Who(StandingApprovalRequest request)
        {
            string name = _Context.Names.Employee(request.EmployeeId) ?? request.EmployeeId ?? "-";
            switch (request.Scope)
            {
                case StandingApprovalScopeEnum.Tenant: return _Context.Loc.T("Every employee of this tenant");
                case StandingApprovalScopeEnum.Team: return _Context.Loc.T("{{name}} and everyone below it", LocalizationArgs.Of("name", name));
                default: return name;
            }
        }

        #endregion
    }
}
