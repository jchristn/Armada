namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// A limit that a person set on what a scope may use (AG-7.16). None exists until a person sets one.
    /// </summary>
    public class Budget
    {
        /// <summary>
        /// Budget id (bdg_).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.BudgetIdPrefix, 24);

        /// <summary>
        /// Tenant id.
        /// </summary>
        public string TenantId { get; set; } = "";

        /// <summary>
        /// What it counts.
        /// </summary>
        public BudgetScopeEnum Scope { get; set; } = BudgetScopeEnum.Employee;

        /// <summary>
        /// Employee, or root lineage, or null for the tenant.
        /// </summary>
        public string? ScopeId { get; set; } = null;

        /// <summary>
        /// What it counts in.
        /// </summary>
        public BudgetMeasureEnum Measure { get; set; } = BudgetMeasureEnum.Tokens;

        /// <summary>
        /// Runtime login whose plan window it measures (rlg_), for the measure Allowance. Null otherwise.
        /// </summary>
        public string? LoginId { get; set; } = null;

        /// <summary>
        /// When it starts again at zero.
        /// </summary>
        public BudgetPeriodEnum Period { get; set; } = BudgetPeriodEnum.Month;

        /// <summary>
        /// Tokens, US dollars, or percent of the login's window.
        /// </summary>
        public decimal Limit { get; set; } = 0;

        /// <summary>
        /// What happens when it is used up.
        /// </summary>
        public BudgetActionEnum Action { get; set; } = BudgetActionEnum.Warn;

        /// <summary>
        /// Why it was set, or null.
        /// </summary>
        public string? Reason { get; set; } = null;

        /// <summary>
        /// The person who set it.
        /// </summary>
        public string? SetByUserId { get; set; } = null;

        /// <summary>
        /// When it last put a notice in Needs You (UTC), or null.
        /// </summary>
        public DateTime? WarnedUtc { get; set; } = null;

        /// <summary>
        /// When it was set first (UTC).
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When it was last changed (UTC).
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// How much is used now. Set on answers, never stored.
        /// </summary>
        public BudgetStatus? Status { get; set; } = null;
    }
}
