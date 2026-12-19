namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// A report an employee filed (AG-5.10): a status, an incident, a decision, a handoff or a root executive's brief. A report
    /// is never changed once filed.
    /// </summary>
    public class Report
    {
        #region Public-Members

        /// <summary>
        /// Most characters of a title.
        /// </summary>
        public const int MaxTitleLength = 200;

        /// <summary>
        /// Most characters of a body.
        /// </summary>
        public const int MaxBodyLength = 32000;

        /// <summary>
        /// Most metrics, issues or decisions in one report.
        /// </summary>
        public const int MaxEntries = 50;

        /// <summary>
        /// Report id (rpt_).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.ReportIdPrefix, 24);

        /// <summary>
        /// Tenant id.
        /// </summary>
        public string TenantId { get; set; } = String.Empty;

        /// <summary>
        /// The employee that filed it (emp_).
        /// </summary>
        public string EmployeeId { get; set; } = String.Empty;

        /// <summary>
        /// The filer's name when it was read, or null.
        /// </summary>
        public string? EmployeeName { get; set; } = null;

        /// <summary>
        /// What it is.
        /// </summary>
        public ReportKindEnum Kind { get; set; } = ReportKindEnum.Status;

        /// <summary>
        /// How healthy the work it covers is.
        /// </summary>
        public ReportHealthEnum Health { get; set; } = ReportHealthEnum.Unknown;

        /// <summary>
        /// Who it is for.
        /// </summary>
        public ReportAudienceEnum Audience { get; set; } = ReportAudienceEnum.Manager;

        /// <summary>
        /// Title.
        /// </summary>
        public string Title { get; set; } = String.Empty;

        /// <summary>
        /// Body, in the language of its reader.
        /// </summary>
        public string? Body { get; set; } = null;

        /// <summary>
        /// Numbers. In a brief each one is a stored count with a link to its source.
        /// </summary>
        [CollectionBound(MaxEntries + 10, Reason = "Its own metrics, and in a brief the figures Armada counted")]
        public List<ReportMetric> Metrics { get; set; } = new List<ReportMetric>();

        /// <summary>
        /// Issues it raises.
        /// </summary>
        [CollectionBound(MaxEntries)]
        public List<string> Issues { get; set; } = new List<string>();

        /// <summary>
        /// Decisions it records.
        /// </summary>
        [CollectionBound(MaxEntries)]
        public List<string> Decisions { get; set; } = new List<string>();

        /// <summary>
        /// The language it was written in (a brief: its owner's), or null.
        /// </summary>
        public string? Locale { get; set; } = null;

        /// <summary>
        /// The lineage of the run that filed it, or null.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// The turn that filed it, or null.
        /// </summary>
        public string? TurnId { get; set; } = null;

        /// <summary>
        /// The wake that filed it, or null.
        /// </summary>
        public string? WakeId { get; set; } = null;

        /// <summary>
        /// A brief: the start of the time it covers (the previous brief), UTC, or null.
        /// </summary>
        public DateTime? PeriodStartUtc { get; set; } = null;

        /// <summary>
        /// When it was filed, UTC.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        #endregion
    }
}
