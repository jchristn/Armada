namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// A dispatch preview without a mission (ML-5.9): who would be picked now, and the runner-up, for a captain target
    /// and an optional persona, so a form can show "will run on: Claude Code, foundation@example.org (62% left)" before it
    /// submits. A preview never writes, reserves or launches. Not thread safe.
    /// </summary>
    public class CaptainTargetPreviewRequest
    {
        /// <summary>Tenant whose captains are considered. Required for usage evidence; null previews routing only.</summary>
        public string? TenantId { get; set; } = null;

        /// <summary>User whose private captains are also considered, or null for tenant-wide captains only.</summary>
        public string? UserId { get; set; } = null;

        /// <summary>Optional captain target. Null previews persona and general routing.</summary>
        public CaptainTarget? Target { get; set; } = null;

        /// <summary>Routing persona, for example Worker or Judge. Null routes as Worker.</summary>
        public string? Persona
        {
            get => _Persona;
            set => _Persona = String.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        /// <summary>Optional vessel the work would run on, for capacity and envelope rules.</summary>
        public string? VesselId { get; set; } = null;

        /// <summary>Optional fallback capability tier.</summary>
        public CaptainTierEnum? Tier { get; set; } = null;

        /// <summary>Comparison rows per page, 1 to 1000. Default 25.</summary>
        public int PageSize
        {
            get => _PageSize;
            set => _PageSize = Math.Clamp(value, 1, 1000);
        }

        private string? _Persona = null;
        private int _PageSize = 25;
    }
}
