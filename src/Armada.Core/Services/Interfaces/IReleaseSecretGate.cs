namespace Armada.Core.Services.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// What secret delivery asks the release pipeline (AG-8.12). The release pipeline implements it over ReleasePreconditions. While nothing does, a grant that names a registry gives nothing.
    /// </summary>
    public interface IReleaseSecretGate
    {
        /// <summary>
        /// The vessel a Publish mission releases. The mission itself runs in an empty workspace and names none.
        /// </summary>
        /// <param name="mission">Mission.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The vessel, or null when the mission publishes nothing.</returns>
        Task<string?> ReadVesselAsync(Mission mission, CancellationToken token = default)
        {
            return Task.FromResult<string?>(null);
        }

        /// <summary>
        /// The Harbor that a mission of a release runs on, because the release is built and published there.
        /// </summary>
        /// <param name="mission">Mission.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The Harbor, or null when the release binds it to none.</returns>
        Task<string?> ReadHostAsync(Mission mission, CancellationToken token = default)
        {
            return Task.FromResult<string?>(null);
        }

        /// <summary>
        /// The registry a mission publishes to.
        /// </summary>
        /// <param name="mission">The mission.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The registry id (reg_), or null when the mission is no Publish stage.</returns>
        Task<string?> ReadRegistryAsync(Mission mission, CancellationToken token = default);

        /// <summary>
        /// Why a run may not be given a key now: the release precondition that does not hold.
        /// </summary>
        /// <param name="run">The run, with its <see cref="SecretRun.RegistryId"/>.</param>
        /// <param name="grant">The grant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The condition in words, or null when all of them hold.</returns>
        Task<string?> RefuseAsync(SecretRun run, SecretGrant grant, CancellationToken token = default);
    }
}
