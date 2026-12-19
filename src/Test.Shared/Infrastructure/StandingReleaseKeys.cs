namespace Test.Shared.Infrastructure
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services.Releases;

    /// <summary>
    /// Release keys that answer what a test says, without a vault.
    /// </summary>
    public sealed class StandingReleaseKeys : IReleaseKeys
    {
        /// <summary>
        /// The value handed out. It opens nothing.
        /// </summary>
        public const string Canary = "canary-registry-key-opens-nothing";

        /// <summary>
        /// Why no grant reaches the registry, or null.
        /// </summary>
        public string? Problem { get; set; } = null;

        /// <summary>
        /// Whether the problem is only that the key expired.
        /// </summary>
        public bool KeyExpired { get; set; } = false;

        /// <summary>
        /// How often the value was read.
        /// </summary>
        public int Reads { get; private set; } = 0;

        /// <inheritdoc/>
        public Task<ReleaseKeyGrant> FindGrantAsync(ReleaseRun run, PackageRegistry registry, string employeeId, CancellationToken token = default)
        {
            return Task.FromResult(Problem == null ? new ReleaseKeyGrant { GrantId = "sgr_test", SecretName = "key", Brokered = true } : new ReleaseKeyGrant { Problem = Problem, KeyExpired = KeyExpired });
        }

        /// <inheritdoc/>
        public Task<SecretResolution> ResolveAsync(PackageRegistry registry, string runId, ReleaseRun? run, CancellationToken token = default)
        {
            Reads++;
            return Task.FromResult(SecretResolution.Resolved(new SecretReference { SecretId = registry.SecretId }, Canary));
        }

        /// <inheritdoc/>
        public Task<SecretReference> ReferAsync(PackageRegistry registry, string harborId, string runId, ReleaseRun? run, CancellationToken token = default)
        {
            return Task.FromResult(new SecretReference { SecretId = registry.SecretId, HarborId = harborId });
        }

        /// <inheritdoc/>
        public Task<string> ContainmentAsync(ReleaseRun run, CancellationToken token = default)
        {
            return Task.FromResult("The captain runs on this computer.");
        }
    }
}
