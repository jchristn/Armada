namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using System.Text.Json.Serialization;
    using Armada.Core.Services;

    /// <summary>
    /// What opens a propagation (AG-8.16). The Propagate stage of the Release pipeline, the open_dependent_updates tool and the REST route all fill one.
    /// </summary>
    public class PropagationOpening
    {
        /// <summary>
        /// Tenant.
        /// </summary>
        public string TenantId { get; set; } = "";

        /// <summary>
        /// The shipped release. One release has one propagation, however often it is asked for.
        /// </summary>
        public string ReleaseId { get; set; } = "";

        /// <summary>
        /// The packages that were published, by name. Empty for every package the vessel publishes.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxLinkedIds, Reason = "PropagationService refuses more")]
        public List<string> Packages { get; set; } = new List<string>();

        /// <summary>
        /// Where the run that released stands, or null to take it from the missions of the release. No caller outside the server sets it.
        /// </summary>
        [JsonIgnore]
        public LineagePosition? Cause { get; set; } = null;

        /// <summary>
        /// The employee that released, or null.
        /// </summary>
        [JsonIgnore]
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// The person the release ran for, or null.
        /// </summary>
        [JsonIgnore]
        public string? UserId { get; set; } = null;
    }
}
