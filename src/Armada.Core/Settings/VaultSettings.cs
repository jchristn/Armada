namespace Armada.Core.Settings
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Where the Admiral keeps its master key.
    /// </summary>
    public class VaultSettings
    {
        #region Public-Members

        /// <summary>
        /// Where the master key is kept. Null (default) uses the operating system's credential store for the per-user
        /// installation in <c>~/.armada</c>, and a file in the data directory for an Admiral with a data directory of its
        /// own (a container, a service, a second installation). The key is never read from an environment variable.
        /// </summary>
        public MasterKeySourceEnum? MasterKeySource { get; set; } = null;

        /// <summary>
        /// The key file. Null (default) is <c>master.key</c> in the data directory. Keep it out of the database's backups:
        /// whoever holds both can read every stored token.
        /// </summary>
        public string? MasterKeyFile
        {
            get { return _MasterKeyFile; }
            set { _MasterKeyFile = String.IsNullOrWhiteSpace(value) ? null : value.Trim(); }
        }

        #endregion

        #region Private-Members

        private string? _MasterKeyFile = null;

        #endregion
    }
}
