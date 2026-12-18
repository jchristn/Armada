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
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Raises the notification events that come from a condition rather than a call (AG-5.11): a freeze placed, a guard
    /// tripped, a mission over its time, missions waiting with no free captain, a stalled captain and a failed mission. It
    /// looks only at tenants with an active endpoint. Each occurrence has a dedupe key, so a second look raises nothing new.
    /// </summary>
    public sealed class NotificationMonitor
    {
        #region Public-Members

        /// <summary>
        /// How far back a sweep looks for freezes and guard trips.
        /// </summary>
        public static readonly TimeSpan Lookback = TimeSpan.FromHours(6);

        #endregion

        #region Private-Members

        private readonly string _Header = "[NotificationMonitor] ";
        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;
        private readonly INotificationEvents _Events;
        private readonly LoggingModule _Logging;
        private readonly TimeProvider _Time;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="settings">Settings.</param>
        /// <param name="events">Where events are raised.</param>
        /// <param name="logging">Logging module.</param>
        /// <param name="time">Clock, or null for the system's.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public NotificationMonitor(DatabaseDriver database, ArmadaSettings settings, INotificationEvents events, LoggingModule logging, TimeProvider? time = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Events = events ?? throw new ArgumentNullException(nameof(events));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Time = time ?? TimeProvider.System;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Look at every tenant with an active endpoint once.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many deliveries were queued.</returns>
        public async Task<int> SweepAsync(CancellationToken token = default)
        {
            int queued = 0;
            EnumerationResult<NotificationEndpoint> endpoints = await _Database.NotificationEndpoints.EnumerateAsync(null, new EnumerationQuery { MaxResults = 1000 }, token).ConfigureAwait(false);
            foreach (string tenantId in endpoints.Objects.Where(e => e.Active).Select(e => e.TenantId).Distinct(StringComparer.Ordinal))
            {
                try
                {
                    queued += await SweepTenantAsync(tenantId, token).ConfigureAwait(false);
                }
                catch (Exception ex) when (!(ex is OperationCanceledException))
                {
                    _Logging.Warn(_Header + "sweep of tenant " + tenantId + " failed: " + ex.Message);
                }
            }

            return queued;
        }

        /// <summary>
        /// Raise mission.failed when a mission that changed has failed.
        /// </summary>
        /// <param name="missionId">Mission id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many deliveries were queued.</returns>
        public async Task<int> OnMissionChangedAsync(string? missionId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(missionId)) return 0;
            Mission? mission = await _Database.Missions.ReadAsync(missionId, token).ConfigureAwait(false);
            if (mission == null || mission.Status != MissionStatusEnum.Failed || String.IsNullOrEmpty(mission.TenantId)) return 0;
            string at = (mission.CompletedUtc ?? mission.LastUpdateUtc).Ticks.ToString(CultureInfo.InvariantCulture);
            return await RaiseAsync(mission.TenantId, NotificationEventCatalog.MissionFailed, "mission", mission.Id, "Mission failed: " + mission.Title, "/missions/" + mission.Id, mission.Id + ":" + at, token).ConfigureAwait(false);
        }

        #endregion

        #region Private-Methods

        private async Task<int> SweepTenantAsync(string tenantId, CancellationToken token)
        {
            int queued = 0;
            DateTime now = _Time.GetUtcNow().UtcDateTime;
            DateTime since = now - Lookback;

            foreach (Freeze freeze in (await _Database.Freezes.EnumerateActiveAsync(tenantId, token).ConfigureAwait(false)).Where(f => f.CreatedUtc >= since))
                queued += await RaiseAsync(tenantId, NotificationEventCatalog.FreezePlaced, "freeze", freeze.Id,
                    "Freeze placed on " + freeze.Scope + (freeze.ScopeId == null ? String.Empty : " " + freeze.ScopeId) + ": " + freeze.Reason, "/organization?tab=chart", freeze.Id, token).ConfigureAwait(false);

            EnumerationResult<GuardEvent> trips = await _Database.GuardEvents.EnumeratePageAsync(new EnumerationQuery { MaxResults = 100, CreatedAfter = since }, ScopedEnumerationFilter.ForTenant(tenantId), null, token).ConfigureAwait(false);
            foreach (GuardEvent trip in trips.Objects)
                queued += await RaiseAsync(tenantId, NotificationEventCatalog.GuardTripped, "guard_event", trip.Id, trip.Guard + " tripped: " + trip.Detail,
                    trip.LineageId == null ? "/activity" : "/lineages/" + trip.LineageId, trip.Id, token).ConfigureAwait(false);

            int overdue = _Settings.NotificationEndpoints.MissionOverdueMinutes;
            foreach (Mission mission in (await _Database.Missions.EnumerateByStatusAsync(tenantId, MissionStatusEnum.InProgress, token).ConfigureAwait(false))
                .Where(m => m.StartedUtc.HasValue && now - m.StartedUtc.Value >= TimeSpan.FromMinutes(overdue)))
                queued += await RaiseAsync(tenantId, NotificationEventCatalog.MissionOverdue, "mission", mission.Id,
                    "Mission in progress for more than " + overdue + " minutes: " + mission.Title, "/missions/" + mission.Id, mission.Id + ":" + mission.StartedUtc!.Value.Ticks.ToString(CultureInfo.InvariantCulture), token).ConfigureAwait(false);

            List<Mission> pending = await _Database.Missions.EnumerateByStatusAsync(tenantId, MissionStatusEnum.Pending, token).ConfigureAwait(false);
            Mission? oldest = pending.OrderBy(m => m.CreatedUtc).FirstOrDefault();
            if (oldest != null && now - oldest.CreatedUtc >= TimeSpan.FromMinutes(_Settings.NotificationEndpoints.PoolExhaustedMinutes)
                && (await _Database.Captains.EnumerateByStateAsync(tenantId, CaptainStateEnum.Idle, token).ConfigureAwait(false)).Count == 0)
                queued += await RaiseAsync(tenantId, NotificationEventCatalog.PoolExhausted, "mission", oldest.Id,
                    pending.Count + " mission(s) wait and no captain is free", "/missions?status=Pending", "pool:" + oldest.Id, token).ConfigureAwait(false);

            foreach (Captain captain in await _Database.Captains.EnumerateByStateAsync(tenantId, CaptainStateEnum.Stalled, token).ConfigureAwait(false))
                queued += await RaiseAsync(tenantId, NotificationEventCatalog.CaptainStalled, "captain", captain.Id, "Captain stalled: " + captain.Name,
                    "/captains/" + captain.Id, captain.Id + ":" + (captain.LastHeartbeatUtc ?? captain.LastUpdateUtc).Ticks.ToString(CultureInfo.InvariantCulture), token).ConfigureAwait(false);

            foreach (Credential credential in await _Database.Credentials.EnumerateAsync(tenantId, token).ConfigureAwait(false))
            {
                NotificationOccurrence? near = NotificationOccurrences.NearExpiry(credential, now);
                if (near == null) continue;
                near.OccurredUtc = now;
                queued += await _Events.RaiseAsync(near, token).ConfigureAwait(false);
            }

            return queued;
        }

        private Task<int> RaiseAsync(string tenantId, string eventName, string subjectType, string subjectId, string title, string link, string key, CancellationToken token)
        {
            return _Events.RaiseAsync(new NotificationOccurrence
            {
                TenantId = tenantId,
                EventName = eventName,
                SubjectType = subjectType,
                SubjectId = subjectId,
                Title = title.Length > 300 ? title.Substring(0, 300) : title,
                Link = link,
                DedupeKey = eventName + ":" + key,
                OccurredUtc = _Time.GetUtcNow().UtcDateTime
            }, token);
        }

        #endregion
    }
}
