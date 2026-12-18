namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Who can approve an act.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum AuthorityApproverKindEnum
    {
        /// <summary>A manager above the caller that holds ActForTeam.</summary>
        Employee,

        /// <summary>A person.</summary>
        Person
    }
}
