namespace Armada.Tui.Freezes
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Placing and releasing a freeze. Placing asks what to freeze and why, counts what it holds, and then asks for a
    /// confirmation. Use on the UI loop thread.
    /// </summary>
    public class FreezeDialogs
    {
        #region Private-Members

        private readonly TuiContext _Context;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">Services.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
        public FreezeDialogs(TuiContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// What can be frozen from the current screen: the employee or the lineage it shows, then all work, then, for a server
        /// administrator, the whole server.
        /// </summary>
        /// <returns>Choices, the nearest first.</returns>
        public List<FreezeChoice> Choices()
        {
            List<FreezeChoice> choices = new List<FreezeChoice>();
            RouteMatch? route = _Context.Router.Current;
            string? employee = null;
            if (route != null && route.Route.ScreenName == "EmployeeScreen") employee = route.Param("id");
            else if (route != null && route.Route.ScreenName == "AskScreen") employee = _Context.Ask?.ConversationExecutiveId;
            if (employee != null) choices.AddRange(ForEmployee(employee, _Context.Names.Employee(employee) ?? employee));

            if (route != null && route.Route.ScreenName == "LineageScreen") choices.Add(new FreezeChoice(FreezeScopeEnum.Lineage, route.Param("id"), route.Param("id")));
            choices.Add(new FreezeChoice(FreezeScopeEnum.Tenant));
            if (_Context.Session.IsGlobalAdmin) choices.Add(new FreezeChoice(FreezeScopeEnum.Server));
            return choices;
        }

        /// <summary>
        /// What can be frozen for one employee: it with everyone below it, then it alone.
        /// </summary>
        /// <param name="employeeId">Employee.</param>
        /// <param name="name">Its name.</param>
        /// <returns>Choices, the subtree first.</returns>
        public static List<FreezeChoice> ForEmployee(string employeeId, string name)
        {
            return new List<FreezeChoice>
            {
                new FreezeChoice(FreezeScopeEnum.Subtree, employeeId, name),
                new FreezeChoice(FreezeScopeEnum.Employee, employeeId, name)
            };
        }

        /// <summary>
        /// Ask what to freeze and why.
        /// </summary>
        /// <param name="only">The one thing to freeze, or null for the choices of the current screen.</param>
        /// <returns>The form.</returns>
        public FormModal Ask(FreezeChoice? only = null)
        {
            return Ask(only != null ? new List<FreezeChoice> { only } : Choices());
        }

        /// <summary>
        /// Ask which of the given things to freeze, and why.
        /// </summary>
        /// <param name="choices">Choices, the one filled in first.</param>
        /// <returns>The form.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="choices"/> is null.</exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="choices"/> is empty.</exception>
        public FormModal Ask(List<FreezeChoice> choices)
        {
            ArgumentNullException.ThrowIfNull(choices);
            if (choices.Count == 0) throw new ArgumentException("At least one choice is required.", nameof(choices));
            FormView form = new FormView();
            SelectField<string> what = form.AddField("What to freeze", new SelectField<string>());
            what.ModalHost = _Context.Modals;
            what.PickerTitle = "What to freeze";
            what.Options = choices.Select(c => new SelectOption<string>(c.Key, FreezeText.Scope(_Context.Loc, c.Scope, c.Name))).ToList();
            what.SetValue(choices[0].Key);
            InputField reason = form.AddField("Reason", new InputField());
            ToggleField cancel = form.AddField("Running work", new ToggleField(false, "Stop it too"));
            form.MarkClean();
            // The nearest choice is filled in; what is left to say is why.
            form.Scope.Focus(reason);
            FreezePreview? preview = null;
            FreezeRequest request = new FreezeRequest();
            FormModal modal = new FormModal("Freeze", form, _Context, "Continue")
            {
                Intro = _Context.Loc.T("Nothing new starts until somebody releases the freeze.")
            };
            modal.SubmitAsync = async () =>
            {
                if (String.IsNullOrWhiteSpace(reason.Value)) return "Say why, so that others know when to release it.";
                FreezeChoice choice = choices.First(c => c.Key == what.Value);
                request = new FreezeRequest { Scope = choice.Scope, ScopeId = choice.ScopeId, Reason = reason.Value.Trim(), Cancel = cancel.Value };
                preview = await _Context.Client.Freezes.PreviewAsync(request).ConfigureAwait(false);
                return null;
            };
            _Context.Modals.Show(modal, result =>
            {
                if (result is bool ok && ok) Confirm(request, choices.First(c => c.Key == what.Value), preview?.Work ?? new FreezeWork());
            });
            return modal;
        }

        /// <summary>
        /// Ask for a reason, then release a freeze.
        /// </summary>
        /// <param name="freeze">Freeze.</param>
        /// <param name="released">Called on the UI loop after the release, or null.</param>
        /// <returns>The form.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="freeze"/> is null.</exception>
        public FormModal Release(Freeze freeze, Action? released = null)
        {
            ArgumentNullException.ThrowIfNull(freeze);
            FormView form = new FormView();
            InputField reason = form.AddField("Reason (optional)", new InputField());
            form.MarkClean();
            form.Scope.FocusFirst();
            FormModal modal = new FormModal("Release Freeze", form, _Context, "Release Freeze")
            {
                SubmitOnEnter = true,
                Intro = FreezeText.Scope(_Context.Loc, freeze.Scope, freeze.Scope == FreezeScopeEnum.Lineage ? freeze.ScopeId : _Context.Names.Employee(freeze.ScopeId)) + ". " + _Context.Loc.T("Waiting missions start again.")
            };
            modal.SubmitAsync = async () =>
            {
                await _Context.Client.Freezes.ReleaseAsync(freeze.Id, String.IsNullOrWhiteSpace(reason.Value) ? null : reason.Value.Trim()).ConfigureAwait(false);
                return null;
            };
            _Context.Modals.Show(modal, result =>
            {
                if (!(result is bool ok) || !ok) return;
                ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, "Freeze released.");
                _Context.Status.RefreshFreezes();
                released?.Invoke();
            });
            return modal;
        }

        #endregion

        #region Private-Methods

        private void Confirm(FreezeRequest request, FreezeChoice choice, FreezeWork work)
        {
            string running = request.Cancel
                ? _Context.Loc.T("Running work that is stopped: {{count}}.", LocalizationArgs.Of("count", work.RunningCount))
                : _Context.Loc.T("Running work that goes on to its end: {{count}}.", LocalizationArgs.Of("count", work.RunningCount));
            string message = FreezeText.Scope(_Context.Loc, choice.Scope, choice.Name) + "\n"
                + _Context.Loc.T("Waiting work that does not start: {{count}}.", LocalizationArgs.Of("count", work.HeldCount)) + "\n" + running;
            _Context.Confirm("Freeze now?", message, () => ScreenOps.Run(_Context, () => _Context.Client.Freezes.CreateAsync(request), detail =>
            {
                List<string> failures = detail?.Failures ?? new List<string>();
                if (failures.Count == 0) ScreenOps.Toast(_Context, NotificationSeverityEnum.Warning, "Frozen. New work waits until you release the freeze.");
                else ScreenOps.ShowText(_Context, _Context.Loc.T("Frozen, but some work could not be stopped"), String.Join("\n", failures));
                _Context.Status.RefreshFreezes();
            }, "The freeze could not be placed."), "Freeze");
        }

        #endregion
    }
}
