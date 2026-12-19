namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// What one kind of caller is sent of its MCP tools: the tools that come first, and the tokens its list may cost. What is
    /// left out is found with <see cref="ToolOffers.FindTool"/> and called through the two tools beside it.
    /// </summary>
    public sealed class ToolOfferPlan
    {
        #region Public-Members

        /// <summary>
        /// Estimated tokens the list may cost.
        /// </summary>
        public long BudgetTokens { get; }

        /// <summary>
        /// The tools that come first, most needed first. A name the caller may not call is ignored.
        /// </summary>
        public IReadOnlyList<string> First { get; }

        /// <summary>
        /// Whether the rest of the caller's tools is listed too while it fits. A run gets its first tools only.
        /// </summary>
        public bool ListsTheRest { get; }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="budgetTokens">Estimated tokens the list may cost.</param>
        /// <param name="first">The tools that come first.</param>
        /// <param name="listsTheRest">Whether the rest is listed while it fits.</param>
        /// <exception cref="ArgumentNullException">Thrown when first is null.</exception>
        public ToolOfferPlan(long budgetTokens, IReadOnlyList<string> first, bool listsTheRest)
        {
            BudgetTokens = budgetTokens;
            First = first ?? throw new ArgumentNullException(nameof(first));
            ListsTheRest = listsTheRest;
        }

        #endregion
    }
}
