namespace Armada.Core.Enums
{
    using System.Runtime.Serialization;
    using System.Text.Json.Serialization;

    /// <summary>
    /// Whether anything holds a stopped stage from starting again (AG-2.48): a freeze on its employee, its lineage or an
    /// executive's subtree. A held stage is not relaunched until the hold is released.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum RecoveryAdmissionStateEnum
    {
        /// <summary>
        /// Nothing holds the stage.
        /// </summary>
        [EnumMember(Value = "Open")]
        Open,

        /// <summary>
        /// A freeze holds the stage.
        /// </summary>
        [EnumMember(Value = "Frozen")]
        Frozen
    }
}
