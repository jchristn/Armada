namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Enums;

    /// <summary>
    /// Which rollup rows a question is about. Every field narrows; null or empty leaves it open.
    /// </summary>
    internal sealed class InsightRollupFilter
    {
        internal string TenantId { get; set; } = "";

        // First and last day, as yyyy-MM-dd in the tenant's time zone.
        internal string FromDay { get; set; } = "";

        internal string ToDay { get; set; } = "";

        // What the caller sees: employees that were one of these or below one of them on the day. Null sees the whole tenant,
        // including the work that concerns no employee.
        internal List<string>? SubtreeIds { get; set; } = null;

        internal string? ExecutiveId { get; set; } = null;

        internal string? SubtreeId { get; set; } = null;

        internal string? EmployeeId { get; set; } = null;

        internal string? Duty { get; set; } = null;

        internal string? CaptainId { get; set; } = null;

        internal string? LoginId { get; set; } = null;

        internal string? VesselId { get; set; } = null;

        internal string? RevisionId { get; set; } = null;

        // True when the rows of organizations answer it without reading those of employees.
        internal bool OrganizationsOnly => SubtreeIds == null && SubtreeId == null && EmployeeId == null && Duty == null && CaptainId == null && LoginId == null && VesselId == null && RevisionId == null;

        internal InsightRollupFilter Copy()
        {
            return (InsightRollupFilter)MemberwiseClone();
        }

        // The dimensions it narrows by, beside the tree.
        internal List<InsightDimensionEnum> Dimensions()
        {
            List<InsightDimensionEnum> used = new List<InsightDimensionEnum>();
            if (EmployeeId != null || SubtreeId != null || SubtreeIds != null) used.Add(InsightDimensionEnum.Employee);
            if (Duty != null) used.Add(InsightDimensionEnum.Duty);
            if (CaptainId != null) used.Add(InsightDimensionEnum.Captain);
            if (LoginId != null) used.Add(InsightDimensionEnum.Login);
            if (VesselId != null) used.Add(InsightDimensionEnum.Vessel);
            if (RevisionId != null) used.Add(InsightDimensionEnum.Revision);
            return used;
        }
    }
}
