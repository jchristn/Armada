namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Where an employee template came from.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum EmployeeTemplateSourceEnum
    {
        /// <summary>
        /// One of the built-in employees. It cannot be changed or removed.
        /// </summary>
        BuiltIn,

        /// <summary>
        /// Added from the library of role templates that ships with Armada.
        /// </summary>
        Library,

        /// <summary>
        /// Imported from a markdown file with front matter.
        /// </summary>
        Imported,

        /// <summary>
        /// Written by a person.
        /// </summary>
        Custom
    }
}
