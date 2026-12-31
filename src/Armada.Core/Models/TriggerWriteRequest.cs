namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// Body of POST /api/v1/triggers and PUT /api/v1/triggers/{id}, and the arguments of create_trigger and update_trigger.
    /// On a change, a field left out (null) is kept. Creating or changing a trigger is a person's decision: an employee's
    /// call becomes a proposal.
    /// </summary>
    public class TriggerWriteRequest
    {
        /// <summary>
        /// Name, required on create, unique in the tenant, at most 128 characters.
        /// </summary>
        public string? Name { get; set; } = null;

        /// <summary>
        /// Webhook, Event, GitHub or Chat; required on create and never changed.
        /// </summary>
        public TriggerKindEnum? Kind { get; set; } = null;

        /// <summary>
        /// False disables it.
        /// </summary>
        public bool? Enabled { get; set; } = null;

        /// <summary>
        /// StandingOrder, Employee, Pipeline or IntakeRule; required on create.
        /// </summary>
        public TriggerTargetKindEnum? TargetKind { get; set; } = null;

        /// <summary>
        /// The employee whose authority its runs use, by id (emp_ prefix) or name; required on create.
        /// </summary>
        public string? Employee { get; set; } = null;

        /// <summary>
        /// The standing order (sor_ prefix), for the StandingOrder target.
        /// </summary>
        public string? StandingOrderId { get; set; } = null;

        /// <summary>
        /// The pipeline by id (ppl_ prefix) or name, for the Pipeline target.
        /// </summary>
        public string? Pipeline { get; set; } = null;

        /// <summary>
        /// For the Pipeline target, the employee that does the work, by id (emp_ prefix) or name, instead of a pipeline. Naming a pipeline
        /// clears it, and naming it clears the pipeline. An empty string clears it.
        /// </summary>
        public string? WorkEmployee { get; set; } = null;

        /// <summary>
        /// For the Pipeline target, the duty of the work. Alone, whoever holds the duty does it. With WorkEmployee, that employee must have it.
        /// Naming a WorkEmployee without a duty clears it.
        /// </summary>
        public DutyEnum? WorkDuty { get; set; } = null;

        /// <summary>
        /// The vessel (vsl_ prefix): required for the Pipeline target, and the vessel of an intake rule's objectives.
        /// </summary>
        public string? VesselId { get; set; } = null;

        /// <summary>
        /// CreateObjective, FileMessage or WakeEmployee, for the IntakeRule target.
        /// </summary>
        public TriggerIntakeActionEnum? IntakeAction { get; set; } = null;

        /// <summary>
        /// The part of the employee's authority its runs may use. Each kind must be one the employee holds.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<AuthorityKindEnum>? AuthorityKinds { get; set; } = null;

        /// <summary>
        /// Event types (Event) or GitHub events (GitHub).
        /// </summary>
        [CollectionBound(Trigger.MaxEventTypes)]
        public List<string>? EventTypes { get; set; } = null;

        /// <summary>
        /// A vessel id (Event) an owner/name repository (GitHub), or words or phrases separated by commas (Chat); an empty string clears it.
        /// </summary>
        public string? Filter { get; set; } = null;

        /// <summary>
        /// The link of the channel (chl_ prefix) or its name, required for the kind Chat.
        /// </summary>
        public string? ChatLinkId { get; set; } = null;

        /// <summary>
        /// Only messages of this sender (Chat): a person (usr_ prefix) or an account id at the chat service; an empty string
        /// clears it.
        /// </summary>
        public string? ChatSender { get; set; } = null;

        /// <summary>
        /// Label mappings of an intake rule.
        /// </summary>
        [CollectionBound(Trigger.MaxLabelMappings)]
        public List<TriggerLabelMapping>? LabelMappings { get; set; } = null;

        /// <summary>
        /// Deliveries per minute, 1 to 600.
        /// </summary>
        public int? RatePerMinute { get; set; } = null;

        /// <summary>
        /// On a change, true makes a new signing secret, shown once in the answer. The old one stops working.
        /// </summary>
        public bool RotateSecret { get; set; } = false;
    }
}
