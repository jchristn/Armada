namespace Armada.Server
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

    /// <summary>
    /// The planning sessions a freeze of the tenant or the server stops. A session has no employee and no lineage.
    /// </summary>
    public sealed class FreezablePlanningSessions : IFreezableWork
    {
        #region Public-Members

        /// <inheritdoc />
        public FreezableWorkKindEnum Kind => FreezableWorkKindEnum.PlanningSession;

        #endregion

        #region Private-Members

        private readonly DatabaseDriver _Database;
        private readonly PlanningSessionCoordinator _Sessions;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="sessions">Session coordinator.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public FreezablePlanningSessions(DatabaseDriver database, PlanningSessionCoordinator sessions)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Sessions = sessions ?? throw new ArgumentNullException(nameof(sessions));
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task<List<FreezableWorkItem>> ListAsync(FreezeReach reach, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(reach);
            List<PlanningSession> sessions;
            try
            {
                sessions = await _Database.PlanningSessions.EnumerateAsync(token).ConfigureAwait(false);
            }
            catch (NotSupportedException)
            {
                // Planning sessions exist on SQLite only, so there are none to hold here.
                return new List<FreezableWorkItem>();
            }

            return sessions.Where(s => IsOpen(s) && reach.Holds(s.TenantId, null, null))
                .Select(s => new FreezableWorkItem { Kind = Kind, Id = s.Id, Title = s.Title, Status = s.Status.ToString(), Running = true }).ToList();
        }

        /// <inheritdoc />
        public async Task CancelAsync(FreezableWorkItem item, Freeze freeze, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(item);
            PlanningSession? session = await _Database.PlanningSessions.ReadAsync(item.Id, token).ConfigureAwait(false);
            if (session != null && IsOpen(session)) await _Sessions.StopAsync(session, token).ConfigureAwait(false);
        }

        #endregion

        #region Private-Methods

        private static bool IsOpen(PlanningSession session)
        {
            return session.Status == PlanningSessionStatusEnum.Active || session.Status == PlanningSessionStatusEnum.Responding || session.Status == PlanningSessionStatusEnum.Stopping;
        }

        #endregion
    }
}
