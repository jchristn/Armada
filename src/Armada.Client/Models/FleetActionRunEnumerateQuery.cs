namespace Armada.Client.Models
{
    using System;
    using Armada.Core.Models;

    /// <summary>
    /// Query for enumerating fleet action runs.
    /// </summary>
    public class FleetActionRunEnumerateQuery : PagedQuery
    {
        #region Public-Members

        /// <summary>
        /// Status filter, or null.
        /// </summary>
        public Armada.Core.Enums.FleetActionRunStatusEnum? Status { get; set; } = null;

        /// <summary>
        /// CreatedAscending or CreatedDescending, or null.
        /// </summary>
        public string? Order { get; set; } = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public FleetActionRunEnumerateQuery() : base(25)
        {
        }

        #endregion
    }
}
