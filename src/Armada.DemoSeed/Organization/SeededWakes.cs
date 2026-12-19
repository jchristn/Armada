namespace Armada.DemoSeed.Organization
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// The scheduler of an Admiral that does not run: nothing wakes while the seeder writes.
    /// </summary>
    internal sealed class SeededWakes : IWakeScheduler
    {
        /// <inheritdoc />
        public Task<Wake> WakeNowAsync(WakeRequest request, CancellationToken token = default)
        {
            throw new NotSupportedException("The seeder wakes nobody.");
        }

        /// <inheritdoc />
        public Task<string?> WhyAsleepAsync(string tenantId, string employeeId, CancellationToken token = default)
        {
            throw new NotSupportedException("The seeder wakes nobody.");
        }

        /// <inheritdoc />
        public Task<TriggerWakeResult> WakeFromTriggerAsync(TriggerWakeRequest request, CancellationToken token = default)
        {
            throw new NotSupportedException("The seeder wakes nobody.");
        }
    }
}
