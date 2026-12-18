namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// What an employee could do without asking, what it would ask for, and what authority does not cover.
    /// </summary>
    public class AuthorityPreview
    {
        /// <summary>
        /// Employee id.
        /// </summary>
        public string EmployeeId { get; set; } = "";

        /// <summary>
        /// Employee name.
        /// </summary>
        public string EmployeeName { get; set; } = "";

        /// <summary>
        /// One line for each authority kind.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems, Reason = "One per authority kind")]
        public List<AuthorityPreviewLine> Lines { get; set; } = new List<AuthorityPreviewLine>();

        /// <summary>
        /// The answer about the tool the request named, or null.
        /// </summary>
        public AuthorityDecision? Decision { get; set; } = null;

        /// <summary>
        /// What keeps captains from going around the authority shown here, and what it does not protect.
        /// </summary>
        public ContainmentStatement? Containment { get; set; } = null;

        /// <summary>
        /// What Armada's authority does not cover.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems, Reason = "Sentences fixed in code")]
        public List<string> NotCovered { get; set; } = new List<string>();
    }
}
