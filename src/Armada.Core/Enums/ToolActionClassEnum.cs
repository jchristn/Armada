namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What calling an MCP tool does.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ToolActionClassEnum
    {
        /// <summary>It returns information and changes nothing.</summary>
        Read,

        /// <summary>It changes something in the ordinary course of work.</summary>
        Act,

        /// <summary>It answers a question that waits for a person.</summary>
        Approve,

        /// <summary>It changes how Armada itself is set up or runs.</summary>
        Administer
    }
}
