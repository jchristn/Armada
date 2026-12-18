namespace Armada.Core.Database.Interfaces
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Locks a person placed on employees against retuning, and the battery packs a person approved as evaluation sets.
    /// </summary>
    public interface IEmployeeLockMethods
    {
        /// <summary>
        /// Replace the locks on an employee.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="employeeId">Employee id.</param>
        /// <param name="locks">The locks after the change; empty removes them all.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task ReplaceAsync(string tenantId, string employeeId, IReadOnlyList<EmployeeLock> locks, CancellationToken token = default);

        /// <summary>
        /// The locks on an employee.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="employeeId">Employee id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The locks.</returns>
        Task<List<EmployeeLock>> EnumerateAsync(string tenantId, string employeeId, CancellationToken token = default);

        /// <summary>
        /// Store a person's approval of a battery pack as an evaluation set, over any earlier one.
        /// </summary>
        /// <param name="approval">Approval, with its tenant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The approval.</returns>
        Task<EvaluationSetApproval> ApproveAsync(EvaluationSetApproval approval, CancellationToken token = default);

        /// <summary>
        /// Withdraw the approval of a battery pack.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="packId">Pack id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when there was one.</returns>
        Task<bool> WithdrawApprovalAsync(string tenantId, string packId, CancellationToken token = default);

        /// <summary>
        /// Read the approval of a battery pack.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="packId">Pack id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The approval, or null.</returns>
        Task<EvaluationSetApproval?> ReadApprovalAsync(string tenantId, string packId, CancellationToken token = default);

        /// <summary>
        /// The approved evaluation sets of a tenant.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The approvals, newest first.</returns>
        Task<List<EvaluationSetApproval>> EnumerateApprovalsAsync(string tenantId, CancellationToken token = default);
    }
}
