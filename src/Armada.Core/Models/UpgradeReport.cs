namespace Armada.Core.Models
{
    using System;
    using System.Linq;
    using Armada.Core.Enums;

    /// <summary>
    /// What one upgrade of the database did (AG-1.7): what moved, what it became, what could not be kept, what was dropped
    /// and what a person still has to do. Stored in <c>upgrade_reports</c>. An upgrade covers the whole server, so a report
    /// belongs to no tenant.
    /// </summary>
    public class UpgradeReport
    {
        #region Public-Members

        /// <summary>
        /// Report id (prefix upr_).
        /// </summary>
        public string Id
        {
            get => _Id;
            set => _Id = String.IsNullOrEmpty(value) ? throw new ArgumentNullException(nameof(Id)) : value;
        }

        /// <summary>
        /// Schema version before the upgrade.
        /// </summary>
        public int? FromSchemaVersion { get; set; } = null;

        /// <summary>
        /// Schema version after it; null until it has finished.
        /// </summary>
        public int? ToSchemaVersion { get; set; } = null;

        /// <summary>
        /// Release the database came from, as far as its schema version tells.
        /// </summary>
        public string? FromProductVersion { get; set; } = null;

        /// <summary>
        /// Release that ran the upgrade.
        /// </summary>
        public string? ToProductVersion { get; set; } = null;

        /// <summary>
        /// State of the upgrade.
        /// </summary>
        public UpgradeReportStatusEnum Status { get; set; } = UpgradeReportStatusEnum.Running;

        /// <summary>
        /// Why the last start stopped; null unless <see cref="Status"/> is Failed.
        /// </summary>
        public string? FailureReason { get; set; } = null;

        /// <summary>
        /// When the upgrade began.
        /// </summary>
        public DateTime StartedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When it finished; null until then.
        /// </summary>
        public DateTime? CompletedUtc { get; set; } = null;

        /// <summary>
        /// The details.
        /// </summary>
        public UpgradeReportDetail Detail
        {
            get => _Detail;
            set => _Detail = value ?? new UpgradeReportDetail();
        }

        #endregion

        #region Private-Members

        private string _Id = Constants.IdGenerator.GenerateKSortable(Constants.UpgradeReportIdPrefix, 24);
        private UpgradeReportDetail _Detail = new UpgradeReportDetail();

        #endregion

        #region Public-Methods

        /// <summary>
        /// The report in a few words, for a log line.
        /// </summary>
        /// <returns>The text.</returns>
        public string Summarize()
        {
            int warnings = Detail.Findings.Count(f => f.Severity != UpgradeFindingSeverityEnum.Info);
            return Status + ": " + Detail.Employees.Count + " personas became employees, " + Detail.Dropped.Count + " old tables and columns dropped, "
                + warnings + " findings to look at (report " + Id + ")";
        }

        #endregion
    }
}
