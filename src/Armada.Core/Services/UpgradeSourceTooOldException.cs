namespace Armada.Core.Services
{
    using System;

    /// <summary>
    /// Raised at startup when the database was last used by a release older than <see cref="MinimumUpgradeSource.Release"/>.
    /// Nothing has been changed when it is thrown.
    /// </summary>
    public class UpgradeSourceTooOldException : InvalidOperationException
    {
        /// <summary>
        /// Schema version the database is at.
        /// </summary>
        public int CurrentVersion { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="currentVersion">Schema version the database is at.</param>
        public UpgradeSourceTooOldException(int currentVersion)
            : base("This database is at schema version " + currentVersion + ", from a release older than " + MinimumUpgradeSource.Release
                + ". Armada " + Constants.ProductVersion + " upgrades only from " + MinimumUpgradeSource.Release + " or later (schema version "
                + MinimumUpgradeSource.SchemaVersion + "). Install Armada " + MinimumUpgradeSource.Release
                + ", start it once so it upgrades this database, stop it, and then start this release. Nothing was changed. See "
                + Armada.Core.ApiSurface.RetiredSurface.UpgradeGuideUrl + ".")
        {
            CurrentVersion = currentVersion;
        }
    }
}
