namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using SyslogLogging;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;

    /// <summary>
    /// Applies <see cref="RetentionSettings"/> (V1 readiness W3.4): archives and optionally deletes inactive Ask
    /// threads, deletes old finished background jobs (always keeping the newest of each kind and name per tenant), deletes
    /// old finished vessel import batches, deletes old decided CLI tool permission requests, and deletes old Harbor metrics (on the job retention). Works on every database provider through the driver interfaces. The
    /// Admiral calls <see cref="PruneAsync"/> on the health-check loop's slow cadence. Settings are read on every
    /// call, so changes apply live. Not designed for concurrent calls.
    /// </summary>
    public class RetentionService
    {
        #region Public-Members

        /// <summary>
        /// Rules for the tables of later items (trigger fires, notification deliveries, reports), run after the built-in ones.
        /// </summary>
        public List<IRetentionRule> Rules { get; } = new List<IRetentionRule>();

        #endregion

        #region Private-Members

        private const int _BatchSize = 500;
        private const int _MaxBatchesPerPass = 200;

        private string _Header = "[RetentionService] ";
        private DatabaseDriver _Database;
        private ArmadaSettings _Settings;
        private LoggingModule _Logging;
        private Func<DateTime> _Clock;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="settings">Application settings; <see cref="ArmadaSettings.Retention"/> is read on every pass.</param>
        /// <param name="logging">Logging module.</param>
        /// <param name="clock">UTC clock; defaults to <see cref="DateTime.UtcNow"/>.</param>
        /// <exception cref="ArgumentNullException">When database, settings, or logging is null.</exception>
        public RetentionService(DatabaseDriver database, ArmadaSettings settings, LoggingModule logging, Func<DateTime>? clock = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Clock = clock ?? (() => DateTime.UtcNow);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Run every retention rule once. A failing rule is logged and does not stop the others.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Counts of what was archived and deleted.</returns>
        public async Task<RetentionResult> PruneAsync(CancellationToken token = default)
        {
            RetentionResult result = new RetentionResult();

            try { result.ConversationsDeleted = await DeleteInactiveConversationsAsync(token).ConfigureAwait(false); }
            catch (Exception ex) when (!(ex is OperationCanceledException)) { _Logging.Warn(_Header + "conversation deletion error: " + ex.Message); }

            try { result.ConversationsArchived = await ArchiveInactiveConversationsAsync(token).ConfigureAwait(false); }
            catch (Exception ex) when (!(ex is OperationCanceledException)) { _Logging.Warn(_Header + "conversation archiving error: " + ex.Message); }

            try { result.JobsDeleted = await PruneJobsAsync(token).ConfigureAwait(false); }
            catch (Exception ex) when (!(ex is OperationCanceledException)) { _Logging.Warn(_Header + "job pruning error: " + ex.Message); }

            try { result.ImportBatchesDeleted = await PruneImportBatchesAsync(token).ConfigureAwait(false); }
            catch (Exception ex) when (!(ex is OperationCanceledException)) { _Logging.Warn(_Header + "import batch pruning error: " + ex.Message); }

            try { result.CliPermissionRequestsDeleted = await PruneCliPermissionRequestsAsync(token).ConfigureAwait(false); }
            catch (Exception ex) when (!(ex is OperationCanceledException)) { _Logging.Warn(_Header + "CLI permission request pruning error: " + ex.Message); }

            try { result.HarborMetricsDeleted = await PruneHarborMetricsAsync(token).ConfigureAwait(false); }
            catch (Exception ex) when (!(ex is OperationCanceledException)) { _Logging.Warn(_Header + "Harbor metrics pruning error: " + ex.Message); }

            try { result.UsageSnapshotsDeleted = await PruneUsageSnapshotsAsync(token).ConfigureAwait(false); }
            catch (Exception ex) when (!(ex is OperationCanceledException)) { _Logging.Warn(_Header + "usage snapshot pruning error: " + ex.Message); }

            try { await PruneRunsAsync(token).ConfigureAwait(false); }
            catch (Exception ex) when (!(ex is OperationCanceledException)) { _Logging.Warn(_Header + "run pruning error: " + ex.Message); }
            try { result.AgentActsDeleted = await PruneAgentActsAsync(token).ConfigureAwait(false); }
            catch (Exception ex) when (!(ex is OperationCanceledException)) { _Logging.Warn(_Header + "agent audit pruning error: " + ex.Message); }

            try { result.InboxItemsDeleted = await PruneInboxItemsAsync(token).ConfigureAwait(false); }
            catch (Exception ex) when (!(ex is OperationCanceledException)) { _Logging.Warn(_Header + "inbox item pruning error: " + ex.Message); }

            try { result.WakesDeleted = await PruneWakesAsync(token).ConfigureAwait(false); }
            catch (Exception ex) when (!(ex is OperationCanceledException)) { _Logging.Warn(_Header + "wake pruning error: " + ex.Message); }

            foreach (IRetentionRule rule in Rules.ToList())
            {
                try { result.OtherDeleted += await rule.PruneAsync(_Settings.Retention, _Clock(), token).ConfigureAwait(false); }
                catch (Exception ex) when (!(ex is OperationCanceledException)) { _Logging.Warn(_Header + rule.Name + " pruning error: " + ex.Message); }
            }

            try { await _Database.InboxSnoozes.DeletePastAsync(_Clock(), token).ConfigureAwait(false); }
            catch (Exception ex) when (!(ex is OperationCanceledException)) { _Logging.Warn(_Header + "inbox snooze retention failed: " + ex.Message); }

            try { await _Database.IdempotencyKeys.DeleteExpiredAsync(_Clock(), token).ConfigureAwait(false); }
            catch (Exception ex) when (!(ex is OperationCanceledException)) { _Logging.Warn(_Header + "idempotency key pruning error: " + ex.Message); }

            if (result.Total > 0)
            {
                _Logging.Info(_Header + "archived " + result.ConversationsArchived + " and deleted " + result.ConversationsDeleted + " conversation(s); deleted " +
                    result.JobsDeleted + " job(s), " + result.ImportBatchesDeleted + " import batch(es), " + result.CliPermissionRequestsDeleted + " CLI permission request(s), and " +
                    result.HarborMetricsDeleted + " Harbor metrics row(s), " + result.UsageSnapshotsDeleted + " usage snapshot(s), " + result.AgentActsDeleted + " agent act(s), " +
                    result.InboxItemsDeleted + " inbox item(s), " + result.WakesDeleted + " wake(s) and " + result.OtherDeleted + " other row(s)");
            }

            return result;
        }

        /// <summary>
        /// Archive unpinned conversations inactive for <see cref="RetentionSettings.ConversationArchiveAfterDays"/> days.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Threads archived.</returns>
        public async Task<int> ArchiveInactiveConversationsAsync(CancellationToken token = default)
        {
            int days = _Settings.Retention.ConversationArchiveAfterDays;
            if (days <= 0) return 0;

            DateTime cutoff = _Clock().AddDays(-days);
            int archived = 0;
            for (int batch = 0; batch < _MaxBatchesPerPass; batch++)
            {
                token.ThrowIfCancellationRequested();
                List<Conversation> threads = await _Database.Conversations.EnumerateInactiveAsync(cutoff, false, _BatchSize, token).ConfigureAwait(false);
                if (threads.Count == 0) break;
                foreach (Conversation thread in threads)
                {
                    thread.Archived = true;
                    await _Database.Conversations.UpdateAsync(thread, token).ConfigureAwait(false);
                    archived++;
                }

                if (threads.Count < _BatchSize) break;
            }

            return archived;
        }

        /// <summary>
        /// Delete unpinned conversations inactive for <see cref="RetentionSettings.ConversationDeleteAfterDays"/> days,
        /// with their messages, tool calls, proposals, and tracked work.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Threads deleted.</returns>
        public async Task<int> DeleteInactiveConversationsAsync(CancellationToken token = default)
        {
            int days = _Settings.Retention.ConversationDeleteAfterDays;
            if (days <= 0) return 0;

            DateTime cutoff = _Clock().AddDays(-days);
            int deleted = 0;
            for (int batch = 0; batch < _MaxBatchesPerPass; batch++)
            {
                token.ThrowIfCancellationRequested();
                List<Conversation> threads = await _Database.Conversations.EnumerateInactiveAsync(cutoff, true, _BatchSize, token).ConfigureAwait(false);
                if (threads.Count == 0) break;
                int deletedThisBatch = 0;
                foreach (Conversation thread in threads)
                {
                    if (String.IsNullOrEmpty(thread.TenantId) || String.IsNullOrEmpty(thread.UserId)) continue;
                    if (await _Database.Conversations.DeleteAsync(thread.TenantId!, thread.UserId!, thread.Id, token).ConfigureAwait(false))
                    {
                        deleted++;
                        deletedThisBatch++;
                    }
                }

                // Stop when nothing could be deleted (avoids re-reading the same undeletable rows) or the page was short.
                if (deletedThisBatch == 0 || threads.Count < _BatchSize) break;
            }

            return deleted;
        }

        /// <summary>
        /// Delete finished background jobs that completed more than <see cref="RetentionSettings.JobRetentionDays"/>
        /// days ago, keeping the newest finished job of each kind and name per tenant.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Jobs deleted.</returns>
        public async Task<int> PruneJobsAsync(CancellationToken token = default)
        {
            int days = _Settings.Retention.JobRetentionDays;
            if (days <= 0) return 0;

            DateTime cutoff = _Clock().AddDays(-days);
            List<Job> jobs = await _Database.Jobs.EnumerateAsync(token).ConfigureAwait(false);
            List<Job> finished = jobs.Where(j => JobStateMachine.IsTerminal(j.Status)).ToList();

            HashSet<string> newestPerKind = new HashSet<string>(
                finished
                    .GroupBy(j => (j.TenantId ?? "") + "|" + j.Kind + "|" + j.Name)
                    .Select(g => g.OrderByDescending(FinishedUtc).ThenByDescending(j => j.Id, StringComparer.Ordinal).First().Id),
                StringComparer.Ordinal);

            int deleted = 0;
            foreach (Job job in finished)
            {
                token.ThrowIfCancellationRequested();
                if (newestPerKind.Contains(job.Id)) continue;
                if (FinishedUtc(job) >= cutoff) continue;
                await _Database.Jobs.DeleteAsync(job.Id, token).ConfigureAwait(false);
                deleted++;
            }

            return deleted;
        }

        /// <summary>
        /// Delete Harbor metrics older than <see cref="RetentionSettings.JobRetentionDays"/> days (they follow the finished
        /// job retention): records of Harbor jobs that ended before the cutoff, link-health samples from before it, and
        /// link events from before it except each Harbor's latest one, which the link timeline opens with.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Rows deleted.</returns>
        public async Task<int> PruneHarborMetricsAsync(CancellationToken token = default)
        {
            int days = _Settings.Retention.JobRetentionDays;
            if (days <= 0) return 0;

            DateTime cutoff = _Clock().AddDays(-days);
            int deleted = await _Database.HarborJobs.DeleteEndedBeforeAsync(cutoff, token).ConfigureAwait(false);
            deleted += await _Database.HarborLinkSamples.DeleteBeforeAsync(cutoff, token).ConfigureAwait(false);

            List<string> harborIds = await _Database.HarborLinkEvents.EnumerateHarborIdsAsync(token).ConfigureAwait(false);
            foreach (string harborId in harborIds)
            {
                token.ThrowIfCancellationRequested();
                HarborLinkEvent? latestBeforeCutoff = await _Database.HarborLinkEvents.ReadLatestBeforeAsync(harborId, cutoff, token).ConfigureAwait(false);
                if (latestBeforeCutoff == null) continue;
                deleted += await _Database.HarborLinkEvents.DeleteBeforeAsync(harborId, latestBeforeCutoff.OccurredUtc, token).ConfigureAwait(false);
            }

            return deleted;
        }

        /// <summary>
        /// Delete finished vessel import batches last updated more than
        /// <see cref="RetentionSettings.ImportBatchRetentionDays"/> days ago, with their items and recommendations.
        /// Batches whose fleet categorization is still pending or running are kept.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Batches deleted.</returns>
        public async Task<int> PruneImportBatchesAsync(CancellationToken token = default)
        {
            int days = _Settings.Retention.ImportBatchRetentionDays;
            if (days <= 0) return 0;

            DateTime cutoff = _Clock().AddDays(-days);
            List<TenantMetadata> tenants = await _Database.Tenants.EnumerateAsync(token).ConfigureAwait(false);
            int deleted = 0;

            foreach (TenantMetadata tenant in tenants)
            {
                if (String.IsNullOrEmpty(tenant.Id)) continue;
                List<string> expired = new List<string>();
                EnumerationQuery query = new EnumerationQuery { MaxResults = 100, CreatedBefore = cutoff };
                while (true)
                {
                    token.ThrowIfCancellationRequested();
                    EnumerationResult<VesselImportBatch> page = await _Database.VesselImportBatches.EnumerateAsync(tenant.Id, query, token).ConfigureAwait(false);
                    foreach (VesselImportBatch batch in page.Objects)
                    {
                        if (!IsFinished(batch)) continue;
                        DateTime last = batch.CompletedUtc.HasValue && batch.CompletedUtc.Value > batch.LastUpdateUtc ? batch.CompletedUtc.Value : batch.LastUpdateUtc;
                        if (last < cutoff) expired.Add(batch.Id);
                    }

                    if (!query.MoveNext(page)) break;
                }

                foreach (string batchId in expired)
                {
                    await _Database.VesselImportBatches.DeleteAsync(tenant.Id, batchId, token).ConfigureAwait(false);
                    deleted++;
                }
            }

            return deleted;
        }

        /// <summary>
        /// Delete run tokens that expired more than a day ago, and turns that ended and inbox items that were disposed of more than
        /// <see cref="ArmadaSettings.DataRetentionDays"/> days ago (none when that is 0).
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Rows deleted.</returns>
        public async Task<int> PruneRunsAsync(CancellationToken token = default)
        {
            int deleted = await _Database.RunTokens.DeleteExpiredAsync(_Clock().AddDays(-1), token).ConfigureAwait(false);
            if (_Settings.DataRetentionDays > 0)
            {
                DateTime before = _Clock().AddDays(-_Settings.DataRetentionDays);
                deleted += await _Database.Turns.DeleteEndedAsync(before, token).ConfigureAwait(false);
                deleted += await _Database.EmployeeInbox.DeleteDoneAsync(before, token).ConfigureAwait(false);
            }

            return deleted;
        }

        /// <summary>
        /// Delete inbox items disposed of more than <see cref="RetentionSettings.InboxItemRetentionDays"/> days ago. Items that
        /// wait or are being read are kept.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Items deleted.</returns>
        public async Task<int> PruneInboxItemsAsync(CancellationToken token = default)
        {
            int days = _Settings.Retention.InboxItemRetentionDays;
            if (days <= 0) return 0;
            return await _Database.EmployeeInbox.DeleteDoneAsync(_Clock().AddDays(-days), token).ConfigureAwait(false);
        }

        /// <summary>
        /// Delete wakes that ended more than <see cref="RetentionSettings.WakeRetentionDays"/> days ago, keeping the newest five of
        /// each standing order, which its next wake turn reads.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Wakes deleted.</returns>
        public async Task<int> PruneWakesAsync(CancellationToken token = default)
        {
            int days = _Settings.Retention.WakeRetentionDays;
            if (days <= 0) return 0;
            DateTime cutoff = _Clock().AddDays(-days);
            int total = 0;
            for (int batch = 0; batch < _MaxBatchesPerPass; batch++)
            {
                token.ThrowIfCancellationRequested();
                int deleted = await _Database.Wakes.DeleteEndedBeforeAsync(cutoff, 5, _BatchSize, token).ConfigureAwait(false);
                total += deleted;
                if (deleted == 0) break;
            }

            return total;
        }

        /// <summary>
        /// Delete CLI tool permission requests decided, expired, or cancelled more than
        /// <see cref="RetentionSettings.CliPermissionRequestRetentionDays"/> days ago. Pending requests are kept.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Requests deleted.</returns>
        public async Task<int> PruneCliPermissionRequestsAsync(CancellationToken token = default)
        {
            int days = _Settings.Retention.CliPermissionRequestRetentionDays;
            if (days <= 0) return 0;
            DateTime cutoff = _Clock().AddDays(-days);
            return await _Database.CliPermissionRequests.DeleteFinishedBeforeAsync(cutoff, token).ConfigureAwait(false);
        }

        /// <summary>Prune raw observations in retry-safe batches, preserving latest-state age and windows.</summary>
        public async Task<int> PruneUsageSnapshotsAsync(CancellationToken token = default)
        {
            using UsageTelemetryOperation telemetry = UsageTelemetry.Start("retention");
            DateTime cutoff = UsageRollupBuilder.Hour(_Clock().AddDays(-_Settings.UsageCapture.RawSnapshotRetentionDays));
            int total = 0;
            for (int batch = 0; batch < _MaxBatchesPerPass; batch++)
            {
                token.ThrowIfCancellationRequested();
                int deleted = await _Database.UsageSnapshots.DeleteOlderThanAsync(cutoff, token).ConfigureAwait(false);
                total += deleted;
                UsageTelemetry.Deleted("raw", deleted);
                if (deleted < _BatchSize) break;
            }
            int rollupsDeleted = await _Database.UsageRollups.DeleteOlderThanAsync(UsageRollupBuilder.Hour(_Clock().AddDays(-_Settings.UsageCapture.RollupRetentionDays)), token).ConfigureAwait(false);
            UsageTelemetry.Deleted("rollup", rollupsDeleted);
            int metadataDeleted = await _Database.UsageSnapshots.PruneInactiveStateAsync(UsageRollupBuilder.Hour(_Clock().AddDays(-_Settings.UsageCapture.RollupRetentionDays)), token).ConfigureAwait(false);
            UsageTelemetry.Deleted("metadata", metadataDeleted);
            telemetry.Complete();
            return total;
        }

        /// <summary>
        /// Delete rows of the agent audit past their retention.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The number deleted.</returns>
        public async Task<int> PruneAgentActsAsync(CancellationToken token = default)
        {
            DateTime cutoff = _Clock().AddDays(-_Settings.Retention.AgentAuditRetentionDays);
            int total = 0;
            for (int batch = 0; batch < _MaxBatchesPerPass; batch++)
            {
                token.ThrowIfCancellationRequested();
                int deleted = await _Database.AgentActs.DeleteBeforeAsync(cutoff, _BatchSize, token).ConfigureAwait(false);
                total += deleted;
                if (deleted < _BatchSize) break;
            }

            return total;
        }

        #endregion

        #region Private-Methods

        private static DateTime FinishedUtc(Job job)
        {
            return job.CompletedUtc ?? job.LastUpdateUtc;
        }

        private static bool IsFinished(VesselImportBatch batch)
        {
            bool statusFinished = batch.Status == VesselImportBatchStatusEnum.Completed
                || batch.Status == VesselImportBatchStatusEnum.CompletedWithFailures
                || batch.Status == VesselImportBatchStatusEnum.Failed;
            bool categorizing = batch.CategorizationStatus == VesselImportCategorizationStatusEnum.Pending
                || batch.CategorizationStatus == VesselImportCategorizationStatusEnum.Running;
            return statusFinished && !categorizing;
        }

        #endregion
    }
}
