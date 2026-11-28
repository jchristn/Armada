namespace Armada.Runtimes
{
    using System.Threading.Tasks;

    /// <summary>
    /// Lease bookkeeping for one login inside <see cref="RuntimeLoginLeases"/>. Guarded by the owner's lock.
    /// </summary>
    internal sealed class RuntimeLoginLeaseState
    {
        /// <summary>Shared leases held.</summary>
        public int SharedCount { get; set; } = 0;

        /// <summary>Whether an exclusive lease is held.</summary>
        public bool Exclusive { get; set; } = false;

        /// <summary>Completed whenever a lease on this login is released.</summary>
        public TaskCompletionSource Changed { get; set; } = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    }
}
