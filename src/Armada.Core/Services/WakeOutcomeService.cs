namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// How a wake ends and what that does to its order (AG-5.9). The employee reports Quiet, Acted, Attention, Escalated or
    /// Failed once, from the turn that holds the wake; the server records Failed for a run that crashed, Skipped for a wake a
    /// freeze or a guard stopped, and Unreported for a turn that ended without an outcome. The outcome moves the order's
    /// interval by <see cref="WakeBackoff"/>, holds it on Attention or Escalated, and pauses it after three Failed or Unreported
    /// in a row. Each outcome is applied to its order once, even across a restart.
    /// </summary>
    public sealed class WakeOutcomeService
    {
        #region Public-Members

        /// <summary>
        /// The longest summary or condition kept.
        /// </summary>
        public const int MaxText = 4000;

        /// <summary>
        /// The desk a held order raises its item on, and the owner is told through.
        /// </summary>
        public IWakeDesk Desk
        {
            get => _Desk;
            set => _Desk = value ?? throw new ArgumentNullException(nameof(value));
        }

        /// <summary>
        /// Called when a wake or an order changed, for the wake.changed event.
        /// </summary>
        public Action<WakeChange>? OnChanged { get; set; } = null;

        #endregion

        #region Private-Members

        private readonly string _Header = "[WakeOutcomeService] ";
        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;
        private readonly LoggingModule _Logging;
        private readonly TimeProvider _Time;
        private readonly OneTimeWakeBackoff _Backoff;
        private IWakeDesk _Desk;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="settings">Settings.</param>
        /// <param name="logging">Logging module.</param>
        /// <param name="time">Clock; the system clock when null.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public WakeOutcomeService(DatabaseDriver database, ArmadaSettings settings, LoggingModule logging, TimeProvider? time = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Time = time ?? TimeProvider.System;
            _Backoff = new OneTimeWakeBackoff(database);
            _Desk = new WakeDesk(database, logging, time);
        }

        #endregion

        #region Internal-Members

        /// <summary>
        /// A number in [0, 1) for the jitter. Tests set it.
        /// </summary>
        internal Func<double> Sample { get; set; } = () => Random.Shared.NextDouble();

        #endregion

        #region Public-Methods

        /// <summary>
        /// Record the outcome a wake turn reports. It is accepted once, and only from the turn that holds the wake's inbox item.
        /// </summary>
        /// <param name="caller">The run that calls.</param>
        /// <param name="request">The outcome.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The ended wake.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="ArgumentException">The request lacks the outcome, the summary or the condition.</exception>
        /// <exception cref="StandingOrderRefusedException">A second outcome, or a call from another run (WakeOutcomeRefused).</exception>
        /// <exception cref="KeyNotFoundException">The run holds no such wake.</exception>
        public async Task<Wake> SubmitAsync(AuthContext caller, WakeOutcomeRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            if (!request.Outcome.HasValue) throw new ArgumentException("outcome is required: Quiet, Acted, Attention, Escalated or Failed.", "outcome");
            WakeOutcomeEnum outcome = request.Outcome.Value;
            if (outcome == WakeOutcomeEnum.Skipped || outcome == WakeOutcomeEnum.Unreported)
                throw new ArgumentException("Skipped and Unreported are recorded by the server. Report Quiet, Acted, Attention, Escalated or Failed.", "outcome");
            if (String.IsNullOrWhiteSpace(request.Summary)) throw new ArgumentException("summary is required: say in a short paragraph what you found and did.", "summary");
            if (WakeBackoff.Holds(outcome) && String.IsNullOrWhiteSpace(request.Condition))
                throw new ArgumentException("condition is required for " + outcome + ": name what needs a person, so the item can be updated or withdrawn when you look again.", "condition");
            if (String.IsNullOrEmpty(caller.TurnId)) throw new StandingOrderRefusedException(StandingOrderRefusedException.WakeOutcomeRefused, "Only the turn of a wake reports its outcome.");

            Wake wake = await HeldByTurnAsync(caller.TurnId, request.WakeId, token).ConfigureAwait(false);
            if (wake.State == WakeStateEnum.Ended)
                throw new StandingOrderRefusedException(StandingOrderRefusedException.WakeOutcomeRefused, "Wake " + wake.Id + " already ended " + wake.Outcome + ". A wake reports one outcome; nothing more is needed.");
            StandingOrder? order = await _Database.StandingOrders.ReadAsync(wake.StandingOrderId, token).ConfigureAwait(false);
            DateTime now = Now();
            wake.TurnId = caller.TurnId;
            wake.Condition = WakeBackoff.Holds(outcome) ? Clip(request.Condition) : null;
            wake.RequestedNextUtc = RequestedNext(request, order, now);
            if (!await EndAsync(wake, WakeStateEnum.Running, outcome, Clip(request.Summary), token).ConfigureAwait(false))
                throw new StandingOrderRefusedException(StandingOrderRefusedException.WakeOutcomeRefused, "Wake " + wake.Id + " already has its outcome, or another attempt holds it. A wake reports one outcome.");
            await MoveNextAsync(wake).ConfigureAwait(false);
            return wake;
        }

        /// <summary>
        /// Settle the wakes a turn read, when the turn ended: one that reported nothing is Unreported, or Failed when the turn
        /// failed, once its inbox item is disposed of. An item the queue gives to another turn keeps its wake running.
        /// </summary>
        /// <param name="turn">The turn.</param>
        /// <param name="finished">Whether it finished with a reply.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many wakes ended.</returns>
        /// <exception cref="ArgumentNullException">Thrown when turn is null.</exception>
        public async Task<int> OnTurnEndedAsync(Turn turn, bool finished, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(turn);
            List<EmployeeInboxItem> held = await _Database.EmployeeInbox.EnumerateByTurnAsync(turn.Id, token).ConfigureAwait(false);
            if (held.Count == 0) return 0;
            int ended = 0;
            foreach (Wake wake in await _Database.Wakes.EnumerateByInboxItemsAsync(held.Select(i => i.Id).ToList(), token).ConfigureAwait(false))
            {
                if (wake.State != WakeStateEnum.Running) continue;
                EmployeeInboxItem? item = held.FirstOrDefault(i => i.Id == wake.InboxItemId);
                // A turn that was cut off gives its item back; the next turn reads it, and the wake runs on.
                if (item != null && item.State != InboxItemStateEnum.Done) continue;
                wake.TurnId = turn.Id;
                bool crashed = !finished && turn.State != TurnStateEnum.Cancelled;
                string summary = crashed ? "The turn failed before it reported an outcome." : "The turn ended without calling armada_submit_wake_outcome.";
                if (await EndAsync(wake, WakeStateEnum.Running, crashed ? WakeOutcomeEnum.Failed : WakeOutcomeEnum.Unreported, summary, token).ConfigureAwait(false)) ended++;
            }

            return ended;
        }

        /// <summary>
        /// Settle a running wake whose item was disposed of while no turn reported: after a restart, or when the queue gave up on
        /// the item after three deliveries.
        /// </summary>
        /// <param name="wake">The wake.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it ended.</returns>
        /// <exception cref="ArgumentNullException">Thrown when wake is null.</exception>
        public async Task<bool> SettleAsync(Wake wake, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(wake);
            if (wake.State != WakeStateEnum.Running || String.IsNullOrEmpty(wake.InboxItemId)) return false;
            EmployeeInboxItem? item = await _Database.EmployeeInbox.ReadAsync(wake.InboxItemId, token).ConfigureAwait(false);
            if (item != null && item.State != InboxItemStateEnum.Done) return false;
            Turn? turn = item?.TurnId == null ? null : await _Database.Turns.ReadAsync(item.TurnId, token).ConfigureAwait(false);
            // A turn that has not ended yet still reports through OnTurnEndedAsync.
            if (turn != null && !TurnStateMachine.IsEnd(turn.State)) return false;
            wake.TurnId = turn?.Id ?? wake.TurnId;
            bool failed = item == null || item.Outcome == InboxItemOutcomeEnum.Failed || turn == null || turn.State != TurnStateEnum.Finished;
            string summary = item == null ? "The item of the wake is gone." : failed ? "The run was cut off or failed before it reported an outcome." : "The turn ended without calling armada_submit_wake_outcome.";
            return await EndAsync(wake, WakeStateEnum.Running, failed ? WakeOutcomeEnum.Failed : WakeOutcomeEnum.Unreported, summary, token).ConfigureAwait(false);
        }

        /// <summary>
        /// End a wake with an outcome, if it is still in the state the caller read, and apply the outcome to its order.
        /// </summary>
        /// <param name="wake">The wake, with the turn, condition or voyage to record.</param>
        /// <param name="expected">The state the caller read.</param>
        /// <param name="outcome">The outcome.</param>
        /// <param name="summary">Why, or what it did.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when another attempt or outcome got there first.</returns>
        /// <exception cref="ArgumentNullException">Thrown when wake is null.</exception>
        public async Task<bool> EndAsync(Wake wake, WakeStateEnum expected, WakeOutcomeEnum outcome, string? summary, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(wake);
            DateTime now = Now();
            wake.State = WakeStateEnum.Ended;
            wake.Outcome = outcome;
            wake.Summary = Clip(summary);
            wake.EndedUtc = now;
            wake.LastUpdateUtc = now;
            wake.LoginId ??= await LoginOfAsync(wake.TurnId, token).ConfigureAwait(false);
            if (!await _Database.Wakes.TryUpdateAsync(wake, expected, wake.Attempt, token).ConfigureAwait(false)) return false;
            CrashPoints.Hit(CrashPointNames.WakeOutcomeStored);
            WakeTelemetry.Ended(wake);
            // The wake is over, so its order has to hear of it: one that does not stays due at an instant that was used.
            StandingOrder? order = await ApplyAsync(wake, CancellationToken.None).ConfigureAwait(false);
            if (wake.IsOnce && expected != WakeStateEnum.Waiting) await TellOfOnceAsync(wake).ConfigureAwait(false);
            Changed(wake, order);
            return true;
        }

        /// <summary>
        /// Apply a wake's outcome to its order, unless it was applied before: the interval, the hold, the failure count, the
        /// pause after three, and the next due instant.
        /// </summary>
        /// <param name="wake">The ended wake.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The order as stored, or null when it is gone.</returns>
        /// <exception cref="ArgumentNullException">Thrown when wake is null.</exception>
        public async Task<StandingOrder?> ApplyAsync(Wake wake, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(wake);
            if (wake.State != WakeStateEnum.Ended || !wake.Outcome.HasValue) return null;
            for (int attempt = 0; attempt < 5; attempt++)
            {
                StandingOrder? order = await _Database.StandingOrders.ReadAsync(wake.StandingOrderId, token).ConfigureAwait(false);
                if (order == null || String.Equals(order.LastWakeId, wake.Id, StringComparison.Ordinal)) return order;
                int expected = order.Revision;
                string? pausedFor = null;
                StandingOrderRevision? revision = await ChangeAsync(order, wake, token).ConfigureAwait(false);
                if (revision != null) pausedFor = order.PausedReason;
                if (!await _Database.StandingOrders.UpdateAsync(order, expected, revision, token).ConfigureAwait(false)) continue;
                if (pausedFor != null) await TellOwnerAsync(order, pausedFor, token).ConfigureAwait(false);
                return order;
            }

            _Logging.Warn(_Header + "could not apply the outcome of wake " + wake.Id + " to its order, which kept changing");
            return null;
        }

        /// <summary>
        /// Apply the outcomes that a restart left unapplied: an order whose latest ended wake is not its last applied one.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many outcomes were applied.</returns>
        public async Task<int> ApplyMissedAsync(CancellationToken token = default)
        {
            int applied = 0;
            string? after = null;
            while (true)
            {
                List<StandingOrder> page = await _Database.StandingOrders.EnumerateInForceAsync(after, 200, token).ConfigureAwait(false);
                if (page.Count == 0) break;
                foreach (StandingOrder order in page)
                {
                    Wake? latest = (await _Database.Wakes.EnumerateRecentAsync(order.Id, 1, token).ConfigureAwait(false)).FirstOrDefault();
                    if (latest == null || String.Equals(order.LastWakeId, latest.Id, StringComparison.Ordinal)) continue;
                    if (await ApplyAsync(latest, token).ConfigureAwait(false) != null) applied++;
                }

                after = page[page.Count - 1].Id;
            }

            if (applied > 0) _Logging.Info(_Header + applied + " wake outcome(s) that a restart left unapplied were applied to their orders");
            return applied;
        }

        /// <summary>
        /// Release the holds whose item a person answered, so the order goes back to its schedule.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many holds were released.</returns>
        public async Task<int> ReleaseAnsweredAsync(CancellationToken token = default)
        {
            int released = 0;
            foreach (StandingOrder order in await _Database.StandingOrders.EnumerateHeldAsync(200, token).ConfigureAwait(false))
            {
                if (String.IsNullOrEmpty(order.HeldItemId)) continue;
                bool answered;
                try
                {
                    answered = await _Desk.IsAnsweredAsync(order.HeldItemId, order, token).ConfigureAwait(false);
                }
                catch (Exception ex) when (!(ex is OperationCanceledException))
                {
                    _Logging.Warn(_Header + "could not read whether the item of order " + order.Id + " is answered: " + ex.Message);
                    continue;
                }

                if (!answered) continue;
                int expected = order.Revision;
                ClearHold(order);
                if (order.State == StandingOrderStateEnum.Active) order.NextDueUtc = StandingOrderSchedule.NextAfter(order, _Settings.Wakes, Now(), Sample());
                order.LastUpdateUtc = Now();
                if (await _Database.StandingOrders.UpdateAsync(order, expected, null, token).ConfigureAwait(false))
                {
                    released++;
                    Changed(null, order);
                }
            }

            return released;
        }

        /// <summary>
        /// Clear an order's hold.
        /// </summary>
        /// <param name="order">The order.</param>
        /// <exception cref="ArgumentNullException">Thrown when order is null.</exception>
        public static void ClearHold(StandingOrder order)
        {
            ArgumentNullException.ThrowIfNull(order);
            order.HeldByWakeId = null;
            order.HeldItemId = null;
            order.HeldCondition = null;
        }

        /// <summary>
        /// Send wake.changed for a wake, or for an order when wake is null.
        /// </summary>
        /// <param name="wake">The wake, or null.</param>
        /// <param name="order">The order, or null.</param>
        public void Changed(Wake? wake, StandingOrder? order)
        {
            Action<WakeChange>? changed = OnChanged;
            if (changed == null || (wake == null && order == null)) return;
            try
            {
                changed(new WakeChange
                {
                    TenantId = wake?.TenantId ?? order!.TenantId,
                    WakeId = wake?.Id,
                    StandingOrderId = wake?.StandingOrderId ?? order!.Id,
                    EmployeeId = wake?.EmployeeId ?? order!.EmployeeId,
                    State = wake?.State,
                    Outcome = wake?.Outcome,
                    OrderState = order?.State ?? StandingOrderStateEnum.Active
                });
            }
            catch (Exception ex)
            {
                _Logging.Debug(_Header + "wake.changed was not sent: " + ex.Message);
            }
        }

        #endregion

        #region Private-Methods

        // The outcome is stored: a next wake that cannot be moved keeps its time.
        private async Task MoveNextAsync(Wake wake)
        {
            try
            {
                foreach (Wake moved in await _Backoff.AfterQuietAsync(wake, Now(), CancellationToken.None).ConfigureAwait(false)) Changed(moved, null);
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "could not move the wakes asked for in wake " + wake.Id + ", so they keep their time: " + ex.Message);
            }
        }

        // The order after the outcome, in place. Returns the revision of a pause, the one change of definition it makes.
        private async Task<StandingOrderRevision?> ChangeAsync(StandingOrder order, Wake wake, CancellationToken token)
        {
            WakeOutcomeEnum outcome = wake.Outcome!.Value;
            DateTime now = Now();
            int min = StandingOrderSchedule.MinMinutes(order.Definition, _Settings.Wakes);
            int max = StandingOrderSchedule.MaxMinutes(order.Definition, _Settings.Wakes);
            bool manual = wake.Source == WakeSourceEnum.Manual;
            order.LastWakeId = wake.Id;
            order.LastOutcome = outcome;
            order.LastUpdateUtc = now;
            if (outcome != WakeOutcomeEnum.Skipped) order.ConsecutiveFailures = WakeBackoff.CountsAsFailure(outcome) ? order.ConsecutiveFailures + 1 : 0;

            if (WakeBackoff.Holds(outcome))
            {
                if (order.IsHeld && !String.IsNullOrEmpty(order.HeldItemId))
                {
                    // The same condition seen again: the item is updated where it is, with no new push.
                    await _Desk.UpdateAttentionAsync(order.HeldItemId, order, wake, token).ConfigureAwait(false);
                    order.HeldCondition = wake.Condition ?? order.HeldCondition;
                }
                else
                {
                    order.HeldItemId = await _Desk.RaiseAttentionAsync(order, wake, token).ConfigureAwait(false);
                    order.HeldByWakeId = wake.Id;
                    order.HeldCondition = wake.Condition;
                }
            }
            else if (order.IsHeld && (outcome == WakeOutcomeEnum.Quiet || outcome == WakeOutcomeEnum.Acted))
            {
                // The condition cleared: the item goes, and the order goes back to its schedule.
                if (!String.IsNullOrEmpty(order.HeldItemId)) await _Desk.WithdrawAttentionAsync(order.HeldItemId, order, token).ConfigureAwait(false);
                ClearHold(order);
            }

            if (!manual && outcome != WakeOutcomeEnum.Skipped && order.Definition.Schedule == StandingOrderScheduleEnum.Interval)
                order.CurrentIntervalMinutes = WakeBackoff.Next(outcome, order.CurrentIntervalMinutes, min, max);

            if (order.State == StandingOrderStateEnum.Active && order.ConsecutiveFailures >= WakeBackoff.PauseAfter)
            {
                order.State = StandingOrderStateEnum.Paused;
                order.NextDueUtc = null;
                order.PausedReason = "Paused by Armada after " + order.ConsecutiveFailures + " wakes in a row ended Failed or Unreported (the last: " + (wake.Summary ?? outcome.ToString())
                    + "). Check the employee's captain and the order, then resume it.";
                order.Revision++;
                return new StandingOrderRevision
                {
                    StandingOrderId = order.Id, Number = order.Revision, TenantId = order.TenantId, Origin = StandingOrderOriginEnum.Admiral, Change = "Paused",
                    Reason = order.PausedReason, State = order.State, Definition = order.Definition.Clone(), CreatedUtc = now
                };
            }

            if (order.State != StandingOrderStateEnum.Active || (manual && !order.IsHeld)) return null;
            if (order.IsHeld) order.NextDueUtc = now.AddMinutes(max);
            else if (wake.RequestedNextUtc.HasValue)
            {
                // A wake that found nothing may ask to look again sooner. It may not go past the backoff, which grows step by step.
                DateTime step = now.AddMinutes(order.CurrentIntervalMinutes);
                bool backsOff = order.Definition.Schedule == StandingOrderScheduleEnum.Interval && (outcome == WakeOutcomeEnum.Quiet || outcome == WakeOutcomeEnum.Failed);
                order.NextDueUtc = backsOff && wake.RequestedNextUtc.Value > step ? step : wake.RequestedNextUtc.Value;
            }
            else order.NextDueUtc = StandingOrderSchedule.NextAfter(order, _Settings.Wakes, now, Sample()) ?? now.AddMinutes(max);
            return null;
        }

        // No order stands behind a one-time wake, so nothing is held and it does not come again. The person it was for hears when
        // it needs them, and also when it did not do what it was asked for.
        private async Task TellOfOnceAsync(Wake wake)
        {
            if (wake.IsListening && wake.Outcome == WakeOutcomeEnum.Skipped) return;
            if (!WakeBackoff.Holds(wake.Outcome!.Value) && wake.Outcome != WakeOutcomeEnum.Failed && wake.Outcome != WakeOutcomeEnum.Skipped) return;
            try
            {
                await _Desk.RaiseAttentionAsync(OneTimeWakeOrder.Of(wake), wake, CancellationToken.None).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "could not tell anyone of one-time wake " + wake.Id + ": " + ex.Message);
            }
        }

        // The login of the captain that ran the wake, for its attribution.
        private async Task<string?> LoginOfAsync(string? turnId, CancellationToken token)
        {
            Turn? turn = String.IsNullOrEmpty(turnId) ? null : await _Database.Turns.ReadAsync(turnId, token).ConfigureAwait(false);
            Captain? captain = String.IsNullOrEmpty(turn?.CaptainId) ? null : await _Database.Captains.ReadAsync(turn.CaptainId, token).ConfigureAwait(false);
            return captain?.LoginId;
        }

        private async Task TellOwnerAsync(StandingOrder order, string text, CancellationToken token)
        {
            try
            {
                await _Desk.TellOwnerAsync(order, text, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                _Logging.Warn(_Header + "could not tell the owner of order " + order.Id + " that it was paused: " + ex.Message);
            }
        }

        private async Task<Wake> HeldByTurnAsync(string turnId, string? wakeId, CancellationToken token)
        {
            List<EmployeeInboxItem> items = await _Database.EmployeeInbox.EnumerateByTurnAsync(turnId, token).ConfigureAwait(false);
            List<Wake> wakes = await _Database.Wakes.EnumerateByInboxItemsAsync(items.Select(i => i.Id).ToList(), token).ConfigureAwait(false);
            if (!String.IsNullOrWhiteSpace(wakeId))
            {
                Wake? named = wakes.FirstOrDefault(w => String.Equals(w.Id, wakeId.Trim(), StringComparison.Ordinal));
                if (named != null) return named;
                Wake? other = await _Database.Wakes.ReadAsync(wakeId.Trim(), token).ConfigureAwait(false);
                if (other != null && other.State == WakeStateEnum.Ended)
                    throw new StandingOrderRefusedException(StandingOrderRefusedException.WakeOutcomeRefused, "Wake " + other.Id + " already ended " + other.Outcome + ". A wake reports one outcome.");
                if (other != null) throw new StandingOrderRefusedException(StandingOrderRefusedException.WakeOutcomeRefused, "Wake " + other.Id + " is held by another run; only the run that holds it reports its outcome.");
                throw new KeyNotFoundException("Wake not found: " + wakeId + ".");
            }

            List<Wake> open = wakes.Where(w => w.State != WakeStateEnum.Ended).ToList();
            if (open.Count == 1) return open[0];
            if (open.Count > 1) throw new ArgumentException("This turn holds " + open.Count + " wakes; name the one you report with wakeId.", "wakeId");
            if (wakes.Count > 0)
                throw new StandingOrderRefusedException(StandingOrderRefusedException.WakeOutcomeRefused, "Wake " + wakes[0].Id + " already ended " + wakes[0].Outcome + ". A wake reports one outcome.");
            throw new KeyNotFoundException("This turn holds no wake. Only the turn of a wake reports its outcome.");
        }

        private DateTime? RequestedNext(WakeOutcomeRequest request, StandingOrder? order, DateTime now)
        {
            if (order == null || (!request.NextWakeMinutes.HasValue && !request.NextWakeUtc.HasValue)) return null;
            int min = StandingOrderSchedule.MinMinutes(order.Definition, _Settings.Wakes);
            int max = StandingOrderSchedule.MaxMinutes(order.Definition, _Settings.Wakes);
            DateTime asked = request.NextWakeMinutes.HasValue ? now.AddMinutes(request.NextWakeMinutes.Value) : DateTime.SpecifyKind(request.NextWakeUtc!.Value, DateTimeKind.Utc);
            DateTime earliest = now.AddMinutes(min);
            DateTime latest = now.AddMinutes(max);
            return asked < earliest ? earliest : asked > latest ? latest : asked;
        }

        private DateTime Now()
        {
            return _Time.GetUtcNow().UtcDateTime;
        }

        private static string? Clip(string? text)
        {
            if (String.IsNullOrWhiteSpace(text)) return null;
            string trimmed = text.Trim();
            return trimmed.Length <= MaxText ? trimmed : trimmed.Substring(0, MaxText) + "...";
        }

        #endregion
    }
}
