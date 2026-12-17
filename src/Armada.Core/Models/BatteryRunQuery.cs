namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// Filters and paging for battery runs.
    /// </summary>
    public class BatteryRunQuery : PagedQuery
    {
        #region Public-Members

        /// <summary>
        /// Tenant filter, or null for every tenant.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Captain filter, or null.
        /// </summary>
        public string? CaptainId { get; set; } = null;

        /// <summary>
        /// Status filter, or null.
        /// </summary>
        public BatteryRunStatusEnum? Status { get; set; } = null;
        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public BatteryRunQuery() : base(25)
        {
        }
        #endregion
    }
}
