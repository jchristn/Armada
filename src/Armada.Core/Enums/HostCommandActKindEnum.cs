namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// A kind of act on a host that an employee can only propose (O-26), and that a standing approval may answer.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum HostCommandActKindEnum
    {
        /// <summary>Create or change a command that a record stores and Armada runs later: a workflow profile's, a vessel's, a
        /// fleet action's, a stdio tool server's, a registry package's or a merge entry's.</summary>
        StoreCommand,

        /// <summary>Run a check with a command override, or run such a check again.</summary>
        CheckCommand,

        /// <summary>Run a fleet action that runs a command (a Command action, or one with an applicability command).</summary>
        FleetActionCommand
    }
}
