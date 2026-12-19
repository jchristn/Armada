namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Turns notification events into deliveries and sends them (AG-5.11). A raise stores one delivery per endpoint that wants
    /// the event at its severity, unique for the endpoint and the occurrence, so a repeat of the same occurrence and a restart
    /// in the middle deliver it once. The same event about the same subject within an endpoint's cooldown is logged as
    /// Suppressed. A failed attempt is retried after 30 seconds, 2, 10 and 30 minutes, then hourly, up to
    /// <see cref="NotificationEndpointSettings.MaxAttempts"/>; a refusal (a 4xx other than 408 and 429, a refused address, a
    /// missing secret) is not retried.
    /// </summary>
    public sealed class NotificationDispatcher : INotificationEvents
    {
        #region Public-Members

        /// <summary>
        /// The waits before the second to fifth attempt; later attempts wait an hour.
        /// </summary>
        public static readonly IReadOnlyList<TimeSpan> RetryDelays = new[] { TimeSpan.FromSeconds(30), TimeSpan.FromMinutes(2), TimeSpan.FromMinutes(10), TimeSpan.FromMinutes(30) };

        /// <summary>
        /// Sends the requests, or null to queue only.
        /// </summary>
        public NotificationSender? Sender { get; set; } = null;

        /// <summary>
        /// Called after a raise queued deliveries, to wake the sending loop, or null.
        /// </summary>
        public Action? OnQueued { get; set; } = null;

        #endregion

        #region Private-Members

        private readonly string _Header = "[NotificationDispatcher] ";
        private static readonly JsonSerializerOptions _Json = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;
        private readonly LoggingModule _Logging;
        private readonly TimeProvider _Time;
        private readonly SemaphoreSlim _Sending = new SemaphoreSlim(1, 1);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="settings">Settings.</param>
        /// <param name="logging">Logging module.</param>
        /// <param name="time">Clock, or null for the system's.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public NotificationDispatcher(DatabaseDriver database, ArmadaSettings settings, LoggingModule logging, TimeProvider? time = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Time = time ?? TimeProvider.System;
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task<int> RaiseAsync(NotificationOccurrence occurrence, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(occurrence);
            NotificationEventDefinition definition = NotificationEventCatalog.Find(occurrence.EventName)
                ?? throw new ArgumentException("Unknown notification event " + occurrence.EventName + ".");
            if (String.IsNullOrEmpty(occurrence.TenantId)) return 0;
            DateTime now = _Time.GetUtcNow().UtcDateTime;
            string dedupe = occurrence.DedupeKey ?? (definition.Name + ":" + (occurrence.SubjectId ?? occurrence.OccurredUtc.Ticks.ToString(System.Globalization.CultureInfo.InvariantCulture)));
            int queued = 0;
            foreach (NotificationEndpoint endpoint in await _Database.NotificationEndpoints.EnumerateSubscribedAsync(occurrence.TenantId, definition.Name, token).ConfigureAwait(false))
            {
                if (definition.Severity < endpoint.MinSeverity) continue;
                NotificationDelivery delivery = New(endpoint, definition, occurrence, dedupe, false, now);
                DateTime? last = await _Database.NotificationDeliveries.LastSentUtcAsync(endpoint.Id, definition.Name, occurrence.SubjectId, token).ConfigureAwait(false);
                if (last.HasValue && endpoint.CooldownSeconds > 0 && now - last.Value < TimeSpan.FromSeconds(endpoint.CooldownSeconds))
                {
                    delivery.State = NotificationDeliveryStateEnum.Suppressed;
                    delivery.NextAttemptUtc = null;
                    delivery.Error = "Within the endpoint's cooldown of " + endpoint.CooldownSeconds + " seconds for this event.";
                }

                if (!await _Database.NotificationDeliveries.TryCreateAsync(delivery, token).ConfigureAwait(false)) continue;
                CrashPoints.Hit(CrashPointNames.NotificationDeliveryQueued);
                if (delivery.State == NotificationDeliveryStateEnum.Pending) queued++;
            }

            if (queued > 0)
            {
                try
                {
                    OnQueued?.Invoke();
                }
                catch (Exception ex)
                {
                    _Logging.Debug(_Header + "could not wake the sending loop: " + ex.Message);
                }
            }

            return queued;
        }

        /// <summary>
        /// Send every delivery that is due. One pass runs at a time.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many were attempted.</returns>
        public async Task<int> SendDueAsync(CancellationToken token = default)
        {
            if (Sender == null) return 0;
            await _Sending.WaitAsync(token).ConfigureAwait(false);
            try
            {
                List<NotificationDelivery> due = await _Database.NotificationDeliveries.EnumerateDueAsync(_Time.GetUtcNow().UtcDateTime, 50, token).ConfigureAwait(false);
                foreach (NotificationDelivery delivery in due) await AttemptAsync(delivery, token).ConfigureAwait(false);
                return due.Count;
            }
            finally
            {
                _Sending.Release();
            }
        }

        /// <summary>
        /// Send a test event to one endpoint now and log it as a test delivery.
        /// </summary>
        /// <param name="endpoint">Endpoint.</param>
        /// <param name="userId">The person who asked, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The delivery as it ended.</returns>
        /// <exception cref="ArgumentNullException">Thrown when endpoint is null.</exception>
        public async Task<NotificationDelivery> TestAsync(NotificationEndpoint endpoint, string? userId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(endpoint);
            DateTime now = _Time.GetUtcNow().UtcDateTime;
            NotificationEventDefinition test = new NotificationEventDefinition { Name = NotificationEventCatalog.Test, Severity = NotificationEventSeverityEnum.Info };
            NotificationOccurrence occurrence = new NotificationOccurrence
            {
                TenantId = endpoint.TenantId,
                EventName = NotificationEventCatalog.Test,
                SubjectType = "notification_endpoint",
                SubjectId = endpoint.Id,
                Title = "A test from Armada for " + endpoint.Name,
                Detail = userId == null ? null : "Sent by " + userId,
                Link = "/server?tab=notifications",
                OccurredUtc = now
            };
            NotificationDelivery delivery = New(endpoint, test, occurrence, "test:" + Guid.NewGuid().ToString("N"), true, now);
            await _Database.NotificationDeliveries.TryCreateAsync(delivery, token).ConfigureAwait(false);
            delivery.Attempts = 0;
            await AttemptAsync(delivery, token, 1).ConfigureAwait(false);
            return delivery;
        }

        #endregion

        #region Private-Methods

        private NotificationDelivery New(NotificationEndpoint endpoint, NotificationEventDefinition definition, NotificationOccurrence occurrence, string dedupe, bool test, DateTime now)
        {
            NotificationDelivery delivery = new NotificationDelivery
            {
                TenantId = endpoint.TenantId,
                EndpointId = endpoint.Id,
                EventName = definition.Name,
                Severity = definition.Severity,
                SubjectType = occurrence.SubjectType,
                SubjectId = occurrence.SubjectId,
                DedupeKey = dedupe,
                IsTest = test,
                TraceParent = occurrence.TraceParent ?? LineageTrace.Current(),
                CreatedUtc = now,
                LastUpdateUtc = now,
                NextAttemptUtc = now
            };
            delivery.Payload = JsonSerializer.Serialize(new NotificationPayload
            {
                Id = delivery.Id,
                Event = definition.Name,
                Severity = definition.Severity.ToString(),
                TenantId = endpoint.TenantId,
                SubjectType = occurrence.SubjectType,
                SubjectId = occurrence.SubjectId,
                Title = occurrence.Title,
                Detail = occurrence.Detail,
                Link = occurrence.Link,
                OccurredUtc = occurrence.OccurredUtc,
                Test = test
            }, _Json);
            return delivery;
        }

        private async Task AttemptAsync(NotificationDelivery delivery, CancellationToken token, int? maxAttempts = null)
        {
            NotificationEndpoint? endpoint = await _Database.NotificationEndpoints.ReadAsync(delivery.TenantId, delivery.EndpointId, token).ConfigureAwait(false);
            delivery.Attempts++;
            NotificationSendResult result;
            if (endpoint == null || (!endpoint.Active && !delivery.IsTest)) result = new NotificationSendResult { Error = endpoint == null ? "The endpoint is gone." : "The endpoint is not active." };
            else if (Sender == null) result = new NotificationSendResult { Error = "Notification delivery is not set up on this Admiral.", Retryable = true };
            else result = await Sender.SendAsync(endpoint, delivery, token).ConfigureAwait(false);
            CrashPoints.Hit(CrashPointNames.NotificationSent);

            delivery.StatusCode = result.StatusCode;
            delivery.Error = result.Error;
            int allowed = maxAttempts ?? _Settings.NotificationEndpoints.MaxAttempts;
            if (result.Delivered)
            {
                delivery.State = NotificationDeliveryStateEnum.Delivered;
                delivery.DeliveredUtc = _Time.GetUtcNow().UtcDateTime;
                delivery.NextAttemptUtc = null;
            }
            else if (result.Retryable && delivery.Attempts < allowed)
            {
                delivery.State = NotificationDeliveryStateEnum.Pending;
                TimeSpan wait = delivery.Attempts - 1 < RetryDelays.Count ? RetryDelays[delivery.Attempts - 1] : TimeSpan.FromHours(1);
                delivery.NextAttemptUtc = _Time.GetUtcNow().UtcDateTime + wait;
            }
            else
            {
                delivery.State = NotificationDeliveryStateEnum.Failed;
                delivery.NextAttemptUtc = null;
                _Logging.Warn(_Header + "delivery " + delivery.Id + " of " + delivery.EventName + " to " + delivery.EndpointId + " failed after " + delivery.Attempts + " attempt(s): " + result.Error);
            }

            NotificationTelemetry.Attempted(delivery.EventName, delivery.State);
            await _Database.NotificationDeliveries.UpdateAsync(delivery, token).ConfigureAwait(false);
        }

        #endregion
    }
}
