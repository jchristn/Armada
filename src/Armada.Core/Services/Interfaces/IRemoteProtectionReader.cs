namespace Armada.Core.Services.Interfaces
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Reads what the remote of a vessel protects (AG-8.19). The release preview calls it before a vessel is ready to publish.
    /// </summary>
    public interface IRemoteProtectionReader
    {
        /// <summary>
        /// Read the protection of a vessel's release branch and tags. What cannot be read is Unknown, with the reason.
        /// </summary>
        /// <param name="vessel">The vessel.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The protection.</returns>
        /// <exception cref="System.ArgumentNullException">vessel is null.</exception>
        Task<RemoteProtection> ReadAsync(Vessel vessel, CancellationToken token = default);
    }
}
