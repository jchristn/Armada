namespace Armada.Core.Database.Interfaces
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The harness sessions conversations and standing orders run in, and what turns measured of them (AG-5.13).
    /// </summary>
    public interface IRunSessionMethods
    {
        /// <summary>
        /// Read the session of an owner.
        /// </summary>
        /// <param name="ownerKind">Owner kind.</param>
        /// <param name="ownerId">Owner id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The session, or null.</returns>
        Task<RunSession?> ReadAsync(RunSessionOwnerEnum ownerKind, string ownerId, CancellationToken token = default);

        /// <summary>
        /// Store the session of an owner, replacing the one it had.
        /// </summary>
        /// <param name="session">Session.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task UpsertAsync(RunSession session, CancellationToken token = default);

        /// <summary>
        /// Forget the session of an owner.
        /// </summary>
        /// <param name="ownerKind">Owner kind.</param>
        /// <param name="ownerId">Owner id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when there was one.</returns>
        Task<bool> DeleteAsync(RunSessionOwnerEnum ownerKind, string ownerId, CancellationToken token = default);

        /// <summary>
        /// Record on a turn whether it continued a session and how long its prompt was.
        /// </summary>
        /// <param name="turnId">Turn id.</param>
        /// <param name="mark">What it measured.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when the turn exists.</returns>
        Task<bool> MarkTurnAsync(string turnId, TurnSessionMark mark, CancellationToken token = default);

        /// <summary>
        /// Read what a turn measured of its session.
        /// </summary>
        /// <param name="turnId">Turn id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The mark, or null when the turn does not exist.</returns>
        Task<TurnSessionMark?> ReadTurnMarkAsync(string turnId, CancellationToken token = default);
    }
}
