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
    /// The objective refinement sessions a freeze of the tenant or the server stops. A session has no employee and no lineage.
    /// </summary>
    public sealed class FreezableRefinementSessions : IFreezableWork
    {
        #region Public-Members

        /// <inheritdoc />
        public FreezableWorkKindEnum Kind => FreezableWorkKindEnum.RefinementSession;

        #endregion

        #region Private-Members

        private readonly DatabaseDriver _Database;
        private readonly ObjectiveRefinementCoordinator _Sessions;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="sessions">Session coordinator.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public FreezableRefinementSessions(DatabaseDriver database, ObjectiveRefinementCoordinator sessions)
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
            return (await _Database.ObjectiveRefinementSessions.EnumerateAsync(token).ConfigureAwait(false)).Where(s => IsOpen(s) && reach.Holds(s.TenantId, null, null))
                .Select(s => new FreezableWorkItem { Kind = Kind, Id = s.Id, Title = s.Title, Status = s.Status.ToString(), Running = true }).ToList();
        }

        /// <inheritdoc />
        public async Task CancelAsync(FreezableWorkItem item, Freeze freeze, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(item);
            ObjectiveRefinementSession? session = await _Database.ObjectiveRefinementSessions.ReadAsync(item.Id, token).ConfigureAwait(false);
            if (session != null && IsOpen(session)) await _Sessions.StopAsync(session, token).ConfigureAwait(false);
        }

        #endregion

        #region Private-Methods

        private static bool IsOpen(ObjectiveRefinementSession session)
        {
            return session.Status == ObjectiveRefinementSessionStatusEnum.Active || session.Status == ObjectiveRefinementSessionStatusEnum.Responding || session.Status == ObjectiveRefinementSessionStatusEnum.Stopping;
        }

        #endregion
    }
}
