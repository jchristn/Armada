namespace Armada.Core.Enums
{
    using System.Runtime.Serialization;
    using System.Text.Json.Serialization;

    /// <summary>
    /// Who chose the employee and captain of a plan slice.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum SliceChoiceSourceEnum
    {
        /// <summary>
        /// The planner wrote it in the plan.
        /// </summary>
        [EnumMember(Value = "Planner")]
        Planner,

        /// <summary>
        /// A person changed it before dispatch.
        /// </summary>
        [EnumMember(Value = "Person")]
        Person,

        /// <summary>
        /// An executive changed it before dispatch, under ChooseCaptain.
        /// </summary>
        [EnumMember(Value = "Executive")]
        Executive,

        /// <summary>
        /// Nobody named one; the stage's employee resolution chose.
        /// </summary>
        [EnumMember(Value = "Default")]
        Default
    }
}
