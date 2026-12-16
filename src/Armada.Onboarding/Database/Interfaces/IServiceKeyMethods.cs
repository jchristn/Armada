namespace Armada.Onboarding.Database.Interfaces
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Service-wide generated values shared by every replica (for example the generated encryption key).
    /// </summary>
    public interface IServiceKeyMethods
    {
        /// <summary>
        /// Read a value, storing <paramref name="candidate"/> first when none exists (the first replica wins).
        /// </summary>
        /// <param name="name">Name.</param>
        /// <param name="candidate">Value to store when missing.</param>
        /// <param name="now">Now.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The stored value.</returns>
        Task<string> GetOrCreateAsync(string name, string candidate, DateTime now, CancellationToken token = default);
    }
}
