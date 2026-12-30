namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;

    /// <summary>
    /// One-time wakes (AG-16.11): an employee asks to be woken once, and a person asks it for an employee. This writes and
    /// cancels the waiting wake; <see cref="WakeScheduler"/> alone decides when it runs. An employee asks only for itself,
    /// and a wake grants nothing: its turn acts under the authority the employee has then. Thread safe.
    /// </summary>
    public sealed class OneTimeWakeService
    {
        #region Public-Members

        /// <summary>
        /// The MCP tool that asks for one.
        /// </summary>
        public const string ScheduleTool = "schedule_wake";

        /// <summary>
        /// The MCP tool that cancels one.
        /// </summary>
        public const string CancelTool = "cancel_wake";

        /// <summary>
        /// The shortest delay, in minutes.
        /// </summary>
        public const int MinDelayMinutes = 1;

        /// <summary>
        /// The longest delay, in days.
        /// </summary>
        public const int MaxDelayDays = 30;

        /// <summary>
        /// The longest note.
        /// </summary>
        public const int MaxNoteLength = 4000;

        /// <summary>
        /// When not to ask for one, as the prompt of a one-time wake tells it. The tool and the instructions of every conversation turn
        /// say it in short, because both are sent with each turn and have a budget (<see cref="ToolOffers"/>).
        /// </summary>
        public const string NoPollingRule =
            "Never schedule a wake to wait for a person's answer: your turn starts when they approve or deny a proposal or answer ask_user. "
            + "Do not poll for a dismissed question or lapsed proposal either. Checking outside work as often as the person asked is fine.";

        #endregion

        #region Private-Members

        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;
        private readonly StandingOrderService _Orders;
        private readonly TimeProvider _Time;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="settings">Settings.</param>
        /// <param name="orders">Standing orders, whose rules of who sees an employee and whom it answers to hold here too.</param>
        /// <param name="time">Clock.</param>
        internal OneTimeWakeService(DatabaseDriver database, ArmadaSettings settings, StandingOrderService orders, TimeProvider time)
        {
            _Database = database;
            _Settings = settings;
            _Orders = orders;
            _Time = time;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Whether an employee asked for the wake itself. One that a person asked for always gets its answer, and is never delayed.
        /// </summary>
        /// <param name="wake">The wake.</param>
        /// <returns>True for a one-time wake that its own employee asked for.</returns>
        /// <exception cref="ArgumentNullException">Thrown when wake is null.</exception>
        public static bool IsOwn(Wake wake)
        {
            ArgumentNullException.ThrowIfNull(wake);
            return wake.Source == WakeSourceEnum.Once && String.Equals(wake.SourceReference, wake.EmployeeId, StringComparison.Ordinal);
        }

        /// <summary>
        /// Called when a one-time wake was asked for or cancelled, for the wake.changed event.
        /// </summary>
        public Action<Wake>? OnChanged { get; set; } = null;

        /// <summary>
        /// Ask for a one-time wake. One that an employee keeps asking for itself in a conversation, and that keeps ending Quiet,
        /// is moved to a later time (<see cref="WakeBackoff.OnceDelay"/>); its Summary then says so while it waits.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="request">When, and what for.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The wake, in the state Waiting.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller or request is null.</exception>
        /// <exception cref="ArgumentException">The request is incomplete, its time is refused, or the employee cannot be woken.</exception>
        /// <exception cref="KeyNotFoundException">No such employee, or the caller may not see it.</exception>
        /// <exception cref="UnauthorizedAccessException">An employee asked for another one.</exception>
        public async Task<Wake> ScheduleAsync(AuthContext caller, ScheduleWakeRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            string? named = String.IsNullOrWhiteSpace(request.EmployeeId) ? caller.EmployeeId : request.EmployeeId.Trim();
            if (String.IsNullOrEmpty(named)) throw new ArgumentException("EmployeeId is required: the employee to wake, by id or name.", "EmployeeId");
            string note = (request.Note ?? "").Trim();
            if (note.Length == 0) throw new ArgumentException("Note is required: what to look at or do then.", "Note");
            if (note.Length > MaxNoteLength) throw new ArgumentException("Note is longer than " + MaxNoteLength + " characters.", "Note");
            Employee employee = await _Orders.FindEmployeeAsync(caller, named, token).ConfigureAwait(false);
            bool itself = !String.IsNullOrEmpty(caller.EmployeeId);
            if (itself && !String.Equals(caller.EmployeeId, employee.Id, StringComparison.Ordinal))
                throw new UnauthorizedAccessException("An employee asks to be woken itself. To have " + employee.Name + " do something, assign it work or set a standing order on it.");
            if (employee.Status == EmployeeStatusEnum.Retired) throw new ArgumentException(employee.Name + " is retired and is never woken.", "EmployeeId");
            string? remote = RemoteWakeRule.Refusal(employee);
            if (remote != null) throw new StandingOrderRefusedException(RemoteWakeRule.ErrorCode, remote, "EmployeeId");

            DateTime now = Now();
            Wake wake = new Wake
            {
                TenantId = employee.TenantId ?? Constants.DefaultTenantId,
                EmployeeId = employee.Id,
                State = WakeStateEnum.Waiting,
                Source = WakeSourceEnum.Once,
                SourceReference = itself ? employee.Id : caller.UserId,
                Note = note,
                DueUtc = DueOf(request, now),
                AskedUtc = now,
                MissionId = caller.MissionId,
                LineageId = itself ? caller.LineageId : null,
                ConversationId = itself ? await WakeConversation.OfAsync(_Database, caller, employee, token).ConfigureAwait(false) : null,
                RequestedByUserId = await _Orders.RequesterAsync(caller, employee, token).ConfigureAwait(false),
                CreatedUtc = now,
                LastUpdateUtc = now
            };
            if (itself) await BackOffAsync(caller, wake, now, token).ConfigureAwait(false);
            int most = _Settings.Wakes.MaxWaitingPerEmployee;
            if (!await _Database.Wakes.TryAddWaitingAsync(wake, most, token).ConfigureAwait(false))
                throw new StandingOrderRefusedException(StandingOrderRefusedException.WakeLimitReached, employee.Name + " already has " + most + " one-time wakes waiting. Cancel one that is no longer needed, or put two in one.");
            OnChanged?.Invoke(wake);
            return wake;
        }

        /// <summary>
        /// Cancel a one-time wake that waits. Cancelling one that is already cancelled changes nothing.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Wake id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The wake.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        /// <exception cref="KeyNotFoundException">No such wake, or the caller may not see it.</exception>
        /// <exception cref="UnauthorizedAccessException">The caller may not cancel it.</exception>
        /// <exception cref="InvalidOperationException">It is no one-time wake, or it runs or has ended.</exception>
        public async Task<Wake> CancelAsync(AuthContext caller, string? id, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            Wake? wake = String.IsNullOrWhiteSpace(id) ? null : await _Database.Wakes.ReadAsync(id.Trim(), token).ConfigureAwait(false);
            Employee? employee = wake == null ? null : await _Database.Employees.ReadAsync(wake.EmployeeId, token).ConfigureAwait(false);
            if (wake == null || !StandingOrderService.CanSee(caller, wake.TenantId, employee)) throw new KeyNotFoundException("Wake not found: " + id + ". List the wakes to see their ids.");
            bool itself = !String.IsNullOrEmpty(caller.EmployeeId);
            if (itself ? !String.Equals(caller.EmployeeId, wake.EmployeeId, StringComparison.Ordinal) : !StandingOrderService.MayAnswer(caller, OneTimeWakeOrder.Of(wake), employee))
                throw new UnauthorizedAccessException(itself ? "An employee cancels only its own wakes." : "Only the person the wake was asked for, the owner of its employee or a tenant admin may cancel it.");
            if (wake.IsListening) throw new InvalidOperationException("Wake " + wake.Id + " is for messages in a chat channel. Change the link of the channel to stop listening there.");
            if (!wake.IsOnce) throw new InvalidOperationException("Wake " + wake.Id + " belongs to a standing order. Pause the order to stop its wakes.");

            string summary = "Cancelled by " + (itself ? "the employee." : "a person.");
            while (wake.State == WakeStateEnum.Waiting)
            {
                wake.State = WakeStateEnum.Ended;
                wake.Outcome = WakeOutcomeEnum.Skipped;
                wake.Summary = summary;
                wake.EndedUtc = wake.LastUpdateUtc = Now();
                if (await _Database.Wakes.TryUpdateAsync(wake, WakeStateEnum.Waiting, wake.Attempt, token).ConfigureAwait(false))
                {
                    OnChanged?.Invoke(wake);
                    return OneTimeWakePrivacy.For(caller, wake, employee);
                }

                wake = await _Database.Wakes.ReadAsync(wake.Id, token).ConfigureAwait(false) ?? throw new KeyNotFoundException("Wake not found: " + id + ".");
            }

            if (wake.State == WakeStateEnum.Ended && wake.StartedUtc == null && wake.Summary != null && wake.Summary.StartsWith("Cancelled by ", StringComparison.Ordinal)) return OneTimeWakePrivacy.For(caller, wake, employee);
            throw new InvalidOperationException("Wake " + wake.Id + " has " + (wake.State == WakeStateEnum.Ended ? "ended" : "started") + ", so there is nothing left to cancel.");
        }

        #endregion

        #region Private-Methods

        // Move a wake that an employee sets for itself to a later time when its last ones in this conversation found nothing. The
        // count is read from the stored wakes, so it survives a restart.
        private async Task BackOffAsync(AuthContext caller, Wake wake, DateTime now, CancellationToken token)
        {
            if (String.IsNullOrEmpty(caller.ConversationId)) return;
            EnumerationQuery latest = new EnumerationQuery { MaxResults = 200, Order = EnumerationOrderEnum.CreatedDescending };
            WakeCriteria criteria = new WakeCriteria { EmployeeId = wake.EmployeeId, Source = WakeSourceEnum.Once };
            // A cancelled or skipped wake never looked, so it says nothing about what there is to find.
            List<Wake> before = (await _Database.Wakes.EnumeratePageAsync(latest, ScopedEnumerationFilter.ForTenant(wake.TenantId), criteria, token).ConfigureAwait(false)).Objects
                .Where(w => IsOwn(w) && String.IsNullOrEmpty(w.MissionId) && String.Equals(w.ConversationId, wake.ConversationId, StringComparison.Ordinal))
                .Where(w => w.State == WakeStateEnum.Running || w.State == WakeStateEnum.Ended && w.Outcome != WakeOutcomeEnum.Skipped)
                .OrderByDescending(w => w.EndedUtc ?? DateTime.MaxValue).ToList();
            if (before.Count < WakeBackoff.OnceQuietBeforeDelay) return;

            DateTime? heard = await LastHeardAsync(wake.TenantId, caller.ConversationId, token).ConfigureAwait(false);
            // The wake whose turn asks has often not reported yet. It counts as Quiet, or the order of two calls would change the delay.
            List<Wake> quiet = before.TakeWhile(w => (w.State == WakeStateEnum.Running || w.Outcome == WakeOutcomeEnum.Quiet) && !(heard >= (w.EndedUtc ?? now))).ToList();
            if (quiet.Count == 0) return;
            double asked = (wake.DueUtc - now).TotalMinutes;
            double delay = WakeBackoff.OnceDelay(asked, quiet.Count, (quiet[0].DueUtc - (quiet[0].AskedUtc ?? quiet[0].CreatedUtc)).TotalMinutes);
            if (delay <= asked) return;
            DateTime wanted = wake.DueUtc;
            wake.DueUtc = now.AddMinutes(delay);
            wake.Summary = "Moved to " + Stamp(wake.DueUtc) + ". You asked for " + Stamp(wanted) + ", but your last wakes in this conversation found nothing new, so the next ones come later. Tell people only the new time."
                + (quiet[0].State == WakeStateEnum.Running ? " Wake " + quiet[0].Id + " has not reported and counts as Quiet: if it is not, report its outcome, cancel this wake and ask again." : "");
        }

        // When a person last wrote in the conversation, which is also how questions are answered, or a proposal of it was answered.
        private async Task<DateTime?> LastHeardAsync(string tenantId, string conversationId, CancellationToken token)
        {
            ConversationMessagePage page = await _Database.ConversationMessages.EnumerateAsync(tenantId, conversationId, null, 200, token).ConfigureAwait(false);
            DateTime? wrote = page.Messages.Where(m => m.Role == ConversationMessageRoleEnum.User).Max(m => (DateTime?)m.CreatedUtc);
            DateTime? decided = (await _Database.Proposals.EnumerateByConversationAsync(tenantId, conversationId, null, token).ConfigureAwait(false))
                .Where(p => p.DecidedByUserId != null || p.DecidedByEmployeeId != null).Max(p => p.DecidedUtc);
            return wrote == null || decided > wrote ? decided : wrote;
        }

        private static string Stamp(DateTime utc)
        {
            return utc.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + " UTC";
        }

        private static DateTime DueOf(ScheduleWakeRequest request, DateTime now)
        {
            if (request.AtUtc.HasValue == request.AfterMinutes.HasValue) throw new ArgumentException("Give either AtUtc, a time, or AfterMinutes, a delay.", request.AtUtc.HasValue ? "AfterMinutes" : "AtUtc");
            string field = request.AtUtc.HasValue ? "AtUtc" : "AfterMinutes";
            double minutes = request.AfterMinutes ?? (Utc(request.AtUtc!.Value) - now).TotalMinutes;
            if (minutes < MinDelayMinutes || minutes > MaxDelayDays * 24 * 60)
                throw new StandingOrderRefusedException(StandingOrderRefusedException.WakeTimeOutOfBounds, "A one-time wake is due " + MinDelayMinutes + " minute to " + MaxDelayDays + " days from now. It is now " + Stamp(now) + ".", field);
            return request.AtUtc.HasValue ? Utc(request.AtUtc.Value) : now.AddMinutes(minutes);
        }

        private static DateTime Utc(DateTime value)
        {
            return value.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(value, DateTimeKind.Utc) : value.ToUniversalTime();
        }

        private DateTime Now()
        {
            return _Time.GetUtcNow().UtcDateTime;
        }

        #endregion
    }
}
