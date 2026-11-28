namespace Armada.Core.Services
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Checks that a captain may run as its runtime login (<see cref="Captain.LoginId"/>): the login exists in the
    /// captain's tenant, authenticates the captain's runtime, and lives on the captain's launch host. A captain with no
    /// login always passes (it uses the host default login, as in 1.5.0). Used on every captain create and update and
    /// by <see cref="RuntimeLoginService"/>. Stateless and thread safe.
    /// </summary>
    public static class RuntimeLoginBindingValidator
    {
        #region Public-Methods

        /// <summary>
        /// The host a captain launches on for login purposes: its credential Harbor
        /// (<see cref="Captain.UsageCaptureHarborId"/>), or null for the Admiral host. In 1.5.0 a captain has no other
        /// fixed host (mission placement follows the vessel's dock), and the credential Harbor is where the captain's
        /// vendor account lives, which is exactly where its login must live.
        /// </summary>
        /// <param name="captain">Captain.</param>
        /// <returns>Harbor id, or null for the Admiral host.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="captain"/> is null.</exception>
        public static string? LaunchHostOf(Captain captain)
        {
            if (captain == null) throw new ArgumentNullException(nameof(captain));
            return captain.UsageCaptureHarborId;
        }

        /// <summary>
        /// Refuse a captain whose login does not match it. Does nothing when <see cref="Captain.LoginId"/> is null.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="captain">Captain about to be created or updated.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The resolved login, or null when the captain has none.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="RuntimeLoginMismatchException">Thrown when the login is missing from the captain's tenant, or its runtime or host differs.</exception>
        public static async Task<RuntimeLogin?> ValidateAsync(DatabaseDriver database, Captain captain, CancellationToken token = default)
        {
            if (database == null) throw new ArgumentNullException(nameof(database));
            if (captain == null) throw new ArgumentNullException(nameof(captain));
            if (captain.LoginId == null) return null;

            RuntimeLogin? login = String.IsNullOrEmpty(captain.TenantId)
                ? await database.RuntimeLogins.ReadAsync(captain.LoginId, token).ConfigureAwait(false)
                : await database.RuntimeLogins.ReadAsync(captain.TenantId!, captain.LoginId, token).ConfigureAwait(false);
            if (login == null || (String.IsNullOrEmpty(captain.TenantId) && !String.IsNullOrEmpty(login.TenantId)))
                throw new RuntimeLoginMismatchException(RuntimeLoginMismatchReasonEnum.LoginNotFound, captain.LoginId, captain.Id,
                    "Runtime login " + captain.LoginId + " was not found in the captain's tenant.");

            Check(login, captain);
            return login;
        }

        /// <summary>
        /// Refuse a login that does not match a captain, without reading the database.
        /// </summary>
        /// <param name="login">Login.</param>
        /// <param name="captain">Captain.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="RuntimeLoginMismatchException">Thrown when the runtime or host differs.</exception>
        public static void Check(RuntimeLogin login, Captain captain)
        {
            if (login == null) throw new ArgumentNullException(nameof(login));
            if (captain == null) throw new ArgumentNullException(nameof(captain));

            if (login.Runtime != captain.Runtime)
                throw new RuntimeLoginMismatchException(RuntimeLoginMismatchReasonEnum.Runtime, login.Id, captain.Id,
                    "Runtime login '" + login.Name + "' (" + login.Id + ") is for " + login.Runtime + ", but captain '" + captain.Name + "' runs " + captain.Runtime + ".");

            string? captainHost = LaunchHostOf(captain);
            if (!String.Equals(login.HarborId, captainHost, StringComparison.Ordinal))
                throw new RuntimeLoginMismatchException(RuntimeLoginMismatchReasonEnum.Host, login.Id, captain.Id,
                    "Runtime login '" + login.Name + "' (" + login.Id + ") lives on " + HostLabel(login.HarborId) + ", but captain '" + captain.Name + "' launches on " + HostLabel(captainHost)
                    + ". Bind a login on the captain's host, or set the captain's credential Harbor (UsageCaptureHarborId) to the login's host.");
        }

        #endregion

        #region Private-Methods

        private static string HostLabel(string? harborId)
        {
            return harborId == null ? "the Admiral host" : "Harbor " + harborId;
        }

        #endregion
    }
}
