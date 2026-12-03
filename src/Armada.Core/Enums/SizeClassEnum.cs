namespace Armada.Core.Enums
{
    using System.Runtime.Serialization;
    using System.Text.Json.Serialization;

    /// <summary>
    /// How large a request looks to the size probe before the Architect plans it (R17-5.1).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum SizeClassEnum
    {
        /// <summary>
        /// A change one Worker can make and test: at most two files and a few hundred lines named.
        /// </summary>
        [EnumMember(Value = "Small")]
        Small,

        /// <summary>
        /// A change across a few files or modules.
        /// </summary>
        [EnumMember(Value = "Medium")]
        Medium,

        /// <summary>
        /// A change across many files or a large part of the repository.
        /// </summary>
        [EnumMember(Value = "Large")]
        Large
    }
}
