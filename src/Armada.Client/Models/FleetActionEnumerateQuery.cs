namespace Armada.Client.Models
{
    using System;
    using Armada.Core.Models;

    /// <summary>
    /// Query for enumerating fleet actions.
    /// </summary>
    public class FleetActionEnumerateQuery : PagedQuery
    {
        #region Public-Members

        /// <summary>
        /// Include inactive actions. Default false.
        /// </summary>
        public bool IncludeInactive { get; set; } = false;

        /// <summary>
        /// CreatedAscending or CreatedDescending, or null.
        /// </summary>
        public string? Order { get; set; } = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public FleetActionEnumerateQuery() : base(25)
        {
        }

        #endregion
    }
}
