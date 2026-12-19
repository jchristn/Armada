namespace Armada.Core.Harbor
{
    using System.Runtime.Serialization;
    using System.Text.Json.Serialization;

    /// <summary>
    /// What a captain launched on a Harbor is doing, so the Harbor can show and log its jobs in plain terms. Sent on
    /// the wire as a string (<see cref="HarborLaunchRequest.JobKind"/>), so a Harbor that does not know a newer value
    /// still accepts the launch.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum HarborJobKindEnum
    {
        /// <summary>
        /// Not stated (an Admiral that predates the field).
        /// </summary>
        [EnumMember(Value = "Unknown")]
        Unknown,

        /// <summary>
        /// A mission.
        /// </summary>
        [EnumMember(Value = "Mission")]
        Mission,

        /// <summary>
        /// An Ask Armada turn.
        /// </summary>
        [EnumMember(Value = "AskTurn")]
        AskTurn,

        /// <summary>
        /// A turn that answers another employee's consult. It only reads.
        /// </summary>
        [EnumMember(Value = "Consult")]
        Consult,

        /// <summary>
        /// A turn of an employee that a standing order or a trigger woke.
        /// </summary>
        [EnumMember(Value = "Wake")]
        Wake,

        /// <summary>
        /// A vessel's model context build.
        /// </summary>
        [EnumMember(Value = "ContextBuild")]
        ContextBuild,

        /// <summary>
        /// A model probe (an Evaluate run's mechanical probe; never a production stage).
        /// </summary>
        [EnumMember(Value = "ModelProbe")]
        ModelProbe,

        /// <summary>
        /// An account usage capture probe: its own isolated host job, never a captain mission launch. A
        /// Harbor that does not know the value still accepts the launch.
        /// </summary>
        [EnumMember(Value = "UsageProbe")]
        UsageProbe,

        /// <summary>
        /// Any other captain launch.
        /// </summary>
        [EnumMember(Value = "Other")]
        Other
    }
}
