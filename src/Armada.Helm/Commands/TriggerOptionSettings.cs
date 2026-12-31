namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Linq;
    using Spectre.Console.Cli;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The options that create or change a trigger. An option left out is kept.
    /// </summary>
    public class TriggerOptionSettings : OutputSettings
    {
        /// <summary>
        /// Name.
        /// </summary>
        [Description("Name, unique in the tenant")]
        [CommandOption("--name <NAME>")]
        public string? TriggerName { get; set; }

        /// <summary>
        /// Kind.
        /// </summary>
        [Description("Webhook, Event, GitHub or Chat")]
        [CommandOption("--kind <KIND>")]
        public TriggerKindEnum? Kind { get; set; }

        /// <summary>
        /// Target kind.
        /// </summary>
        [Description("What it starts: StandingOrder, Employee, Pipeline or IntakeRule")]
        [CommandOption("--target <TARGET>")]
        public TriggerTargetKindEnum? Target { get; set; }

        /// <summary>
        /// Employee.
        /// </summary>
        [Description("The employee the work runs as (name or emp_ id)")]
        [CommandOption("--employee <EMPLOYEE>")]
        public string? Employee { get; set; }

        /// <summary>
        /// Standing order.
        /// </summary>
        [Description("The standing order a StandingOrder target wakes")]
        [CommandOption("--standing-order <ID>")]
        public string? StandingOrder { get; set; }

        /// <summary>
        /// Pipeline.
        /// </summary>
        [Description("The pipeline a Pipeline target dispatches (name or ppl_ id)")]
        [CommandOption("--pipeline <PIPELINE>")]
        public string? Pipeline { get; set; }

        /// <summary>
        /// Who does the work, instead of a pipeline.
        /// </summary>
        [Description("The employee that does the dispatched work (name or emp_ id), instead of a pipeline")]
        [CommandOption("--work-employee <EMPLOYEE>")]
        public string? WorkEmployee { get; set; }

        /// <summary>
        /// Duty of the work, instead of a pipeline.
        /// </summary>
        [Description("The duty of the dispatched work, for example Operate, instead of a pipeline")]
        [CommandOption("--work-duty <DUTY>")]
        public DutyEnum? WorkDuty { get; set; }

        /// <summary>
        /// Vessel.
        /// </summary>
        [Description("The vessel of a Pipeline target or of an intake rule's objectives (vsl_ id)")]
        [CommandOption("--vessel <ID>")]
        public string? Vessel { get; set; }

        /// <summary>
        /// Intake action.
        /// </summary>
        [Description("What an intake rule does: CreateObjective, FileMessage or WakeEmployee")]
        [CommandOption("--intake <ACTION>")]
        public TriggerIntakeActionEnum? Intake { get; set; }

        /// <summary>
        /// Authority kinds.
        /// </summary>
        [Description("Comma-separated authority kinds of the employee's that what it starts may use")]
        [CommandOption("--authority <KINDS>")]
        public string? Authority { get; set; }

        /// <summary>
        /// Event types.
        /// </summary>
        [Description("Comma-separated event types (Event: mission.failed, pool.*; GitHub: issues, pull_request, ...)")]
        [CommandOption("--events <TYPES>")]
        public string? Events { get; set; }

        /// <summary>
        /// Filter.
        /// </summary>
        [Description("Event: only this vessel id. GitHub: only this repository (owner/name). Chat: only messages with one of these words, comma-separated")]
        [CommandOption("--filter <FILTER>")]
        public string? Filter { get; set; }

        /// <summary>
        /// Channel.
        /// </summary>
        [Description("Chat: the linked channel (chl_ id or its name); see armada chat link list")]
        [CommandOption("--channel <CHANNEL>")]
        public string? Channel { get; set; }

        /// <summary>
        /// Sender.
        /// </summary>
        [Description("Chat: only messages of this person (usr_ id) or of this account at the chat service")]
        [CommandOption("--sender <SENDER>")]
        public string? Sender { get; set; }

        /// <summary>
        /// Label mappings.
        /// </summary>
        [Description("Comma-separated label mappings, label=Kind or label=Priority (for example bug=Bug,urgent=P0)")]
        [CommandOption("--labels <MAPPINGS>")]
        public string? Labels { get; set; }

        /// <summary>
        /// Rate.
        /// </summary>
        [Description("Deliveries accepted per minute, 1 to 600")]
        [CommandOption("--rate <N>")]
        public int? Rate { get; set; }

        /// <summary>
        /// The request these options make.
        /// </summary>
        /// <returns>The request.</returns>
        /// <exception cref="ArgumentException">A kind or a mapping is not valid.</exception>
        public TriggerWriteRequest ToRequest()
        {
            return new TriggerWriteRequest
            {
                Name = TriggerName, Kind = Kind, TargetKind = Target, Employee = Employee, StandingOrderId = StandingOrder, Pipeline = Pipeline,
                WorkEmployee = WorkEmployee, WorkDuty = WorkDuty,
                VesselId = Vessel, IntakeAction = Intake, Filter = Filter, ChatLinkId = Channel, ChatSender = Sender, RatePerMinute = Rate,
                AuthorityKinds = Authority == null ? null : Split(Authority).Select(k => Parse<AuthorityKindEnum>(k, "authority kind")).ToList(),
                EventTypes = Events == null ? null : Split(Events),
                LabelMappings = Labels == null ? null : Split(Labels).Select(Mapping).ToList()
            };
        }

        private static List<string> Split(string text)
        {
            return text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        }

        private static TriggerLabelMapping Mapping(string item)
        {
            int equals = item.LastIndexOf('=');
            if (equals <= 0 || equals == item.Length - 1) throw new ArgumentException("A label mapping is label=Kind or label=Priority: " + item);
            string label = item.Substring(0, equals).Trim();
            string value = item.Substring(equals + 1).Trim();
            TriggerLabelMapping mapping = new TriggerLabelMapping { Label = label };
            if (Enum.TryParse(value, true, out ObjectivePriorityEnum priority) && Enum.IsDefined(priority)) mapping.Priority = priority;
            else mapping.Kind = Parse<ObjectiveKindEnum>(value, "objective kind or priority");
            return mapping;
        }

        private static T Parse<T>(string value, string what) where T : struct, Enum
        {
            return Enum.TryParse(value, true, out T parsed) && Enum.IsDefined(parsed) ? parsed
                : throw new ArgumentException("Not an " + what + ": " + value + ". One of " + String.Join(", ", Enum.GetNames<T>()) + ".");
        }
    }
}
