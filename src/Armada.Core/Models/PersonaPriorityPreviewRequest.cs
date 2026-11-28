namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// Ask how many captains each persona captain priority matches right now and how many of them could take work
    /// (UX1-24). Names a saved persona, or sends an unsaved list of priority matchers to check while editing; a preview
    /// never writes, reserves or launches. Not thread safe.
    /// </summary>
    public class PersonaPriorityPreviewRequest
    {
        #region Public-Members

        /// <summary>
        /// Tenant whose captains are counted. Taken from the caller; only a global administrator may name another tenant.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// User whose private captains also count, or null for every captain in the tenant. Always set by the server from
        /// the caller (null for a tenant or global administrator).
        /// </summary>
        public string? UserId { get; set; } = null;

        /// <summary>
        /// Persona name, for example Worker or Judge. Null is Worker. Its saved priorities, availability and exhaustion
        /// policies apply unless the fields below replace them; a persona that does not exist yet previews with the
        /// sent fields only.
        /// </summary>
        public string? Persona
        {
            get => _Persona;
            set => _Persona = String.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        /// <summary>
        /// Unsaved priority matchers to preview in place of the persona's saved list, or null to preview the saved list.
        /// An empty list previews legacy routing (no priorities). At most <see cref="CollectionLimits.MaxConfigItems"/>.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<PersonaCaptainPriority>? CaptainPriorities { get; set; } = null;

        /// <summary>
        /// Availability policy to preview, or null for the persona's saved policy (FallThrough for a new persona).
        /// </summary>
        public PersonaPriorityAvailabilityEnum? PriorityAvailability { get; set; } = null;

        /// <summary>
        /// Exhaustion policy to preview, or null for the persona's saved policy (Wait for a new persona).
        /// </summary>
        public PersonaPriorityExhaustionEnum? PriorityExhaustion { get; set; } = null;

        /// <summary>
        /// Optional vessel the work would run on, for capacity and envelope rules.
        /// </summary>
        public string? VesselId { get; set; } = null;

        /// <summary>
        /// Optional fallback capability tier the work would ask for.
        /// </summary>
        public CaptainTierEnum? Tier { get; set; } = null;

        #endregion

        #region Private-Members

        private string? _Persona = null;

        #endregion
    }
}
