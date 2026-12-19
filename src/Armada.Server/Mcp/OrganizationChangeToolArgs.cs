namespace Armada.Server.Mcp
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Arguments of the tools that move, retire, restore, retune, lock and try employees.
    /// </summary>
    public class OrganizationChangeToolArgs
    {
        /// <summary>Employee id.</summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>Trial id.</summary>
        public string? TrialId { get; set; } = null;

        /// <summary>Battery pack id.</summary>
        public string? PackId { get; set; } = null;

        /// <summary>New manager, or null for a root.</summary>
        public string? ManagerId { get; set; } = null;

        /// <summary>Person a root answers to.</summary>
        public string? OwnerUserId { get; set; } = null;

        /// <summary>Employee that takes the direct reports.</summary>
        public string? SuccessorId { get; set; } = null;

        /// <summary>Why.</summary>
        public string? Reason { get; set; } = null;

        /// <summary>Another prompt template.</summary>
        public string? PromptTemplateName { get; set; } = null;

        /// <summary>The whole text of new instructions.</summary>
        public string? Instructions { get; set; } = null;

        /// <summary>Instructions added on one vessel or fleet.</summary>
        public string? AdditionalInstructions { get; set; } = null;

        /// <summary>Duties after the change.</summary>
        public List<DutyEnum>? Duties { get; set; } = null;

        /// <summary>Routing change.</summary>
        public RetuneRouting? Routing { get; set; } = null;

        /// <summary>Turn settings after the change.</summary>
        public ExecutiveTurnSettings? TurnSettings { get; set; } = null;

        /// <summary>Skills after the change.</summary>
        public List<string>? SkillIds { get; set; } = null;

        /// <summary>Vessel the change is aimed at.</summary>
        public string? VesselId { get; set; } = null;

        /// <summary>Fleet the change is aimed at.</summary>
        public string? FleetId { get; set; } = null;

        /// <summary>Records that support a self-initiated retune.</summary>
        public List<string>? Evidence { get; set; } = null;

        /// <summary>The message in which a person accepted the diff.</summary>
        public string? ConfirmationMessageId { get; set; } = null;

        /// <summary>Try the change first.</summary>
        public RetuneTrialOptions? Trial { get; set; } = null;

        /// <summary>Fields to lock or unlock.</summary>
        public List<string>? Fields { get; set; } = null;

        /// <summary>Draft revision to try.</summary>
        public int? RevisionNumber { get; set; } = null;

        /// <summary>Kind and size of a trial started on its own.</summary>
        public RetuneTrialOptions? Options { get; set; } = null;

        /// <summary>Employee that wrote a battery pack.</summary>
        public string? AuthorEmployeeId { get; set; } = null;

        /// <summary>
        /// The retune these arguments describe.
        /// </summary>
        /// <returns>The request.</returns>
        public RetuneRequest ToRetune()
        {
            return new RetuneRequest
            {
                PromptTemplateName = PromptTemplateName,
                Instructions = Instructions,
                AdditionalInstructions = AdditionalInstructions,
                Duties = Duties,
                Routing = Routing,
                TurnSettings = TurnSettings,
                SkillIds = SkillIds,
                VesselId = VesselId,
                FleetId = FleetId,
                Reason = Reason,
                Evidence = Evidence,
                ConfirmationMessageId = ConfirmationMessageId,
                Trial = Trial
            };
        }
    }
}
