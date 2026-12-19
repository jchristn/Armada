namespace Test.Shared.Infrastructure
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Another secret manager that has every secret it is asked for, with a value that opens nothing.
    /// </summary>
    public sealed class StubSecretProvider : ISecretProvider
    {
        /// <summary>The value it answers.</summary>
        public string Value { get; set; } = "stub-canary-value-0123456789";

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
            return Task.FromResult(true);
        }
    }
}
