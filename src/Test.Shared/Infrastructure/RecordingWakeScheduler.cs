namespace Test.Shared.Infrastructure
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// A wake scheduler that records what triggers ask it to wake and wakes nothing.
    /// </summary>
    public sealed class RecordingWakeScheduler : IWakeScheduler
    {
        /// <summary>
        /// The requests, in order.
        /// </summary>
        public List<TriggerWakeRequest> Requests { get; } = new List<TriggerWakeRequest>();

        /// <summary>
        /// When set, every wake is skipped with this reason.
        /// </summary>
        public string? SkipReason { get; set; } = null;

        /// <summary>
        /// When set, every employee is asleep for this reason.
        /// </summary>
        public string? AsleepReason { get; set; } = null;

        /// <summary>
        /// Called once a trigger's wake was recorded, or null.
        /// </summary>
        public System.Action? Woken { get; set; } = null;

        /// <inheritdoc />
        public Task<Wake> WakeNowAsync(WakeRequest request, CancellationToken token = default)
        {
            return Task.FromResult(new Wake { StandingOrderId = request.StandingOrderId, Source = request.Source });
        }

        /// <inheritdoc />
        public Task<string?> WhyAsleepAsync(string tenantId, string employeeId, CancellationToken token = default)
        {
            return Task.FromResult(AsleepReason);
        }

        /// <inheritdoc />
        public Task<TriggerWakeResult> WakeFromTriggerAsync(TriggerWakeRequest request, CancellationToken token = default)
        {
            lock (Requests) Requests.Add(request);
            TriggerWakeResult result = SkipReason != null
                ? new TriggerWakeResult { Skipped = true, Reason = SkipReason }
                : new TriggerWakeResult { WakeId = "wak_test" + Requests.Count };
            Woken?.Invoke();
            return Task.FromResult(result);
        }
    }
}
