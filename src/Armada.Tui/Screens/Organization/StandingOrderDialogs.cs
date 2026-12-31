namespace Armada.Tui.Screens.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Dialogs that write a standing order and start, pause or wake it. What the schedule may not be is said in the
    /// person's language before anything is sent. Not thread-safe; use on the UI thread.
    /// </summary>
    public class StandingOrderDialogs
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
        public StandingOrderDialogs(TuiContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Load the choices, then ask for a new order or for changes to one.
        /// </summary>
        /// <param name="order">Order to change, or null for a new one.</param>
        /// <param name="saved">Called with the order once it is stored.</param>
        /// <param name="employeeId">Employee a new order starts with, or null.</param>
        public void Open(StandingOrder? order = null, Action<StandingOrder>? saved = null, string? employeeId = null)
        {
            ScreenOps.Run(_Context, () => StandingOrderLookups.ChoicesAsync(_Context.Client), choices => Open(order, choices, saved, employeeId), "The list could not be loaded.");
        }

        /// <summary>
        /// Ask for a new order, or for changes to one.
        /// </summary>
        /// <param name="order">Order to change, or null for a new one.</param>
        /// <param name="choices">What the form offers.</param>
        /// <param name="saved">Called with the order once it is stored.</param>
        /// <param name="employeeId">Employee a new order starts with, or null.</param>
        /// <returns>The dialog.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="choices"/> is null.</exception>
        public FormModal Open(StandingOrder? order, WorkChoices choices, Action<StandingOrder>? saved = null, string? employeeId = null)
        {
            ArgumentNullException.ThrowIfNull(choices);
            StandingOrderDefinition now = order?.Definition ?? new StandingOrderDefinition { TimeZone = LocalZone() };
            FormFields fields = new FormFields(_Context);
            SelectField<string>? employee = order != null ? null
                : fields.Choose("Who keeps an eye on it?", employeeId ?? "", choices.Employees.Select(e => new SelectOption<string>(e.Id, e.Name, EmployeeLabel.JobTitle(e.Name, e.Title) ?? "")));
            TextAreaField objective = fields.Area("What should it keep an eye on?", now.Objective, 3, "In your own words, for example: keep the nightly build green and tell me when it breaks.");
            InputField title = fields.Line("Title (optional)", now.Title, null, "The first line of the above");
            TextAreaField healthy = fields.Area("What does good look like? (optional)", now.Healthy, 2);
            TextAreaField mayDo = fields.Area("What may it do about it? (optional)", now.MayDo, 2, "This gives no permission: it still asks for whatever it may not do by itself.");
            InputField escalate = fields.Line("When should it come to you? (optional)", now.EscalateTo);
            SelectField<string> schedule = fields.Choose("When it wakes", now.Schedule.ToString(), new[]
            {
                fields.Option(nameof(StandingOrderScheduleEnum.Interval), "Regularly, less often while nothing happens"),
                fields.Option(nameof(StandingOrderScheduleEnum.Cron), "At set times")
            });
            InputField min = fields.Line("At most every", WakeText.Typed(now.MinIntervalMinutes), "Such as 30m, 2h or 1d; at least 5 minutes. Empty uses 15m or your server's setting.");
            InputField max = fields.Line("At least every", WakeText.Typed(now.MaxIntervalMinutes), "At most 7d. Empty uses 1d or your server's setting.");
            InputField cron = fields.Line("Cron expression", now.CronExpression, "Minute, hour, day, month, weekday: \"0 7 * * 1-5\" is seven in the morning on weekdays.");
            InputField zone = fields.Line("Time zone", now.TimeZone, null, "UTC");
            SelectField<string> action = fields.Choose("What a wake does", now.Action.ToString(), new[]
            {
                fields.Option(nameof(StandingOrderActionEnum.Wake), "Wakes the employee, which decides what to do"),
                fields.Option(nameof(StandingOrderActionEnum.Dispatch), "Sends the same work to a vessel each time")
            });
            SelectField<string> vessel = fields.Choose("Vessel", now.VesselId, choices.Vessels.Select(v => new SelectOption<string>(v.Id, v.Name)));
            WorkerChoice stands = WorkerChoice.Of(now.Pipeline, now.WorkEmployeeId, now.WorkDuty);
            SelectField<string> worker = fields.Choose("Who does the work", stands.Value, new[] { fields.Option("", "The default pipeline of the vessel") }
                .Concat(WorkerChoice.Options(_Context.Loc.T, choices.Employees, choices.Pipelines.Select(p => new SelectOption<string>(p.Name, p.Name)), stands)), WorkerChoice.Hint);
            TextAreaField instructions = fields.Area("Instructions (optional)", now.Instructions, 2);
            SelectField<string> missed = fields.Choose("After the server was down", now.CatchUp.ToString(), new[]
            {
                fields.Option(nameof(WakeCatchUpEnum.Skip), "Waits for the next time"),
                fields.Option(nameof(WakeCatchUpEnum.RunOnce), "Wakes once for what it missed")
            });
            ToggleField? start = order != null ? null : fields.Toggle("Turn it on", true, "It first wakes when its schedule says. Off keeps it as a draft that does not wake");
            InputField? reason = order == null ? null : fields.Line("Reason (optional)", "");

            void Follow()
            {
                bool set = schedule.Value == nameof(StandingOrderScheduleEnum.Cron);
                min.Visible = !set;
                max.Visible = !set;
                cron.Visible = set;
                zone.Visible = set;
                bool runs = action.Value == nameof(StandingOrderActionEnum.Dispatch);
                vessel.Visible = runs;
                worker.Visible = runs;
                instructions.Visible = runs;
            }

            schedule.ValueChanged += (s, e) => Follow();
            action.ValueChanged += (s, e) => Follow();
            Follow();

            StandingOrder? stored = null;
            FormModal modal = fields.Dialog(order == null ? "New standing order" : "Change the standing order", order == null ? "Create" : "Save",
                _Context.Loc.T("A standing order lets an employee look after something by itself. Every wake runs an agent and uses your allowance."));
            modal.SubmitAsync = async () =>
            {
                if (employee != null && String.IsNullOrEmpty(employee.Value)) return "Choose an employee.";
                if (String.IsNullOrWhiteSpace(objective.Value)) return "Say what it should keep an eye on.";
                StandingOrderDefinition wanted = new StandingOrderDefinition
                {
                    Schedule = Enum.Parse<StandingOrderScheduleEnum>(schedule.Value ?? nameof(StandingOrderScheduleEnum.Interval)),
                    CronExpression = cron.Value.Trim(),
                    TimeZone = zone.Value.Trim()
                };
                bool interval = wanted.Schedule == StandingOrderScheduleEnum.Interval;
                if (interval)
                {
                    string? unread = Interval(min.Value, now.MinIntervalMinutes, out int? shortest);
                    string? unreadLongest = Interval(max.Value, now.MaxIntervalMinutes, out int? longest);
                    if ((unread ?? unreadLongest) != null) return unread ?? unreadLongest;
                    wanted.MinIntervalMinutes = shortest;
                    wanted.MaxIntervalMinutes = longest;
                }

                string? problem = ScheduleProblem(_Context.Loc, wanted, _Context.Clock.UtcNow);
                if (problem != null) return problem;
                bool runs = action.Value == nameof(StandingOrderActionEnum.Dispatch);
                if (runs && String.IsNullOrEmpty(vessel.Value)) return "Choose the vessel the work goes to.";
                WorkerChoice does = WorkerChoice.Read(worker.Value);
                StandingOrderRequest request = new StandingOrderRequest
                {
                    EmployeeId = employee?.Value,
                    Title = order != null || !String.IsNullOrWhiteSpace(title.Value) ? title.Value.Trim() : null,
                    Objective = objective.Value.Trim(),
                    Healthy = Text(healthy.Value, order),
                    MayDo = Text(mayDo.Value, order),
                    EscalateTo = Text(escalate.Value, order),
                    Schedule = wanted.Schedule,
                    MinIntervalMinutes = wanted.MinIntervalMinutes,
                    MaxIntervalMinutes = wanted.MaxIntervalMinutes,
                    CronExpression = interval ? null : wanted.CronExpression,
                    TimeZone = interval ? null : wanted.TimeZone,
                    Action = runs ? StandingOrderActionEnum.Dispatch : StandingOrderActionEnum.Wake,
                    VesselId = runs ? vessel.Value : null,
                    Pipeline = runs ? Text(does.Pipeline, order) : null,
                    WorkEmployee = runs ? Text(does.Employee, order) : null,
                    WorkDuty = runs ? does.Duty : null,
                    Instructions = runs ? Text(instructions.Value, order) : null,
                    CatchUp = Enum.Parse<WakeCatchUpEnum>(missed.Value ?? nameof(WakeCatchUpEnum.Skip)),
                    State = start == null ? null : start.Value ? StandingOrderStateEnum.Active : StandingOrderStateEnum.Draft,
                    Reason = EntityUi.Blank(reason?.Value)
                };
                stored = order == null
                    ? await _Context.Client.StandingOrders.CreateAsync(request).ConfigureAwait(false)
                    : await _Context.Client.StandingOrders.UpdateAsync(order.Id, request).ConfigureAwait(false);
                return null;
            };
            _Context.Modals.Show(modal, result =>
            {
                if (!(result is bool ok) || !ok || stored == null) return;
                ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, order != null ? "Saved." : stored.State == StandingOrderStateEnum.Draft ? "The draft is stored. Start it when it is ready." : "The standing order is on.");
                saved?.Invoke(stored);
            });
            return modal;
        }

        /// <summary>
        /// Start a draft, or let a paused or waiting order go on.
        /// </summary>
        /// <param name="order">Order.</param>
        /// <param name="changed">Called once it is done.</param>
        /// <returns>The dialog.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="order"/> is null.</exception>
        public FormModal Resume(StandingOrder order, Action? changed = null)
        {
            ArgumentNullException.ThrowIfNull(order);
            string intro = order.State == StandingOrderStateEnum.Draft ? _Context.Loc.T("It starts to wake by itself.")
                : order.IsHeld ? _Context.Loc.T("It waits for an answer to: {{condition}}", LocalizationArgs.Of("condition", order.HeldCondition ?? "-"))
                : _Context.Loc.T("It wakes again soon, and as often as it may, until things are quiet.");
            return Ask(order.State == StandingOrderStateEnum.Draft ? "Start the order" : "Let the order go on", order.State == StandingOrderStateEnum.Draft ? "Start" : "Go on", intro,
                order.IsHeld ? "Answer (optional)" : "Reason (optional)", text => _Context.Client.StandingOrders.ResumeAsync(order.Id, text), "The standing order is on.", changed);
        }

        /// <summary>
        /// Pause an order.
        /// </summary>
        /// <param name="order">Order.</param>
        /// <param name="changed">Called once it is done.</param>
        /// <returns>The dialog.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="order"/> is null.</exception>
        public FormModal Pause(StandingOrder order, Action? changed = null)
        {
            ArgumentNullException.ThrowIfNull(order);
            return Ask("Pause the order", "Pause", _Context.Loc.T("It does not wake until somebody lets it go on. A wake that runs now finishes."), "Reason (optional)",
                text => _Context.Client.StandingOrders.PauseAsync(order.Id, text), "The standing order is paused.", changed);
        }

        /// <summary>
        /// Wake an order now.
        /// </summary>
        /// <param name="order">Order.</param>
        /// <param name="changed">Called once it is done.</param>
        /// <returns>The dialog.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="order"/> is null.</exception>
        public FormModal Wake(StandingOrder order, Action? changed = null)
        {
            ArgumentNullException.ThrowIfNull(order);
            return Ask("Wake it now", "Wake", _Context.Loc.T("This does not change its schedule."), "What should it know? (optional)",
                text => _Context.Client.StandingOrders.WakeAsync(order.Id, text), "It is waking up.", changed);
        }

        /// <summary>
        /// Why a schedule is refused, or null when it can be used.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="wanted">Definition; only its schedule is read.</param>
        /// <param name="nowUtc">Now.</param>
        /// <returns>Translated explanation, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string? ScheduleProblem(ITextLocalizer loc, StandingOrderDefinition wanted, DateTime nowUtc)
        {
            ArgumentNullException.ThrowIfNull(loc);
            ArgumentNullException.ThrowIfNull(wanted);
            bool set = wanted.Schedule == StandingOrderScheduleEnum.Cron;
            if (!set)
            {
                int? min = wanted.MinIntervalMinutes;
                int? max = wanted.MaxIntervalMinutes;
                if (min < WakeSettings.FloorMinutes || max < WakeSettings.FloorMinutes)
                    return loc.T("An order cannot wake an employee more often than every 5 minutes, and you asked for {{time}}. Every wake runs an agent and uses your allowance. To react at once when something happens, use a trigger.",
                        LocalizationArgs.Of("time", WakeText.Length(loc, Math.Min(min ?? Int32.MaxValue, max ?? Int32.MaxValue))));
                if (min > WakeSettings.CeilingHours * 60 || max > WakeSettings.CeilingHours * 60) return loc.T("An order wakes its employee at least once every 7 days (10080 minutes).");
                return min > max ? loc.T("\"At most every\" must be the shorter time of the two.") : null;
            }

            if (String.IsNullOrWhiteSpace(wanted.CronExpression)) return loc.T("Write a cron expression with five fields: minute, hour, day, month and weekday.");
            try
            {
                StandingOrderSchedule.Check(wanted, nowUtc);
                return null;
            }
            catch (StandingOrderRefusedException ex)
            {
                return ex.Code == StandingOrderRefusedException.CronNeverFires
                    ? loc.T("These times never come: no date matches, such as 30 February. Check the day and the month.")
                    : loc.T("These times are less than 5 minutes apart. Every wake runs an agent and uses your allowance. Use a step of 5 minutes or more, for example */15 * * * *, or add a trigger to act the moment something happens.");
            }
            catch (ArgumentException ex)
            {
                return ex.ParamName == "TimeZone" ? loc.T("This time zone is not known. Use a name such as Europe/Paris, or leave it empty for UTC.")
                    : loc.T("This is not a cron expression. Use five fields: minute, hour, day, month and weekday, for example 0 7 * * 1-5.");
            }
        }

        /// <summary>
        /// The time zone of this computer, as an IANA name.
        /// </summary>
        /// <returns>Time zone.</returns>
        internal static string LocalZone()
        {
            string id = TimeZoneInfo.Local.Id;
            return TimeZoneInfo.TryConvertWindowsIdToIanaId(id, out string? iana) ? iana : id;
        }

        #endregion

        #region Private-Methods

        private FormModal Ask<T>(string title, string button, string intro, string label, Func<string?, Task<T>> call, string said, Action? changed)
        {
            FormFields fields = new FormFields(_Context);
            InputField text = fields.Line(label, "");
            FormModal modal = fields.Dialog(title, button, intro);
            modal.SubmitOnEnter = true;
            modal.SubmitAsync = async () =>
            {
                await call(EntityUi.Blank(text.Value)).ConfigureAwait(false);
                return null;
            };
            _Context.Modals.Show(modal, result =>
            {
                if (!(result is bool ok) || !ok) return;
                ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, said);
                changed?.Invoke();
            });
            return modal;
        }

        // A field the server leaves as it is when it is empty must not look as if it was cleared.
        private static string? Interval(string text, int? before, out int? minutes)
        {
            minutes = null;
            if (String.IsNullOrWhiteSpace(text)) return before.HasValue ? "Enter both times, such as 30m, 2h or 1d." : null;
            minutes = WakeText.ParseLength(text);
            return minutes == null ? "Enter a time such as 30m, 2h or 1d." : null;
        }

        private static string? Text(string value, StandingOrder? order)
        {
            return order == null && String.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        #endregion
    }
}
