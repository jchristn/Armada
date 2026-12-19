namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// A change to the definition of an employee below the caller, in one or more retune classes. The classes come from the
    /// members that are set. The server derives the origin, checks the evidence and the guards, and never widens anything.
    /// </summary>
    public class RetuneRequest
    {
        /// <summary>
        /// Instructions: another prompt template the caller may see.
        /// </summary>
        public string? PromptTemplateName { get; set; } = null;

        /// <summary>
        /// Instructions: the whole text of new instructions. They are stored as a prompt template of the employee's own,
        /// named for its next revision, so that a rollback brings the old text back.
        /// </summary>
        public string? Instructions { get; set; } = null;

        /// <summary>
        /// Instructions aimed at one vessel or fleet: text added to the employee's instructions there.
        /// </summary>
        public string? AdditionalInstructions { get; set; } = null;

        /// <summary>
        /// Duties: the duties the employee holds after the change.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<DutyEnum>? Duties { get; set; } = null;

        /// <summary>
        /// Routing: captain priorities, ladder, default captain, strategy and time limits.
        /// </summary>
        public RetuneRouting? Routing { get; set; } = null;

        /// <summary>
        /// New turn settings (WakeTuning): history length and time limits of its turns and wakes. Null keeps them; values left out
        /// follow the server's settings.
        /// </summary>
        public ExecutiveTurnSettings? TurnSettings { get; set; } = null;

        /// <summary>
        /// Skills: the skills attached to the employee after the change.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<string>? SkillIds { get; set; } = null;

        /// <summary>
        /// Aim the change at one vessel: it is written as a project profile override, and the definition stays.
        /// </summary>
        public string? VesselId { get; set; } = null;

        /// <summary>
        /// Aim the change at one fleet: it is written as a project profile override, and the definition stays.
        /// </summary>
        public string? FleetId { get; set; } = null;

        /// <summary>
        /// Why. Kept on the revision.
        /// </summary>
        public string? Reason { get; set; } = null;

        /// <summary>
        /// Records that support a self-initiated retune: mission (msn_), stage outcome (sto_), stage submission (sbm_),
        /// memory (mem_) or lineage retrospective (rtp_) ids. Each must exist and concern the employee.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<string>? Evidence { get; set; } = null;

        /// <summary>
        /// The message (amg_) in which a person accepted the diff, which makes a retune by an agent PersonDirected.
        /// </summary>
        public string? ConfirmationMessageId { get; set; } = null;

        /// <summary>
        /// Try the change before adopting it. Without it the change takes effect at once, unless the authority requires a
        /// trial.
        /// </summary>
        public RetuneTrialOptions? Trial { get; set; } = null;
    }
}
