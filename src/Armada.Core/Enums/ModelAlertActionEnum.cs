namespace Armada.Core.Enums
{
    using System.Runtime.Serialization;
    using System.Text.Json.Serialization;

    /// <summary>
    /// A suggested action of a model alert, applied only when the operator asks.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ModelAlertActionEnum
    {
        /// <summary>
        /// Move the employee captain priority entries that select only this profile's captains to the bottom of the list.
        /// </summary>
        [EnumMember(Value = "MoveDown")]
        MoveDown,

        /// <summary>
        /// Remove the employee captain priority entries that select only this profile's captains, and the default captain when it is on this profile.
        /// </summary>
        [EnumMember(Value = "RemoveFromEmployee")]
        RemoveFromEmployee,

        /// <summary>
        /// Switch this profile to the compact prompt template for this employee.
        /// </summary>
        [EnumMember(Value = "CompactTemplate")]
        CompactTemplate,

        /// <summary>
        /// Start a Quick Evaluate of a captain on this profile, within the evaluation budgets.
        /// </summary>
        [EnumMember(Value = "Reevaluate")]
        Reevaluate,

        /// <summary>
        /// Hide the alert for a number of days (default 7).
        /// </summary>
        [EnumMember(Value = "Ignore")]
        Ignore,

        /// <summary>
        /// Set the profile's tier to the tier the scorecard data suggests (a TierSuggestion alert, RS-8.5).
        /// </summary>
        [EnumMember(Value = "ApplyTier")]
        ApplyTier
    }
}
