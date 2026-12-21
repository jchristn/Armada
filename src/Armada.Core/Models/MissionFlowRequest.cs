namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Who or what asked for the work of a <see cref="MissionFlow"/>.
    /// </summary>
    public class MissionFlowRequest
    {
        #region Public-Members

        /// <summary>Where the work came from: a person, an objective, a schedule and so on. Null when no lineage was recorded.</summary>
        public LineageRootKindEnum? RootKind { get; set; } = null;

        /// <summary>Employee whose run dispatched the work, or null.</summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>Name of that employee, or null.</summary>
        public string? EmployeeName { get; set; } = null;

        /// <summary>Person the work belongs to, or null.</summary>
        public string? UserId { get; set; } = null;

        /// <summary>Name of that person, else their email address, or null.</summary>
        public string? UserName { get; set; } = null;

        /// <summary>Lineage, or null for work from before 2.0.0.</summary>
        public string? LineageId { get; set; } = null;

        /// <summary>The start of the brief, at most 600 characters, or null when there is none.</summary>
        public string? Brief { get; set; } = null;

        /// <summary>Length of the whole brief in characters.</summary>
        public int BriefLength { get; set; } = 0;

        /// <summary>When the work was asked for (UTC).</summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        #endregion
    }
}
