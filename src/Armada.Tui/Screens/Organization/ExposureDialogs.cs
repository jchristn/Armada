namespace Armada.Tui.Screens.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Modals;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Changes who outside its organization can reach an employee. The confirmation says what becomes reachable, at which
    /// address and by whom; nothing is sent before it. Use on the UI loop thread.
    /// </summary>
    public class ExposureDialogs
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
        public ExposureDialogs(TuiContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Whether the person may change who reaches an employee: its owner and the administrators may, and a retired employee
        /// stays closed.
        /// </summary>
        /// <param name="session">Session.</param>
        /// <param name="employee">Employee.</param>
        /// <returns>True when the server would accept a change.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static bool CanChange(SessionService session, Employee employee)
        {
            ArgumentNullException.ThrowIfNull(session);
            ArgumentNullException.ThrowIfNull(employee);
            if (employee.Status == EmployeeStatusEnum.Retired) return false;
            if (session.IsGlobalAdmin || session.IsTenantAdmin) return true;
            string? me = session.Identity?.User?.Id;
            return !String.IsNullOrEmpty(me) && me == (employee.OwnerUserId ?? employee.CreatedByUserId);
        }

        /// <summary>
        /// Read an employee and ask who can reach it.
        /// </summary>
        /// <param name="employeeId">Employee id.</param>
        /// <param name="changed">Called after a change.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="employeeId"/> is null.</exception>
        public void Change(string employeeId, Action? changed = null)
        {
            ArgumentNullException.ThrowIfNull(employeeId);
            ScreenOps.Run(_Context, () => _Context.Client.Employees.GetAsync(employeeId), employee =>
            {
                if (employee != null) Change(employee, changed);
            }, "The details could not be loaded.");
        }

        /// <summary>
        /// Ask who can reach an employee, then confirm what that opens or closes.
        /// </summary>
        /// <param name="employee">Employee.</param>
        /// <param name="changed">Called after a change.</param>
        /// <returns>The form.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="employee"/> is null.</exception>
        public FormModal Change(Employee employee, Action? changed = null)
        {
            ArgumentNullException.ThrowIfNull(employee);
            FormView form = new FormView();
            SelectField<EmployeeExposureEnum> who = form.AddField("Open to", new SelectField<EmployeeExposureEnum>());
            who.ModalHost = _Context.Modals;
            who.PickerTitle = "Who can reach it";
            who.Options = Enum.GetValues<EmployeeExposureEnum>().Select(e => new SelectOption<EmployeeExposureEnum>(e, _Context.Loc.T(ExposureText.Name(e)), _Context.Loc.T(ExposureText.Summary(e)))).ToList();
            who.SetValue(employee.Exposure);
            form.MarkClean();
            form.Scope.FocusFirst();
            AgentCardDetail? card = null;
            List<A2APeer>? peers = null;
            FormModal modal = new FormModal("Who can reach it", form, _Context, "Continue")
            {
                Intro = employee.Name + ". " + _Context.Loc.T("Outside callers use A2A, the protocol agents talk to each other with. You see what opens before anything changes.")
            };
            modal.SubmitAsync = async () =>
            {
                if (who.Value == employee.Exposure) return "That is how it is now. Choose a different answer.";
                card = await ReadOrNullAsync(() => _Context.Client.AgentCards.GetAsync(employee.Id)).ConfigureAwait(false);
                peers = await ReadOrNullAsync<List<A2APeer>>(async () => await PeerDialogs.ActivePeersAsync(_Context.Client).ConfigureAwait(false)).ConfigureAwait(false);
                return null;
            };
            _Context.Modals.Show(modal, result =>
            {
                if (!(result is bool ok) || !ok) return;
                EmployeeExposureEnum chosen = who.Value;
                bool raises = ExposureText.Raises(employee.Exposure, chosen);
                _Context.Confirm(raises ? "Open it to the outside?" : "Close it to the outside?", ExposureText.Change(_Context.Loc, employee, chosen, card, peers), () =>
                    ScreenOps.Run(_Context, () => _Context.Client.A2AManagement.SetExposureAsync(employee.Id, chosen), _ =>
                    {
                        ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, "{{name}} is open to: {{who}}.", LocalizationArgs.Of("name", employee.Name, "who", _Context.Loc.T(ExposureText.Name(chosen))));
                        changed?.Invoke();
                    }, "Who can reach it could not be changed."), raises ? "Open|verb" : "Close");
            });
            return modal;
        }

        #endregion

        #region Private-Methods

        // What cannot be read is said in the confirmation; it does not stop the person.
        private static async Task<T?> ReadOrNullAsync<T>(Func<Task<T?>> read) where T : class
        {
            try
            {
                return await read().ConfigureAwait(false);
            }
            catch (ArmadaApiException)
            {
                return null;
            }
        }

        #endregion
    }
}
