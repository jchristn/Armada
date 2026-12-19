namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// Set, replace or clear one envelope of an employee (AG-6.1). The envelope is named by its duty, tier and captain
    /// target; a request with no limit and no capability clears it. With AcceptMeasured the limits are taken from the
    /// measured envelope of the same duty and tier.
    /// </summary>
    public class EmployeeEnvelopeRequest
    {
        /// <summary>
        /// The duty, or null for every duty.
        /// </summary>
        public DutyEnum? Duty { get; set; } = null;

        /// <summary>
        /// The tier of captain, or null for any.
        /// </summary>
        public CaptainTierEnum? Tier { get; set; } = null;

        /// <summary>
        /// A captain target, or null.
        /// </summary>
        public CaptainTarget? CaptainTarget { get; set; } = null;

        /// <summary>
        /// Most files (1 to 1000), or null for no limit.
        /// </summary>
        public int? MaxFiles { get; set; } = null;

        /// <summary>
        /// Most steps (1 to 1000), or null for no limit.
        /// </summary>
        public int? MaxSteps { get; set; } = null;

        /// <summary>
        /// Most context in tokens (1 to 100,000,000), or null for no limit.
        /// </summary>
        public int? MaxContextTokens { get; set; } = null;

        /// <summary>
        /// Capabilities the employee relies on: <c>tools</c>, <c>mcp</c>.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<string>? Capabilities { get; set; } = null;

        /// <summary>
        /// Take the limits from the measured envelope of the same duty and tier instead of from this request.
        /// </summary>
        public bool AcceptMeasured { get; set; } = false;

        /// <summary>
        /// Why, recorded with the envelope.
        /// </summary>
        public string? Reason { get; set; } = null;
    }
}
