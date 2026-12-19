namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// The largest task an employee does reliably (AG-6.1), for one duty and one tier of captain, or for one captain
    /// target. A person or the employee's manager sets it. Beside it the Admiral shows a measured envelope, which is
    /// advice until someone accepts it.
    /// </summary>
    public class EmployeeEnvelope
    {

        /// <summary>
        /// Most envelopes one employee may have.
        /// </summary>
        public const int MaxPerEmployee = 256;

        /// <summary>
        /// Tenant.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Employee (emp_ prefix).
        /// </summary>
        public string EmployeeId { get; set; } = "";

        /// <summary>
        /// The duty the envelope is for, or null for every duty of the employee.
        /// </summary>
        public DutyEnum? Duty { get; set; } = null;

        /// <summary>
        /// The tier of captain the envelope is for, or null for any tier.
        /// </summary>
        public CaptainTierEnum? Tier { get; set; } = null;

        /// <summary>
        /// A specific captain target the envelope is for (a captain, a login or a runtime, with an optional model), or
        /// null. A target is more specific than a tier.
        /// </summary>
        public CaptainTarget? CaptainTarget { get; set; } = null;

        /// <summary>
        /// Most files one task changes, or null for no limit.
        /// </summary>
        public int? MaxFiles { get; set; } = null;

        /// <summary>
        /// Most steps one task takes, or null for no limit.
        /// </summary>
        public int? MaxSteps { get; set; } = null;

        /// <summary>
        /// Most context, in tokens, one task may need, or null for no limit.
        /// </summary>
        public int? MaxContextTokens { get; set; } = null;

        /// <summary>
        /// Capabilities the employee relies on, which a captain's model profile must record: <c>tools</c> and <c>mcp</c>.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<string> Capabilities
        {
            get => _Capabilities;
            set => _Capabilities = value ?? new List<string>();
        }

        /// <summary>
        /// Whether a person or manager wrote it, or accepted the measured envelope.
        /// </summary>
        public EnvelopeSourceEnum Source { get; set; } = EnvelopeSourceEnum.Configured;

        /// <summary>
        /// Why it was set, or null.
        /// </summary>
        public string? Reason { get; set; } = null;

        /// <summary>
        /// The person who set it, or null.
        /// </summary>
        public string? SetByUserId { get; set; } = null;

        /// <summary>
        /// The manager that set it, or null.
        /// </summary>
        public string? SetByEmployeeId { get; set; } = null;

        /// <summary>
        /// When it was first set.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When it last changed.
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;

        private List<string> _Capabilities = new List<string>();
    }
}
