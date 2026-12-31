namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// A trigger (AG-5.7): an outside event, a webhook, an Armada event or a GitHub delivery, that wakes an employee or a
    /// standing order, dispatches a pipeline or feeds an intake rule. A schedule is never a trigger. A person creates and
    /// changes it, and chooses the part of the employee's authority its runs may use, because its payload can come from a
    /// stranger.
    /// </summary>
    public class Trigger
    {
        #region Public-Members

        /// <summary>
        /// The longest name.
        /// </summary>
        public const int MaxNameLength = 128;

        /// <summary>
        /// The most event types or GitHub events one trigger names.
        /// </summary>
        public const int MaxEventTypes = 32;

        /// <summary>
        /// The most label mappings one trigger holds.
        /// </summary>
        public const int MaxLabelMappings = 64;

        /// <summary>
        /// Rate of a new trigger, in deliveries per minute.
        /// </summary>
        public const int DefaultRatePerMinute = 60;

        /// <summary>
        /// The highest rate a trigger may have, in deliveries per minute.
        /// </summary>
        public const int MaxRatePerMinute = 600;

        /// <summary>
        /// Identifier (trg_ prefix).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.TriggerIdPrefix, 24);

        /// <summary>
        /// Tenant.
        /// </summary>
        public string TenantId { get; set; } = String.Empty;

        /// <summary>
        /// Name, unique in the tenant.
        /// </summary>
        public string Name { get; set; } = String.Empty;

        /// <summary>
        /// What it listens to.
        /// </summary>
        public TriggerKindEnum Kind { get; set; } = TriggerKindEnum.Webhook;

        /// <summary>
        /// False while it is disabled: its endpoint answers Disabled and its events are not taken.
        /// </summary>
        public bool Enabled { get; set; } = true;

        /// <summary>
        /// What it starts.
        /// </summary>
        public TriggerTargetKindEnum TargetKind { get; set; } = TriggerTargetKindEnum.Employee;

        /// <summary>
        /// The employee whose authority its runs use (emp_ prefix): the one it wakes, the owner of the standing order, the
        /// employee that dispatches the pipeline, or the executive that owns the intake.
        /// </summary>
        public string EmployeeId { get; set; } = String.Empty;

        /// <summary>
        /// The standing order it wakes (sor_ prefix), for the StandingOrder target.
        /// </summary>
        public string? StandingOrderId { get; set; } = null;

        /// <summary>
        /// The pipeline it dispatches (ppl_ prefix), for the Pipeline target. Null when the target names an employee or a duty instead.
        /// </summary>
        public string? PipelineId { get; set; } = null;

        /// <summary>
        /// The employee that does the dispatched work (emp_ prefix) of a Pipeline target, instead of a pipeline. <see cref="EmployeeId"/> is
        /// the employee the trigger acts as.
        /// </summary>
        public string? WorkEmployeeId { get; set; } = null;

        /// <summary>
        /// The duty of the dispatched work. With no <see cref="WorkEmployeeId"/>, whoever holds the duty does it.
        /// </summary>
        public DutyEnum? WorkDuty { get; set; } = null;

        /// <summary>
        /// The vessel a Pipeline target dispatches at, and the vessel an intake rule's objectives belong to.
        /// </summary>
        public string? VesselId { get; set; } = null;

        /// <summary>
        /// What an intake rule does, for the IntakeRule target.
        /// </summary>
        public TriggerIntakeActionEnum? IntakeAction { get; set; } = null;

        /// <summary>
        /// The part of the employee's authority its runs may use. A person chooses it. Empty means none: its runs read,
        /// report and propose, and every act that needs authority asks for approval.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<AuthorityKindEnum> AuthorityKinds { get; set; } = new List<AuthorityKindEnum>();

        /// <summary>
        /// For an Event trigger, the Armada event types it takes (a type, or a prefix ending in <c>.*</c>). For a GitHub
        /// trigger, the GitHub events it takes (issues, pull_request, issue_comment, release, workflow_run); empty takes
        /// all five. A Webhook trigger takes every delivery.
        /// </summary>
        [CollectionBound(MaxEventTypes)]
        public List<string> EventTypes { get; set; } = new List<string>();

        /// <summary>
        /// For an Event trigger, only events of this vessel; for a GitHub trigger, only deliveries of this repository
        /// (owner/name); for a Chat trigger, only messages with one of these words or phrases, separated by commas. Null takes
        /// every one.
        /// </summary>
        public string? Filter { get; set; } = null;

        /// <summary>
        /// For a Chat trigger, the link of the channel whose messages it takes (chl_ prefix).
        /// </summary>
        public string? ChatLinkId { get; set; } = null;

        /// <summary>
        /// For a Chat trigger, the one sender whose messages it takes: a linked person (usr_ prefix), or the id of an account at
        /// the chat service. Null takes everybody whom the link allows.
        /// </summary>
        public string? ChatSender { get; set; } = null;

        /// <summary>
        /// For an intake rule, how labels turn into an objective's kind and priority. The first mapping that matches a label
        /// sets each.
        /// </summary>
        [CollectionBound(MaxLabelMappings)]
        public List<TriggerLabelMapping> LabelMappings { get; set; } = new List<TriggerLabelMapping>();

        /// <summary>
        /// The signing secret in the vault (sec_ prefix). Its value is shown once, when it is made.
        /// </summary>
        public string? SecretId { get; set; } = null;

        /// <summary>
        /// Whether a signing secret is stored. A Webhook or GitHub trigger without one accepts nothing.
        /// </summary>
        public bool HasSigningSecret { get; set; } = false;

        /// <summary>
        /// Whether deliveries are posted to it, which a signing secret proves. Events and chat messages come from Armada itself.
        /// </summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public bool TakesDeliveries => Kind == TriggerKindEnum.Webhook || Kind == TriggerKindEnum.GitHub;

        /// <summary>
        /// The path a sender posts to, for a Webhook or GitHub trigger; null for an Event or a Chat trigger.
        /// </summary>
        public string? WebhookPath
        {
            get { return !TakesDeliveries ? null : "/api/v1/triggers/" + Id + "/webhook"; }
        }

        /// <summary>
        /// Deliveries accepted per minute before RateLimited.
        /// </summary>
        public int RatePerMinute { get; set; } = DefaultRatePerMinute;

        /// <summary>
        /// The person who created it. The lineages its fires open run for this person.
        /// </summary>
        public string? CreatedByUserId { get; set; } = null;

        /// <summary>
        /// The person who last changed it.
        /// </summary>
        public string? UpdatedByUserId { get; set; } = null;

        /// <summary>
        /// When it last received a delivery, whatever the outcome.
        /// </summary>
        public DateTime? LastFiredUtc { get; set; } = null;

        /// <summary>
        /// How that delivery was received.
        /// </summary>
        public TriggerFireOutcomeEnum? LastOutcome { get; set; } = null;

        /// <summary>
        /// Created.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Last changed.
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;

        #endregion
    }
}
