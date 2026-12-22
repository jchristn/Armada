namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using SyslogLogging;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;

    /// <summary>
    /// Closes the stored report of an upgrade to 2.0 (AG-1.7). The data steps write what they moved inside their own
    /// transactions; this adds what only the start as a whole knows: the outcome, the drops, the findings about settings and
    /// clients, and the files that hold old tokens in the clear. Holds no state between calls.
    /// </summary>
    internal sealed class UpgradeReportRecorder
    {
        private static readonly UpgradeFindingKindEnum[] _FromCheck = new[]
        {
            UpgradeFindingKindEnum.Setting, UpgradeFindingKindEnum.SettingsTemplate, UpgradeFindingKindEnum.AutoApprove, UpgradeFindingKindEnum.DefaultCredential, UpgradeFindingKindEnum.Client
        };

        private const string _Header = "[UpgradeReportRecorder] ";
        private readonly ArmadaSettings _Settings;
        private readonly LoggingModule _Logging;
        private readonly Func<DateTime> _Clock;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="settings">Settings of the installation.</param>
        /// <param name="logging">Logging module.</param>
        /// <param name="clock">Clock.</param>
        /// <exception cref="ArgumentNullException">An argument is missing.</exception>
        internal UpgradeReportRecorder(ArmadaSettings settings, LoggingModule logging, Func<DateTime> clock)
        {
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Clock = clock ?? throw new ArgumentNullException(nameof(clock));
        }

        /// <summary>
        /// Record what did not match, in a transaction of its own, since the one that found it was rolled back.
        /// </summary>
        /// <param name="driver">Database driver.</param>
        /// <param name="result">What was prepared for this start.</param>
        /// <param name="failure">The verification that failed.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        internal async Task FailAsync(DatabaseDriver driver, MigrationBackupResult result, SchemaVerificationException failure, CancellationToken token = default)
        {
            try
            {
                await driver.UpgradeReports.ChangeAsync(report =>
                {
                    Describe(report, result);
                    report.Status = UpgradeReportStatusEnum.Failed;
                    report.FailureReason = failure.Message;
                    report.Detail.Mismatches = failure.Mismatches.ToList();
                }, token).ConfigureAwait(false);
            }
            catch (DbException ex)
            {
                // The caller throws the failure itself, which says the same.
                _Logging.Warn(_Header + "could not store the upgrade report: " + ex.Message);
            }
        }

        /// <summary>
        /// Close the report of an upgrade that has finished, also when an earlier start was killed before it could. Does
        /// nothing on any other start.
        /// </summary>
        /// <param name="driver">Database driver.</param>
        /// <param name="result">What was prepared for this start.</param>
        /// <param name="pendingBefore">Labels of the removals that were still to do before it.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        internal async Task CompleteAsync(DatabaseDriver driver, MigrationBackupResult result, List<string> pendingBefore, CancellationToken token = default)
        {
            if (!result.IsUpgradeTo20)
            {
                UpgradeReport? latest = await driver.UpgradeReports.ReadLatestAsync(token).ConfigureAwait(false);
                if (latest == null || latest.Status == UpgradeReportStatusEnum.Completed) return;
            }

            UpgradeReport stored = await driver.UpgradeReports.ChangeAsync(report =>
            {
                Describe(report, result);
                report.Status = UpgradeReportStatusEnum.Completed;
                report.FailureReason = null;
                report.Detail.Mismatches.Clear();
                report.Detail.Dropped = report.Detail.Dropped.Union(pendingBefore).ToList();
                report.Detail.ClearTextFiles = ClearTextCopies.Find(_Settings);
                report.ToSchemaVersion = driver.GetLatestSchemaVersion();
                report.CompletedUtc = _Clock().ToUniversalTime();
            }, token).ConfigureAwait(false);

            _Logging.Warn(_Header + "upgrade to 2.0 " + stored.Summarize());
            foreach (string file in stored.Detail.ClearTextFiles)
                _Logging.Warn(_Header + "holds tokens and keys of the old version in the clear, delete it when you will not go back: " + file);
        }

        /// <summary>
        /// The findings of the check before the upgrade that the report keeps. The check says a default password or token
        /// is still accepted; once the upgrade has retired it, the report says so in its own words, and the check's line,
        /// no longer true, is left out.
        /// </summary>
        /// <param name="stored">What the upgrade recorded.</param>
        /// <param name="check">The check before the upgrade.</param>
        /// <returns>The findings to add.</returns>
        internal static List<UpgradeFinding> FromCheck(UpgradeReportDetail stored, UpgradeCheckReport check)
        {
            bool password = stored.Findings.Any(f => f.Kind == UpgradeFindingKindEnum.DefaultCredentialRetired && String.Equals(f.Subject, Constants.DefaultUserEmail, StringComparison.OrdinalIgnoreCase));
            bool bearer = stored.Findings.Any(f => f.Kind == UpgradeFindingKindEnum.DefaultCredentialRetired && !String.Equals(f.Subject, Constants.DefaultUserEmail, StringComparison.OrdinalIgnoreCase));
            return check.Findings
                .Where(f => _FromCheck.Contains(f.Kind))
                .Where(f => f.Kind != UpgradeFindingKindEnum.DefaultCredential || !(String.Equals(f.Subject, Constants.DefaultUserEmail, StringComparison.OrdinalIgnoreCase) ? password : bearer))
                .ToList();
        }

        private static void Describe(UpgradeReport report, MigrationBackupResult result)
        {
            if (result.CurrentVersion > 0 && result.CurrentVersion <= MigrationBackupService.LastSchemaVersionBefore20)
            {
                report.FromSchemaVersion = result.CurrentVersion;
                report.FromProductVersion = UpgradeReportRows.ReleaseOf(result.CurrentVersion);
            }

            if (result.UpgradeCheck == null) return;
            UpgradeReportDetail check = new UpgradeReportDetail { Findings = FromCheck(report.Detail, result.UpgradeCheck) };
            UpgradeReportRows.Merge(report.Detail, check);
        }
    }
}
