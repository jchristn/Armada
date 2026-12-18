namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Named sets of authority a person can pick when creating an executive. Each one adds to the one before it.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ExecutiveStartingPointEnum
    {
        /// <summary>No authority: it asks a person before every act that is not a read.</summary>
        AskFirst,

        /// <summary>Start work and choose pipelines and captains, where its reach allows.</summary>
        Dispatch,

        /// <summary>Dispatch, and hire, change and retire employees below it, inside a headcount.</summary>
        RunATeam,

        /// <summary>Run a team, and merge finished work or open pull requests, where its reach allows.</summary>
        Ship
    }
}
