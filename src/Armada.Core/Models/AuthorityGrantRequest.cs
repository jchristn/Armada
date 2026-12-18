namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Services;
    using Armada.Core.Enums;

    /// <summary>
    /// A request to give an employee an authority.
    /// </summary>
    public class AuthorityGrantRequest
    {
        /// <summary>
        /// What it allows.
        /// </summary>
        public AuthorityKindEnum? Kind { get; set; } = null;

        /// <summary>
        /// Where it reaches. A kind that needs a place takes the value * for any.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<AuthorityScope> Scopes { get; set; } = new List<AuthorityScope>();

        /// <summary>
        /// Whether the employee may pass it down.
        /// </summary>
        public bool Delegable { get; set; } = false;

        /// <summary>
        /// How many pieces of work it may have running at once. For Dispatch.
        /// </summary>
        public int? ParallelLimit { get; set; } = null;

        /// <summary>
        /// How many employees may stand below the employee. For Hire.
        /// </summary>
        public int? HeadcountLimit { get; set; } = null;

        /// <summary>
        /// How many levels may stand below the employee. For Hire.
        /// </summary>
        public int? DepthLimit { get; set; } = null;

        /// <summary>
        /// When it ends (UTC), or null.
        /// </summary>
        public DateTime? ExpiresUtc { get; set; } = null;

        /// <summary>
        /// Why.
        /// </summary>
        public string? Reason { get; set; } = null;
    }
}
