namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// Everything one voyage creation needs, from any surface (REST, MCP, WebSocket, planning, fleet actions, battery
    /// runs). <see cref="VoyageCreationService"/> is the only consumer.
    /// </summary>
    public class VoyageCreationRequest
    {
        /// <summary>
        /// Voyage title. Required.
        /// </summary>
        public string Title { get; set; } = String.Empty;

        /// <summary>
        /// Voyage description (the overall objective Architect slices hand to every Worker).
        /// </summary>
        public string? Description { get; set; } = null;

        /// <summary>
        /// Target vessel. Required, unless <see cref="AllowBareVoyage"/> is set.
        /// </summary>
        public string? VesselId { get; set; } = null;

        /// <summary>
        /// Missions to dispatch. Empty creates a bare voyage when <see cref="AllowBareVoyage"/> is set.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxRequestItems)]
        public List<MissionDescription> Missions { get; set; } = new List<MissionDescription>();

        /// <summary>
        /// Pipeline id (a name is accepted too). Null for the vessel or fleet default.
        /// </summary>
        public string? PipelineId { get; set; } = null;

        /// <summary>
        /// Pipeline name, used when <see cref="PipelineId"/> is not set.
        /// </summary>
        public string? PipelineName { get; set; } = null;

        /// <summary>
        /// Whether nobody named the pipeline above: Armada chose it. A request never carries it.
        /// </summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public bool PipelineIsDefault { get; set; } = false;

        /// <summary>
        /// Whether a mission that asks for a duty and names no employee keeps the review of the vessel's or fleet's default pipeline
        /// (<see cref="DutyDefinition.KeepsDefaultReview"/>). Build work then runs the whole default pipeline, and other work runs as one
        /// stage followed by the pipeline's review stages. Set by fleet actions. Everywhere else a duty is an explicit choice that skips the
        /// default pipeline.
        /// </summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public bool KeepDefaultReview { get; set; } = false;

        /// <summary>
        /// Whether the routing check leaves these missions alone, as it does for the updates of a propagation. A request never carries it.
        /// </summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public bool SkipRoutingCheck { get; set; } = false;

        /// <summary>
        /// Playbooks applied to every mission.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<SelectedPlaybook> SelectedPlaybooks { get; set; } = new List<SelectedPlaybook>();

        /// <summary>
        /// Per-employee captain overrides, stored on the voyage before any mission is assigned.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<CaptainAssignmentOverride> CaptainOverrides { get; set; } = new List<CaptainAssignmentOverride>();

        /// <summary>
        /// Landing mode, or null for the vessel default.
        /// </summary>
        public LandingModeEnum? LandingMode { get; set; } = null;

        /// <summary>
        /// Run approval options, or null.
        /// </summary>
        public RunApprovalOptions? ApprovalOptions { get; set; } = null;

        /// <summary>
        /// Whether the voyage is evaluation work.
        /// </summary>
        public bool IsEvaluation { get; set; } = false;

        /// <summary>
        /// Objective to link the voyage to, or null.
        /// </summary>
        public string? ObjectiveId { get; set; } = null;

        /// <summary>
        /// Conversation the voyage was dispatched from, or null.
        /// </summary>
        public string? SourceConversationId { get; set; } = null;

        /// <summary>
        /// Message of that conversation the voyage came from, or null.
        /// </summary>
        public string? SourceMessageId { get; set; } = null;

        /// <summary>
        /// Whether the voyage is created bare, with its missions added later (the Draft of a request). Without it a request
        /// with no vessel or no missions is refused; with it a request that has missions is.
        /// </summary>
        public bool AllowBareVoyage { get; set; } = false;

        /// <summary>
        /// Where its missions stand, or null to open a lineage for them. Armada's own dispatches set it, such as the updates of a
        /// propagation (AG-8.16); a request never carries it.
        /// </summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public LineagePosition? Lineage { get; set; } = null;
    }
}
