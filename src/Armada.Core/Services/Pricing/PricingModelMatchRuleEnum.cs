namespace Armada.Core.Services.Pricing
{
    using System.Runtime.Serialization;
    using System.Text.Json.Serialization;

    /// <summary>
    /// Which model-matching rule tied a recorded model id to a Weathertop model (see <see cref="PricingModelMatcher"/>).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum PricingModelMatchRuleEnum
    {
        /// <summary>
        /// The ids are equal, ignoring case.
        /// </summary>
        [EnumMember(Value = "Exact")]
        Exact,

        /// <summary>
        /// The ids are equal after normalization (lower case, provider prefix, bracketed suffix, date suffix and
        /// dotted version removed or rewritten).
        /// </summary>
        [EnumMember(Value = "Normalized")]
        Normalized,

        /// <summary>
        /// A bare Claude Code family alias (opus, sonnet, haiku) resolved to the newest current model of that family.
        /// </summary>
        [EnumMember(Value = "Alias")]
        Alias,

        /// <summary>
        /// The longest Weathertop id the recorded id extends with a dash, when the extra part names no price tier.
        /// </summary>
        [EnumMember(Value = "Prefix")]
        Prefix
    }
}
