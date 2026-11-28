namespace Armada.Core.Services
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Models;

    /// <summary>
    /// Resolves a captain's runtime login from the database for a launch. A captain with no login resolves to null (the
    /// host default login, 1.5.0 behavior). A bound captain's login must exist in the captain's tenant, be for the
    /// captain's runtime and live on the captain's launch host (<see cref="RuntimeLoginBindingValidator"/>); any mismatch,
    /// or a missing login, fails the launch with <see cref="RuntimeLoginUnavailableException"/> so the captain never runs
    /// as the host default by accident. The launch itself checks the actual host and the directory on that host. Thread
    /// safe.
    /// </summary>
    public sealed class DatabaseRuntimeLoginResolver : IRuntimeLoginResolver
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
        public DatabaseRuntimeLoginResolver(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Resolve the login a captain launches as.
        /// </summary>
        /// <param name="captain">The captain being launched.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The login, or null when the captain has none.</returns>
        /// <exception cref="ArgumentNullException">captain is null.</exception>
        /// <exception cref="RuntimeLoginUnavailableException">The login is missing, in another tenant, for another runtime
        /// or on another host.</exception>
        public async Task<RuntimeLogin?> ResolveAsync(Captain captain, CancellationToken token = default)
        {
            if (captain == null) throw new ArgumentNullException(nameof(captain));
            if (String.IsNullOrEmpty(captain.LoginId)) return null;
            try
            {
                return await RuntimeLoginBindingValidator.ValidateAsync(_Database, captain, token).ConfigureAwait(false);
            }
            catch (RuntimeLoginMismatchException ex)
            {
                throw new RuntimeLoginUnavailableException(captain.Runtime, captain.LoginId, ex.Message, ex);
            }
        }

        #endregion
    }
}
