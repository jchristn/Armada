namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Push;
    using SyslogLogging;

    /// <summary>
    /// The people's side of a wake. A wake that ends Attention or Escalated holds its order, and the held order is one
    /// wake_attention item in Needs You, whose id is the wake that raised it. Raising it pushes once and tells the
    /// notification endpoints; another wake that finds the same updates the item where it is; a condition that clears, or a
    /// person who resumes or pauses the order, withdraws it. Thread safe.
    /// </summary>
    public sealed class WakeDesk : IWakeDesk
    {
        #region Public-Members

        /// <summary>
        /// The event type of a notice to an order's owner.
        /// </summary>
        public const string NoticeEventType = "standing_order.notice";

        /// <summary>
        /// The most inbox items the digest names.
        /// </summary>
        public const int MaxItems = 25;

        /// <summary>
        /// How far back the digest of a first wake reads.
        /// </summary>
        public static readonly TimeSpan FirstLookback = TimeSpan.FromHours(24);

        /// <summary>
        /// Sends pushes, or null for none.
        /// </summary>
        public PushNotificationService? Push { get; set; } = null;

        /// <summary>
        /// Receives wake.attention, or null for none.
        /// </summary>
        public INotificationEvents? Notifications { get; set; } = null;

        #endregion

        #region Private-Members

        private const string _Header = "[WakeDesk] ";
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
        /// <param name="time">Clock, or null for the system clock.</param>
        /// <exception cref="ArgumentNullException">Thrown when database or logging is null.</exception>
        public WakeDesk(DatabaseDriver database, LoggingModule logging, TimeProvider? time = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Time = time ?? TimeProvider.System;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The page of an order, for the links of an item, a push and a notification. An order without an id stands for a
        /// one-time wake, whose page is the wake's.
        /// </summary>
        /// <param name="order">The order.</param>
        /// <returns>The path.</returns>
        /// <exception cref="ArgumentNullException">Thrown when order is null.</exception>
        public static string HrefOf(StandingOrder order)
        {
            ArgumentNullException.ThrowIfNull(order);
            if (String.IsNullOrEmpty(order.Id)) return "/wakes/" + Uri.EscapeDataString(order.LastWakeId ?? "");
            return "/standing-orders/" + Uri.EscapeDataString(order.Id);
        }

        /// <inheritdoc />
        public async Task<string> RaiseAttentionAsync(StandingOrder order, Wake wake, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(order);
            ArgumentNullException.ThrowIfNull(wake);
            // The held order is the item. What tells people of it must not keep the outcome from being applied.
            try
            {
                string name = await NameAsync(order, token).ConfigureAwait(false);
                Push?.OnWakeAttention(order, wake, name);
                if (Notifications != null)
                {
                    // What was said in a person's conversation stays out of the endpoints of the tenant.
                    string title = name + " needs a person: " + (wake.ConversationId != null ? "a wake it asked for" : wake.Condition ?? wake.Summary ?? order.Definition.Title);
                    await Notifications.RaiseAsync(new NotificationOccurrence
                    {
                        TenantId = order.TenantId,
                        EventName = NotificationEventCatalog.WakeAttention,
                        SubjectType = "wake",
                        SubjectId = wake.Id,
                        Title = title.Length > 300 ? title.Substring(0, 300) : title,
                        Link = HrefOf(order),
                        DedupeKey = NotificationEventCatalog.WakeAttention + ":" + wake.Id
                    }, token).ConfigureAwait(false);
                }
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                _Logging.Warn(_Header + "could not tell anyone of wake " + wake.Id + ": " + ex.Message);
            }

            return wake.Id;
        }

        /// <inheritdoc />
        public Task UpdateAttentionAsync(string itemId, StandingOrder order, Wake wake, CancellationToken token = default)
        {
            // The item is read from the held order, which carries the new condition.
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public async Task WithdrawAttentionAsync(string itemId, StandingOrder order, CancellationToken token = default)
        {
            if (Push == null) return;
            try
            {
                await Push.WithdrawAsync(itemId, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                _Logging.Warn(_Header + "could not withdraw the push of " + itemId + ": " + ex.Message);
            }
        }

        /// <inheritdoc />
        public Task<bool> IsAnsweredAsync(string itemId, StandingOrder order, CancellationToken token = default)
        {
            // An answer resumes or pauses the order in the same write that clears the hold, so a held order is not answered.
            ArgumentNullException.ThrowIfNull(order);
            return Task.FromResult(!order.IsHeld);
        }

        /// <inheritdoc />
        public async Task TellOwnerAsync(StandingOrder order, string text, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(order);
            ArmadaEvent notice = new ArmadaEvent(NoticeEventType, text)
            {
                TenantId = order.TenantId,
                UserId = order.RequestedByUserId,
                EntityType = "standing_order",
                EntityId = order.Id,
                EmployeeId = order.EmployeeId
            };
            await _Database.Events.CreateAsync(notice, token).ConfigureAwait(false);
            Push?.OnStandingOrderPaused(order, await NameAsync(order, token).ConfigureAwait(false));
        }

        /// <inheritdoc />
        public async Task<string?> ReadSinceAsync(Employee employee, DateTime? sinceUtc, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(employee);
            DateTime since = sinceUtc ?? _Time.GetUtcNow().UtcDateTime - FirstLookback;
            StringBuilder text = new StringBuilder();
            EnumerationResult<EmployeeInboxItem> inbox = await _Database.EmployeeInbox.EnumerateForEmployeeAsync(employee.Id, new EmployeeInboxCriteria(), new EnumerationQuery { MaxResults = 100, CreatedAfter = since }, token).ConfigureAwait(false);
            // Wakes of the employee are items too; the prompt lists them by itself.
            List<EmployeeInboxItem> arrived = inbox.Objects.Where(i => i.DedupeKey == null || !i.DedupeKey.StartsWith(WakeScheduler.DedupePrefix, StringComparison.Ordinal)).ToList();
            foreach (EmployeeInboxItem item in arrived.Take(MaxItems))
            {
                text.Append("- ").Append(Stamp(item.CreatedUtc)).Append(' ').Append(item.Kind).Append(' ').Append(item.Id).Append(" (").Append(item.Urgency == InboxUrgencyEnum.Urgent ? "urgent, " : "").Append(item.State).Append(')');
                if (!String.IsNullOrEmpty(item.SubjectId)) text.Append(" about ").Append(item.SubjectId);
                string body = await BodyAsync(item, token).ConfigureAwait(false);
                if (body.Length > 0) text.Append(": ").Append(body);
                text.Append('\n');
            }

            if (arrived.Count > MaxItems || inbox.TotalRecords > inbox.Objects.Count) text.Append("- More arrived; read_incoming lists all of it.\n");
            List<Employee> team = await _Database.Employees.EnumerateAsync(ScopedEnumerationFilter.ForTenant(employee.TenantId ?? Constants.DefaultTenantId),
                new EmployeeCriteria { ParentEmployeeId = employee.Id, ExcludeRetired = true }, token).ConfigureAwait(false);
            if (team.Count > 0)
            {
                EnumerationResult<Report> reports = await _Database.Reports.EnumerateAsync(new ReportCriteria { TenantId = employee.TenantId ?? Constants.DefaultTenantId, EmployeeIds = team.Select(e => e.Id).ToList() },
                    new EnumerationQuery { MaxResults = 10, CreatedAfter = since }, token).ConfigureAwait(false);
                foreach (Report report in reports.Objects)
                    text.Append("- ").Append(Stamp(report.CreatedUtc)).Append(" Report ").Append(report.Id).Append(" from ").Append(report.EmployeeName ?? team.Find(e => e.Id == report.EmployeeId)?.Name ?? report.EmployeeId)
                        .Append(" (").Append(report.Health).Append("): ").Append(Line(report.Title)).Append('\n');
            }

            return text.Length == 0 ? null : text.ToString().TrimEnd('\n');
        }

        #endregion

        #region Private-Methods

        private async Task<string> NameAsync(StandingOrder order, CancellationToken token)
        {
            return (await _Database.Employees.ReadAsync(order.EmployeeId, token).ConfigureAwait(false))?.Name ?? order.EmployeeId;
        }

        private async Task<string> BodyAsync(EmployeeInboxItem item, CancellationToken token)
        {
            if (!String.IsNullOrWhiteSpace(item.Body)) return Line(item.Body);
            if (String.IsNullOrEmpty(item.MessageId)) return "";
            ConversationMessage? message = await _Database.ConversationMessages.ReadAsync(item.TenantId, item.MessageId, token).ConfigureAwait(false);
            return Line(message?.ContentText);
        }

        private static string Line(string? text)
        {
            if (String.IsNullOrWhiteSpace(text)) return "";
            string line = String.Join(" ", text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
            return line.Length <= 200 ? line : line.Substring(0, 200) + "...";
        }

        private static string Stamp(DateTime utc)
        {
            return utc.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
        }

        #endregion
    }
}
