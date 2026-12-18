namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Which kind of caller an MCP tool is for, beside its permission.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ToolAudienceEnum
    {
        /// <summary>People and employees.</summary>
        Anyone,

        /// <summary>People only. It is refused to an employee and never becomes a proposal.</summary>
        PeopleOnly,

        /// <summary>The runs of employees only, such as the tool a stage submits its result with.</summary>
        RunsOnly,

        /// <summary>Whoever the record waits for, an employee's run or a person. The service of the tool checks who that is.</summary>
        Holder
    }
}
