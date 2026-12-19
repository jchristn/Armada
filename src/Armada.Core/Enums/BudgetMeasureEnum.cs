namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What a budget counts in.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum BudgetMeasureEnum
    {
        /// <summary>
        /// Input and output tokens.
        /// </summary>
        Tokens,

        /// <summary>
        /// US dollars: what a paid provider reported, and else what the same tokens cost at published API prices.
        /// </summary>
        Cost,

        /// <summary>
        /// Percent of the plan window of one runtime login.
        /// </summary>
        Allowance
    }
}
