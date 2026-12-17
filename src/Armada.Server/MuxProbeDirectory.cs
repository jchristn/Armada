namespace Armada.Server
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Models;
    using Armada.Runtimes.Logins;

    /// <summary>
    /// The Mux config directory a captain's probe reads: the one of its runtime login, so a probe sees the endpoints the
    /// launch will see. Stateless.
    /// </summary>
    internal static class MuxProbeDirectory
    {
        /// <summary>
        /// Resolve the directory.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="captain">Mux captain.</param>
        /// <param name="remote">True when the probe runs on a Harbor, which gets the directory as the login stores it.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The directory, or null for the host's own Mux configuration.</returns>
        /// <exception cref="ArgumentNullException">database or captain is null.</exception>
        internal static async Task<string?> ResolveAsync(DatabaseDriver database, Captain captain, bool remote, CancellationToken token = default)
        {
            if (database == null) throw new ArgumentNullException(nameof(database));
            if (captain == null) throw new ArgumentNullException(nameof(captain));
            if (String.IsNullOrEmpty(captain.LoginId)) return null;
            RuntimeLogin? login = String.IsNullOrEmpty(captain.TenantId)
                ? await database.RuntimeLogins.ReadAsync(captain.LoginId, token).ConfigureAwait(false)
                : await database.RuntimeLogins.ReadAsync(captain.TenantId, captain.LoginId, token).ConfigureAwait(false);
            if (login?.ConfigDirectory == null) return null;
            return remote ? login.ConfigDirectory : RuntimeLoginDirectory.Resolve(login.ConfigDirectory) ?? login.ConfigDirectory;
        }
    }
}
