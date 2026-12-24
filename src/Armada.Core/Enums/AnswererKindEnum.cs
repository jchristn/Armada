namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Who answered an item of Needs You.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum AnswererKindEnum
    {
        /// <summary>A person.</summary>
        Person,

        /// <summary>An employee.</summary>
        Employee,

        /// <summary>Armada itself, with no person recorded: the server, or a credential that names no person, released a freeze.</summary>
        Server
    }
}
