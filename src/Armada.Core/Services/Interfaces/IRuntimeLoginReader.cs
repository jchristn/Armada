namespace Armada.Core.Services.Interfaces
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Reads runtime login records for usage capture, so a bound captain's probe runs against its login's directory on
    /// its login's host. Implementations must be thread safe and never return token material (a login record has none).
    /// </summary>
    public interface IRuntimeLoginReader
    {
        /// <summary>
        /// Read one login in a tenant.
        /// </summary>
        /// <param name="tenantId">Owning tenant.</param>
        /// <param name="loginId">Runtime login identifier (rlg_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The login, or null when it does not exist in the tenant.</returns>
        /// <exception cref="System.ArgumentNullException">loginId is null or empty.</exception>
        Task<RuntimeLogin?> ReadAsync(string tenantId, string loginId, CancellationToken token = default);
    }
}
