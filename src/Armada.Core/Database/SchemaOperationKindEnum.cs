namespace Armada.Core.Database
{
    using System.Runtime.Serialization;
    using System.Text.Json.Serialization;

    /// <summary>
    /// Kind of one step of a <see cref="SchemaMigrationDefinition"/> (R17-7.1).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    internal enum SchemaOperationKindEnum
    {
        /// <summary>
        /// Add a nullable or defaulted column to an existing table.
        /// </summary>
        [EnumMember(Value = "AddColumn")]
        AddColumn,

        /// <summary>
        /// Create a table if it does not exist.
        /// </summary>
        [EnumMember(Value = "CreateTable")]
        CreateTable,

        /// <summary>
        /// Create an index if it does not exist.
        /// </summary>
        [EnumMember(Value = "CreateIndex")]
        CreateIndex
    }
}
