namespace Armada.Onboarding.Database
{
    using Armada.Onboarding.Enums;

    /// <summary>
    /// The few SQL fragments that differ between SQLite and PostgreSQL.
    /// </summary>
    public class SqlDialect
    {
        /// <summary>
        /// Column type for binary data.
        /// </summary>
        public string BlobType { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="type">Provider.</param>
        public SqlDialect(DatabaseTypeEnum type)
        {
            BlobType = type == DatabaseTypeEnum.Postgresql ? "BYTEA" : "BLOB";
        }
    }
}
