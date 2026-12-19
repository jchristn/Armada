namespace Armada.Server.Mcp
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Arguments of the envelope and plan fit tools.
    /// </summary>
    public class PlanFitToolArgs
    {
        /// <summary>
        /// Employee whose envelope to set.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Duty the envelope is for.
        /// </summary>
        public DutyEnum? Duty { get; set; } = null;

        /// <summary>
        /// Tier of the envelope or the slice.
        /// </summary>
        public CaptainTierEnum? Tier { get; set; } = null;

        /// <summary>
        /// Captain target of the envelope or the slice.
        /// </summary>
        public CaptainTarget? CaptainTarget { get; set; } = null;

        /// <summary>
        /// Most files.
        /// </summary>
        public int? MaxFiles { get; set; } = null;

        /// <summary>
        /// Most steps.
        /// </summary>
        public int? MaxSteps { get; set; } = null;

        /// <summary>
        /// Most context tokens.
        /// </summary>
        public int? MaxContextTokens { get; set; } = null;

        /// <summary>
        /// Capabilities the employee relies on.
        /// </summary>
        public List<string>? Capabilities { get; set; } = null;

        /// <summary>
        /// Take the measured limits.
        /// </summary>
        public bool AcceptMeasured { get; set; } = false;

        /// <summary>
        /// Draft plan.
        /// </summary>
        public ArchitectPlan? Plan { get; set; } = null;

        /// <summary>
        /// Vessel the plan is for.
        /// </summary>
        public string? VesselId { get; set; } = null;

        /// <summary>
        /// Executive that would dispatch the plan.
        /// </summary>
        public string? Executive { get; set; } = null;

        /// <summary>
        /// Plan: its Plan stage mission.
        /// </summary>
        public string? PlanId { get; set; } = null;

        /// <summary>
        /// Slice number, from 1.
        /// </summary>
        public int SliceNumber { get; set; } = 0;

        /// <summary>
        /// Employee the slice goes to.
        /// </summary>
        public string? Employee { get; set; } = null;

        /// <summary>
        /// Why.
        /// </summary>
        public string? Reason { get; set; } = null;
    }
}
