namespace Armada.Core.Services.Interfaces
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Takes a trip to the common manager of the employees in it, or to a person when there is none. The escalation service
    /// (AG-7.7) implements it; without one a trip is recorded and told to clients, and asks nobody.
    /// </summary>
    public interface IGuardEscalations
    {
        /// <summary>
        /// Raise an escalation about a trip.
        /// </summary>
        /// <param name="trip">The trip, not stored yet.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The escalation id, or null when none was raised.</returns>
        Task<string?> RaiseAsync(GuardEvent trip, CancellationToken token = default);
    }
}
