namespace Test.Shared.Infrastructure
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// A release pipeline that publishes to one registry and can refuse.
    /// </summary>
    public sealed class StubReleaseSecretGate : IReleaseSecretGate
    {
        /// <summary>Registry every mission publishes to.</summary>
        public string? RegistryId { get; set; } = "reg_test";

        /// <summary>Why it refuses, or null.</summary>
        public string? Refusal { get; set; } = null;

        /// <inheritdoc />
        public Task<string?> ReadRegistryAsync(Mission mission, CancellationToken token = default)
        {
            return Task.FromResult(RegistryId);
        }

        /// <inheritdoc />
        public Task<string?> RefuseAsync(SecretRun run, SecretGrant grant, CancellationToken token = default)
        {
            return Task.FromResult(Refusal);
        }
    }
}
