namespace Armada.Core.Services
{
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Withdraws the Agent Card of a retired employee. The directory (AG-3.8) implements it; until then a retirement
    /// withdraws nothing.
    /// </summary>
    public interface IAgentCardWithdrawal
    {
        /// <summary>
        /// Withdraw the card of an employee, if it has one.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="employeeId">Employee id.</param>
        /// <param name="reason">Why, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task WithdrawAsync(string tenantId, string employeeId, string? reason, CancellationToken token = default);
    }
}
