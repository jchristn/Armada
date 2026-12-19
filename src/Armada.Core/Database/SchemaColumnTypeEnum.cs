namespace Armada.Core.Database
{
    using System.Runtime.Serialization;
    using System.Text.Json.Serialization;

    /// <summary>
    /// Logical column type of a shared schema definition (R17-7.1). <see cref="SchemaSqlGenerator"/> maps each value to
    /// the SQL type of a provider, so a table is defined once for SQLite and PostgreSQL.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    internal enum SchemaColumnTypeEnum
    {
        /// <summary>
        /// Text of any length: TEXT on both providers.
        /// </summary>
        [EnumMember(Value = "Text")]
        Text,

        /// <summary>
        /// 32-bit integer: INTEGER on both providers.
        /// </summary>
        [EnumMember(Value = "Integer")]
        Integer,

        /// <summary>
        /// 64-bit integer: INTEGER on SQLite, BIGINT on PostgreSQL.
        /// </summary>
        [EnumMember(Value = "BigInteger")]
        BigInteger,

        /// <summary>
        /// UTC timestamp: TEXT (ISO 8601) on SQLite, TIMESTAMP on PostgreSQL.
        /// </summary>
        [EnumMember(Value = "Timestamp")]
        Timestamp,

        /// <summary>
        /// Fractional number: REAL on SQLite, DECIMAL(18,6) on PostgreSQL.
        /// </summary>
        [EnumMember(Value = "Decimal")]
        Decimal,

        /// <summary>
        /// Bytes: BLOB on SQLite, BYTEA on PostgreSQL.
        /// </summary>
        [EnumMember(Value = "Blob")]
        Blob
    }
}
