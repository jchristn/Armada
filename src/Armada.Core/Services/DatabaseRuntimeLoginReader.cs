namespace Armada.Core.Services
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Reads runtime logins from the database for usage capture (directory, mode and identity of a captain's login),
    /// always scoped to the caller's tenant. Thread safe.
    /// </summary>
    public sealed class DatabaseRuntimeLoginReader : IRuntimeLoginReader
    {
        #region Private-Members

        private readonly DatabaseDriver _Database;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <exception cref="ArgumentNullException">database is null.</exception>
        public DatabaseRuntimeLoginReader(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Read one login in a tenant.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="loginId">Login.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The login, or null when it does not exist in the tenant.</returns>
        /// <exception cref="ArgumentNullException">tenantId or loginId is null or empty.</exception>
        public async Task<RuntimeLogin?> ReadAsync(string tenantId, string loginId, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrWhiteSpace(loginId)) throw new ArgumentNullException(nameof(loginId));
            return await _Database.RuntimeLogins.ReadAsync(tenantId, loginId, token).ConfigureAwait(false);
        }

        #endregion
    }
}
