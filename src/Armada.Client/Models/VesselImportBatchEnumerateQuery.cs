namespace Armada.Client.Models
{
    using System;
    using Armada.Core.Models;

    /// <summary>
    /// Query for enumerating vessel import batches.
    /// </summary>
    public class VesselImportBatchEnumerateQuery : PagedQuery
    {
        #region Public-Members

        /// <summary>
        /// Status filter, or null.
        /// </summary>
        public string? Status { get; set; } = null;

        /// <summary>
        /// Order, or null.
        /// </summary>
        public string? Order { get; set; } = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public VesselImportBatchEnumerateQuery() : base(25)
        {
        }

        #endregion
    }
}
