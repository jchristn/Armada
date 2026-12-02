namespace Armada.Server
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>Partial persona update. Omitted routing fields preserve stored settings.</summary>
    public class PersonaUpdateRequest
    {
        /// <summary>Optional description.</summary>
        public string? Description { get; set; }
        /// <summary>Optional prompt template name.</summary>
        public string? PromptTemplateName { get; set; }
        /// <summary>Default captain; omitted keeps it, an explicit null clears the legacy default.</summary>
        public string? DefaultCaptainId { get; set; }
        /// <summary>Optional ownership scope, editable by administrators.</summary>
        public ScopeEnum? Scope { get; set; }
        /// <summary>Ordered matching classes; empty clears, null preserves. At most 256 entries.</summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<PersonaCaptainPriority>? CaptainPriorities { get; set; }
        /// <summary>Escalation ladder, lowest rung first (RS-5.6); empty clears, null preserves. At most 256 entries.</summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<PersonaCaptainPriority>? EscalationLadder { get; set; }
        /// <summary>Optional unavailable-class policy.</summary>
        public PersonaPriorityAvailabilityEnum? PriorityAvailability { get; set; }
        /// <summary>Optional exhausted-list policy.</summary>
        public PersonaPriorityExhaustionEnum? PriorityExhaustion { get; set; }
        /// <summary>Optional persona selection strategy (1.6.0); omitted keeps the stored value, an explicit null clears it
        /// back to the server setting.</summary>
        public CaptainSelectionStrategyEnum? SelectionStrategy { get; set; }
        /// <summary>Set by the transport when the body carried SelectionStrategy (including an explicit null). Never read
        /// from the body.</summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public bool SelectionStrategyPresent { get; set; }
        /// <summary>First-response timeout for this persona's stages in milliseconds (R17-4.1, 1000 to 1800000); omitted keeps
        /// it, an explicit null clears it so the stage inherits from the captain, endpoint or server.</summary>
        public int? FirstResponseTimeoutMs { get; set; }
        /// <summary>Set by the transport when the body carried FirstResponseTimeoutMs. Never read from the body.</summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public bool FirstResponseTimeoutMsPresent { get; set; }
        /// <summary>Run-time budget for this persona's stages in minutes (R17-4.1, 1 to 1440); omitted keeps it, an explicit
        /// null clears it.</summary>
        public int? StageBudgetMinutes { get; set; }
        /// <summary>Set by the transport when the body carried StageBudgetMinutes. Never read from the body.</summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public bool StageBudgetMinutesPresent { get; set; }
        /// <summary>Overrun action for this persona's stages (R17-4.1); omitted keeps it, an explicit null clears it.</summary>
        public StageOverrunActionEnum? OverrunAction { get; set; }
        /// <summary>Set by the transport when the body carried OverrunAction. Never read from the body.</summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public bool OverrunActionPresent { get; set; }
    }
}
