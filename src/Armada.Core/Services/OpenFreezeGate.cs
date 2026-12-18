namespace Armada.Core.Services
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// The gate of an Admiral that has no freezes: nothing is held.
    /// </summary>
    public sealed class OpenFreezeGate : IFreezeGate
    {
        /// <inheritdoc />
        public Task<FreezeHold?> FindHoldAsync(string tenantId, string? employeeId, string? lineageId, CancellationToken token = default)
        {
            return Task.FromResult<FreezeHold?>(null);
        }
    }
}
