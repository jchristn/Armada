namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// The fit of one slice (AG-6.3): who does it, on what, its estimate against its effective limit, and the result.
    /// </summary>
    public class SliceFit
    {

        /// <summary>
        /// Most captains a slice lists.
        /// </summary>
        public const int MaxCandidates = 25;

        /// <summary>
        /// The slice, counted from 1.
        /// </summary>
        public int Slice { get; set; } = 0;

        /// <summary>
        /// Its title.
        /// </summary>
        public string? Title { get; set; } = null;

        /// <summary>
        /// Its duty.
        /// </summary>
        public DutyEnum Duty { get; set; } = DutyEnum.Build;

        /// <summary>
        /// The employee that does it, or null when none is known yet.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Its name.
        /// </summary>
        public string? EmployeeName { get; set; } = null;

        /// <summary>
        /// Whether the plan or whoever set the slice named the employee, rather than the stage giving it one. Not part of
        /// the JSON.
        /// </summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public bool EmployeeNamed { get; set; } = false;

        /// <summary>
        /// Whether Armada gave the slice to this employee instead of the one its stage would get: another that stood for the
        /// work does it on a cheaper tier. Not part of the JSON.
        /// </summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public bool EmployeeFromEnvelope { get; set; } = false;

        /// <summary>
        /// Who chose the employee and captain.
        /// </summary>
        public SliceChoiceSourceEnum ChosenBy { get; set; } = SliceChoiceSourceEnum.Default;

        /// <summary>
        /// The captain target, or null.
        /// </summary>
        public CaptainTarget? CaptainTarget { get; set; } = null;

        /// <summary>
        /// The tier, or null.
        /// </summary>
        public CaptainTierEnum? Tier { get; set; } = null;

        /// <summary>
        /// Whether nobody named a tier or a captain and Armada chose the tier: the lowest one whose envelope fits.
        /// </summary>
        public bool TierFromEnvelope { get; set; } = false;

        /// <summary>
        /// The estimate, or null.
        /// </summary>
        public SliceEstimate? Estimate { get; set; } = null;

        /// <summary>
        /// The verifying employee, or null.
        /// </summary>
        public string? Verifier { get; set; } = null;

        /// <summary>
        /// The effective limit.
        /// </summary>
        public SliceLimit Limit { get; set; } = new SliceLimit();

        /// <summary>
        /// The result.
        /// </summary>
        public SliceFitResultEnum Result { get; set; } = SliceFitResultEnum.Unknown;

        /// <summary>
        /// Why, one line per reason, in plain words.
        /// </summary>
        [CollectionBound(16, Reason = "SliceFitChecker writes at most one per measure, or the first five captains it ruled out")]
        public List<string> Reasons { get; set; } = new List<string>();

        /// <summary>
        /// Captains that could take the slice (cpt_ prefix).
        /// </summary>
        [CollectionBound(MaxCandidates, Reason = "The first MaxCandidates; CandidateCaptainCount carries the full count")]
        public List<string> CandidateCaptainIds { get; set; } = new List<string>();

        /// <summary>
        /// How many captains can take the slice.
        /// </summary>
        public int CandidateCaptainCount { get; set; } = 0;
    }
}
