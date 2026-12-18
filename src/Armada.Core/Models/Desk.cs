namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// The desk of an executive or a manager (AG-5.4): a stored, bounded summary rebuilt from records whenever they change, never
    /// from a model's recollection. The organization section of its prompt and the office's desk panel read it. Work a person
    /// started privately is named with who asked; nothing anyone wrote in a conversation is in it.
    /// </summary>
    public class Desk
    {
        #region Public-Members

        /// <summary>
        /// Most entries of each list.
        /// </summary>
        public const int MaxEntries = 25;

        /// <summary>
        /// Most reports in the digest from below.
        /// </summary>
        public const int MaxReports = 20;

        /// <summary>
        /// Most wake outcomes.
        /// </summary>
        public const int MaxWakes = 5;

        /// <summary>
        /// The employee whose desk it is (emp_).
        /// </summary>
        public string EmployeeId { get; set; } = String.Empty;

        /// <summary>
        /// Tenant id.
        /// </summary>
        public string TenantId { get; set; } = String.Empty;

        /// <summary>
        /// The employee's name.
        /// </summary>
        public string Name { get; set; } = String.Empty;

        /// <summary>
        /// The employee's title, or null.
        /// </summary>
        public string? Title { get; set; } = null;

        /// <summary>
        /// Health: the latest report of the employee combined with what Armada measured.
        /// </summary>
        public ReportHealthEnum Health { get; set; } = ReportHealthEnum.Unknown;

        /// <summary>
        /// Why the health is what it is, in plain words.
        /// </summary>
        [CollectionBound(MaxEntries, Reason = "One per cause of a health the desk names")]
        public List<string> HealthReasons { get; set; } = new List<string>();

        /// <summary>
        /// Open objectives it owns.
        /// </summary>
        [CollectionBound(MaxEntries, Reason = "The first entries; Truncated names a section that has more")]
        public List<DeskEntry> Objectives { get; set; } = new List<DeskEntry>();

        /// <summary>
        /// Its direct reports and what each is doing.
        /// </summary>
        [CollectionBound(MaxEntries, Reason = "The first entries; Truncated names a section that has more")]
        public List<DeskMember> Team { get; set; } = new List<DeskMember>();

        /// <summary>
        /// Work its lineages have under way, with who asked.
        /// </summary>
        [CollectionBound(MaxEntries, Reason = "The first entries; Truncated names a section that has more")]
        public List<DeskEntry> Work { get; set; } = new List<DeskEntry>();

        /// <summary>
        /// Proposals of its conversations that wait for an answer.
        /// </summary>
        [CollectionBound(MaxEntries, Reason = "The first entries; Truncated names a section that has more")]
        public List<DeskEntry> Proposals { get; set; } = new List<DeskEntry>();

        /// <summary>
        /// Escalations in its inbox that wait.
        /// </summary>
        [CollectionBound(MaxEntries, Reason = "The first entries; Truncated names a section that has more")]
        public List<DeskEntry> Escalations { get; set; } = new List<DeskEntry>();

        /// <summary>
        /// Freezes that hold it or its team.
        /// </summary>
        [CollectionBound(MaxEntries, Reason = "The first entries; Truncated names a section that has more")]
        public List<DeskEntry> Freezes { get; set; } = new List<DeskEntry>();

        /// <summary>
        /// The outcomes of its last wakes, newest first.
        /// </summary>
        [CollectionBound(MaxWakes, Reason = "The last wakes")]
        public List<DeskEntry> Wakes { get; set; } = new List<DeskEntry>();

        /// <summary>
        /// The newest reports from below, newest first.
        /// </summary>
        [CollectionBound(MaxReports, Reason = "The latest reports")]
        public List<DeskEntry> Reports { get; set; } = new List<DeskEntry>();

        /// <summary>
        /// Its last brief, or null.
        /// </summary>
        public DeskEntry? LastBrief { get; set; } = null;

        /// <summary>
        /// Lists that had more entries than the desk keeps.
        /// </summary>
        [CollectionBound(16, Reason = "At most one name per section")]
        public List<string> Truncated { get; set; } = new List<string>();

        /// <summary>
        /// When it was built from the records, UTC.
        /// </summary>
        public DateTime BuiltUtc { get; set; } = DateTime.UtcNow;

        #endregion
    }
}
