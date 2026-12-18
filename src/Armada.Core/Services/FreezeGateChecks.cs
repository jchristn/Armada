namespace Armada.Core.Services
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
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
    }
}
