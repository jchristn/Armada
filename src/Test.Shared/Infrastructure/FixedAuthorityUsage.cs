namespace Test.Shared.Infrastructure
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Services.Authority;

    /// <summary>
    /// Reports a set number of running pieces of work.
    /// </summary>
    public sealed class FixedAuthorityUsage : IAuthorityUsage
    {
        /// <summary>
        /// The number.
        /// </summary>
        public int Running { get; set; } = 0;

        /// <inheritdoc />
        public Task<int> CountRunningAsync(string tenantId, string employeeId, CancellationToken token = default)
        {
            return Task.FromResult(Running);
        }
    }
}
