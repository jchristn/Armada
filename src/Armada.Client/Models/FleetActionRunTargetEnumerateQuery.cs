namespace Armada.Client.Models
{
    using System;
    using Armada.Core.Models;

    /// <summary>
    /// Query for enumerating the targets of a fleet action run.
    /// </summary>
    public class FleetActionRunTargetEnumerateQuery : PagedQuery
    {
        #region Public-Members

        /// <summary>
        /// Status filter, or null.
        /// </summary>
        public Armada.Core.Enums.FleetActionTargetStatusEnum? Status { get; set; } = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public FleetActionRunTargetEnumerateQuery() : base(25)
        {
        }

        #endregion
    }
}
