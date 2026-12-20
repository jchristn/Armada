namespace Armada.Core.Authorization
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// The one rule on a command that a person chooses to run on a host (O-26). A command reads what the account of its host
    /// can read: on a Harbor its credential and the work and secrets sent to it, on the Admiral host the database and the master
    /// key. So it is the act RunHostCommand of <see cref="PersonOnlyActs"/>: a signed-in person with an elevation, at the
    /// Admiral itself, whose account nobody outside the tenant just changed. A route that always runs one is held in front by
    /// <see cref="AuthorityDecisionTable"/>; a service where only the stored record says so calls <see cref="RequireAsync"/>.
    /// On the Admiral host, while it holds more than one tenant, only a server administrator runs one.
    /// </summary>
    public static class HostCommandRule
    {
        #region Public-Members

        /// <summary>
        /// The act, as the end of "Only a signed-in person may ...".
        /// </summary>
        public const string Act = "run a command on a host";

        /// <summary>
        /// Code of a command on the Admiral host that a server administrator has to run.
        /// </summary>
        public const string AdmiralHostAdminOnlyCode = "AdmiralHostAdminOnly";

        /// <summary>
        /// The rule in a sentence, for the description of each route it holds.
        /// </summary>
        public const string Note = " The act of a signed-in person with an elevation, at the Admiral and not through the remote-access Proxy: a token is refused (403 PersonOnly, ElevationRequired or AccountHeld). On the Admiral's own host, while it holds more than one tenant, server admins only (403 AdmiralHostAdminOnly).";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Refuse a caller that may not run a chosen command on a host. Call it before anything runs.
        /// </summary>
        /// <param name="database">Database, which holds the accounts that are held back.</param>
        /// <param name="caller">Caller.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the database or the caller is null.</exception>
        /// <exception cref="PersonOnlyException">Thrown when the caller is refused, with the code of the refusal.</exception>
        public static Task RequireAsync(DatabaseDriver database, AuthContext caller, CancellationToken token = default)
        {
            return PersonProof.RequireAtAdmiralAsync(database, caller, Act, token);
        }

        /// <summary>
        /// Refuse a command on the Admiral's own host to a caller that is no server administrator while the Admiral holds more
        /// than one tenant: the host holds every tenant's records.
        /// </summary>
        /// <param name="database">Database, which holds the tenants.</param>
        /// <param name="caller">Caller.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the database or the caller is null.</exception>
        /// <exception cref="PersonOnlyException">Thrown with <see cref="AdmiralHostAdminOnlyCode"/> when the caller is refused.</exception>
        public static async Task RequireAdmiralHostAsync(DatabaseDriver database, AuthContext caller, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            ArgumentNullException.ThrowIfNull(caller);
            if (caller.IsAdmin || !await IsSharedAsync(database, token).ConfigureAwait(false)) return;
            throw new PersonOnlyException("This Admiral holds more than one tenant, and a command on its own host can read the records of every tenant, so only a server administrator may run one there. Set the vessel's preferred Harbor to run it on a Harbor, or ask a server administrator.", AdmiralHostAdminOnlyCode);
        }

        /// <summary>
        /// Whether the Admiral holds more than one tenant.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it does.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the database is null.</exception>
        public static async Task<bool> IsSharedAsync(DatabaseDriver database, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            List<TenantMetadata> tenants = await database.Tenants.EnumerateAsync(token).ConfigureAwait(false);
            return tenants.Count(t => !String.Equals(t.Id, Constants.SystemTenantId, StringComparison.Ordinal)) > 1;
        }

        #endregion
    }
}
