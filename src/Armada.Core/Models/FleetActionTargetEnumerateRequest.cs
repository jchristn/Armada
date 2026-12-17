namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// Enumeration query for the targets of one fleet action run.
    /// </summary>
    public class FleetActionTargetEnumerateRequest : PagedQuery
    {
        #region Public-Members

        /// <summary>
        /// Optional status filter.
        /// </summary>
        public FleetActionTargetStatusEnum? Status { get; set; } = null;
        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public FleetActionTargetEnumerateRequest() : base(25, 500)
        {
        }
        #endregion
    }
}
