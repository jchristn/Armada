namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// Someone who can approve an act. The answer lists them nearest first.
    /// </summary>
    public class AuthorityApprover
    {
        /// <summary>
        /// Whether it is a manager or a person.
        /// </summary>
        public AuthorityApproverKindEnum Kind { get; set; } = AuthorityApproverKindEnum.Person;

        /// <summary>
        /// Employee id or user id.
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// Name to show.
        /// </summary>
        public string Name { get; set; } = "";

        /// <summary>
        /// What makes it an approver.
        /// </summary>
        public string Because { get; set; } = "";
    }
}
