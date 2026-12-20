namespace Test.Shared.Infrastructure
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// A secret provider that hands out one key and then cannot end its lease (O-31).
    /// </summary>
    public sealed class LeaseEndFailingSecretProvider : ISecretProvider
    {
        /// <summary>
        /// The key handed out.
        /// </summary>
        public string Value { get; set; } = "registry-key-0123456789";

        /// <summary>
        /// Times the lease end was asked for.
        /// </summary>
        public int Releases { get; private set; } = 0;

        /// <inheritdoc />
        public bool Handles(SecretReference reference)
        {
            return true;
        }

        /// <inheritdoc />
        public Task<SecretResolution> CheckAsync(SecretReference reference, SecretResolutionContext context, CancellationToken token = default)
        {
            return Task.FromResult(SecretResolution.Present(reference));
        }

        /// <inheritdoc />
        public Task<SecretResolution> ResolveAsync(SecretReference reference, SecretResolutionContext context, CancellationToken token = default)
        {
            return Task.FromResult(SecretResolution.Resolved(reference, Value));
        }

        /// <inheritdoc />
        public Task<bool> ReleaseAsync(SecretResolution resolution, CancellationToken token = default)
        {
            Releases++;
            throw new InvalidOperationException("The secret store did not answer.");
        }
    }
}
