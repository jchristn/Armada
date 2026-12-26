namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// Query parameters for paginated enumeration of entities.
    /// Supports paging, date filtering, ordering, and entity-specific filters. Page with MaxResults, then Skip or
    /// ContinuationToken (docs/ENUMERATION.md).
    /// </summary>
    public class EnumerationQuery : PagedQuery
    {
        #region Public-Members

        /// <summary>
        /// Sort order. Default is CreatedDescending (newest first).
        /// </summary>
        public EnumerationOrderEnum Order { get; set; } = EnumerationOrderEnum.CreatedDescending;

        /// <summary>
        /// Filter to entities created after this timestamp (exclusive).
        /// </summary>
        public DateTime? CreatedAfter { get; set; }

        /// <summary>
        /// Filter to entities created before this timestamp (exclusive).
        /// </summary>
        public DateTime? CreatedBefore { get; set; }

        /// <summary>
        /// Text that an entry must contain, in either case, in one of the texts its list shows: the title, branch or ID of a
        /// mission; the title or ID of a voyage; the branch, worktree path or ID of a dock; the branch, target branch or ID of a
        /// merge queue entry; the message, event type, entity type or entity ID of an event; the key, summary, content, topic or tags of a memory. Other lists do not read it.
        /// </summary>
        public string? Search { get; set; }

        /// <summary>
        /// Filter to entities last updated at or after this timestamp. Applied by mission summary enumeration (the
        /// history timeline reads a time range's missions with it); other enumerations ignore it.
        /// </summary>
        public DateTime? UpdatedAfter { get; set; }

        /// <summary>
        /// Filter to entities last updated at or before this timestamp. Applied by mission summary enumeration; other
        /// enumerations ignore it.
        /// </summary>
        public DateTime? UpdatedBefore { get; set; }

        /// <summary>
        /// Filter by status (entity-specific: MissionStatusEnum, VoyageStatusEnum, CaptainStateEnum, MergeStatusEnum).
        /// </summary>
        public string? Status { get; set; }

        /// <summary>
        /// Filter by fleet identifier.
        /// </summary>
        public string? FleetId { get; set; }

        /// <summary>
        /// Filter by vessel identifier.
        /// </summary>
        public string? VesselId { get; set; }

        /// <summary>
        /// Filter by captain identifier.
        /// </summary>
        public string? CaptainId { get; set; }

        /// <summary>
        /// Filter by the employee that does the work, an employee id or a name (missions only).
        /// </summary>
        public string? Employee { get; set; }

        /// <summary>
        /// Filter by voyage identifier.
        /// </summary>
        public string? VoyageId { get; set; }

        /// <summary>
        /// Filter by mission identifier.
        /// </summary>
        public string? MissionId { get; set; }

        /// <summary>
        /// Filter by event type (events only).
        /// </summary>
        public string? EventType { get; set; }

        /// <summary>
        /// Filter by parent mission (missions only): the direct children of this logical mission.
        /// </summary>
        public string? ParentMissionId { get; set; }

        /// <summary>
        /// Return only top-level logical missions (missions only): no parent and not a later pipeline stage.
        /// </summary>
        public bool? RootsOnly { get; set; }

        /// <summary>
        /// Return only Pending missions currently waiting on this gate (missions only), from recorded wait intervals.
        /// </summary>
        public MissionWaitGateEnum? WaitingGate { get; set; }

        /// <summary>
        /// Return only captains with exactly this many mission slots (captains only), for example 1 for serial captains.
        /// </summary>
        public int? MaxConcurrency { get; set; }

        /// <summary>
        /// Return only captains bound to this runtime login (captains only). Null or empty applies no login filter.
        /// </summary>
        public string? LoginId { get; set; }

        /// <summary>
        /// Return only what belongs to this lineage (artifacts, agent tasks, wakes, memories, messages, consults, findings, disputes, escalations and guard trips). Null or empty applies no lineage filter.
        /// </summary>
        public string? LineageId { get; set; }

        /// <summary>
        /// Return only what belongs to this conversation: for artifacts, those its turns stored or were given (artifacts and CLI permission requests). Null or empty applies no filter.
        /// </summary>
        public string? ConversationId { get; set; }

        /// <summary>
        /// Server-set filter: ids to leave out, applied before counting. Never read from a request.
        /// </summary>
        [JsonIgnore]
        internal IReadOnlyCollection<string>? ExcludeIds { get; set; } = null;

        /// <summary>
        /// Server-set merge entry filter: leave out entries whose mission is Complete. Applied in the data source before
        /// counting. Never read from a request.
        /// </summary>
        [JsonIgnore]
        internal bool ExcludeCompleteMissions { get; set; } = false;

        /// <summary>
        /// Server-set mission filter: leave out missions with this failure kind (missions without a failure kind are
        /// kept). Applied in the data source before counting. Never read from a request body or querystring.
        /// </summary>
        [JsonIgnore]
        public MissionFailureKindEnum? ExcludeFailureKind { get; set; }

        /// <summary>
        /// Owner-user filter for privileged callers. Ignored for a regular user (always scoped to self). A
        /// tenant admin may set this to view a specific user's records within their tenant; a global admin may
        /// combine it with <see cref="TenantId"/>. Empty means "all users in scope".
        /// </summary>
        public string? UserId { get; set; }

        /// <summary>
        /// Owner-tenant filter for a global admin. Ignored for tenant admins and regular users (locked to their
        /// own tenant). Empty means "all tenants" for a global admin.
        /// </summary>
        public string? TenantId { get; set; }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate with defaults.
        /// </summary>
        public EnumerationQuery()
        {
        }

        /// <summary>
        /// Instantiate for a list with its own page size.
        /// </summary>
        /// <param name="defaultPageSize">Page size when the caller names none.</param>
        /// <param name="maxPageSize">Largest page, at most 1000.</param>
        public EnumerationQuery(int defaultPageSize, int maxPageSize = CollectionLimits.MaxPageSize) : base(defaultPageSize, maxPageSize)
        {
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Apply querystring overrides. Any non-null/non-empty querystring value replaces the body value.
        /// </summary>
        /// <param name="queryGetter">Function that retrieves a querystring value by key.</param>
        public void ApplyQuerystringOverrides(Func<string, string?> queryGetter)
        {
            string? val;

            ApplyPagingQuerystring(queryGetter);

            val = queryGetter("order");
            if (!String.IsNullOrEmpty(val) && Enum.TryParse<EnumerationOrderEnum>(val, true, out EnumerationOrderEnum ord)) Order = ord;

            val = queryGetter("search");
            if (!String.IsNullOrWhiteSpace(val)) Search = val;

            val = queryGetter("createdAfter");
            if (!String.IsNullOrEmpty(val) && DateTime.TryParse(val, out DateTime ca)) CreatedAfter = ca;

            val = queryGetter("createdBefore");
            if (!String.IsNullOrEmpty(val) && DateTime.TryParse(val, out DateTime cb)) CreatedBefore = cb;

            val = queryGetter("status");
            if (!String.IsNullOrEmpty(val)) Status = val;

            val = queryGetter("userId");
            if (!String.IsNullOrEmpty(val)) UserId = val;

            val = queryGetter("tenantId");
            if (!String.IsNullOrEmpty(val)) TenantId = val;

            val = queryGetter("fleetId");
            if (!String.IsNullOrEmpty(val)) FleetId = val;

            val = queryGetter("vesselId");
            if (!String.IsNullOrEmpty(val)) VesselId = val;

            val = queryGetter("captainId");
            if (!String.IsNullOrEmpty(val)) CaptainId = val;

            val = queryGetter("employee");
            if (!String.IsNullOrEmpty(val)) Employee = val;

            val = queryGetter("voyageId");
            if (!String.IsNullOrEmpty(val)) VoyageId = val;

            val = queryGetter("missionId");
            if (!String.IsNullOrEmpty(val)) MissionId = val;

            val = queryGetter("type");
            if (!String.IsNullOrEmpty(val)) EventType = val;

            val = queryGetter("parentMissionId");
            if (!String.IsNullOrEmpty(val)) ParentMissionId = val;

            val = queryGetter("rootsOnly");
            if (!String.IsNullOrEmpty(val) && bool.TryParse(val, out bool ro)) RootsOnly = ro;

            val = queryGetter("maxConcurrency");
            if (!String.IsNullOrEmpty(val) && int.TryParse(val, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int mc)) MaxConcurrency = mc;

            val = queryGetter("loginId");
            if (!String.IsNullOrEmpty(val)) LoginId = val;

            val = queryGetter("lineageId");
            if (!String.IsNullOrEmpty(val)) LineageId = val;

            val = queryGetter("conversationId");
            if (!String.IsNullOrEmpty(val)) ConversationId = val;

            val = queryGetter("waitingGate");
            if (!String.IsNullOrEmpty(val) && Enum.TryParse(val, true, out MissionWaitGateEnum gate) && Enum.IsDefined(typeof(MissionWaitGateEnum), gate)) WaitingGate = gate;
        }

        #endregion
    }
}
