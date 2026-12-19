namespace Armada.Core.Services.Interfaces
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// The single owner of "is it time" (AG-5.6). Everything that wakes a standing order outside its schedule, a person or a
    /// trigger, asks here, so every wake is one row per order and due instant and counts against the wake rate.
    /// </summary>
    public interface IWakeScheduler
    {
        /// <summary>
        /// Wake an order now. The wake is written at once and started on the scheduler's next pass, under the same freeze,
        /// guard and concurrency rules as a scheduled one.
        /// </summary>
        /// <param name="request">The order and what fired it.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The wake. It is Ended with Skipped when the order's employee is frozen.</returns>
        /// <exception cref="System.Collections.Generic.KeyNotFoundException">No such order.</exception>
        /// <exception cref="System.InvalidOperationException">The order is a Draft, or a wake of it is already running.</exception>
        Task<Wake> WakeNowAsync(WakeRequest request, CancellationToken token = default);

        /// <summary>
        /// Wake a standing order or an employee now, because a trigger fired. The wake records the trigger and its fires as
        /// what fired it, runs in the lineage given, and does not move the order's schedule.
        /// </summary>
        /// <param name="request">The order or employee, the trigger, its fires and the digest.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The wake, or why it was skipped.</returns>
        Task<TriggerWakeResult> WakeFromTriggerAsync(TriggerWakeRequest request, CancellationToken token = default);

        /// <summary>
        /// Why an employee cannot be woken at this moment: a freeze, which a spent budget sets too, the wake rate, or the
        /// tenant's wakes per day. It starts nothing.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="employeeId">Employee.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The reason, or null when it can.</returns>
        Task<string?> WhyAsleepAsync(string tenantId, string employeeId, CancellationToken token = default);
    }
}
