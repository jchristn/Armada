namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for one-time codes.
    /// </summary>
    public interface IOneTimeCodeMethods
    {
        /// <summary>
        /// Store a code.
        /// </summary>
        /// <param name="code">Code with its hash.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The stored code.</returns>
        Task<OneTimeCode> CreateAsync(OneTimeCode code, CancellationToken token = default);

        /// <summary>
        /// Read a code by its hash, used or not.
        /// </summary>
        /// <param name="codeHash">Hash.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The code, or null.</returns>
        Task<OneTimeCode?> ReadByHashAsync(string codeHash, CancellationToken token = default);

        /// <summary>
        /// Use a code. Of two callers with the same code, one gets it.
        /// </summary>
        /// <param name="codeHash">Hash.</param>
        /// <param name="kind">Kind the caller expects.</param>
        /// <param name="nowUtc">Now, in UTC.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The code, or null when it does not exist, is of another kind, expired or was used.</returns>
        Task<OneTimeCode?> RedeemAsync(string codeHash, OneTimeCodeKindEnum kind, DateTime nowUtc, CancellationToken token = default);

        /// <summary>
        /// Read a user's unused codes of a kind that have a time limit and are still within it.
        /// </summary>
        /// <param name="userId">User.</param>
        /// <param name="kind">Kind.</param>
        /// <param name="nowUtc">Current time.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The codes.</returns>
        Task<List<OneTimeCode>> EnumerateRunningAsync(string userId, OneTimeCodeKindEnum kind, DateTime nowUtc, CancellationToken token = default);

        /// <summary>
        /// Delete a user's unused codes of a kind.
        /// </summary>
        /// <param name="userId">User.</param>
        /// <param name="kind">Kind.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Number of codes deleted.</returns>
        Task<int> DeleteUnusedAsync(string userId, OneTimeCodeKindEnum kind, CancellationToken token = default);

        /// <summary>
        /// Delete every code of a tenant.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Number of codes deleted.</returns>
        Task<int> DeleteByTenantAsync(string tenantId, CancellationToken token = default);
    }
}
