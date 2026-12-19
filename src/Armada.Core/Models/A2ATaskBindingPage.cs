namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// One page of A2A task bindings with the number that match.
    /// </summary>
    public class A2ATaskBindingPage
    {
        #region Public-Members

        /// <summary>
        /// The bindings, newest first: at most the query's Limit.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxPageSize)]
        public List<A2ATaskBinding> Bindings { get; set; } = new List<A2ATaskBinding>();

        /// <summary>
        /// How many match the query.
        /// </summary>
        public int Total { get; set; } = 0;

        #endregion
    }
}
