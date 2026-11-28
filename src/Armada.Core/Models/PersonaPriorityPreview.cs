namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// "Matches now" for a persona's captain priorities (UX1-24): per row, the captains it matches, how many are eligible
    /// and how many are free, from the same eligibility and capacity rules dispatch uses. Read-only. Not thread safe.
    /// </summary>
    public class PersonaPriorityPreview
    {
        #region Public-Members

        /// <summary>
        /// Persona the rows were evaluated for.
        /// </summary>
        public string Persona { get; set; } = "Worker";

        /// <summary>
        /// Whether the persona exists in the caller's scope.
        /// </summary>
        public bool PersonaFound { get; set; } = false;

        /// <summary>
        /// Whether the rows are an unsaved list sent with the request (false: the persona's saved list).
        /// </summary>
        public bool Unsaved { get; set; } = false;

        /// <summary>
        /// Availability policy the evaluation used.
        /// </summary>
        public PersonaPriorityAvailabilityEnum PriorityAvailability { get; set; } = PersonaPriorityAvailabilityEnum.FallThrough;

        /// <summary>
        /// Exhaustion policy the evaluation used.
        /// </summary>
        public PersonaPriorityExhaustionEnum PriorityExhaustion { get; set; } = PersonaPriorityExhaustionEnum.Wait;

        /// <summary>
        /// Whether a captain outside every row may still take the work when no row has a free captain
        /// (FallThrough with UseEligibleCaptain, or an empty list).
        /// </summary>
        public bool GeneralFallback { get; set; } = false;

        /// <summary>
        /// Zero-based index of the first considered row with a free captain, the row dispatch would draw from now, or
        /// null when none has one.
        /// </summary>
        public int? SelectedIndex { get; set; } = null;

        /// <summary>
        /// Captains in the caller's scope that were considered. Minimum 0.
        /// </summary>
        public int CaptainCount
        {
            get => _CaptainCount;
            set => _CaptainCount = Math.Max(0, value);
        }

        /// <summary>
        /// When the evaluation ran (UTC).
        /// </summary>
        public DateTime EvaluatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// One entry per priority row, in list order.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems, Reason = "One entry per persona priority row")]
        public List<PersonaPriorityMatch> Priorities { get; set; } = new List<PersonaPriorityMatch>();

        #endregion

        #region Private-Members

        private int _CaptainCount = 0;

        #endregion
    }
}
