namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// Whether a slice fits an employee on a tier: the question cheapest-first routing asks the fit check (AG-6.4).
    /// </summary>
    public sealed class SliceTierQuery
    {
        /// <summary>
        /// Tenant.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Employee that would do the slice, or null for the built-in one of the duty.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Duty of the slice.
        /// </summary>
        public DutyEnum Duty { get; set; } = DutyEnum.Build;

        /// <summary>
        /// Tier asked about.
        /// </summary>
        public CaptainTierEnum Tier { get; set; } = CaptainTierEnum.Economy;

        /// <summary>
        /// Files the slice is estimated to change.
        /// </summary>
        public int? Files { get; set; } = null;

        /// <summary>
        /// Steps the slice is estimated to take.
        /// </summary>
        public int? Steps { get; set; } = null;

        /// <summary>
        /// Context the slice is estimated to need, in tokens.
        /// </summary>
        public int? ContextTokens { get; set; } = null;
    }
}
