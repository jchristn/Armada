namespace Armada.Core.Services.Releases
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Keys where no secret grants exist: nobody holds one, so a registry that needs a key takes no push (AG-8.12). A registry
    /// without a secret, such as a folder, is not affected.
    /// </summary>
    public sealed class UngrantedReleaseKeys : IReleaseKeys
    {
        private const string _Nothing = "No secret grant reaches this registry.";

        /// <inheritdoc />
        public Task<string?> MissingGrantAsync(ReleaseRun run, PackageRegistry registry, string employeeId, CancellationToken token = default)
        {
            return Task.FromResult<string?>(_Nothing);
        }

        /// <inheritdoc />
        public Task<SecretResolution> ResolveAsync(PackageRegistry registry, string runId, string? employeeId, CancellationToken token = default)
        {
            return Task.FromResult(SecretResolution.Unavailable(new SecretReference { SecretId = registry.SecretId }, SecretResolutionStateEnum.Invalid, _Nothing));
        }

        /// <inheritdoc />
        public Task<string> ContainmentAsync(ReleaseRun run, CancellationToken token = default)
        {
            return Task.FromResult("The captain and the Admiral share one account, so nothing stops a captain that runs any command from reading what the account can read.");
        }
    }
}
