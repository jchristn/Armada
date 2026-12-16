namespace Armada.Onboarding.Database.Interfaces
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Leases that let one replica at a time run a background job.
    /// </summary>
    public interface IJobLeaseMethods
    {
        /// <summary>
        /// Take or renew a lease with conditional writes: succeeds when the lease is free, expired, or already held by
        /// this holder.
        /// </summary>
        /// <param name="name">Job name.</param>
        /// <param name="holder">This replica's id.</param>
        /// <param name="now">Now.</param>
        /// <param name="expiresUtc">Lease expiry.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when this holder has the lease.</returns>
        Task<bool> TryAcquireAsync(string name, string holder, DateTime now, DateTime expiresUtc, CancellationToken token = default);
    }
}
