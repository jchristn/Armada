namespace Armada.Core.Services
{
    using System;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Settings;

    /// <summary>
    /// The oldest installation this release upgrades. An older database is refused before anything is written to it, because
    /// the one-time conversions that the releases up to 1.7.0 ran at startup are no longer in the product. Stateless.
    /// </summary>
    public static class MinimumUpgradeSource
    {
        #region Public-Members

        /// <summary>
        /// The oldest release an installation can upgrade from.
        /// </summary>
        public const string Release = "1.7.0";

        /// <summary>
        /// The schema version <see cref="Release"/> left a database at.
        /// </summary>
        public const int SchemaVersion = 154;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Whether a database at a schema version belongs to an installation older than <see cref="Release"/>. A database
        /// with no schema (0) is a new installation.
        /// </summary>
        /// <param name="schemaVersion">Schema version in the database.</param>
        /// <returns>True when it is too old.</returns>
        public static bool IsTooOld(int schemaVersion)
        {
            return schemaVersion > 0 && schemaVersion < SchemaVersion;
        }

        /// <summary>
        /// Refuse a schema version that is too old.
        /// </summary>
        /// <param name="schemaVersion">Schema version in the database.</param>
        /// <exception cref="UpgradeSourceTooOldException">The installation is older than <see cref="Release"/>.</exception>
        public static void Require(int schemaVersion)
        {
            if (IsTooOld(schemaVersion)) throw new UpgradeSourceTooOldException(schemaVersion);
        }

        /// <summary>
        /// Refuse a database that is too old. Call before the pre-migration backup and the migrations. A SQLite file that
        /// does not exist is not created.
        /// </summary>
        /// <param name="database">Driver for the configured database, not yet initialized.</param>
        /// <param name="settings">Database settings.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">database or settings is null.</exception>
        /// <exception cref="UpgradeSourceTooOldException">The installation is older than <see cref="Release"/>.</exception>
        public static async Task RequireAsync(DatabaseDriver database, DatabaseSettings settings, CancellationToken token = default)
        {
            if (database == null) throw new ArgumentNullException(nameof(database));
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            if (settings.Type == DatabaseTypeEnum.Sqlite && !File.Exists(settings.Filename)) return;
            Require(await database.GetSchemaVersionAsync(token).ConfigureAwait(false));
        }

        #endregion
    }
}
