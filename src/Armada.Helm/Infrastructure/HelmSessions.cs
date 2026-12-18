namespace Armada.Helm.Infrastructure
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Security;
    using Armada.Tui.Services.Credentials;

    /// <summary>
    /// Keeps the credential of a target in the store the CLI and armada tui share: the OS keychain, or a file only this
    /// account can read.
    /// </summary>
    public static class HelmSessions
    {
        /// <summary>
        /// Store a credential for a target.
        /// </summary>
        /// <param name="target">Target.</param>
        /// <param name="value">Session or token.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The name of the store.</returns>
        /// <exception cref="AdmiralTargetException">The target has no profile, or the store refused.</exception>
        public static async Task<string> SaveAsync(AdmiralTarget target, string value, CancellationToken token = default)
        {
            string key = RequireKey(target);
            ICredentialStore store = CredentialStoreFactory.Create();
            if (!await store.SetAsync(key, value, token).ConfigureAwait(false))
                throw new AdmiralTargetException(AdmiralTargetErrorEnum.Unauthorized, "Could not store the credential in the " + store.Name + " credential store.");
            return store.Name;
        }

        /// <summary>
        /// Forget the credential of a target.
        /// </summary>
        /// <param name="target">Target.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        public static async Task ForgetAsync(AdmiralTarget target, CancellationToken token = default)
        {
            await CredentialStoreFactory.Create().DeleteAsync(RequireKey(target), token).ConfigureAwait(false);
        }

        /// <summary>
        /// The store key of a target.
        /// </summary>
        /// <param name="target">Target.</param>
        /// <returns>Key.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="target"/> is null.</exception>
        /// <exception cref="AdmiralTargetException">The target is a bare URL without a profile.</exception>
        public static string RequireKey(AdmiralTarget target)
        {
            if (target == null) throw new ArgumentNullException(nameof(target));
            return target.CredentialKey ?? throw new AdmiralTargetException(AdmiralTargetErrorEnum.UnknownProfile,
                "No profile has the URL " + target.BaseUrl + ", so there is nowhere to keep a sign-in. Add one with: armada profile add <name> --server " + target.BaseUrl + " --no-token");
        }
    }
}
