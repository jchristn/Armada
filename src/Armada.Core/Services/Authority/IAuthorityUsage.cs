namespace Armada.Core.Services.Authority
{
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Counts what an employee has running, for the parallel limit of a Dispatch item.
    /// </summary>
    public interface IAuthorityUsage
    {
        /// <summary>
        /// How many pieces of work that an employee started are running.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="employeeId">Employee id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The number.</returns>
        Task<int> CountRunningAsync(string tenantId, string employeeId, CancellationToken token = default);
    }
}
