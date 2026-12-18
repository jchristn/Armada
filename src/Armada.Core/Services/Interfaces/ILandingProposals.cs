namespace Armada.Core.Services.Interfaces
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Puts finished work before the people and managers who may allow its landing. An answer comes back as
    /// <see cref="HeldLandings.ReleaseAsync"/> followed by a landing.
    /// </summary>
    public interface ILandingProposals
    {
        /// <summary>
        /// Propose a landing. It is called at least once for each run of a held mission, so file nothing twice for the same
        /// mission and run.
        /// </summary>
        /// <param name="proposal">What would land, who may allow it and the diff.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task. A failure is retried by the Admiral's health check.</returns>
        Task ProposeAsync(LandingProposal proposal, CancellationToken token = default);
    }
}
