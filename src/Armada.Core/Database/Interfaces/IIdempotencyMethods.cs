namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for idempotency keys.
    /// </summary>
    public interface IIdempotencyMethods
    {
        /// <summary>Hold a key for a call. Returns the stored record: the given one when the key was free or had expired, and the earlier one otherwise.</summary>
        Task<IdempotencyRecord> ClaimAsync(IdempotencyRecord record, DateTime nowUtc, CancellationToken token = default);

        /// <summary>Read a key of a caller.</summary>
        Task<IdempotencyRecord?> ReadAsync(string caller, string key, CancellationToken token = default);

        /// <summary>Store how the call ended.</summary>
        Task CompleteAsync(IdempotencyRecord record, CancellationToken token = default);

        /// <summary>Free a key whose call did nothing.</summary>
        Task ReleaseAsync(IdempotencyRecord record, CancellationToken token = default);

        /// <summary>Delete expired keys. Returns the number deleted.</summary>
        Task<int> DeleteExpiredAsync(DateTime nowUtc, CancellationToken token = default);
    }
}
