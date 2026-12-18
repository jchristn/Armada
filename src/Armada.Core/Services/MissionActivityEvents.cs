namespace Armada.Core.Services
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Models;
    using SyslogLogging;

    /// <summary>
    /// Records what happens to a mission beside its status changes: that a captain was given it, reported progress on it, could
    /// not be started, or was started again. A step that cannot be recorded is logged and never stops the mission.
    /// Stateless and thread safe.
    /// </summary>
    public static class MissionActivityEvents
    {
        /// <summary>
        /// A captain was given the mission and its dock is ready.
        /// </summary>
        public const string Assigned = "mission.assigned";

        /// <summary>
        /// The captain's agent could not be started, and the mission waits for another try.
        /// </summary>
        public const string LaunchFailed = "mission.launch_failed";

        /// <summary>
        /// The mission failed before its agent ran, or could not be recovered.
        /// </summary>
        public const string Failed = "mission.failed";

        /// <summary>
        /// The captain's agent stopped responding and was started again.
        /// </summary>
        public const string RecoveryAttempted = "captain.recovery_attempted";

        /// <summary>
        /// The captain could not be started again, and the mission had already ended or moved on.
        /// </summary>
        public const string RecoveryAbandoned = "captain.recovery_abandoned";

        /// <summary>
        /// The captain reported progress with a status line.
        /// </summary>
        public const string Progress = "captain.progress";

        /// <summary>
        /// Record a step.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="logging">Logging.</param>
        /// <param name="eventType">One of the types of this class.</param>
        /// <param name="message">What happened.</param>
        /// <param name="mission">Mission.</param>
        /// <param name="captainId">Captain.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">database, logging, eventType, message or mission is null.</exception>
        /// <exception cref="OperationCanceledException">token was canceled.</exception>
        public static async Task RecordAsync(DatabaseDriver database, LoggingModule logging, string eventType, string message, Mission mission, string? captainId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            ArgumentNullException.ThrowIfNull(logging);
            ArgumentNullException.ThrowIfNull(eventType);
            ArgumentNullException.ThrowIfNull(message);
            ArgumentNullException.ThrowIfNull(mission);
            try
            {
                await database.Events.CreateAsync(new ArmadaEvent(eventType, message)
                {
                    TenantId = mission.TenantId, UserId = mission.UserId, EntityType = "mission", EntityId = mission.Id, CaptainId = captainId, MissionId = mission.Id,
                    VesselId = mission.VesselId, VoyageId = mission.VoyageId, EmployeeId = mission.EmployeeId, LineageId = mission.LineageId
                }, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
            {
                logging.Warn("[MissionActivityEvents] could not record " + eventType + " for mission " + mission.Id + ": " + ex.Message);
            }
        }
    }
}
