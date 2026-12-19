namespace Armada.Core.Services
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Refuses work that a freeze holds.
    /// </summary>
    public static class FreezeGateChecks
    {
        /// <summary>
        /// Throw when a freeze holds the work.
        /// </summary>
        /// <param name="gate">The gate.</param>
        /// <param name="tenantId">Tenant of the work.</param>
        /// <param name="employeeId">Employee that does it, or null.</param>
        /// <param name="lineageId">Its lineage, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="gate"/> is null.</exception>
        /// <exception cref="FrozenException">A freeze holds the work.</exception>
        public static async Task RequireOpenAsync(this IFreezeGate gate, string? tenantId, string? employeeId = null, string? lineageId = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(gate);
            FreezeHold? hold = await gate.FindHoldAsync(tenantId ?? "", employeeId, lineageId, token).ConfigureAwait(false);
            if (hold != null) throw new FrozenException(hold);
        }

        /// <summary>
        /// Throw when a freeze holds the run that would decide about work, or the work itself. A person is never held.
        /// </summary>
        /// <param name="gate">The gate.</param>
        /// <param name="caller">The caller.</param>
        /// <param name="tenantId">Tenant of the work.</param>
        /// <param name="lineageId">Lineage of the work, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="gate"/> or <paramref name="caller"/> is null.</exception>
        /// <exception cref="FrozenException">A freeze holds the run or the work.</exception>
        public static async Task RequireDeciderOpenAsync(this IFreezeGate gate, AuthContext caller, string? tenantId, string? lineageId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            if (!CallerKinds.IsRun(caller)) return;
            await gate.RequireOpenAsync(tenantId, caller.EmployeeId, caller.LineageId, token).ConfigureAwait(false);
            if (!String.IsNullOrEmpty(lineageId) && lineageId != caller.LineageId) await gate.RequireOpenAsync(tenantId, null, lineageId, token).ConfigureAwait(false);
        }
    }
}
