namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// Body of POST /api/v1/ask/threads/enumerate.
    /// </summary>
    public class AskThreadEnumerateRequest : PagedQuery
    {
        #region Public-Members

        /// <summary>
        /// Case-insensitive substring matched against the title, or null.
        /// </summary>
        public string? Search { get; set; } = null;

        /// <summary>
        /// Whether archived threads are included. Default false.
        /// </summary>
        public bool IncludeArchived { get; set; } = false;
        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public AskThreadEnumerateRequest() : base(25, 100)
        {
        }
        #endregion
    }
}
