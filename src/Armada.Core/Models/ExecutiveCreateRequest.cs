namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// Body of POST /api/v1/executives and of POST /api/v1/executives/preview. Only Name is required, and an executive that
    /// names no starting point and no authority gets none.
    /// </summary>
    public class ExecutiveCreateRequest
    {
        #region Public-Members

        /// <summary>
        /// Name, unique in the tenant. A preview can leave it out.
        /// </summary>
        public string? Name { get; set; } = null;

        /// <summary>
        /// Job title. Left out, the template's.
        /// </summary>
        public string? Title { get; set; } = null;

        /// <summary>
        /// What the executive is for. Left out, the template's.
        /// </summary>
        public string? Description { get; set; } = null;

        /// <summary>
        /// Person it answers to (usr_ prefix). Left out, the caller. Only an admin may name somebody else.
        /// </summary>
        public string? OwnerUserId { get; set; } = null;

        /// <summary>
        /// Id of a template of GET /api/v1/executives/templates, or null for a blank executive.
        /// </summary>
        public string? Template { get; set; } = null;

        /// <summary>
        /// Prompt template with its instructions. Left out, the template's, and for a blank executive the built-in one's.
        /// </summary>
        public string? PromptTemplateName { get; set; } = null;

        /// <summary>
        /// Captains it may use, in order, for its own turns and for the work it starts. Empty means any.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<EmployeeCaptainPriority> CaptainPriorities
        {
            get => _CaptainPriorities;
            set => _CaptainPriorities = value ?? new List<EmployeeCaptainPriority>();
        }

        /// <summary>
        /// Fleets and vessels it may work on. Authority that needs a place and names none gets these. The value * is any.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<AuthorityScope> Reach
        {
            get => _Reach;
            set => _Reach = value ?? new List<AuthorityScope>();
        }

        /// <summary>
        /// A named set of authority, or null for none. Authority adds to it.
        /// </summary>
        public ExecutiveStartingPointEnum? StartingPoint { get; set; } = null;

        /// <summary>
        /// For the starting point Ship: Land to merge finished work, or OpenPullRequest (the default).
        /// </summary>
        public AuthorityKindEnum? ShipBy { get; set; } = null;

        /// <summary>
        /// For the starting points Run A Team and Ship: most employees below it (default 5).
        /// </summary>
        public int? HeadcountLimit { get; set; } = null;

        /// <summary>
        /// Authority to grant, kind by kind.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<AuthorityGrantRequest> Authority
        {
            get => _Authority;
            set => _Authority = value ?? new List<AuthorityGrantRequest>();
        }

        /// <summary>
        /// Changes to the standing order of the template, or the order of an executive without one. A field left out stays as the
        /// template has it. EmployeeId and State are not used.
        /// </summary>
        public StandingOrderRequest? StandingOrder { get; set; } = null;

        /// <summary>
        /// Start the standing order now. Without it the order is kept as a draft, which wakes nobody until a person resumes it.
        /// </summary>
        public bool StartStandingOrder { get; set; } = false;

        /// <summary>
        /// Why it is created, kept on its first revision and on each grant.
        /// </summary>
        public string? Reason { get; set; } = null;

        #endregion

        #region Private-Members

        private List<EmployeeCaptainPriority> _CaptainPriorities = new List<EmployeeCaptainPriority>();
        private List<AuthorityScope> _Reach = new List<AuthorityScope>();
        private List<AuthorityGrantRequest> _Authority = new List<AuthorityGrantRequest>();

        #endregion
    }
}
