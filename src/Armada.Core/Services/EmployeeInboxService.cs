namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using SyslogLogging;

    /// <summary>
    /// The inbox of every employee (AG-5.3). An item is Pending until a run is handed it, Delivered while that run holds it and
    /// Done when the run disposes of it. A run that fails returns its items to Pending and schedules their redelivery after one,
    /// five and fifteen minutes, and the redelivery starts a turn as an arrival does. An item delivered
    /// <see cref="MaxDeliveries"/> times without a disposition goes to the employee's manager. Items are filed in the employee's
    /// management thread, whose queue runs one turn at a time, so one run at a time holds an employee's inbox; a frozen
    /// employee's turn waits in admission and receives nothing.
    /// </summary>
    public sealed class EmployeeInboxService
    {
        #region Public-Members

        /// <summary>
        /// How often an item is handed to a run before it goes to the employee's manager.
        /// </summary>
        public const int MaxDeliveries = 3;

        /// <summary>
        /// Most characters of a body.
        /// </summary>
        public const int MaxBodyLength = 16000;

        /// <summary>
        /// The waits before the first, second and third redelivery.
        /// </summary>
        public static readonly IReadOnlyList<TimeSpan> RedeliveryDelays = new[] { TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(15) };

        /// <summary>
        /// Where items are filed and their turns start: the management turns of the Admiral. Required to file.
        /// </summary>
        public IManagementTurns? Turns { get; set; } = null;

        /// <summary>
        /// Starts the turn of a conversation when an item's redelivery comes due, or null.
        /// </summary>
        public Func<string, CancellationToken, Task<bool>>? StartTurn { get; set; } = null;

        /// <summary>
        /// The freezes, so that a due redelivery of a frozen employee waits for the release. Null treats nothing as frozen.
        /// </summary>
        public IFreezeGate? Freezes { get; set; } = null;

        /// <summary>
        /// Notification events (escalation.raised, escalation.to_person), or null.
        /// </summary>
        public INotificationEvents? Notifications { get; set; } = null;

        /// <summary>
        /// Called with an item after it was filed, returned, forwarded, expired or acknowledged, or null.
        /// </summary>
        public Action<EmployeeInboxItem>? OnChanged { get; set; } = null;

        #endregion

        #region Private-Members

        private readonly string _Header = "[EmployeeInboxService] ";
        private readonly DatabaseDriver _Database;
        private readonly LoggingModule _Logging;
        private readonly TimeProvider _Time;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="logging">Logging module.</param>
        /// <param name="time">Clock, or null for the system's.</param>
        /// <exception cref="ArgumentNullException">Thrown when database or logging is null.</exception>
        public EmployeeInboxService(DatabaseDriver database, LoggingModule logging, TimeProvider? time = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Time = time ?? TimeProvider.System;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// File an item in an employee's inbox and start a turn that reads it when none runs. A person's message goes through its
        /// conversation instead, and a completion notice through the work tracker.
        /// </summary>
        /// <param name="employee">Employee.</param>
        /// <param name="item">Item: its kind, urgency, body, and optionally its expiry, sender, lineage, subject and dedupe key.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The item, or null when one with its dedupe key was filed before.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the kind, body or expiry is not accepted.</exception>
        /// <exception cref="InvalidOperationException">Thrown when no management turns are attached.</exception>
        public async Task<EmployeeInboxItem?> FileAsync(Employee employee, EmployeeInboxItem item, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(employee);
            ArgumentNullException.ThrowIfNull(item);
            if (Turns == null) throw new InvalidOperationException("No management turns are attached to the inbox.");
            try
            {
                Validate(item);
            }
            catch (ArgumentException)
            {
                InboxTelemetry.Message(item.Kind, item.Urgency, InboxTelemetry.Refused);
                throw;
            }

            item.TenantId = employee.TenantId ?? Constants.DefaultTenantId;
            item.EmployeeId = employee.Id;
            item.Body = item.Body!.Trim();
            item.CreatedUtc = _Time.GetUtcNow().UtcDateTime;
            string? conversationId = await Turns.FileAsync(employee, item, token).ConfigureAwait(false);
            if (conversationId == null) return null;
            Changed(item);
            if (item.Kind == InboxItemKindEnum.Escalation)
                await RaiseAsync(item.TenantId, NotificationEventCatalog.EscalationRaised, item, employee.Name + " has an escalation to answer", token).ConfigureAwait(false);
            return item;
        }

        /// <summary>
        /// Return an item after the run that held it failed: back to Pending with its redelivery scheduled, or to the manager
        /// when it was delivered <see cref="MaxDeliveries"/> times.
        /// </summary>
        /// <param name="item">The item.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when the item was returned or forwarded; false when its kind is not redelivered or it is done.</returns>
        /// <exception cref="ArgumentNullException">Thrown when item is null.</exception>
        public async Task<bool> ReturnAfterFailureAsync(EmployeeInboxItem item, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(item);
            if (item.State == InboxItemStateEnum.Done || !EmployeeInboxKinds.IsRedelivered(item.Kind)) return false;
            if (item.DeliveryCount >= MaxDeliveries) return await ForwardAsync(item, token).ConfigureAwait(false);
            TimeSpan wait = RedeliveryDelays[Math.Clamp(item.DeliveryCount - 1, 0, RedeliveryDelays.Count - 1)];
            DateTime at = _Time.GetUtcNow().UtcDateTime + wait;
            if (!await _Database.EmployeeInbox.RequeueAsync(item.Id, at, token).ConfigureAwait(false)) return false;
            item.State = InboxItemStateEnum.Pending;
            item.TurnId = null;
            item.RedeliverUtc = at;
            InboxTelemetry.Redelivered();
            Changed(item);
            return true;
        }

        /// <summary>
        /// Start the turns of items whose redelivery came due, and close the items that went stale. Called on a timer.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many turns were asked to start.</returns>
        public async Task<int> SweepAsync(CancellationToken token = default)
        {
            DateTime now = _Time.GetUtcNow().UtcDateTime;
            foreach (EmployeeInboxItem stale in await _Database.EmployeeInbox.EnumerateExpiredAsync(now, 500, token).ConfigureAwait(false))
            {
                if (!await _Database.EmployeeInbox.CompleteAsync(stale.Id, InboxItemOutcomeEnum.Expired, token).ConfigureAwait(false)) continue;
                InboxTelemetry.Message(stale.Kind, stale.Urgency, InboxTelemetry.Expired);
                stale.State = InboxItemStateEnum.Done;
                stale.Outcome = InboxItemOutcomeEnum.Expired;
                Changed(stale);
            }

            int started = 0;
            HashSet<string> woken = new HashSet<string>(StringComparer.Ordinal);
            foreach (EmployeeInboxItem due in await _Database.EmployeeInbox.EnumerateDueRedeliveriesAsync(now, 500, token).ConfigureAwait(false))
            {
                if (Freezes != null && await Freezes.FindHoldAsync(due.TenantId, due.EmployeeId, due.LineageId, token).ConfigureAwait(false) != null) continue;
                if (!await _Database.EmployeeInbox.ClearRedeliveryAsync(due.Id, token).ConfigureAwait(false)) continue;
                if (String.IsNullOrEmpty(due.ConversationId) || StartTurn == null || !woken.Add(due.ConversationId)) continue;
                try
                {
                    await StartTurn(due.ConversationId, token).ConfigureAwait(false);
                    started++;
                }
                catch (Exception ex) when (!(ex is OperationCanceledException))
                {
                    _Logging.Warn(_Header + "could not start the turn of conversation " + due.ConversationId + " for a redelivery: " + ex.Message);
                }
            }

            return started;
        }

        /// <summary>
        /// One page of an employee's open items, urgent first and then oldest first, for its run (read_incoming).
        /// </summary>
        /// <param name="employeeId">Employee id.</param>
        /// <param name="criteria">Filters, or null for every open item.</param>
        /// <param name="query">Paging.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArgumentNullException">Thrown when employeeId or query is null.</exception>
        public Task<EnumerationResult<EmployeeInboxItem>> ReadIncomingAsync(string employeeId, EmployeeInboxCriteria? criteria, EnumerationQuery query, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(employeeId);
            ArgumentNullException.ThrowIfNull(query);
            return _Database.EmployeeInbox.EnumerateForEmployeeAsync(employeeId, criteria ?? new EmployeeInboxCriteria { OpenOnly = true }, query, token);
        }

        /// <summary>
        /// Mark an open item of an employee Done (ack_incoming_item).
        /// </summary>
        /// <param name="employeeId">The employee whose run acknowledges it.</param>
        /// <param name="itemId">Item id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The item as it is now, or null when it is not the employee's.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<EmployeeInboxItem?> AcknowledgeAsync(string employeeId, string itemId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(employeeId);
            ArgumentNullException.ThrowIfNull(itemId);
            EmployeeInboxItem? item = await _Database.EmployeeInbox.ReadAsync(itemId, token).ConfigureAwait(false);
            if (item == null || !String.Equals(item.EmployeeId, employeeId, StringComparison.Ordinal)) return null;
            if (item.State != InboxItemStateEnum.Done && await _Database.EmployeeInbox.CompleteAsync(item.Id, InboxItemOutcomeEnum.Acknowledged, token).ConfigureAwait(false))
            {
                item.State = InboxItemStateEnum.Done;
                item.Outcome = InboxItemOutcomeEnum.Acknowledged;
                item.DoneUtc = _Time.GetUtcNow().UtcDateTime;
                Changed(item);
            }

            return item;
        }

        #endregion

        #region Private-Methods

        private void Validate(EmployeeInboxItem item)
        {
            if (!EmployeeInboxKinds.IsNoteLike(item.Kind))
                throw new ArgumentException("A " + item.Kind + " is filed by its own path; file a Note, Assignment, ConsultTicket, FindingNotice, Escalation or EscalationAnswer.");
            if (String.IsNullOrWhiteSpace(item.Body)) throw new ArgumentException("An inbox item needs a body.");
            if (item.Body.Length > MaxBodyLength) throw new ArgumentException("An inbox item's body is at most " + MaxBodyLength + " characters.");
            if (item.ExpiresUtc.HasValue)
            {
                if (!EmployeeInboxKinds.CanGoStale(item.Kind)) throw new ArgumentException("A " + item.Kind + " does not go stale, so it takes no expiry.");
                if (item.ExpiresUtc.Value <= _Time.GetUtcNow().UtcDateTime) throw new ArgumentException("The expiry must be in the future.");
            }
        }

        private async Task<bool> ForwardAsync(EmployeeInboxItem item, CancellationToken token)
        {
            Employee? employee = String.IsNullOrEmpty(item.EmployeeId) ? null : await _Database.Employees.ReadAsync(item.EmployeeId, token).ConfigureAwait(false);
            Employee? manager = employee?.ParentEmployeeId == null ? null : await _Database.Employees.ReadAsync(employee.ParentEmployeeId, token).ConfigureAwait(false);
            string name = employee?.Name ?? item.EmployeeId ?? "an employee";
            if (manager != null && Turns != null)
            {
                EmployeeInboxItem forwarded = new EmployeeInboxItem
                {
                    Kind = item.Kind,
                    Urgency = item.Urgency,
                    Body = "Delivered " + item.DeliveryCount + " times to " + name + " (" + item.EmployeeId + ") without a disposition, so it comes to you as its manager:\n\n" + (item.Body ?? String.Empty),
                    SenderEmployeeId = item.SenderEmployeeId,
                    SenderUserId = item.SenderUserId,
                    LineageId = item.LineageId,
                    SubjectId = item.SubjectId ?? item.Id,
                    ForwardedFromEmployeeId = item.EmployeeId,
                    DedupeKey = "inbox-forward:" + item.Id,
                    TenantId = manager.TenantId ?? item.TenantId,
                    EmployeeId = manager.Id,
                    CreatedUtc = _Time.GetUtcNow().UtcDateTime
                };
                if (forwarded.Body.Length > MaxBodyLength) forwarded.Body = forwarded.Body.Substring(0, MaxBodyLength);
                await Turns.FileAsync(manager, forwarded, token).ConfigureAwait(false);
                await _Database.EmployeeInbox.CompleteAsync(item.Id, InboxItemOutcomeEnum.Forwarded, token).ConfigureAwait(false);
                item.State = InboxItemStateEnum.Done;
                item.Outcome = InboxItemOutcomeEnum.Forwarded;
                _Logging.Info(_Header + "item " + item.Id + " of " + item.EmployeeId + " went to its manager " + manager.Id + " after " + item.DeliveryCount + " deliveries");
                Changed(item);
                Changed(forwarded);
                return true;
            }

            // A root executive has no manager: the item ends, and its owner (or the tenant's admins) hear of it.
            await _Database.EmployeeInbox.CompleteAsync(item.Id, InboxItemOutcomeEnum.Failed, token).ConfigureAwait(false);
            item.State = InboxItemStateEnum.Done;
            item.Outcome = InboxItemOutcomeEnum.Failed;
            _Logging.Warn(_Header + "item " + item.Id + " of " + item.EmployeeId + " was delivered " + item.DeliveryCount + " times without a disposition and has no manager to go to");
            Changed(item);
            await RaiseAsync(item.TenantId, NotificationEventCatalog.EscalationToPerson, item, name + " could not dispose of an inbox item after " + item.DeliveryCount + " tries", token).ConfigureAwait(false);
            return true;
        }

        private async Task RaiseAsync(string tenantId, string eventName, EmployeeInboxItem item, string title, CancellationToken token)
        {
            if (Notifications == null) return;
            try
            {
                await Notifications.RaiseAsync(new NotificationOccurrence
                {
                    TenantId = tenantId,
                    EventName = eventName,
                    SubjectType = "employee_inbox_item",
                    SubjectId = item.Id,
                    Title = title,
                    Link = item.EmployeeId == null ? null : "/employees/" + item.EmployeeId + "?tab=activity",
                    DedupeKey = eventName + ":" + item.Id
                }, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                _Logging.Warn(_Header + "could not raise " + eventName + " for " + item.Id + ": " + ex.Message);
            }
        }

        private void Changed(EmployeeInboxItem item)
        {
            try
            {
                OnChanged?.Invoke(item);
            }
            catch (Exception ex)
            {
                _Logging.Debug(_Header + "change listener failed for " + item.Id + ": " + ex.Message);
            }
        }

        #endregion
    }
}
