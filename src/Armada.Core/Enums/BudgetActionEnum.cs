namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What happens when a budget is used up.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum BudgetActionEnum
    {
        /// <summary>
        /// Puts a notice in Needs You, once in a period. Work goes on.
        /// </summary>
        Warn,

        /// <summary>
        /// Freezes the scope until a person releases it.
        /// </summary>
        Freeze
    }
}
