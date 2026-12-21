namespace Armada.Core.Enums
{
    using System.Runtime.Serialization;
    using System.Text.Json.Serialization;

    /// <summary>
    /// What one step of the reorganization into the company structure does.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum CompanyReorganizationStepKindEnum
    {
        /// <summary>
        /// A built-in employee takes the name, title and description of its role. Its id, prompt, routing, limits and history stay.
        /// </summary>
        [EnumMember(Value = "Rename")]
        Rename,

        /// <summary>
        /// A built-in employee keeps the name a person gave it, or one another employee has already taken.
        /// </summary>
        [EnumMember(Value = "KeepName")]
        KeepName,

        /// <summary>
        /// A role the tenant does not have yet is filled by a new built-in employee.
        /// </summary>
        [EnumMember(Value = "Hire")]
        Hire,

        /// <summary>
        /// An employee moves under the manager of its role.
        /// </summary>
        [EnumMember(Value = "Move")]
        Move
    }
}
