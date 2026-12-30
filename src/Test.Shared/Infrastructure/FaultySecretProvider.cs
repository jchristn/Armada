namespace Test.Shared.Infrastructure
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// A source of secrets that fails, or does not answer until the caller gives up, or gives its value once it is told to.
    /// </summary>
    internal sealed class FaultySecretProvider : ISecretProvider
    {
        /// <summary>The value it has.</summary>
        internal string Value { get; set; } = SecretGrantFixture.Canary();

        /// <summary>Why it fails, or null when it answers.</summary>
        internal string? Failure { get; set; } = null;

        /// <summary>Whether it never answers.</summary>
        internal bool Hangs { get; set; } = false;

        /// <summary>Completes when it was asked for a value.</summary>
        internal TaskCompletionSource Asked { get; } = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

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
        public async Task<SecretResolution> ResolveAsync(SecretReference reference, SecretResolutionContext context, CancellationToken token = default)
        {
            Asked.TrySetResult();
            if (Hangs) await Task.Delay(Timeout.Infinite, token).ConfigureAwait(false);
            return Failure == null ? SecretResolution.Resolved(reference, Value) : SecretResolution.Unavailable(reference, SecretResolutionStateEnum.Failed, Failure);
        }

        /// <inheritdoc />
        public Task<bool> ReleaseAsync(SecretResolution resolution, CancellationToken token = default)
        {
            return Task.FromResult(true);
        }
    }
}
