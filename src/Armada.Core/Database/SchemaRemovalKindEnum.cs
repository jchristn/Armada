namespace Armada.Core.Database
{
    using System.Runtime.Serialization;
    using System.Text.Json.Serialization;

    /// <summary>
    /// Kind of thing a <see cref="SchemaRemoval"/> takes out of the schema (AG-1.4).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    internal enum SchemaRemovalKindEnum
    {
        /// <summary>
        /// A table with its rows and indexes.
        /// </summary>
        [EnumMember(Value = "Table")]
        Table,

        /// <summary>
        /// A column with the indexes and table constraints that use it.
        /// </summary>
        [EnumMember(Value = "Column")]
        Column,

        /// <summary>
        /// An index.
        /// </summary>
        [EnumMember(Value = "Index")]
        Index
    }
}
