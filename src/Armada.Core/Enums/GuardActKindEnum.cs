namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What an act in the chain of a guard event is.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum GuardActKindEnum
    {
        /// <summary>
        /// A lineage that was opened.
        /// </summary>
        Lineage,

        /// <summary>
        /// A mission.
        /// </summary>
        Mission,

        /// <summary>
        /// A turn of an employee.
        /// </summary>
        Turn
    }
}
