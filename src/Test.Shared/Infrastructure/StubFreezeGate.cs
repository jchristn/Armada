namespace Test.Shared.Infrastructure
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// A freeze gate whose answer a test sets.
    /// </summary>
    public sealed class StubFreezeGate : IFreezeGate
    {
        /// <summary>
        /// The hold that applies to everyone, or null for none.
        /// </summary>
        public FreezeHold? Hold { get; set; } = null;

        /// <inheritdoc />
        public Task<FreezeHold?> FindHoldAsync(string tenantId, string? employeeId, string? lineageId, CancellationToken token = default)
        {
            return Task.FromResult(Hold);
        }
    }
}
