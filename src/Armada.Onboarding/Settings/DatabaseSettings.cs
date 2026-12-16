namespace Armada.Onboarding.Settings
{
    using System;
    using Armada.Onboarding.Enums;

    /// <summary>
    /// Onboarding database settings.
    /// </summary>
    public class DatabaseSettings
    {
        /// <summary>
        /// Provider. Default <see cref="DatabaseTypeEnum.Sqlite"/>. Use PostgreSQL to run more than one replica.
        /// </summary>
        public DatabaseTypeEnum Type { get; set; } = DatabaseTypeEnum.Sqlite;

        /// <summary>
        /// ADO.NET connection string. Default <c>Data Source=data/onboarding.db</c>; a relative SQLite path is resolved
        /// against the directory of the settings file.
        /// </summary>
        /// <exception cref="ArgumentNullException">The value is null or empty.</exception>
        public string ConnectionString
        {
            get { return _ConnectionString; }
            set
            {
                if (String.IsNullOrWhiteSpace(value)) throw new ArgumentNullException(nameof(ConnectionString));
                _ConnectionString = value;
            }
        }

        private string _ConnectionString = "Data Source=onboarding.db";
    }
}
