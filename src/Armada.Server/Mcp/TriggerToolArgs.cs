namespace Armada.Server.Mcp
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Arguments of the trigger tools (AG-5.7).
    /// </summary>
    public class TriggerToolArgs
    {
        /// <summary>
        /// Trigger ID or name.
        /// </summary>
        public string? TriggerId { get; set; } = null;

        /// <summary>
        /// Name.
        /// </summary>
        public string? Name { get; set; } = null;

        /// <summary>
        /// Kind.
        /// </summary>
        public TriggerKindEnum? Kind { get; set; } = null;

        /// <summary>
        /// Whether it is on.
        /// </summary>
        public bool? Enabled { get; set; } = null;

        /// <summary>
        /// What it starts.
        /// </summary>
        public TriggerTargetKindEnum? TargetKind { get; set; } = null;

        /// <summary>
        /// Employee ID or name.
        /// </summary>
        public string? Employee { get; set; } = null;

        /// <summary>
        /// Standing order of a StandingOrder target.
        /// </summary>
        public string? StandingOrderId { get; set; } = null;

        /// <summary>
        /// Pipeline ID or name of a Pipeline target.
        /// </summary>
        public string? Pipeline { get; set; } = null;

        /// <summary>
        /// Employee ID or name that does the work of a Pipeline target.
        /// </summary>
        public string? WorkEmployee { get; set; } = null;

        /// <summary>
        /// Duty of the work of a Pipeline target.
        /// </summary>
        public DutyEnum? WorkDuty { get; set; } = null;

        /// <summary>
        /// Vessel ID.
        /// </summary>
        public string? VesselId { get; set; } = null;

        /// <summary>
        /// What an intake rule does.
        /// </summary>
        public TriggerIntakeActionEnum? IntakeAction { get; set; } = null;

        /// <summary>
        /// The part of the employee's authority it may use.
        /// </summary>
        public List<AuthorityKindEnum>? AuthorityKinds { get; set; } = null;

        /// <summary>
        /// Event types.
        /// </summary>
        public List<string>? EventTypes { get; set; } = null;

        /// <summary>
        /// Filter.
        /// </summary>
        public string? Filter { get; set; } = null;

        /// <summary>
        /// The linked channel, for the kind Chat.
        /// </summary>
        public string? ChatLinkId { get; set; } = null;

        /// <summary>
        /// The one sender, for the kind Chat.
        /// </summary>
        public string? ChatSender { get; set; } = null;

        /// <summary>
        /// Label mappings.
        /// </summary>
        public List<TriggerLabelMapping>? LabelMappings { get; set; } = null;

        /// <summary>
        /// Rate per minute.
        /// </summary>
        public int? RatePerMinute { get; set; } = null;

        /// <summary>
        /// Replace the signing secret.
        /// </summary>
        public bool? RotateSecret { get; set; } = null;

        /// <summary>
        /// Sample payload (test_trigger).
        /// </summary>
        public string? Payload { get; set; } = null;

        /// <summary>
        /// Sample event name (test_trigger).
        /// </summary>
        public string? EventName { get; set; } = null;

        /// <summary>
        /// Fire the sample (test_trigger).
        /// </summary>
        public bool? Fire { get; set; } = null;

        /// <summary>
        /// The write request these arguments make.
        /// </summary>
        /// <returns>The request.</returns>
        public TriggerWriteRequest ToWriteRequest()
        {
            return new TriggerWriteRequest
            {
                Name = Name, Kind = Kind, Enabled = Enabled, TargetKind = TargetKind, Employee = Employee, StandingOrderId = StandingOrderId,
                Pipeline = Pipeline, WorkEmployee = WorkEmployee, WorkDuty = WorkDuty, VesselId = VesselId, IntakeAction = IntakeAction, AuthorityKinds = AuthorityKinds, EventTypes = EventTypes,
                Filter = Filter, ChatLinkId = ChatLinkId, ChatSender = ChatSender, LabelMappings = LabelMappings, RatePerMinute = RatePerMinute, RotateSecret = RotateSecret ?? false
            };
        }
    }
}
