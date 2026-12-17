namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// A dispatch preview without a mission (ML-5.9): who would be picked now, and the runner-up, for a captain target
    /// and an optional employee, so a form can show "will run on: Claude Code, foundation@example.org (62% left)" before it
    /// submits. A preview never writes, reserves or launches. Not thread safe.
    /// </summary>
    public class CaptainTargetPreviewRequest : PagedQuery
    {
        /// <summary>Tenant whose captains are considered. Required for usage evidence; null previews routing only.</summary>
        public string? TenantId { get; set; } = null;

        /// <summary>User whose private captains are also considered, or null for tenant-wide captains only.</summary>
        public string? UserId { get; set; } = null;

        /// <summary>Optional captain target. Null previews employee and general routing.</summary>
        public CaptainTarget? Target { get; set; } = null;

        /// <summary>Routing employee, for example Worker or Judge. Null routes as Worker.</summary>
        public string? Employee
        {
            get => _Employee;
            set => _Employee = String.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        /// <summary>
        /// Duty the work has. Null is the first duty of the employee named. With no employee, the built-in employee of the duty does the work.
        /// </summary>
        public DutyEnum? Duty { get; set; } = null;

        /// <summary>Optional vessel the work would run on, for capacity and envelope rules.</summary>
        public string? VesselId { get; set; } = null;

        /// <summary>Optional fallback capability tier.</summary>
        public CaptainTierEnum? Tier { get; set; } = null;

        private string? _Employee = null;

        /// <summary>
        /// Instantiate.
        /// </summary>
        public CaptainTargetPreviewRequest() : base(25)
        {
        }
    }
}
