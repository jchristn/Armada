namespace Armada.Core.Enums
{
    using System.Runtime.Serialization;
    using System.Text.Json.Serialization;

    /// <summary>
    /// A countable tenant entitlement checked when something is created (2.0.0).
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
        Vessels,

        /// <summary>
        /// Employees, executives among them. Built-in and retired employees do not count.
        /// </summary>
        [EnumMember(Value = "Employees")]
        Employees,

        /// <summary>
        /// Executives. Built-in and retired ones do not count.
        /// </summary>
        [EnumMember(Value = "Executives")]
        Executives,

        /// <summary>
        /// Missions shadow runs replayed in the last 24 hours.
        /// </summary>
        ShadowReplays,

        /// <summary>
        /// Peers of the tenant that are not removed (AG-4.20).
        /// </summary>
        [EnumMember(Value = "Peers")]
        Peers,

        /// <summary>
        /// Tool servers registered in the tenant (AG-6.10).
        /// </summary>
        [EnumMember(Value = "ToolServers")]
        ToolServers,

        /// <summary>
        /// Secrets in the vault (MaxSecrets).
        /// </summary>
        [EnumMember(Value = "Secrets")]
        Secrets,

        /// <summary>
        /// Package registries (MaxRegistries).
        /// </summary>
        [EnumMember(Value = "Registries")]
        Registries,

        /// <summary>
        /// Triggers (AG-5.16).
        /// </summary>
        [EnumMember(Value = "Triggers")]
        Triggers,

        /// <summary>
        /// Standing orders in force (AG-5.5).
        /// </summary>
        [EnumMember(Value = "StandingOrders")]
        StandingOrders,

        /// <summary>
        /// Wakes in the last 24 hours (AG-5.6).
        /// </summary>
        [EnumMember(Value = "WakesPerDay")]
        WakesPerDay
    }
}
