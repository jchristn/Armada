namespace Armada.Core.Services.Releases
{
    using System;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Models;
    using SyslogLogging;

    /// <summary>
    /// Writes the events of releases and tells listeners (AG-8.24). An event that cannot be written never stops a release.
    /// </summary>
    public sealed class ReleaseEvents
    {
        #region Public-Members

        /// <summary>
        /// Event when an approval is asked for, answered, goes stale or is closed.
        /// </summary>
        public const string Approval = "release.approval";

        /// <summary>
        /// Event when the pipeline of a release moves.
        /// </summary>
        public const string Progress = "release.progress";

        /// <summary>
        /// Event when a publish intent moves.
        /// </summary>
        public const string Intent = "release.intent";

        /// <summary>
        /// Called with every event, for the WebSocket.
        /// </summary>
        public Action<ArmadaEvent>? OnEvent { get; set; } = null;

        #endregion

        #region Private-Members

        private const string _Header = "[ReleaseEvents] ";
        private readonly DatabaseDriver _Database;
        private readonly LoggingModule _Logging;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="logging">Logging.</param>
        public ReleaseEvents(DatabaseDriver database, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Tell that a pipeline moved.
        /// </summary>
        /// <param name="run">Pipeline.</param>
        /// <param name="message">What happened.</param>
        /// <returns>A task.</returns>
        public Task MovedAsync(ReleaseRun run, string message)
        {
            ArgumentNullException.ThrowIfNull(run);
            return RaiseAsync(new ArmadaEvent(Progress, message)
            {
                TenantId = run.TenantId, UserId = run.UserId, EntityType = "release", EntityId = run.ReleaseId, VesselId = run.VesselId, EmployeeId = run.EmployeeId, LineageId = run.LineageId
            });
        }

        /// <summary>
        /// Tell that an approval was asked, answered or closed.
        /// </summary>
        /// <param name="approval">Approval.</param>
        /// <param name="message">What happened.</param>
        /// <returns>A task.</returns>
        public Task ApprovalAsync(ReleaseApproval approval, string message)
        {
            ArgumentNullException.ThrowIfNull(approval);
            return RaiseAsync(new ArmadaEvent(Approval, message)
            {
                TenantId = approval.TenantId, UserId = approval.AnsweredByUserId ?? approval.RequestedByUserId, EntityType = "release_approval", EntityId = approval.Id, VesselId = approval.VesselId,
                EmployeeId = approval.RequestedByEmployeeId, LineageId = approval.LineageId
            });
        }

        /// <summary>
        /// Tell that a publish intent moved.
        /// </summary>
        /// <param name="intent">Intent.</param>
        /// <param name="message">What happened.</param>
        /// <returns>A task.</returns>
        public Task IntentAsync(PublishIntent intent, string message)
        {
            ArgumentNullException.ThrowIfNull(intent);
            return RaiseAsync(new ArmadaEvent(Intent, message)
            {
                TenantId = intent.TenantId, EntityType = "publish_intent", EntityId = intent.Id, VesselId = intent.VesselId, MissionId = intent.MissionId, EmployeeId = intent.EmployeeId, LineageId = intent.LineageId
            });
        }

        #endregion

        #region Private-Methods

        private async Task RaiseAsync(ArmadaEvent evt)
        {
            try
            {
                await _Database.Events.CreateAsync(evt).ConfigureAwait(false);
                OnEvent?.Invoke(evt);
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "could not record " + evt.EventType + " of " + evt.EntityId + ": " + ex.Message);
            }
        }

        #endregion
    }
}
