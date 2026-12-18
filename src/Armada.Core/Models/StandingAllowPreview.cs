namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// The authority item that "approve and allow from now on" would create, for the person to read before confirming.
    /// </summary>
    public sealed class StandingAllowPreview
    {
        /// <summary>
        /// Employee that would hold it.
        /// </summary>
        public string EmployeeId { get; set; } = "";

        /// <summary>
        /// Its name.
        /// </summary>
        public string EmployeeName { get; set; } = "";

        /// <summary>
        /// Authority kind.
        /// </summary>
        public AuthorityKindEnum Kind { get; set; } = AuthorityKindEnum.Dispatch;

        /// <summary>
        /// What the kind allows, in words.
        /// </summary>
        public string KindText { get; set; } = "";

        /// <summary>
        /// Where it would reach: as narrow as the act.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<AuthorityScope> Scopes { get; set; } = new List<AuthorityScope>();

        /// <summary>
        /// Dashboard path where it can be taken back.
        /// </summary>
        public string RevokeHref { get; set; } = "";

        /// <summary>
        /// How often this employee's proposals for the same tool were approved.
        /// </summary>
        public long ApprovedBefore { get; set; } = 0;

        /// <summary>
        /// How often they were denied.
        /// </summary>
        public long DeniedBefore { get; set; } = 0;
    }
}
