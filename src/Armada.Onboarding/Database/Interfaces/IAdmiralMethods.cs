namespace Armada.Onboarding.Database.Interfaces
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Onboarding.Models;

    /// <summary>
    /// Admirals.
    /// </summary>
    public interface IAdmiralMethods
    {
        /// <summary>
        /// Insert or update an Admiral.
        /// </summary>
        /// <param name="admiral">Admiral.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task UpsertAsync(AdmiralRecord admiral, CancellationToken token = default);

        /// <summary>
        /// Every Admiral.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Admirals.</returns>
        Task<List<AdmiralRecord>> ListAsync(CancellationToken token = default);
    }
}
