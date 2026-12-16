namespace Armada.Core.Enums
{
    using System.Runtime.Serialization;
    using System.Text.Json.Serialization;

    /// <summary>
    /// A countable tenant entitlement checked when something is created (1.8.0).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum TenantLimitKindEnum
    {
        /// <summary>
        /// Users (MaxUsers).
        /// </summary>
        [EnumMember(Value = "Users")]
        Users,

        /// <summary>
        /// Captains (MaxCaptains).
        /// </summary>
        [EnumMember(Value = "Captains")]
        Captains,

        /// <summary>
        /// Registered Harbors (MaxHarbors).
        /// </summary>
        [EnumMember(Value = "Harbors")]
        Harbors,

        /// <summary>
        /// Vessels (MaxVessels).
        /// </summary>
        [EnumMember(Value = "Vessels")]
        Vessels
    }
}
