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
        CreateIndex,

        /// <summary>
        /// Drop a table. Only the closing phase does it, from <see cref="SchemaRemovals"/>.
        /// </summary>
        [EnumMember(Value = "DropTable")]
        DropTable,

        /// <summary>
        /// Drop a column with its indexes and constraints. Only the closing phase does it, from <see cref="SchemaRemovals"/>.
        /// </summary>
        [EnumMember(Value = "DropColumn")]
        DropColumn,

        /// <summary>
        /// Drop an index.
        /// </summary>
        [EnumMember(Value = "DropIndex")]
        DropIndex,

        /// <summary>
        /// Rename a table, keeping its rows, indexes and the foreign keys that refer to it.
        /// </summary>
        [EnumMember(Value = "RenameTable")]
        RenameTable,

        /// <summary>
        /// Rename a column, keeping its values, indexes and foreign keys.
        /// </summary>
        [EnumMember(Value = "RenameColumn")]
        RenameColumn,

        /// <summary>
        /// Run an <see cref="ISchemaDataStep"/> in the migration's transaction.
        /// </summary>
        [EnumMember(Value = "DataStep")]
        DataStep
    }
}
