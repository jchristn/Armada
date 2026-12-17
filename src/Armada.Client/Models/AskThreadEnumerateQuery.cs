namespace Armada.Client.Models
{
    using System;
    using Armada.Core.Models;

    /// <summary>
    /// Query for enumerating Ask Armada threads.
    /// </summary>
    public class AskThreadEnumerateQuery : PagedQuery
    {
        #region Public-Members

        /// <summary>
        /// Server-side search text, or null.
        /// </summary>
        public string? Search { get; set; } = null;

        /// <summary>
        /// Include archived threads. Default false.
        /// </summary>
        public bool IncludeArchived { get; set; } = false;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public AskThreadEnumerateQuery() : base(50)
        {
        }

        #endregion
    }
}
