namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json.Serialization;
    using Armada.Core.Services;

    /// <summary>
    /// An ordered sequence of employee stages that a dispatch goes through.
    /// Pipelines define the workflow for processing missions (e.g. Architect then Worker then Judge).
    /// </summary>
    public class Pipeline
    {
        #region Public-Members

        /// <summary>Lowest MaxArchitectSlices (0 is unlimited).</summary>
        public const int MinMaxArchitectSlices = 0;

        /// <summary>Highest MaxArchitectSlices.</summary>
        public const int MaxMaxArchitectSlices = 50;

        /// <summary>Lowest MaxParallelSlices (0 is no slice limit).</summary>
        public const int MinMaxParallelSlices = 0;

        /// <summary>Highest MaxParallelSlices.</summary>
        public const int MaxMaxParallelSlices = 20;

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
        /// Owning user identifier (null for tenant-wide objects).
        /// </summary>
        public string? UserId { get; set; } = null;

        /// <summary>
        /// Ownership scope: tenant-wide objects are visible to everyone in the tenant but editable only by
        /// tenant/global admins; user-specific objects are owned by <see cref="UserId"/>. Defaults tenant-wide.
        /// </summary>
        public Armada.Core.Enums.ScopeEnum Scope { get; set; } = Armada.Core.Enums.ScopeEnum.TenantWide;

        /// <summary>
        /// Pipeline name (e.g. "WorkerOnly", "FullPipeline", "Reviewed").
        /// </summary>
        public string Name
        {
            get => _Name;
            set
            {
                if (String.IsNullOrEmpty(value)) throw new ArgumentNullException(nameof(Name));
                _Name = value;
            }
        }

        /// <summary>
        /// Human-readable description of the pipeline workflow.
        /// </summary>
        public string? Description { get; set; } = null;

        /// <summary>
        /// Ordered list of pipeline stages.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<PipelineStage> Stages
        {
            get => _Stages;
            set => _Stages = value ?? new List<PipelineStage>();
        }

        /// <summary>
        /// Whether this is a built-in system pipeline. Built-in pipelines cannot be deleted.
        /// </summary>
        public bool IsBuiltIn { get; set; } = false;

        /// <summary>
        /// Whether the pipeline is active.
        /// </summary>
        public bool Active { get; set; } = true;

        /// <summary>
        /// Judge strength rule for the voyages this pipeline creates (RS-8.7): a Judge must be at least as strong as the
        /// stages it reviews. Null means Off, which is what pipelines stored before 1.5.0 read as; a pipeline created
        /// through the REST, MCP or WebSocket API without a value gets Wait.
        /// </summary>
        public Armada.Core.Enums.JudgeStrengthPolicyEnum? JudgeStrength { get; set; } = null;

        /// <summary>
        /// Most slices an Architect in this pipeline may plan (R17-5.2). Null (the default) uses the size probe's
        /// recommendation for the request's size class; 0 is unlimited, the 1.6.0 behavior. Range 0 to 50.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is outside the range.</exception>
        [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
        public int? MaxArchitectSlices
        {
            get => _MaxArchitectSlices;
            set => _MaxArchitectSlices = CheckMaxArchitectSlices(value, nameof(MaxArchitectSlices));
        }

        /// <summary>
        /// Most slices of one Architect's plan that run at once (R17-5.14). Null (the default) uses the server's
        /// MaxParallelSlices; 0 is no slice limit (the voyage and captain limits still apply). Range 0 to 20. Slices run
        /// together only when they are disjoint; see docs/PIPELINES.md.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is outside the range.</exception>
        [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
        public int? MaxParallelSlices
        {
            get => _MaxParallelSlices;
            set => _MaxParallelSlices = CheckMaxParallelSlices(value, nameof(MaxParallelSlices));
        }

        /// <summary>
        /// True for a stage list composed for one voyage (AG-6.6). It is not in the catalog and runs one voyage; a person saves it
        /// into the catalog by updating it, which clears the flag.
        /// </summary>
        public bool IsComposed { get; set; } = false;

        /// <summary>
        /// Employee whose run composed it, or null when a person did. Set by the server.
        /// </summary>
        public string? ComposedByEmployeeId { get; set; } = null;

        /// <summary>
        /// The voyage a composed pipeline ran, or null until it is dispatched. Set by the server.
        /// </summary>
        public string? ComposedForVoyageId { get; set; } = null;

        /// <summary>
        /// Creation timestamp in UTC.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Last update timestamp in UTC.
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;

        #endregion

        #region Private-Members

        private int? _MaxArchitectSlices = null;
        private int? _MaxParallelSlices = null;
        private string _Id = Constants.IdGenerator.GenerateKSortable("ppl_", 24);
        private string _Name = "WorkerOnly";
        private List<PipelineStage> _Stages = new List<PipelineStage>();

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public Pipeline()
        {
        }

        /// <summary>
        /// Instantiate with name.
        /// </summary>
        /// <param name="name">Pipeline name.</param>
        public Pipeline(string name)
        {
            Name = name;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Check a MaxArchitectSlices value (R17-5.2): null, or 0 to 50.
        /// </summary>
        /// <param name="value">Value.</param>
        /// <param name="name">Parameter name for the exception.</param>
        /// <returns>The value.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is outside the range.</exception>
        public static int? CheckMaxArchitectSlices(int? value, string name)
        {
            if (value.HasValue && (value.Value < MinMaxArchitectSlices || value.Value > MaxMaxArchitectSlices))
                throw new ArgumentOutOfRangeException(name, "Must be null or in range [" + MinMaxArchitectSlices + ", " + MaxMaxArchitectSlices + "].");
            return value;
        }

        /// <summary>
        /// Check a MaxParallelSlices value (R17-5.14): null, or 0 to 20.
        /// </summary>
        /// <param name="value">Value.</param>
        /// <param name="name">Parameter name for the exception.</param>
        /// <returns>The value.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is outside the range.</exception>
        public static int? CheckMaxParallelSlices(int? value, string name)
        {
            if (value.HasValue && (value.Value < MinMaxParallelSlices || value.Value > MaxMaxParallelSlices))
                throw new ArgumentOutOfRangeException(name, "Must be null or in range [" + MinMaxParallelSlices + ", " + MaxMaxParallelSlices + "].");
            return value;
        }

        #endregion
    }
}
