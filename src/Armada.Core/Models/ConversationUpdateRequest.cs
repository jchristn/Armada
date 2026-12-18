namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// Body of PUT /api/v1/conversations/{id}. Absent fields are left unchanged; CaptainId or CliPermissionPolicy
    /// present with null clears it. HarborId, WorkingDirectory, VesselId and ObjectiveId are left unchanged when null and cleared when empty or
    /// whitespace.
    /// </summary>
    public class ConversationUpdateRequest
    {
        #region Public-Members

        /// <summary>
        /// New title, or null.
        /// </summary>
        public string? Title { get; set; } = null;

        /// <summary>
        /// New captain (cpt_ prefix); null or empty clears it when CaptainIdSpecified is true.
        /// </summary>
        public string? CaptainId { get; set; } = null;

        /// <summary>
        /// Whether the request body contained CaptainId (set by the route; not part of the JSON body).
        /// </summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public bool CaptainIdSpecified { get; set; } = false;

        /// <summary>
        /// New command policy of the captain's own tools (Refuse, ApproveInArmada or Bypass); null clears it when
        /// CliPermissionPolicySpecified is true, so that the conversation inherits one. Bypass requires an admin.
        /// </summary>
        public CliPermissionPolicyEnum? CliPermissionPolicy { get; set; } = null;

        /// <summary>
        /// Whether the request body contained CliPermissionPolicy (set by the route; not part of the JSON body).
        /// </summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public bool CliPermissionPolicySpecified { get; set; } = false;

        /// <summary>
        /// New vessel (vsl_ prefix) the conversation is about. Null leaves it unchanged; an empty string clears it.
        /// </summary>
        public string? VesselId { get; set; } = null;

        /// <summary>
        /// New objective (obj_ prefix) the conversation is focused on. Null leaves it unchanged; an empty string clears it.
        /// </summary>
        public string? ObjectiveId { get; set; } = null;

        /// <summary>
        /// Playbooks for a conversation on a vessel, placed in each turn's prompt beside the vessel's context. Null leaves them
        /// as they are; an empty list clears them.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<SelectedPlaybook>? SelectedPlaybooks { get; set; } = null;

        /// <summary>
        /// Whether the owner and the members of the office may read the conversation, or null to leave it unchanged.
        /// </summary>
        public bool? Shared { get; set; } = null;

        /// <summary>
        /// New pinned flag, or null.
        /// </summary>
        public bool? Pinned { get; set; } = null;

        /// <summary>
        /// New archived flag, or null.
        /// </summary>
        public bool? Archived { get; set; } = null;

        /// <summary>
        /// New Harbor (hbr_ prefix) that runs every turn of the conversation. Null leaves it unchanged; an empty or
        /// whitespace string clears it (turns run where Armada picks, usually the Admiral host).
        /// </summary>
        public string? HarborId { get; set; } = null;

        /// <summary>
        /// New folder the captain runs in, on the machine that runs the turn. A leading ~ expands to that machine's
        /// home directory. Null leaves it unchanged; an empty or whitespace string clears it (turns run in a
        /// temporary scratch folder). Trimmed; maximum 1024 characters.
        /// </summary>
        public string? WorkingDirectory { get; set; } = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public ConversationUpdateRequest()
        {
        }

        #endregion
    }
}
