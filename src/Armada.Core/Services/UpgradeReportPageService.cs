namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;

    /// <summary>
    /// The What Changed page of one person (AG-2.31): the stored report of the last finished upgrade, the Harbors that still
    /// need an update, and whether the page should open by itself. Holds no state between calls.
    /// </summary>
    public class UpgradeReportPageService
    {
        private readonly DatabaseDriver _Database;
        private readonly Func<DateTime> _Clock;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="clock">Clock, for tests.</param>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public UpgradeReportPageService(DatabaseDriver database, Func<DateTime>? clock = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Clock = clock ?? (() => DateTime.UtcNow);
        }

        /// <summary>
        /// Read the page.
        /// </summary>
        /// <param name="caller">Caller. A caller who does not administer the server gets only what concerns its tenant.</param>
        /// <param name="client">The kind of client that asks; Unknown never opens the page by itself.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page; without a report when the installation was never upgraded.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        public async Task<UpgradeReportPage> ReadAsync(AuthContext caller, CredentialClientEnum client, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            UpgradeReportPage page = new UpgradeReportPage();
            UpgradeReport? report = await _Database.UpgradeReports.ReadLatestAsync(token).ConfigureAwait(false);
            if (report == null || report.Status != UpgradeReportStatusEnum.Completed) return page;

            DateTime upgradedUtc = report.CompletedUtc ?? report.StartedUtc;
            page.Show = await ShouldShowAsync(caller, client, report.Id, upgradedUtc, token).ConfigureAwait(false);
            page.Harbors = await ReadHarborsAsync(caller, upgradedUtc, token).ConfigureAwait(false);
            page.Restricted = !caller.IsAdmin;
            if (page.Restricted)
            {
                // The report covers every tenant, and its findings name settings, files and captains of all of them.
                report.FailureReason = null;
                report.Detail = new UpgradeReportDetail
                {
                    Employees = report.Detail.Employees.Where(e => String.Equals(e.TenantId, caller.TenantId, StringComparison.Ordinal)).ToList()
                };
            }

            page.Report = report;
            return page;
        }

        /// <summary>
        /// Record that the caller has seen the page in one kind of client, so that it does not open there again.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="client">Kind of client.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page as it is now.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the client is Unknown.</exception>
        public async Task<UpgradeReportPage> MarkSeenAsync(AuthContext caller, CredentialClientEnum client, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            if (client == CredentialClientEnum.Unknown) throw new ArgumentException("Name the client the page was shown in: Dashboard, Tui or Mobile.", nameof(client));
            UpgradeReport? report = await _Database.UpgradeReports.ReadLatestAsync(token).ConfigureAwait(false);
            if (report?.Status == UpgradeReportStatusEnum.Completed && !String.IsNullOrEmpty(caller.UserId) && !String.IsNullOrEmpty(caller.TenantId))
                await _Database.UpgradeReports.MarkSeenAsync(caller.TenantId, caller.UserId, client, report.Id, _Clock(), token).ConfigureAwait(false);
            return await ReadAsync(caller, client, token).ConfigureAwait(false);
        }

        private async Task<bool> ShouldShowAsync(AuthContext caller, CredentialClientEnum client, string reportId, DateTime upgradedUtc, CancellationToken token)
        {
            if (client == CredentialClientEnum.Unknown || String.IsNullOrEmpty(caller.UserId)) return false;
            UserMaster? person = await _Database.Users.ReadByIdAsync(caller.UserId, token).ConfigureAwait(false);
            // Somebody who joined after the upgrade never knew the older version.
            if (person == null || person.CreatedUtc > upgradedUtc) return false;
            return !String.Equals(await _Database.UpgradeReports.ReadSeenAsync(caller.UserId, client, token).ConfigureAwait(false), reportId, StringComparison.Ordinal);
        }

        private async Task<List<UpgradeHarbor>> ReadHarborsAsync(AuthContext caller, DateTime upgradedUtc, CancellationToken token)
        {
            List<Harbor> harbors;
            if (caller.IsAdmin) harbors = await _Database.Harbors.EnumerateAsync(token).ConfigureAwait(false);
            else if (String.IsNullOrEmpty(caller.TenantId) || String.IsNullOrEmpty(caller.UserId)) return new List<UpgradeHarbor>();
            else if (caller.IsTenantAdmin) harbors = await _Database.Harbors.EnumerateAsync(caller.TenantId, token).ConfigureAwait(false);
            else harbors = await _Database.Harbors.EnumerateAsync(caller.TenantId, caller.UserId, token).ConfigureAwait(false);

            // A Harbor added after the upgrade states no version until it connects for the first time, and needs no update.
            return harbors.Where(h => h.Enabled && h.CreatedUtc <= upgradedUtc && HarborProtocolVersion.RefuseHarbor(h.ProtocolVersion) != null)
                .OrderBy(h => h.Name, StringComparer.OrdinalIgnoreCase)
                .Take(CollectionLimits.MaxRequestItems)
                .Select(h => new UpgradeHarbor { Id = h.Id, Name = h.Name, OsPlatform = h.OsPlatform })
                .ToList();
        }
    }
}
