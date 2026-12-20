namespace Test.Shared.Infrastructure
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// A secret provider that hands out one fixed value and counts what is given back.
    /// </summary>
    public sealed class CountingSecretProvider : ISecretProvider
    {
        private readonly string _Value;
        private int _Released = 0;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="value">The value every reference resolves to.</param>
        public CountingSecretProvider(string value)
        {
            _Value = value;
        }

        /// <summary>
        /// How many resolutions were given back.
        /// </summary>
        public int Released => _Released;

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
            return Task.FromResult(SecretResolution.Resolved(reference, _Value));
        }

        /// <inheritdoc />
        public Task<bool> ReleaseAsync(SecretResolution resolution, CancellationToken token = default)
        {
            Interlocked.Increment(ref _Released);
            return Task.FromResult(true);
        }
    }
}
