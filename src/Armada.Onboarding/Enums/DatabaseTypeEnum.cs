namespace Armada.Onboarding.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Database provider for the onboarding database.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum DatabaseTypeEnum
    {
        /// <summary>
        /// SQLite file database (one replica).
        /// </summary>
        Sqlite,

        /// <summary>
        /// PostgreSQL server (any number of replicas).
        /// </summary>
        Postgresql
    }
}
