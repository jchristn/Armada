namespace Armada.Onboarding.Database.Interfaces
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Onboarding.Models;

    /// <summary>
    /// Plans.
    /// </summary>
    public interface IPlanMethods
    {
        /// <summary>
        /// Insert or update a plan.
        /// </summary>
        /// <param name="plan">Plan.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task UpsertAsync(Plan plan, CancellationToken token = default);

        /// <summary>
        /// Read by name.
        /// </summary>
        /// <param name="name">Plan name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Plan or null.</returns>
        Task<Plan?> ReadAsync(string name, CancellationToken token = default);

        /// <summary>
        /// Every plan, cheapest first.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Plans.</returns>
        Task<List<Plan>> ListAsync(CancellationToken token = default);
    }
}
