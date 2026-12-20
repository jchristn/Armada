namespace Armada.Tui.Screens.Organization
{
    using System;
    using Armada.Client.Localization;
    using Armada.Core.Models;
    using Armada.Tui.Modals;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Dialogs that set and cancel a one-time wake. Not thread-safe; use on the UI thread.
    /// </summary>
    public class OneTimeWakeDialogs
    {
        private readonly TuiContext _Context;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">Services.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
        public OneTimeWakeDialogs(TuiContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
        }

        /// <summary>
        /// Ask what for and when, then set the wake.
        /// </summary>
        /// <param name="employee">Employee to wake.</param>
        /// <param name="set">Called once it is set.</param>
        /// <returns>The dialog.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="employee"/> is null.</exception>
        public FormModal Schedule(Employee employee, Action? set = null)
        {
            ArgumentNullException.ThrowIfNull(employee);
            FormFields fields = new FormFields(_Context);
            TextAreaField note = fields.Area("What it should look at or do", "", 4);
            InputField after = fields.Line("Wake it after", "1h", "Such as 30m, 2h or 1d; at most 30d.");
            Wake? made = null;
            FormModal modal = fields.Dialog("Wake it once", "Set the wake", _Context.Loc.T("It wakes one time and looks at what you write. For something it should look after again and again, add a standing order."));
            modal.SubmitAsync = async () =>
            {
                if (String.IsNullOrWhiteSpace(note.Value)) return "Write what it should look at or do then.";
                int? minutes = WakeText.ParseLength(after.Value);
                if (minutes == null) return "Enter a time such as 30m, 2h or 1d.";
                made = await _Context.Client.Wakes.ScheduleAsync(new ScheduleWakeRequest { EmployeeId = employee.Id, Note = note.Value.Trim(), AfterMinutes = minutes }).ConfigureAwait(false);
                return null;
            };
            _Context.Modals.Show(modal, result =>
            {
                if (!(result is bool ok) || !ok) return;
                ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, "It wakes {{when}}.", LocalizationArgs.Of("when", WakeText.Until(_Context, made?.DueUtc)));
                set?.Invoke();
            });
            return modal;
        }

        /// <summary>
        /// Cancel a wake that waits, after a confirmation.
        /// </summary>
        /// <param name="wake">Wake.</param>
        /// <param name="cancelled">Called once it is cancelled.</param>
        /// <returns>The dialog.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="wake"/> is null.</exception>
        public ConfirmDialog Cancel(Wake wake, Action? cancelled = null)
        {
            ArgumentNullException.ThrowIfNull(wake);
            return _Context.Confirm("Cancel this wake?", _Context.Loc.T("The employee does not wake for it. You can set a new one at any time."), () => ScreenOps.Run(_Context, () => _Context.Client.Wakes.CancelAsync(wake.Id), _ =>
            {
                ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, "The wake is cancelled.");
                cancelled?.Invoke();
            }, "The wake could not be cancelled."), "Cancel the wake", cancelLabel: "Keep it");
        }
    }
}
