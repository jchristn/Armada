namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// A single actionable item in the operator's "needs you" inbox -- something awaiting a human
    /// decision or intervention (a review to approve, a failed landing, a stalled captain, etc.).
    /// </summary>
    public class InboxItem
    {
        /// <summary>
        /// The key a key_expiry item is about, with the page of the registry that makes a new one, or null. Never its value.
        /// </summary>
        public RegistryKeyStatus? RegistryKey { get; set; } = null;

        /// <summary>
        /// A short machine-readable kind (e.g. "review", "landing_failed", "failed", "stalled_captain").
        /// </summary>
        public string Kind { get; set; } = string.Empty;

        /// <summary>
        /// Id to answer or snooze the item with. It is the id of the thing behind it.
        /// </summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// Whether it waits for a decision, stopped work or only advises.
        /// </summary>
        public InboxTierEnum Tier { get; set; } = InboxTierEnum.Problem;

        /// <summary>
        /// The answers POST /api/v1/inbox/{id}/answer takes for it. Empty when it is settled where the problem is.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems, Reason = "The options of one kind")]
        public List<string> Options { get; set; } = new List<string>();

        /// <summary>
        /// Severity of the item.
        /// </summary>
        public InboxSeverityEnum Severity { get; set; } = InboxSeverityEnum.Info;

        /// <summary>
        /// Human-readable title.
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Additional detail.
        /// </summary>
        public string Detail { get; set; } = string.Empty;

        /// <summary>
        /// Catalog key of <see cref="Title"/>, so a client can word it in its own language.
        /// </summary>
        public string? TitleKey { get; set; } = null;

        /// <summary>
        /// Catalog key of <see cref="Detail"/>, or null when the detail is stored text shown as written (the recorded
        /// reason of a failed mission).
        /// </summary>
        public string? MessageKey { get; set; } = null;

        /// <summary>
        /// Values of the placeholders of <see cref="TitleKey"/> and <see cref="MessageKey"/>, or null when they have none.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems, Reason = "The values of one sentence")]
        public Dictionary<string, string>? MessageParams { get; set; } = null;

        /// <summary>
        /// The referenced entity type (e.g. "mission", "captain").
        /// </summary>
        public string? EntityType { get; set; } = null;

        /// <summary>
        /// Display name of the referenced entity (mission title, captain name, deployment environment, merge target
        /// branch), or null. Use this instead of parsing <see cref="Title"/>.
        /// </summary>
        public string? EntityName { get; set; } = null;

        /// <summary>
        /// For deployment items: the deployment's environment name, or null. Clients build the localized deployment
        /// approval label ("Deploy to {environment}: {title}") from this and <see cref="DeploymentTitle"/>.
        /// </summary>
        public string? EnvironmentName { get; set; } = null;

        /// <summary>
        /// For deployment items: the deployment's title, or null.
        /// </summary>
        public string? DeploymentTitle { get; set; } = null;

        /// <summary>
        /// The referenced entity id.
        /// </summary>
        public string? EntityId { get; set; } = null;

        /// <summary>
        /// A relative dashboard path that takes the operator to the item.
        /// </summary>
        public string Href { get; set; } = string.Empty;

        /// <summary>
        /// For proposals and CLI permission items: the executive whose organization asks (emp_ prefix), or null. A client shows the open
        /// requests of one executive by it.
        /// </summary>
        public string? ExecutiveId { get; set; } = null;

        /// <summary>
        /// For CLI permission items: the request (tool, input summary, captain, vessel, mission or conversation, expiry, and
        /// whether the caller may decide it), or null for other kinds.
        /// </summary>
        public CliPermissionRequest? CliPermission { get; set; } = null;

        /// <summary>
        /// The questions a question item waits for (question kind). They are answered in their conversation.
        /// </summary>
        public ConversationQuestionSet? QuestionSet { get; set; } = null;

        /// <summary>
        /// For proposals: the kind of authority the employee lacks, or null when none would let it act without asking.
        /// </summary>
        public AuthorityKindEnum? MissingKind { get; set; } = null;

        /// <summary>
        /// For model alert items: the alert (counts, revision group, employee, vessel scope, applied actions) and its
        /// suggested actions, or null for other kinds.
        /// </summary>
        public ModelAlert? ModelAlert { get; set; } = null;

        /// <summary>
        /// Since when the item waits for a person, or null for a kind that records no such time.
        /// </summary>
        public DateTime? WaitingSinceUtc { get; set; } = null;

        /// <summary>
        /// When the item stops waiting (for CLI permission items, the request expiry), or null.
        /// </summary>
        public DateTime? ExpiresUtc { get; set; } = null;

        /// <summary>
        /// For a proposal: the ArgumentsBasis of what it asks for, which an approval sends back, or null for other kinds.
        /// </summary>
        public string? ArgumentsBasis { get; set; } = null;

        /// <summary>Default answer at expiry for timed tool or mission review approvals.</summary>
        public ApprovalTimeoutDecisionEnum? TimeoutDecision { get; set; } = null;

        /// <summary>
        /// The employee that asks or whose work it is, or null.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Name of the employee whose work a mission item is, or null.
        /// </summary>
        public string? EmployeeName { get; set; } = null;

        /// <summary>
        /// The vessel (repository) of a mission item, or null.
        /// </summary>
        public string? VesselId { get; set; } = null;

        /// <summary>
        /// Name of that vessel, or null.
        /// </summary>
        public string? VesselName { get; set; } = null;

        /// <summary>
        /// Who is asking: the name of that employee, or null when the Admiral itself reports something.
        /// </summary>
        public string? AskedBy { get; set; } = null;

        /// <summary>
        /// What the one who asks recommends, as written, or null.
        /// </summary>
        public string? Recommendation { get; set; } = null;

        /// <summary>
        /// What waits until it is answered, in English; <see cref="WaitsKey"/> is the same text as a catalog key.
        /// </summary>
        public string Waits { get; set; } = string.Empty;

        /// <summary>
        /// Catalog key of <see cref="Waits"/>. It takes no values.
        /// </summary>
        public string WaitsKey { get; set; } = string.Empty;

        /// <summary>
        /// The lineage it belongs to, or null.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// Items with the same key show as one group: one kind from one lineage. Null for an item without a lineage.
        /// </summary>
        public string? GroupKey { get; set; } = null;

        /// <summary>
        /// Whether the items of its group can be answered together with the same option.
        /// </summary>
        public bool GroupAnswer { get; set; } = false;

        /// <summary>
        /// The question with its context and options, for an escalation.
        /// </summary>
        public Escalation? Escalation { get; set; } = null;

        /// <summary>
        /// Both positions, for a dispute.
        /// </summary>
        public Dispute? Dispute { get; set; } = null;
    }
}
