namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// A batch of related missions tracked together.
    /// </summary>
    public class Voyage
    {
        #region Public-Members

        /// <summary>Per-run tool permission and mission review approval choices.</summary>
        public Armada.Core.Models.RunApprovalOptions? ApprovalOptions { get; set; } = null;

        /// <summary>
        /// Unique identifier.
        /// </summary>
        public string Id
        {
            get => _Id;
            set
            {
                if (String.IsNullOrEmpty(value)) throw new ArgumentNullException(nameof(Id));
                _Id = value;
            }
        }

        /// <summary>
        /// Tenant identifier.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Owning user identifier.
        /// </summary>
        public string? UserId { get; set; } = null;

        /// <summary>
        /// Voyage title.
        /// </summary>
        public string Title
        {
            get => _Title;
            set
            {
                if (String.IsNullOrEmpty(value)) throw new ArgumentNullException(nameof(Title));
                _Title = value;
            }
        }

        /// <summary>
        /// Voyage description.
        /// </summary>
        public string? Description { get; set; } = null;

        /// <summary>
        /// Current voyage status.
        /// </summary>
        public VoyageStatusEnum Status { get; set; } = VoyageStatusEnum.Open;

        /// <summary>
        /// Creation timestamp in UTC.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Timestamp when voyage completed in UTC.
        /// </summary>
        public DateTime? CompletedUtc { get; set; } = null;

        /// <summary>
        /// Last update timestamp in UTC.
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Per-voyage override for AutoMergePullRequests. Null = use global setting.
        /// </summary>
        public bool? AutoMergePullRequests { get; set; } = null;

        /// <summary>
        /// Per-voyage override for landing mode. Null = use vessel or global setting.
        /// </summary>
        public LandingModeEnum? LandingMode { get; set; } = null;

        /// <summary>
        /// Conversation the voyage was dispatched from, or null. A planning session carried over by the upgrade keeps its id as its conversation's.
        /// </summary>
        public string? SourceConversationId { get; set; } = null;

        /// <summary>
        /// Message of that conversation the dispatch came from, or null.
        /// </summary>
        public string? SourceMessageId { get; set; } = null;

        /// <summary>
        /// Ordered list of playbooks selected for this voyage. At most <see cref="CollectionLimits.MaxConfigItems"/>;
        /// dispatch rejects more.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<SelectedPlaybook> SelectedPlaybooks { get; set; } = new List<SelectedPlaybook>();

        /// <summary>
        /// Per-employee captain assignments selected at dispatch, stored as relational rows (voyage_captain_assignments,
        /// migration 149). They decide the captains of every mission of an employee in this voyage, including fan-out
        /// missions created later. An empty list means no per-voyage assignment. At most
        /// <see cref="CollectionLimits.MaxConfigItems"/> entries.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<CaptainAssignmentOverride> CaptainAssignments
        {
            get => _CaptainAssignments;
            set => _CaptainAssignments = value ?? new List<CaptainAssignmentOverride>();
        }

        /// <summary>
        /// True for evaluation work (fixture battery runs and other model evaluations). Set at dispatch; every mission of
        /// the voyage inherits it, so their stage outcomes are tagged IsEvaluation.
        /// </summary>
        public bool IsEvaluation { get; set; } = false;

        /// <summary>
        /// Lineage the voyage belongs to (lin_ prefix), or null for one created before 2.0.0. The server sets it when the voyage is
        /// created and nothing changes it afterward.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// Hand-offs between what started the lineage and this voyage. 0 when a person asked for it.
        /// </summary>
        public int Hop { get; set; } = 0;

        /// <summary>
        /// Runs of employees between what started the lineage and this voyage. 0 when a person asked for it.
        /// </summary>
        public int LineageDepth { get; set; } = 0;

        /// <summary>
        /// Employee whose run asked for this voyage (emp_ prefix), or null when a person or Armada itself did. Set by the server.
        /// </summary>
        public string? RequestedByEmployeeId { get; set; } = null;

        /// <summary>
        /// Set of the only captains that may take the missions it was dispatched with, or null for no limit. Set by the server.
        /// </summary>
        public string? AllowedCaptainSetId { get; set; } = null;

        /// <summary>
        /// True when the missions it was dispatched with do not land by themselves. Each mission records its own release.
        /// </summary>
        public bool LandingHeld { get; set; } = false;

        /// <summary>
        /// The Judge strength rule its pipeline set when the voyage was created (RS-8.7), or null for none (the rule is
        /// off, as for every voyage created before 1.5.0). Copied once; a later pipeline edit does not change it.
        /// </summary>
        public Armada.Core.Enums.JudgeStrengthPolicyEnum? JudgeStrength { get; set; } = null;

        /// <summary>
        /// The slice cap its pipeline set when the voyage was created (R17-5.2): null uses the size probe's
        /// recommendation, 0 is unlimited. Copied once; a later pipeline edit does not change it.
        /// </summary>
        public int? MaxArchitectSlices { get; set; } = null;

        /// <summary>
        /// The parallel slice limit its pipeline set when the voyage was created (R17-5.14): null uses the server's
        /// MaxParallelSlices, 0 is no slice limit. Copied once.
        /// </summary>
        public int? MaxParallelSlices { get; set; } = null;

        /// <summary>
        /// The pipeline the voyage ran (AG-6.6), or null for a voyage without one or created before 2.0.0. Set by the server.
        /// </summary>
        public string? PipelineId { get; set; } = null;

        /// <summary>
        /// The voyage's current black box entry (bbx_ prefix), or null when it has none.
        /// </summary>
        public string? LastBlackBoxEntryId { get; set; } = null;

        /// <summary>
        /// Overlap warnings found when this voyage's missions was dispatched (black box prevention, at most 50), or null. Returned by
        /// the dispatch responses only; never stored.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [CollectionBound(Armada.Core.BlackBox.BlackBoxInsightLimits.MaxOverlapWarnings, Reason = "Dispatch keeps the strongest 50")]
        public List<MissionOverlapWarning>? OverlapWarnings { get; set; } = null;

        /// <summary>
        /// Brief lint findings found when this voyage's missions was dispatched (at most 50), or null. Returned by the dispatch
        /// responses only; never stored. Lint never blocks a dispatch.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [CollectionBound(Armada.Core.BlackBox.BlackBoxInsightLimits.MaxLintFindings, Reason = "Lint stops at 50")]
        public List<BriefLintFinding>? BriefLintWarnings { get; set; } = null;

        /// <summary>
        /// Missions the dispatch sent to another employee, or warns about, because of what their text asks for (at most 50), or null. Returned by the dispatch responses only; never stored.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [CollectionBound(Armada.Core.Models.RoutingAdvice.MaxAdvice, Reason = "The first 50 missions; the event of each mission has the rest")]
        public List<RoutingAdvice>? RoutingAdvice { get; set; } = null;

        /// <summary>
        /// Who does each mission, the first 100, or null. Returned by the dispatch responses only; never stored.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [CollectionBound(DispatchAssignment.MaxAssignments, Reason = "enumerate lists every mission of the voyage")]
        public List<DispatchAssignment>? Assigned { get; set; } = null;

        #endregion

        #region Private-Members

        private string _Id = Constants.IdGenerator.GenerateKSortable(Constants.VoyageIdPrefix, 24);
        private string _Title = "New Voyage";
        private List<CaptainAssignmentOverride> _CaptainAssignments = new List<CaptainAssignmentOverride>();

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public Voyage()
        {
        }

        /// <summary>
        /// Instantiate with title.
        /// </summary>
        /// <param name="title">Voyage title.</param>
        /// <param name="description">Voyage description.</param>
        public Voyage(string title, string? description = null)
        {
            Title = title;
            Description = description;
        }

        #endregion
    }
}
