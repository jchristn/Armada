namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// How long a budget counts before it starts again at zero. Days, weeks and months are in UTC.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum BudgetPeriodEnum
    {
        /// <summary>
        /// The five-hour window of a subscription. For the measure Allowance only.
        /// </summary>
        FiveHours,

        /// <summary>
        /// A calendar day.
        /// </summary>
        Day,

        /// <summary>
        /// A calendar week from Monday, or the weekly window of the subscription for the measure Allowance.
        /// </summary>
        Week,

        /// <summary>
        /// A calendar month.
        /// </summary>
        Month,

        /// <summary>
        /// Never starts again.
        /// </summary>
        Total
    }
}
