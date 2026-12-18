namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// What a hire did: the employee it created, or the hire request a person now decides on.
    /// </summary>
    public class HireResult
    {
        /// <summary>
        /// Hired or Requested. A refused hire is an error.
        /// </summary>
        public HireOutcomeEnum Outcome { get; set; } = HireOutcomeEnum.Hired;

        /// <summary>
        /// The new employee, when hired.
        /// </summary>
        public Employee? Employee { get; set; } = null;

        /// <summary>
        /// Its first revision, when hired.
        /// </summary>
        public EmployeeRevision? Revision { get; set; } = null;

        /// <summary>
        /// The authority it holds, when hired.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<AuthorityItem> Authority { get; set; } = new List<AuthorityItem>();

        /// <summary>
        /// The hire request (aap_ prefix), when requested.
        /// </summary>
        public string? HireRequestId { get; set; } = null;

        /// <summary>
        /// The guard that sent it to a person, or null.
        /// </summary>
        public GuardEnum? Guard { get; set; } = null;

        /// <summary>
        /// What happened, in words.
        /// </summary>
        public string Message { get; set; } = "";
    }
}
