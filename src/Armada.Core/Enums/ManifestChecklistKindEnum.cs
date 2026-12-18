namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What a person still has to provide after a manifest apply.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ManifestChecklistKindEnum
    {
        /// <summary>
        /// A captain the routing names.
        /// </summary>
        Captain,

        /// <summary>
        /// A runtime login the routing names.
        /// </summary>
        Login,

        /// <summary>
        /// An authority the manifest asks for that was not granted.
        /// </summary>
        Authority,

        /// <summary>
        /// A step that waits for a person in Needs You.
        /// </summary>
        Approval,

        /// <summary>
        /// An executive that only a signed-in person may create.
        /// </summary>
        Executive,

        /// <summary>
        /// Skills, which this Admiral does not apply from a manifest yet.
        /// </summary>
        Skill,

        /// <summary>
        /// Agent Card overrides, which this Admiral does not apply from a manifest yet.
        /// </summary>
        AgentCard,

        /// <summary>
        /// Team connections, which this Admiral does not apply from a manifest yet.
        /// </summary>
        TeamConnection,

        /// <summary>
        /// A retired employee that a revert cannot bring back yet.
        /// </summary>
        Retired
    }
}
