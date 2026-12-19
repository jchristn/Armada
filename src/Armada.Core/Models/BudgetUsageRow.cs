namespace Armada.Core.Models
{
    /// <summary>
    /// Token usage of one model on one day, added up.
    /// </summary>
    public class BudgetUsageRow
    {
        /// <summary>
        /// Model, runtime, provider, login, tokens and the cost the harness reported.
        /// </summary>
        public TokenUsageRecord Usage { get; set; } = new TokenUsageRecord();

        /// <summary>
        /// How many records it adds up.
        /// </summary>
        public long Records { get; set; } = 0;
    }
}
